#!/usr/bin/env bash
# Обязательный аудит собранного APK. Это главная проверяемая гарантия проекта.
#
# Почему аудит, а не доверие: манифест Android не пишется руками, а собирается слиянием
# манифестов движка, плагинов и пакетов. Любой добавленный пакет может молча притащить
# разрешение. Internet Access = Auto — эвристика статического анализа Unity, а не гарантия.
# Единственное доказательство — разбор собранного APK.
#
# Запуск: Tools/ci/audit-apk.sh <путь-к-apk>
# Код возврата: 0 — чисто, 1 — найдено разрешение или тестовая сборка внутри.

set -uo pipefail

APK="${1:-}"
if [ -z "$APK" ] || [ ! -f "$APK" ]; then
  echo "Использование: $0 <путь-к-apk>" >&2
  exit 2
fi

# --- поиск aapt2 ---------------------------------------------------------------
# В CI это Android SDK образа, локально — SDK внутри редактора Unity.
find_aapt2() {
  if [ -n "${ANDROID_HOME:-}" ]; then
    local c
    c="$(ls -1 "$ANDROID_HOME"/build-tools/*/aapt2 2>/dev/null | sort -V | tail -1)"
    [ -n "$c" ] && { echo "$c"; return; }
  fi
  local unity
  unity="$(ls -1d /Applications/Unity/Hub/Editor/*/PlaybackEngines/AndroidPlayer/SDK 2>/dev/null | tail -1)"
  if [ -n "$unity" ]; then
    local c
    c="$(ls -1 "$unity"/build-tools/*/aapt2 2>/dev/null | sort -V | tail -1)"
    [ -n "$c" ] && { echo "$c"; return; }
  fi
  command -v aapt2 2>/dev/null
}

AAPT2="$(find_aapt2)"
if [ -z "$AAPT2" ]; then
  echo "ОШИБКА: aapt2 не найден. Задай ANDROID_HOME или положи aapt2 в PATH." >&2
  exit 2
fi

echo "APK   : $APK"
echo "aapt2 : $AAPT2"
echo

fail=0

# --- 1. разрешения -------------------------------------------------------------
# Внимание: aapt2 печатает не только разрешения, но и строку package. Поэтому
# «пустой вывод» из устава читается точнее: ни одной строки про permission.
PERMS="$("$AAPT2" dump permissions "$APK" 2>/dev/null | grep -E "^(uses-)?permission" || true)"

if [ -n "$PERMS" ]; then
  echo "ПРОВАЛ: в APK есть разрешения, а офлайн-сборка обязана быть без единого:" >&2
  echo "$PERMS" >&2
  echo >&2
  echo "Частые причины: включён Development Build (он добавляет INTERNET независимо" >&2
  echo "от Internet Access); добавлен пакет, притащивший разрешение; Custom Main" >&2
  echo "Manifest выключен или в нём потеряна строка tools:node=\"remove\"." >&2
  fail=1
else
  echo "ok: разрешений в манифесте APK нет"
fi

# --- 2. тестовые сборки внутри -------------------------------------------------
# defineConstraints UNITY_INCLUDE_TESTS должен держать тесты вне плеера.
TESTS="$(unzip -l "$APK" 2>/dev/null | grep -iE "Tests?\.dll|nunit|TestRunner" || true)"

if [ -n "$TESTS" ]; then
  echo >&2
  echo "ПРОВАЛ: внутри APK найдены тестовые сборки:" >&2
  echo "$TESTS" >&2
  echo "Проверь defineConstraints: [\"UNITY_INCLUDE_TESTS\"] в Kosynka.Domain.Tests.asmdef." >&2
  fail=1
else
  echo "ok: тестовых сборок внутри APK нет"
fi

# --- 3. справочно: размер ------------------------------------------------------
SIZE_MB=$(( $(wc -c < "$APK") / 1024 / 1024 ))
echo "размер: ${SIZE_MB} МБ (ориентир для Unity — 15–25 МБ)"

exit "$fail"
