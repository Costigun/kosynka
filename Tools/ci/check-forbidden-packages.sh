#!/usr/bin/env bash
# Проверка, что в проект не приехали пакеты рекламы, аналитики, трекинга и облака.
#
# Это единственный запрет устава, который остался абсолютным после снятия запрета
# на модули движка: он про назначение, а не про технологию, и живёт в разделе
# «Не обсуждается». Ловить его глазами на ревью ненадёжно — пакет может приехать
# транзитивно, поэтому проверяются и manifest.json, и packages-lock.json.
#
# Запуск: Tools/ci/check-forbidden-packages.sh
# Код возврата: 0 — чисто, 1 — найден запрещённый пакет.

set -uo pipefail

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
MANIFEST="$PROJECT_DIR/Packages/manifest.json"
LOCK="$PROJECT_DIR/Packages/packages-lock.json"

# Шаблоны запрещённого. Проверяются подстрокой по имени пакета.
FORBIDDEN=(
  "com.unity.services."      # весь Unity Gaming Services целиком
  "com.unity.analytics"
  "com.unity.ads"
  "com.unity.purchasing"
  "com.unity.cloud."
  "com.google.firebase"
  "com.google.android.gms"
  "crashlytics"
)

fail=0

check_file() {
  local file="$1"
  [ -f "$file" ] || { echo "ОШИБКА: не найден $file" >&2; exit 2; }

  for pattern in "${FORBIDDEN[@]}"; do
    # -F: подстрока, а не регулярка (точки в именах пакетов не должны быть «любым символом»)
    if grep -nF "\"$pattern" "$file" >/dev/null 2>&1; then
      echo "ПРОВАЛ: в ${file#"$PROJECT_DIR"/} найден запрещённый пакет по шаблону '$pattern':" >&2
      grep -nF "\"$pattern" "$file" >&2
      fail=1
    fi
  done
}

check_file "$MANIFEST"
check_file "$LOCK"

if [ "$fail" -ne 0 ]; then
  echo >&2
  echo "Устав, раздел «Не обсуждается»: никакой рекламы, аналитики, трекинга," >&2
  echo "рекламных SDK и привязки к Unity Cloud. Это запрет по назначению," >&2
  echo "и снятие запрета на модули движка его не касается." >&2
  exit 1
fi

echo "ok: запрещённых пакетов нет ни в manifest.json, ни в packages-lock.json"
