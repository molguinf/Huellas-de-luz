"""Convierte a OGG Vorbis los WAV generados por make_audio.py, usando el módulo de audio de Blender.
Uso: blender -b --factory-startup --python Tools/Audio/convert_ogg.py
"""
import glob
import os

import aud

root = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
out = os.path.join(root, "Assets", "05_Audio", "Mundo1")
os.makedirs(out, exist_ok=True)
for wav in glob.glob(os.path.join(root, "Temp", "Audio", "*.wav")):
    name = os.path.splitext(os.path.basename(wav))[0]
    aud.Sound(wav).write(os.path.join(out, name + ".ogg"), rate=32000, channels=aud.CHANNELS_MONO,
                         format=aud.FORMAT_S16, container=aud.CONTAINER_OGG, codec=aud.CODEC_VORBIS, bitrate=96000)
    print("ogg", name)
