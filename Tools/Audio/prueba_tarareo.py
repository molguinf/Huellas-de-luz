"""Prueba de audio del tarareo de Noa: «Mmm... mmm... mmm...», grave, media y aguda.
Síntesis pura (sin muestras ni voces grabadas). No se integra en el juego: es para escucharla y decidir.
Genera en Docs/Revisiones/Bahia/Pruebas_Audio:
  tarareo_prueba.wav       las tres notas tarareadas, con la sala del campanario
  tarareo_y_campanas.wav   el tarareo y después las mismas notas en campana, para comparar
Uso: python Tools/Audio/prueba_tarareo.py
"""
import os
import wave

import numpy as np
from scipy import signal

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SALIDA = os.path.join(ROOT, "Docs", "Revisiones", "Bahia", "Pruebas_Audio")
rng = np.random.default_rng(5)

# Grave, media y aguda: re, la y re de la octava siguiente. Intervalos amplios y fáciles de distinguir de oído.
NOTAS = (("grave", 293.66), ("media", 440.00), ("aguda", 587.33))


def t_axis(s):
    return np.arange(int(s * SR)) / SR


def ruido_lento(n, corte, escala):
    """Ruido suave para que el tono y el volumen no sean de máquina."""
    b, a = signal.butter(2, corte / (SR / 2))
    r = signal.lfilter(b, a, rng.standard_normal(n))
    return r / max(np.abs(r).max(), 1e-9) * escala


def voz(f, dur):
    """Un «mmm» con la boca cerrada: tono que entra desde abajo, vibrato que llega tarde, casi sin agudos."""
    t = t_axis(dur)
    n = len(t)
    cents = -45 * np.exp(-t / 0.07)
    vib = np.clip((t - 0.35) / 0.4, 0, 1) * 9 * np.sin(2 * np.pi * 5.2 * t + rng.uniform(0, 6))
    cents = cents + vib + ruido_lento(n, 6, 4)
    ft = f * 2 ** (cents / 1200)
    fase = 2 * np.pi * np.cumsum(ft) / SR
    fuente = np.zeros(n)
    for k in range(1, 40):
        if f * k > 6000:
            break
        fuente += np.sin(k * fase) / k ** 1.75
    # Resonancia nasal baja, un antiformante y casi nada por encima de 3 kHz: así suena la boca cerrada.
    y = fuente
    for f0, q, g in ((280, 2.2, 1.0), (2300, 5, 0.18)):
        b, a = signal.iirpeak(f0 / (SR / 2), q)
        y = y + g * signal.lfilter(b, a, fuente) * 2.0
    b, a = signal.iirnotch(1000 / (SR / 2), 1.6)
    y = signal.lfilter(b, a, y)
    b, a = signal.butter(4, 3200 / (SR / 2))
    y = signal.lfilter(b, a, y)
    # Un poco de aire por la nariz.
    soplo = signal.lfilter(*signal.butter(2, [1800 / (SR / 2), 5200 / (SR / 2)], btype="band"), rng.standard_normal(n))
    y = y / max(np.abs(y).max(), 1e-9) + soplo / max(np.abs(soplo).max(), 1e-9) * 0.035
    ataque = np.clip(t / 0.2, 0, 1) ** 2 * (3 - 2 * np.clip(t / 0.2, 0, 1))
    caida = np.clip((dur - t) / 0.5, 0, 1) ** 1.5
    vida = 1 + ruido_lento(n, 3, 0.06) + 0.08 * np.sin(np.pi * t / dur)
    return y * ataque * caida * vida


def campana(f, s=3.5, decay=0.95):
    t = t_axis(s)
    y = (np.sin(2 * np.pi * f * t) * np.exp(-t * decay)
         + 0.42 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t * decay * 1.7)
         + 0.22 * np.sin(2 * np.pi * f * 3.01 * t) * np.exp(-t * decay * 2.6)
         + 0.1 * np.sin(2 * np.pi * f * 4.2 * t) * np.exp(-t * decay * 4))
    return y * np.minimum(1, t / 0.006)


def sala(x, s=3.6, mezcla=0.42):
    """Reverberación larga y clara: la piedra del campanario, abierta al cielo."""
    n = int(s * SR)
    ir = rng.standard_normal(n) * np.exp(-np.arange(n) / (n / 5.5))
    ir = signal.lfilter(*signal.butter(1, 5000 / (SR / 2)), ir)
    ir[: int(0.03 * SR)] = 0
    y = signal.fftconvolve(x, ir)[: len(x)]
    y = y / max(np.abs(y).max(), 1e-9) * np.abs(x).max()
    return x * (1 - mezcla) + y * mezcla


def poner(buf, sig, inicio):
    i = int(inicio * SR)
    buf[i:i + len(sig)] += sig[: max(0, len(buf) - i)]


def guardar(nombre, y):
    y = y / max(np.abs(y).max(), 1e-9) * 0.82
    os.makedirs(SALIDA, exist_ok=True)
    ruta = os.path.join(SALIDA, nombre)
    with wave.open(ruta, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((y * 32000).astype("<i2").tobytes())
    print("audio", ruta, round(len(y) / SR, 1), "s")


def main():
    dur, hueco = 1.25, 0.55
    total = 0.4 + len(NOTAS) * (dur + hueco) + 3.0
    b = np.zeros(int(total * SR))
    for i, (_, f) in enumerate(NOTAS):
        v = voz(f, dur)
        # Un segundo hilo de voz, apenas desafinado y desplazado: da la sensación de eco celeste sin coro.
        v2 = np.concatenate([np.zeros(int(0.028 * SR)), voz(f * 2 ** (6 / 1200), dur)])[: len(v)] * 0.45
        poner(b, v + v2, 0.4 + i * (dur + hueco))
    tarareo = sala(b)
    guardar("tarareo_prueba.wav", tarareo)

    c = np.zeros(int(4.5 * SR))
    for i, (_, f) in enumerate(NOTAS):
        poner(c, campana(f) * 0.5, 0.3 + i * 1.1)
    guardar("tarareo_y_campanas.wav", np.concatenate([tarareo, np.zeros(int(0.6 * SR)), sala(c, 3.0, 0.4)]))


if __name__ == "__main__":
    main()
