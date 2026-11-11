"""Música del descenso al puerto y efectos del viento y de las hojas (síntesis pura, sin muestras ni letra).
  Mus_Descenso  ~36 s: empieza con una ráfaga, crece con un pulso que empuja y se abre en una melodía que vuela.
  Sfx_Rafaga    la ráfaga que levanta a la protagonista al empezar a deslizarse.
  Sfx_Hojas     el susurro de las hojas que brotan en el árbol de Rocío.
Escribe WAV en la carpeta indicada (por defecto Temp/Audio del proyecto).
Uso: python Tools/Audio/musica_descenso.py [carpeta_salida]
"""
import os
import sys
import wave

import numpy as np
from scipy import signal

SR = 32000
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SALIDA = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Temp", "Audio")
rng = np.random.default_rng(1111)
NOTA = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11}


def f(n):
    """'D4' → hercios."""
    nombre, octava = n[:-1], int(n[-1])
    return 440.0 * 2 ** ((NOTA[nombre] + 12 * (octava + 1) - 69) / 12)


def t_axis(s):
    return np.arange(int(s * SR)) / SR


def poner(buf, sig, inicio, g=1.0):
    i = int(inicio * SR)
    if i >= len(buf):
        return
    n = min(len(sig), len(buf) - i)
    buf[i:i + n] += sig[:n] * g


def sala(x, s=2.8, mezcla=0.3):
    n = int(s * SR)
    ir = rng.standard_normal(n) * np.exp(-np.arange(n) / (n / 5.5))
    ir = signal.lfilter(*signal.butter(1, 6000 / (SR / 2)), ir)
    ir[: int(0.02 * SR)] = 0
    y = signal.fftconvolve(x, ir)[: len(x)]
    y = y / max(np.abs(y).max(), 1e-9) * np.abs(x).max()
    return x * (1 - mezcla) + y * mezcla


def ruido(s, lo, hi):
    b, a = signal.butter(2, [lo / (SR / 2), min(hi, SR / 2 - 100) / (SR / 2)], btype="band")
    return signal.lfilter(b, a, rng.standard_normal(int(s * SR)))


def pluck(fr, s=0.5, d=7.0):
    t = t_axis(s)
    y = np.sin(2 * np.pi * fr * t) + 0.5 * np.sin(2 * np.pi * fr * 2 * t) * np.exp(-t * 4) + 0.2 * np.sin(2 * np.pi * fr * 3.01 * t) * np.exp(-t * 8)
    return y * np.exp(-t * d) * np.minimum(1, t / 0.004)


def cuerdas(frs, s, ataque=0.8, caida=0.8):
    t = t_axis(s)
    y = np.zeros_like(t)
    for fr in frs:
        for d in (-0.08, 0.0, 0.09):
            ff = fr * 2 ** (d / 12)
            fase = 2 * np.pi * ff * t + rng.uniform(0, 6)
            # Diente de sierra suave: varios armónicos que decrecen, como un conjunto de cuerdas.
            for k in range(1, 7):
                y += np.sin(k * fase) / k ** 1.3 * (0.6 if k > 1 else 1.0)
    y = signal.lfilter(*signal.butter(2, 2600 / (SR / 2)), y)
    env = np.minimum(1, t / ataque) * np.minimum(1, (s - t) / caida)
    return y * env / (len(frs) * 3)


def bajo(fr, s):
    t = t_axis(s)
    y = np.sin(2 * np.pi * fr * t) + 0.35 * np.sin(2 * np.pi * fr * 2 * t)
    return y * np.exp(-t * 2.2) * np.minimum(1, t / 0.01)


def golpe():
    t = t_axis(0.35)
    fr = 45 + 70 * np.exp(-t * 28)
    return np.sin(2 * np.pi * np.cumsum(fr) / SR) * np.exp(-t * 9)


def melodia_voz(fr, s):
    """Voz del viento: la melodía como un silbido aireado, con vibrato."""
    t = t_axis(s)
    vib = 1 + 0.006 * np.sin(2 * np.pi * 5.4 * t) * np.clip((t - 0.15) / 0.3, 0, 1)
    fase = 2 * np.pi * np.cumsum(fr * vib) / SR
    y = np.sin(fase) + 0.25 * np.sin(2 * fase) + 0.08 * np.sin(3 * fase)
    aire = ruido(s, fr * 0.9, fr * 3) * 0.04
    env = np.minimum(1, t / 0.07) * np.minimum(1, (s - t) / 0.18)
    return (y + aire / max(np.abs(aire).max(), 1e-9) * 0.12) * env


ACORDES = {"Dm": ("D", "F", "A"), "Bb": ("Bb", "D", "F"), "F": ("F", "A", "C"), "C": ("C", "E", "G"), "Gm": ("G", "Bb", "D"), "A": ("A", "C#", "E")}


def descenso():
    bpm = 108
    pulso = 60 / bpm
    compas = 4 * pulso
    secuencia = ["Dm", "Bb", "F", "C", "Dm", "Bb", "Gm", "A", "Bb", "C", "Dm", "F", "Bb", "C", "F", "F"]
    total = len(secuencia) * compas + 3.0
    b = np.zeros(int(total * SR))

    # Ráfaga de entrada: el viento la levanta.
    t = t_axis(2.4)
    r = ruido(2.4, 300, 5000) * np.sin(np.pi * t / 2.4) ** 2
    poner(b, r / np.abs(r).max() * 0.35, 0.0)

    for i, nombre in enumerate(secuencia):
        t0 = i * compas
        notas = ACORDES[nombre]
        base = [f(n + "3") for n in notas]
        # Cuerdas: siempre, y más abiertas en la segunda mitad.
        voces = base + ([f(notas[0] + "4"), f(notas[2] + "4")] if i >= 8 else [])
        poner(b, cuerdas(voces, compas + 0.6, 0.5 if i else 1.4, 0.6), t0, 0.5 if i < 8 else 0.62)
        # Pulso de corcheas en arpegio: el empuje de la bajada.
        if i >= 1 and i < 15:
            arpegio = [f(notas[0] + "5"), f(notas[1] + "5"), f(notas[2] + "5"), f(notas[1] + "5")]
            for k in range(8):
                g = 0.13 if i < 4 else 0.2
                poner(b, pluck(arpegio[k % 4] * (2 if (k == 6 and i >= 8) else 1)), t0 + k * pulso / 2, g * (1.0 if k % 2 == 0 else 0.75))
        # Bajo y latido desde el quinto compás.
        if 4 <= i < 15:
            raiz = f(notas[0] + "2")
            poner(b, bajo(raiz, pulso * 2), t0, 0.4)
            poner(b, bajo(raiz, pulso * 2), t0 + pulso * 2, 0.32)
            for k in (0, 2):
                poner(b, golpe(), t0 + k * pulso, 0.5)
        # Aire en los contratiempos cuando se abre la melodía.
        if 8 <= i < 15:
            for k in range(4):
                sh = ruido(0.09, 5000, 12000) * np.exp(-t_axis(0.09) * 40)
                poner(b, sh / np.abs(sh).max(), t0 + k * pulso + pulso / 2, 0.06)

    # Crecida antes de abrirse (compás 8) y el golpe de luz al llegar al 9.
    t = t_axis(compas)
    crecida = ruido(compas, 800, 9000) * (t / compas) ** 2.5
    poner(b, crecida / np.abs(crecida).max() * 0.22, 7 * compas)
    t = t_axis(3.0)
    luz = ruido(3.0, 3000, 14000) * np.exp(-t * 1.6)
    poner(b, luz / np.abs(luz).max() * 0.16, 8 * compas)

    # Melodía que vuela: entra en el compás 9 (pulsos, nota).
    frase = [(0, "A4", 1.5), (1.5, "D5", 0.5), (2, "E5", 1), (3, "F5", 1),
             (4, "E5", 1.5), (5.5, "C5", 0.5), (6, "D5", 2),
             (8, "A4", 1), (9, "D5", 1), (10, "F5", 1), (11, "A5", 1),
             (12, "G5", 1.5), (13.5, "F5", 0.5), (14, "E5", 2),
             (16, "F5", 1.5), (17.5, "E5", 0.5), (18, "D5", 1), (19, "C5", 1),
             (20, "D5", 1), (21, "E5", 1), (22, "G5", 2),
             (24, "A5", 3), (27, "G5", 1), (28, "F5", 4)]
    for p, n, d in frase:
        poner(b, melodia_voz(f(n), d * pulso + 0.15), 8 * compas + p * pulso, 0.3)

    # Final: campanas sobre el acorde que queda en el aire.
    for k, n in enumerate(("F5", "A5", "C6", "F6")):
        poner(b, pluck(f(n), 2.5, 1.4), 14 * compas + k * pulso * 0.5, 0.22)

    y = sala(b, 3.0, 0.3)
    t = t_axis(total)
    y *= np.minimum(1, (total - t) / 2.5)
    return y


def rafaga():
    s = 2.4
    t = t_axis(s)
    y = ruido(s, 250, 6500)
    # Barrido: el viento sube y pasa.
    env = np.sin(np.pi * np.clip(t / s, 0, 1)) ** 1.5
    y = y / np.abs(y).max() * env
    for k, n in enumerate(("A5", "D6", "E6", "A6")):
        poner(y, pluck(f(n), 1.6, 3.0) * 0.18, 0.5 + k * 0.08)
    return sala(y, 1.6, 0.35)


def hojas():
    s = 1.6
    y = np.zeros(int(s * SR))
    for _ in range(140):
        d = rng.uniform(0.015, 0.05)
        g = ruido(d, 2500, 9000) * np.hanning(int(d * SR))
        poner(y, g, rng.uniform(0, s - 0.1) ** 1.2, rng.uniform(0.2, 1.0))
    y = y / np.abs(y).max() * 0.6
    for k, n in enumerate(("E6", "B6")):
        poner(y, pluck(f(n), 1.0, 5.0) * 0.12, 0.2 + k * 0.12)
    return sala(y, 1.0, 0.3)


def guardar(nombre, y):
    os.makedirs(SALIDA, exist_ok=True)
    y = y / max(np.abs(y).max(), 1e-9) * 0.85
    with wave.open(os.path.join(SALIDA, nombre + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((y * 32000).astype("<i2").tobytes())
    print("audio", nombre, round(len(y) / SR, 1), "s")


if __name__ == "__main__":
    guardar("Mus_Descenso", descenso())
    guardar("Sfx_Rafaga", rafaga())
    guardar("Sfx_Hojas", hojas())
