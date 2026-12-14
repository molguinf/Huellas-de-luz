"""El mar del despertar (final de la introducción): olas lentas que rompen y se retiran sobre la arena. Original, sintetizado.

Uso: python Tools/Intro/sonido_mar.py
Crea Assets/05_Audio/Intro/Amb_Mar.wav (estéreo, 32 kHz, 26 s). Suena sobre el negro al final de la introducción y
sigue unos segundos al llegar a la Bahía, mientras se apaga (IntroHistoria.MarQueSeApaga).
"""
import os

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
DESTINO = os.path.join(RAIZ, "Assets", "05_Audio", "Intro", "Amb_Mar.wav")
SR = 32000
DUR = 26.0


def ruido(n, rng):
    """Ruido rosado aproximado (filtro de Voss simplificado por suma de pasabajos)."""
    w = rng.standard_normal(n)
    out = np.zeros(n)
    for fc, g in ((80, 1.0), (300, 0.7), (1200, 0.45), (4000, 0.25)):
        out += sosfilt(butter(1, fc, "low", fs=SR, output="sos"), w) * g
    return out / np.max(np.abs(out))


def canal(semilla, retraso):
    rng = np.random.default_rng(semilla)
    n = int(SR * DUR)
    t = np.arange(n) / SR
    fondo = sosfilt(butter(2, 420, "low", fs=SR, output="sos"), ruido(n, rng)) * 0.18
    rompe = np.zeros(n)
    espuma = sosfilt(butter(2, [700, 6000], "band", fs=SR, output="sos"), ruido(n, rng))
    cuerpo = sosfilt(butter(2, 900, "low", fs=SR, output="sos"), ruido(n, rng))
    inicio = 0.8 + retraso
    while inicio < DUR:
        largo = rng.uniform(5.5, 7.5)
        k = np.clip((t - inicio) / largo, 0, 1)
        sube = np.clip((t - inicio) / 1.6, 0, 1) ** 2
        env = np.where(t < inicio, 0, sube * np.exp(-k * 4.2) * (1 - k))
        rompe += env * (cuerpo * 0.55 + espuma * 0.35) * rng.uniform(0.7, 1.0)
        inicio += largo * rng.uniform(0.9, 1.15)
    x = fondo + rompe
    return x


def main():
    izq, der = canal(3, 0.0), canal(5, 0.35)
    st = np.stack([izq, der], axis=1)
    # Entra y sale suave.
    n = st.shape[0]
    f = np.ones(n)
    f[: SR * 2] = np.linspace(0, 1, SR * 2)
    f[-SR * 3:] = np.linspace(1, 0, SR * 3)
    st *= f[:, None]
    st /= np.max(np.abs(st)) / 0.6
    os.makedirs(os.path.dirname(DESTINO), exist_ok=True)
    wavfile.write(DESTINO, SR, (st * 32767).astype(np.int16))
    print("Mar:", DESTINO)


if __name__ == "__main__":
    main()
