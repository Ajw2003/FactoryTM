#!/bin/sh
# Issue #26: runs every panel play test in turn (they open all seven panels at 2340x1080 and 1920x1080,
# check text size, key size and fit, and save the screenshots), then totals PASS and FAIL.
# Run from Git Bash: sh docs/qa/panel-layouts/run-capture.sh   (close the Unity editor first)
U="/c/Program Files/Unity/Hub/Editor/6000.3.10f1/Editor/Unity.exe"
P="C:/Users/aj/Desktop/GameDev/Projects/FactoryTM"
cd "$P" || exit 1
for t in BuildingWindow:bwpt StoreWindow:stpt WindowsStep5:w5pt GameOver:gopt; do
  c=${t%%:*}; n=${t##*:}
  "$U" -batchmode -projectPath "$P" -executeMethod ${c}PlayTest.Begin -logFile "Logs/$n-qa.log"
  echo "$n exit=$?"
done
pass=0; fail=0
for n in bwpt stpt w5pt gopt; do
  p=$(grep -c ' PASS ' "Logs/$n-qa.log"); f=$(grep -c ' FAIL ' "Logs/$n-qa.log")
  echo "$n pass=$p fail=$f"; pass=$((pass+p)); fail=$((fail+f))
done
echo "TOTAL pass=$pass fail=$fail"
[ "$fail" -eq 0 ]
