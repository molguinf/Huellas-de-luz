#!/bin/bash
# Prueba completa de la introducción en dos procesos de Unity (el segundo es «volver a abrir el juego»).
# Uso: bash Tools/Intro/probar_intro.sh <carpeta de salida>
# Antes: Unity cerrado (el proyecto no se puede abrir dos veces). Usa su propia partida: intro_test.json.
OUT="${1:-Docs/Revisiones/Intro/Pruebas}"
mkdir -p "$OUT"
DIR="$(cd "$(dirname "$0")" && pwd)"
ABS="$(cd "$OUT" && pwd -W 2>/dev/null || pwd)"
for FASE in uno dos; do
  bash "$DIR/../unity_batch.sh" "$ABS/unity_$FASE.log" -executeMethod HuellasDeLuz.EditorTools.Intro.IntroPruebas.Ejecutar \
    -introtest -fase $FASE -capturas "$ABS" -report "$ABS/informe_$FASE.txt"
  echo "fase $FASE: exit=$?"
  grep -E "INTROTEST" "$ABS/unity_$FASE.log" | sed 's/^INTROTEST //' | cut -c1-220
done
