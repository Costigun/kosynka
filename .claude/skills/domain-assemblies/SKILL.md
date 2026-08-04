---
name: domain-assemblies
description: >-
  Структура сборок «Косынки»: четыре asmdef (Kosynka.Domain с noEngineReferences, Kosynka.App,
  Kosynka.Editor, Kosynka.Domain.Tests), граф ссылок, почему домен не видит UnityEngine,
  внешний xUnit-проект на тех же исходниках и проверка инварианта по метаданным dll.
  Используй при создании и правке .asmdef, добавлении новых папок и сборок, настройке ссылок
  между слоями, заведении тестовых сборок, а также когда компилятор ругается на недоступный тип
  или когда надо решить, в какой слой положить новый код.
  Триггеры: asmdef, assembly definition, noEngineReferences, слой, ссылка между сборками,
  структура папок, куда положить код.
license: Unlicense
---

## Граф

```
Assets/Scripts/Domain/     Kosynka.Domain.asmdef        noEngineReferences: true
Assets/Scripts/App/        Kosynka.App.asmdef           → Kosynka.Domain, Unity.InputSystem
Assets/Scripts/Editor/     Kosynka.Editor.asmdef        → Domain, App; Platforms: Editor
Assets/Tests/EditMode/     Kosynka.Domain.Tests.asmdef  → Domain; UNITY_INCLUDE_TESTS
```

Ссылка идёт только `App → Domain`. Обратной нет и быть не может: домен не знает ни о вью,
ни о сохранении, ни о синхронизации.

## Главная галка проекта

`Kosynka.Domain.asmdef` собран с `"noEngineReferences": true`. Компилятор **физически** не даст
написать в правилах игры `using UnityEngine`.

Это тот же контракт, что раньше давало правило «`Rules.kt` не импортирует `android.*`», только
теперь его стережёт сборочная система, а не дисциплина.

Проверка — не по галке в инспекторе, а по метаданным собранной библиотеки:

```bash
strings -a Library/ScriptAssemblies/Kosynka.Domain.dll | grep -xE "UnityEngine.*"
```

Пустой вывод — инвариант держится. Тот же инвариант продублирован тестом
`AssemblyStructureTests.DomainDoesNotReferenceUnityEngine`, который упадёт, если галку снимут.

## Куда класть новый код

| Что | Куда | Признак |
|---|---|---|
| Правила, состояние, ходы, тасовка, кодек сохранения | `Domain` | не нужен ни один тип из UnityEngine |
| Отрисовка, ввод, файлы, сеть, MonoBehaviour | `App` | нужен движок или платформа |
| Скрипты сборки, инспекторы, меню редактора | `Editor` | нужен UnityEditor |

Если тип не проходит в `Domain` из-за компилятора — это не повод снять галку, а сигнал,
что тип относится к `App`. Например, сериализация: чистый `GameStateCodec` живёт в домене,
а `JsonUtility` и запись файла — в `App`. См. [[domain-persistence]].

## Сборка без скриптов

Unity пишет в лог: `Assembly for Assembly Definition File '…' will not be compiled, because it
has no scripts associated with it`. Это норма, а не ошибка — `Kosynka.App` и `Kosynka.Editor`
сейчас пустые. Сообщение исчезнет с первым же `.cs`.

## Тестовые сборки

`Kosynka.Domain.Tests` создаётся через `Window > General > Test Runner`, а не руками, — тогда
Unity сама пропишет `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll`
и `overrideReferences: true`.

Обязателен `"defineConstraints": ["UNITY_INCLUDE_TESTS"]` — благодаря ему тестовая сборка
не попадает в APK. Проверить постфактум: `unzip -l kosynka.apk | grep -i tests` должен быть пуст.

## Внешний проект тестов

Основной цикл — не Unity, а `dotnet test`: секунды против десятков секунд у headless-редактора,
и не требует закрывать редактор.

Внешний xUnit-проект **линкует те же исходники**, а не копирует:

```xml
<Compile Include="../../Assets/Scripts/Domain/**/*.cs" Link="Domain/%(RecursiveDir)%(Filename)%(Extension)" />
<LangVersion>9.0</LangVersion>
```

`LangVersion 9.0` обязателен, иначе легко написать синтаксис C# 10+, который Unity не соберёт.
Важное ограничение: он ограничивает **синтаксис, но не набор API** — вызов метода BCL, которого
нет в .NET Standard 2.1, вскроется только в Unity.

Второе расхождение: xUnit по умолчанию гоняет коллекции **параллельно**, а Unity Test Framework
последовательно. Любой статик в домене даст флаки ровно в одном из двух наборов — ещё одна
причина не заводить статиков (см. [[domain-rng]]).

Прогон в Unity: [[unity-headless]].
