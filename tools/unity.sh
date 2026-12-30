#!/usr/bin/env bash
# Runs Unity headless on Game/. Usage: bash tools/unity.sh setup|ui|build|probe|test|audit|relief|pick|sites|web
cd "$(dirname "$0")/.." || exit 1
. tools/lock.sh
U="/c/Program Files/Unity/Hub/Editor/6000.3.31f1/Editor/Unity.exe"; P="$(cygpath -w "$PWD/Game")"; mkdir -p Builds; L="Builds/unity-$1.log"; W="$(cygpath -w "$PWD/$L")"
case "$1" in
  setup) "$U" -batchmode -quit -projectPath "$P" -executeMethod HR.EditorTools.ProjectSetup.Run -logFile "$W" ;;
  ui) "$U" -batchmode -projectPath "$P" -executeMethod HR.EditorTools.UiPrefabs.RunAndBuild -logFile "$W" ;;
  build) "$U" -batchmode -projectPath "$P" -executeMethod HR.EditorTools.ProjectSetup.Build -logFile "$W" ;;
  probe) "$U" -batchmode -quit -projectPath "$P" -executeMethod HR.EditorTools.Probe.Run -logFile "$W" ;;
  audit) "$U" -batchmode -nographics -quit -projectPath "$P" -executeMethod HR.EditorTools.Audit.Run -logFile "$W" ;;
  relief) "$U" -batchmode -nographics -quit -projectPath "$P" -executeMethod HR.EditorTools.ReliefCheck.Run -logFile "$W" ;;
  sites) "$U" -batchmode -nographics -quit -projectPath "$P" -executeMethod HR.EditorTools.SitePlan.Run -logFile "$W" ;;
  web) "$U" -batchmode -nographics -quit -projectPath "$P" -executeMethod HR.EditorTools.WebExport.Run -logFile "$W" ;;
  pick) "$U" -batchmode -nographics -quit -projectPath "$P" -executeMethod HR.EditorTools.Pick.Run -logFile "$W" ;;
  test) "$U" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults "$(cygpath -w "$PWD/Builds/tests.xml")" -logFile "$W" ;;
esac
code=$?; echo "exit $code"
grep -aE "error CS|Shader error|HR SETUP|HR BUILD|HR PROBE|HR AUDIT|HR WEB|Exception:|No material|URP property missing|No valid Unity Editor license|Scripts have compiler errors|executeMethod" "$L" | sort | uniq -c | sort -rn | head -${2:-30}
exit $code
