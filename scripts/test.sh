#!/bin/bash
# コンパイルとEditModeテストを実行し、結果の要約を表示する
#   scripts/test.sh                    すべて実行
#   scripts/test.sh MessageUpdaterTests   名前で絞り込む（-testFilterに渡す）
# 終了コード: 0=成功 / 0以外=コンパイルエラー、テスト失敗、実行できなかった
# 別の場所のUnityを使うときは、環境変数UNITYに実行ファイルを指定する
set -u
root="$(cd "$(dirname "$0")/.." && pwd)"
version="$(awk '/^m_EditorVersion:/ {print $2}' "$root/ProjectSettings/ProjectVersion.txt")"
unity="${UNITY:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
results="$root/Logs/test-results.xml"
log="$root/Logs/test.log"

if [ ! -x "$unity" ]; then
  echo "Unity $version が見つかりません: $unity" >&2
  exit 1
fi

mkdir -p "$root/Logs"
rm -f "$results" "$log"   # 前回の結果を今回のものと取り違えない

args=(-batchmode -nographics -projectPath "$root" -runTests -testPlatform EditMode
      -testResults "$results" -logFile "$log")
[ $# -gt 0 ] && args+=(-testFilter "$1")

# テスト実行機能がrunInBackgroundを書き換えたまま残すため、実行前の内容に戻す
settings="$root/ProjectSettings/ProjectSettings.asset"
backup="$(mktemp)"
cp "$settings" "$backup"
restore() { cmp -s "$backup" "$settings" || cp "$backup" "$settings"; rm -f "$backup"; }
trap restore EXIT

"$unity" "${args[@]}"
code=$?

if [ ! -s "$results" ]; then
  echo "テストを実行できませんでした（Unityの終了コード ${code}）"
  grep -hE 'error CS[0-9]+|No valid Unity Editor license|another Unity instance' "$log" 2>/dev/null | sort -u
  echo "ログ: $log"
  [ "$code" -ne 0 ] && exit "$code"
  exit 1
fi

python3 - "$results" "$code" <<'PY'
import sys
import xml.etree.ElementTree as ET

run = ET.parse(sys.argv[1]).getroot()
code = int(sys.argv[2])
for case in run.iter("test-case"):
    result = case.get("result")
    if result == "Passed":
        continue
    print(f"[{result}] {case.get('fullname')}")
    for tag in ("failure/message", "reason/message"):
        text = case.findtext(tag)
        if text:
            print("    " + text.strip().replace("\n", "\n    "))

total, failed = int(run.get("total")), int(run.get("failed"))
print(f"合計 {total} / 成功 {run.get('passed')} / 失敗 {failed} / 保留 {run.get('skipped')}")
if total == 0:
    print("条件に合うテストがありません")
sys.exit(code or (1 if failed or total == 0 else 0))
PY
