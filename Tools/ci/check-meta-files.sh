#!/usr/bin/env bash
# Проверка парности ассетов и .meta в том, что реально закоммичено.
#
# Потерянный .meta — это потерянный GUID, то есть «Missing (Mono Script)» во всей сцене.
# Осиротевший .meta — мусор, который Unity рано или поздно удалит сама, создав лишний диф.
# Смотрим ИНДЕКС git, а не рабочий каталог: важно, что попало в коммит, а не что лежит на диске.
#
# Запуск: Tools/ci/check-meta-files.sh
# Код возврата: 0 — парность соблюдена, 1 — нет.

set -uo pipefail

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$PROJECT_DIR" || exit 2

python3 - <<'PY'
import subprocess, sys, os

files = subprocess.run(
    ["git", "ls-files", "Assets"], capture_output=True, text=True, check=True
).stdout.splitlines()

assets = {f for f in files if not f.endswith(".meta")}
metas  = {f[:-5] for f in files if f.endswith(".meta")}

missing = sorted(assets - metas)

# .meta на папку — норма: сама папка в git не хранится, но её .meta обязан быть.
# Поэтому осиротевшим считаем только тот .meta, для которого нет ни файла, ни каталога.
orphan = sorted(m for m in (metas - assets) if not os.path.isdir(m))

if missing:
    print("ПРОВАЛ: ассеты без .meta (потерянный GUID ломает ссылки в сценах):", file=sys.stderr)
    for m in missing:
        print("  " + m, file=sys.stderr)

if orphan:
    print("ПРОВАЛ: .meta без ассета:", file=sys.stderr)
    for o in orphan:
        print("  " + o + ".meta", file=sys.stderr)

if missing or orphan:
    print("", file=sys.stderr)
    print("Устав: «.meta-файлы коммитятся ВСЕГДА вместе с ассетом».", file=sys.stderr)
    sys.exit(1)

print(f"ok: парность соблюдена, проверено ассетов: {len(assets)}")
PY
