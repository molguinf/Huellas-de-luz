#!/bin/bash
# Ejecuta Unity en modo batch sobre este proyecto: Tools/unity_batch.sh <log> <args...>
# Si arranca justo tras otra instancia puede cerrarse sin avisar antes de cargar el proyecto:
# por eso espera un momento y reintenta una vez, solo si murió en esa fase temprana.
PROJ="C:/Users/Constanza/Documents/COMPU/UNI/4TO_SEMESTRE/GAME_DEVELOPMENT/HuellasDeLuz"
LOG="$1"; shift
run() { sleep 8; "/c/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe" -batchmode -force-d3d11 -projectPath "$PROJ" -logFile "$LOG" "$@"; }
START=$SECONDS; run "$@"; CODE=$?
if [ "$CODE" -ne 0 ] && [ $((SECONDS - START)) -lt 30 ]; then
  echo "unity: cierre temprano (exit=$CODE), reintento"
  sleep 20; run "$@"; CODE=$?
fi
echo "unity exit=$CODE"
exit $CODE
