"""Regenera todos los modelos del Mundo 1.
Uso: blender -b --factory-startup --python Tools/Blender/build_all.py -- [arquitectura|naturaleza|personajes]"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_architecture
import build_characters
import build_nature

root = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
out = os.path.join(root, "Assets", "04_Models", "Mundo1")
os.makedirs(out, exist_ok=True)
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if not args or "arquitectura" in args:
    build_architecture.run(out)
if not args or "naturaleza" in args:
    build_nature.run(out)
if not args or "personajes" in args:
    build_characters.run(out)
