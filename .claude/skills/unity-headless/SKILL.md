---
name: unity-headless
description: >-
  Запуск Unity из командной строки в этом проекте без Rider и без MCP: прогон EditMode-тестов,
  импорт ассетов, проверка компиляции. Используй ВСЕГДА, когда надо запустить тесты, а MCP-инструменты
  Unity (run_unity_tests, get_unity_compilation_result) недоступны — например редактор закрыт,
  MCP-сервер Rider не поднят, или работа идёт из чистого терминала.
  Также используй, когда надо убедиться, что тесты действительно прошли: у Unity CLI код возврата 0
  ничего не доказывает. Триггеры: "прогони тесты", "запусти EditMode", "проверь что собирается",
  headless, batchmode, -runTests, editmode.xml.
license: Unlicense
---

## Главное правило

**Код возврата Unity CLI не является доказательством.** В этом проекте дважды наблюдалось
`EXIT CODE: 0` при том, что тесты вообще не запускались и XML не создавался.

Признак успеха ровно один: файл результатов **существует** и в нём `<test-run result="Passed">`.
Проверять всегда обе части — отсутствующий XML при нулевом коде это норма для Unity, а не аномалия.

## Перед запуском

Unity в batchmode не может открыть проект, который держит редактор. Он не ругается — он молча
выходит с кодом 0, оставляя лог на 30 строк, обрывающийся на `[Package Manager] Server process was shutdown`.

```bash
pgrep -f "Unity.app/Contents/MacOS/Unity" | wc -l   # должно быть 0
ls Temp/UnityLockfile                                # файла быть не должно
```

Если лок есть — не пытайся обойти. Либо попроси закрыть редактор, либо прогони тесты в открытом
редакторе через Window > General > Test Runner.

## Команда

```bash
Tools/run-unity-tests.sh
```

Скрипт делает всё перечисленное: проверяет лок, запускает Unity, разбирает XML, возвращает
ненулевой код при падении. Пользуйся им, а не сырой командой.

Сырая команда, если нужна руками:

```bash
/Applications/Unity/Hub/Editor/6000.3.21f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics \
  -projectPath /Users/maksim/kosynka_project/kosynka \
  -runTests -testPlatform EditMode \
  -assemblyNames Kosynka.Domain.Tests \
  -testResults <путь>/editmode.xml \
  -runSynchronously \
  -logFile <путь>/unity.log
```

**Без `-quit`** — он оборвёт прогон до конца тестов. `-runSynchronously` обязателен.
`-assemblyNames` ограничивает прогон нашей сборкой и экономит время.

## Разбор результата

```python
import xml.etree.ElementTree as ET
r = ET.parse(xml).getroot()
r.get('result')   # 'Passed' / 'Failed'
r.get('total'), r.get('passed'), r.get('failed')
for tc in r.iter('test-case'):
    tc.get('result'), tc.get('fullname')
```

## Первый прогон после правки asmdef

Unity сначала компилирует новые сборки и может завершиться, не дойдя до тестов. Это не ошибка —
просто запусти повторно, сборки уже будут в `Library/ScriptAssemblies/`.

## Проверка инварианта домена без тестов

Быстрее и надёжнее тестов — посмотреть метаданные собранной библиотеки:

```bash
strings -a Library/ScriptAssemblies/Kosynka.Domain.dll | grep -xE "UnityEngine.*"
```

Пустой вывод означает, что `noEngineReferences` работает и правила игры физически не видят движок.
Непустой — кто-то снял галку в `Kosynka.Domain.asmdef`.

## Где искать причину, если что-то не так

- `<путь>/unity.log` — лог самого прогона. Если он короче ~40 строк, Unity даже не открыла проект.
- `~/Library/Logs/Unity/Editor.log` — лог GUI-редактора; там ищи `error CS` после его работы.
- `Logs/AssetImportWorker*.log` внутри проекта — ошибки импорта ассетов.

## Связанное

Набор `nowsprinting/unity-coding-skills` содержит скилл `run-tests`, но он требует MCP-сервера Rider
и инструмента `run_unity_tests`. Когда MCP поднят — пользуйся им, он умнее (ждёт domain reload,
не даёт запускать инструменты параллельно). Этот скилл — путь без MCP.
