#!/bin/bash
# Ejecuta Unity en modo batch sobre este proyecto: Tools/unity_batch.sh <log> <args...>
PROJ="C:/Users/Constanza/Documents/COMPU/UNI/4TO_SEMESTRE/GAME_DEVELOPMENT/HuellasDeLuz"
LOG="$1"; shift
"/c/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe" -batchmode -force-d3d11 -projectPath "$PROJ" -logFile "$LOG" "$@"
echo "unity exit=$?"
