#!/bin/bash
# Partida completa automática en Play Mode: Tools/playtest.sh <log> [semilla]
LOG="$1"; SEED="${2:-7}"
bash "$(dirname "$0")/unity_batch.sh" "$LOG" -executeMethod HuellasDeLuz.EditorTools.Mundo1Tests.RunPlaythrough -autotest -seed "$SEED"
grep -E "AUTOTEST" "$LOG" | sed 's/^AUTOTEST //' | cut -c1-200
