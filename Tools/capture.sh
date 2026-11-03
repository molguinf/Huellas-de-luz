#!/bin/bash
# Capturas de revisión: Tools/capture.sh <carpeta> [argumentos de CaptureTools...]
OUT="$1"; shift
mkdir -p "$OUT"
bash "$(dirname "$0")/unity_batch.sh" "$OUT/capture.log" -quit -executeMethod HuellasDeLuz.EditorTools.CaptureTools.Capture \
  -scene Assets/00_Scenes/Mundo1_Faro.unity -out "$OUT" "$@"
grep -E "error CS|Exception|Shader error" "$OUT/capture.log" | cut -c1-200 | sort -u | head
