#!/bin/bash
# Runs the level design tool's tests in batch mode. Unity must be closed.
#   ./Tools/Run-LD-Tests.sh            -> EditMode (LevelDesign.Tests)
#   ./Tools/Run-LD-Tests.sh PlayMode   -> PlayMode (LevelDesign.PlayTests)
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$PROJECT/Logs/LDTests"
mkdir -p "$OUT"
PLATFORM="${1:-EditMode}"
ASM=$([ "$PLATFORM" = "PlayMode" ] && echo LevelDesign.PlayTests || echo LevelDesign.Tests)
UNITY="${UNITY:-/c/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe}"
rm -f "$OUT/results.xml"
"$UNITY" -batchmode -projectPath "$PROJECT" -runTests -testPlatform "$PLATFORM" -assemblyNames "$ASM" -testResults "$OUT/results.xml" -logFile "$OUT/log.txt"
code=$?
grep -E "error CS" "$OUT/log.txt" | sed 's/.*Assets/Assets/' | sort -u | head -20
if [ -f "$OUT/results.xml" ]; then
  grep -o '<test-run[^>]*>' "$OUT/results.xml" | grep -oE ' (total|passed|failed|result)="[^"]*"' | tr '\n' ' '; echo
  grep -oE 'fullname="[^"]*"[^>]*result="Failed"' "$OUT/results.xml" | grep -oE '^fullname="[^"]*"'
else
  echo "Sonuç dosyası yok: Unity açık olabilir ya da derleme hatası var ($OUT/log.txt)."
fi
exit $code
