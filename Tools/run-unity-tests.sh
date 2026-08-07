#!/usr/bin/env bash
# Прогон EditMode-тестов «Косынки» в headless-режиме.
#
# Почему скрипт, а не сырая команда: у Unity CLI код возврата 0 не означает, что тесты
# выполнялись. Единственное доказательство — созданный XML с result="Passed".
# Скрипт проверяет лок редактора, запускает Unity и разбирает XML.
#
# Использование:
#   Tools/run-unity-tests.sh                 # сборка Kosynka.Domain.Tests
#   Tools/run-unity-tests.sh <AssemblyName>  # другая сборка
#
# Переменные окружения:
#   UNITY_PATH  — путь к бинарнику Unity (по умолчанию берётся из ProjectVersion.txt)

set -uo pipefail

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
ASSEMBLY="${1:-Kosynka.Domain.Tests}"
OUT_DIR="$PROJECT_DIR/artifacts"
XML="$OUT_DIR/editmode.xml"
LOG="$OUT_DIR/unity-tests.log"

# --- версия редактора берётся из проекта, а не хардкодится --------------------
if [ -z "${UNITY_PATH:-}" ]; then
  VERSION="$(awk '/^m_EditorVersion:/ {print $2}' "$PROJECT_DIR/ProjectSettings/ProjectVersion.txt" 2>/dev/null)"
  if [ -z "$VERSION" ]; then
    echo "ОШИБКА: не удалось прочитать версию из ProjectSettings/ProjectVersion.txt" >&2
    exit 2
  fi
  UNITY_PATH="/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity"
fi

if [ ! -x "$UNITY_PATH" ]; then
  echo "ОШИБКА: редактор не найден: $UNITY_PATH" >&2
  echo "Задай путь явно: UNITY_PATH=... $0" >&2
  exit 2
fi

# --- редактор должен быть закрыт ---------------------------------------------
# Открытый редактор держит проект, и batchmode молча выходит с кодом 0.
if [ -f "$PROJECT_DIR/Temp/UnityLockfile" ] || pgrep -qf "Unity.app/Contents/MacOS/Unity"; then
  echo "ОШИБКА: проект залочен — Unity Editor открыт." >&2
  echo "Закрой редактор или прогоняй тесты через Window > General > Test Runner." >&2
  exit 3
fi

mkdir -p "$OUT_DIR"
rm -f "$XML" "$LOG"

echo "Редактор : $UNITY_PATH"
echo "Сборка   : $ASSEMBLY"
echo "Прогон..."

# Без -quit: он обрывает прогон до завершения тестов.
"$UNITY_PATH" \
  -batchmode -nographics \
  -projectPath "$PROJECT_DIR" \
  -runTests -testPlatform EditMode \
  -assemblyNames "$ASSEMBLY" \
  -testResults "$XML" \
  -runSynchronously \
  -logFile "$LOG"
UNITY_EXIT=$?

# --- разбор результата: код возврата сам по себе ничего не доказывает ---------
if [ ! -f "$XML" ]; then
  echo >&2
  echo "ПРОВАЛ: XML с результатами не создан (код возврата Unity: $UNITY_EXIT)." >&2
  echo "Тесты, скорее всего, вообще не запускались. Хвост лога:" >&2
  tail -15 "$LOG" >&2
  echo >&2
  echo "Частые причины: открыт редактор; первая компиляция после правки asmdef" >&2
  echo "(в этом случае просто запусти скрипт повторно)." >&2
  exit 1
fi

python3 - "$XML" <<'PY'
import sys, xml.etree.ElementTree as ET

root = ET.parse(sys.argv[1]).getroot()
result = root.get('result')
total = int(root.get('total') or 0)
print()
print(f"result : {result} | total: {root.get('total')} | passed: {root.get('passed')} "
      f"| failed: {root.get('failed')} | skipped: {root.get('skipped')}")
print("-" * 60)

failed = []
for tc in root.iter('test-case'):
    mark = "ok  " if tc.get('result') == 'Passed' else "FAIL"
    print(f"  {mark} {tc.get('fullname')}")
    if tc.get('result') != 'Passed':
        failed.append(tc)

for tc in failed:
    msg = tc.find('.//message')
    trace = tc.find('.//stack-trace')
    print()
    print(f"=== {tc.get('fullname')}")
    if msg is not None and msg.text:
        print(msg.text.strip())
    if trace is not None and trace.text:
        print(trace.text.strip()[:1500])

# Прогон из нуля тестов Unity помечает как Passed. Для сборки, которая не собралась
# или которую отфильтровали мимо, это выглядит как успех — а это провал.
if total == 0:
    print()
    print("ПРОВАЛ: в отчёте ноль тестов. Сборка не собралась или -assemblyNames "
          "не совпал с именем сборки.")
    sys.exit(1)

sys.exit(0 if result == 'Passed' else 1)
PY
