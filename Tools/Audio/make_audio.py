"""Música y efectos originales del Mundo 1 (síntesis pura: sin muestras ni licencias externas).
Genera WAV temporales en Temp/Audio y un script los convierte a OGG con Blender (ver convert_ogg.py).
Uso: python Tools/Audio/make_audio.py
"""
import os
import struct
import wave

import numpy as np

SR = 32000
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
TMP = os.path.join(ROOT, "Temp", "Audio")
os.makedirs(TMP, exist_ok=True)
rng = np.random.default_rng(20261103)

NOTE = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "A#": 10, "B": 11}


def freq(name, octave):
    return 440.0 * 2 ** ((NOTE[name] + 12 * (octave + 1) - 69) / 12)


def t_axis(seconds):
    return np.arange(int(seconds * SR)) / SR


def reverb(x, seconds=3.2, wet=0.35):
    """Convolución con ruido decreciente: sala grande."""
    n = int(seconds * SR)
    ir = rng.standard_normal(n) * np.exp(-np.arange(n) / (n / 6.0))
    ir[: int(0.02 * SR)] = 0
    size = 1 << int(np.ceil(np.log2(len(x) + n)))
    y = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(ir, size), size)
    # Cola circular para que el bucle no tenga corte.
    out = y[: len(x)].copy()
    tail = y[len(x): len(x) + n]
    m = min(len(out), len(tail))
    out[:m] += tail[:m]
    out /= max(np.abs(out).max(), 1e-6)
    return x * (1 - wet) + out * wet * np.abs(x).max()


def pad(freqs, seconds, attack=3.0, release=3.0, detune=0.12, bright=0.25):
    t = t_axis(seconds)
    y = np.zeros_like(t)
    for f in freqs:
        for d in (-detune, 0.0, detune):
            ff = f * 2 ** (d / 12)
            ph = rng.uniform(0, 6.28)
            y += np.sin(2 * np.pi * ff * t + ph)
            y += bright * np.sin(2 * np.pi * ff * 2 * t + ph)
            y += bright * 0.4 * np.sin(2 * np.pi * ff * 3 * t + ph)
    env = np.minimum(1, t / attack) * np.minimum(1, (seconds - t) / release)
    lfo = 0.85 + 0.15 * np.sin(2 * np.pi * 0.11 * t + rng.uniform(0, 6))
    return y * env * lfo / (len(freqs) * 3)


def bell(f, seconds=4.5, decay=1.1):
    """Nota de campana o piano suave."""
    t = t_axis(seconds)
    y = (np.sin(2 * np.pi * f * t) * np.exp(-t * decay)
         + 0.42 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t * decay * 1.7)
         + 0.22 * np.sin(2 * np.pi * f * 3.01 * t) * np.exp(-t * decay * 2.6)
         + 0.1 * np.sin(2 * np.pi * f * 4.2 * t) * np.exp(-t * decay * 4))
    return y * np.minimum(1, t / 0.006)


def add(buf, sig, start):
    """Suma en el búfer con vuelta al inicio (bucle sin corte)."""
    i = int(start * SR) % len(buf)
    n = len(sig)
    first = min(n, len(buf) - i)
    buf[i: i + first] += sig[:first]
    if first < n:
        buf[: n - first] += sig[first:]


def music(name, chords, scale, seconds=96, chord_time=16, notes_per_chord=5, octave=4, bright=0.25, gain=0.8, melody_gain=0.22):
    buf = np.zeros(int(seconds * SR))
    i = 0
    tstart = 0.0
    while tstart < seconds:
        chord = chords[i % len(chords)]
        add(buf, pad(chord, chord_time + 6, 4.0, 4.0, bright=bright), tstart)
        for _ in range(notes_per_chord):
            when = tstart + rng.uniform(0, chord_time)
            n = scale[rng.integers(len(scale))]
            add(buf, bell(n, decay=rng.uniform(0.8, 1.3)) * melody_gain * rng.uniform(0.6, 1.0), when)
        tstart += chord_time
        i += 1
    y = reverb(buf, 3.6, 0.45)
    y = y / max(np.abs(y).max(), 1e-6) * gain
    save(name, y)


def noise_filtered(seconds, cutoff, q=0.0):
    n = int(seconds * SR)
    spec = np.fft.rfft(rng.standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / SR)
    spec *= 1 / (1 + (f / cutoff) ** 2)
    y = np.fft.irfft(spec, n)
    return y / np.abs(y).max()


def wind(seconds=48):
    y = noise_filtered(seconds, 420)
    t = t_axis(seconds)
    gust = 0.55 + 0.3 * np.sin(2 * np.pi * t / 12) + 0.15 * np.sin(2 * np.pi * t / 4.8 + 1)
    y = y * gust
    fade = int(2 * SR)  # cruza el final con el principio
    y[:fade] = y[:fade] * np.linspace(0, 1, fade) + y[-fade:] * np.linspace(1, 0, fade)
    y = y[:-fade]
    save("Amb_Viento", y / np.abs(y).max() * 0.8)


def save(name, y):
    y = np.clip(y, -1, 1)
    path = os.path.join(TMP, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((y * 32000).astype("<i2").tobytes())
    print("audio", name, round(len(y) / SR, 1), "s")


def env_ad(t, a, d):
    return np.minimum(1, t / a) * np.exp(-t * d)


def sfx():
    # Pasos sobre piedra.
    for name, cut, d in (("Sfx_Paso_A", 900, 34), ("Sfx_Paso_B", 700, 30)):
        t = t_axis(0.16)
        y = noise_filtered(0.16, cut) * env_ad(t, 0.002, d) + 0.5 * np.sin(2 * np.pi * 95 * t) * np.exp(-t * 40)
        save(name, y / np.abs(y).max() * 0.6)
    # Pista anotada: dos notas ascendentes.
    b = np.zeros(int(1.8 * SR))
    add(b, bell(freq("E", 5), 1.6, 2.4) * 0.5, 0)
    add(b, bell(freq("B", 5), 1.6, 2.4) * 0.5, 0.14)
    save("Sfx_Pista", reverb(b, 1.2, 0.3))
    # Piedra de Luz.
    b = np.zeros(int(3 * SR))
    for i, n in enumerate((freq("A", 4), freq("C#", 5), freq("E", 5), freq("A", 5))):
        add(b, bell(n, 2.6, 1.7) * 0.42, i * 0.11)
    save("Sfx_Checkpoint", reverb(b, 2, 0.35))
    # Voz de alma: suspiro cristalino.
    t = t_axis(1.1)
    y = (np.sin(2 * np.pi * (660 + 60 * np.sin(2 * np.pi * 2.2 * t)) * t) * 0.5
         + np.sin(2 * np.pi * (990 + 40 * np.sin(2 * np.pi * 3.1 * t)) * t) * 0.25) * np.sin(np.pi * t / 1.1) ** 2
    save("Sfx_Voz", reverb(y, 1.4, 0.4) * 0.6)
    # Muros y piedra en movimiento.
    t = t_axis(3.2)
    y = noise_filtered(3.2, 170) * np.minimum(1, t / 0.3) * np.minimum(1, (3.2 - t) / 1.2)
    y += 0.3 * noise_filtered(3.2, 900) * (rng.random(len(t)) > 0.997).astype(float).cumsum() % 2 * 0.15
    y += 0.5 * np.sin(2 * np.pi * 48 * t) * np.minimum(1, t / 0.4) * np.minimum(1, (3.2 - t) / 1.2)
    save("Sfx_Muros", y / np.abs(y).max() * 0.8)
    # Espejo que gira.
    t = t_axis(0.55)
    y = noise_filtered(0.55, 2400) * np.sin(np.pi * t / 0.55) * 0.25 + np.sin(2 * np.pi * (300 + 240 * t) * t) * np.sin(np.pi * t / 0.55) * 0.35
    save("Sfx_Espejo", y)
    # Brasero.
    t = t_axis(1.3)
    y = noise_filtered(1.3, 1200) * env_ad(t, 0.02, 3.2) + np.sin(2 * np.pi * 180 * t) * env_ad(t, 0.01, 6) * 0.5
    save("Sfx_Brasero", y / np.abs(y).max() * 0.7)
    # Error: dos tonos que descienden.
    t = t_axis(1.0)
    y = (np.sin(2 * np.pi * 196 * t) + np.sin(2 * np.pi * 207.6 * t)) * 0.4 * np.exp(-t * 3.6)
    y[int(0.2 * SR):] += np.sin(2 * np.pi * 146.8 * t[: len(t) - int(0.2 * SR)]) * 0.5 * np.exp(-t[: len(t) - int(0.2 * SR)] * 4)
    save("Sfx_Error", y / np.abs(y).max() * 0.7)
    # Campana del Viento.
    y = bell(freq("D", 5), 5, 0.75) + 0.6 * bell(freq("A", 5), 5, 0.9)
    save("Sfx_Campana", reverb(y / np.abs(y).max(), 3, 0.45) * 0.85)
    # Restauración: arpegio y crecida.
    b = np.zeros(int(7.5 * SR))
    notes = [freq(n, o) for n, o in (("C", 4), ("G", 4), ("C", 5), ("E", 5), ("G", 5), ("B", 5), ("C", 6), ("E", 6))]
    for i, n in enumerate(notes):
        add(b, bell(n, 5, 0.9) * 0.34, i * 0.19)
    add(b, pad([freq("C", 3), freq("G", 3), freq("E", 4)], 7.5, 2.0, 3.0) * 0.5, 0)
    save("Sfx_Restauracion", reverb(b, 3, 0.4) / max(np.abs(b).max(), 1e-6) * 0.9)


def main():
    def ch(*names):
        return [freq(n, o) for n, o in names]

    # Cada zona tiene su modo. Apagado: menor y escaso. Restaurado: mayor y con más notas.
    a_min = [freq(n, o) for n, o in (("A", 4), ("C", 5), ("D", 5), ("E", 5), ("G", 5), ("A", 5))]
    e_min = [freq(n, o) for n, o in (("E", 4), ("G", 4), ("A", 4), ("B", 4), ("D", 5), ("E", 5))]
    d_dor = [freq(n, o) for n, o in (("D", 4), ("F", 4), ("G", 4), ("A", 4), ("B", 4), ("C", 5), ("D", 5))]
    c_maj = [freq(n, o) for n, o in (("C", 5), ("D", 5), ("E", 5), ("G", 5), ("A", 5), ("C", 6))]
    g_maj = [freq(n, o) for n, o in (("G", 4), ("A", 4), ("B", 4), ("D", 5), ("E", 5), ("G", 5))]
    music("Mus_Menu", [ch(("A", 2), ("E", 3), ("C", 4)), ch(("F", 2), ("C", 3), ("A", 3)), ch(("C", 3), ("G", 3), ("E", 4)), ch(("G", 2), ("D", 3), ("B", 3))], a_min, seconds=64, notes_per_chord=3)
    music("Mus_Despertar", [ch(("A", 2), ("E", 3), ("B", 3)), ch(("F", 2), ("C", 3), ("G", 3))], a_min, notes_per_chord=2, bright=0.12, gain=0.7)
    music("Mus_Archivo", [ch(("D", 3), ("A", 3), ("F", 4)), ch(("G", 2), ("D", 3), ("B", 3)), ch(("A", 2), ("E", 3), ("C", 4))], d_dor, notes_per_chord=4)
    music("Mus_Viento", [ch(("E", 3), ("B", 3), ("F#", 4)), ch(("C", 3), ("G", 3), ("D", 4)), ch(("D", 3), ("A", 3), ("E", 4))], e_min, chord_time=12, notes_per_chord=5, bright=0.35)
    music("Mus_Bosque", [ch(("E", 2), ("B", 2), ("G", 3)), ch(("C", 3), ("G", 3), ("E", 4))], e_min, notes_per_chord=3, bright=0.15, gain=0.72)
    music("Mus_Restaurado", [ch(("C", 3), ("G", 3), ("E", 4)), ch(("F", 2), ("C", 3), ("A", 3)), ch(("A", 2), ("E", 3), ("C", 4)), ch(("G", 2), ("D", 3), ("B", 3))], c_maj, chord_time=12, notes_per_chord=6, bright=0.32)
    music("Mus_Faro", [ch(("G", 2), ("D", 3), ("B", 3)), ch(("E", 2), ("B", 2), ("G", 3)), ch(("C", 3), ("G", 3), ("D", 4)), ch(("D", 3), ("A", 3), ("F#", 4))], g_maj, chord_time=14, notes_per_chord=5, bright=0.3)
    music("Mus_Umbral", [ch(("C", 3), ("G", 3), ("E", 4), ("B", 4)), ch(("A", 2), ("E", 3), ("C", 4), ("G", 4)), ch(("F", 2), ("C", 3), ("A", 3), ("E", 4)), ch(("G", 2), ("D", 3), ("B", 3), ("A", 4))], c_maj, chord_time=16, notes_per_chord=7, bright=0.4, gain=0.85, melody_gain=0.3)
    wind()
    sfx()


main()
