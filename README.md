# Косынка

Klondike без рекламы, без аналитики и без регистрации — для пожилого человека.
Игра полностью работает офлайн; релизная сборка собирается вообще без разрешения
`android.permission.INTERNET`.

Устав проекта (что не обсуждается, какие решения приняты и почему) — [CLAUDE.unity.md](CLAUDE.unity.md).
Операционные детали разнесены по скиллам в [.claude/skills/](.claude/skills/).

**Целевое устройство:** Samsung Galaxy Tab S10 FE, Android 16, arm64-v8a, экран 1440×2304
(~960 dp), держат вертикально. Target API Level — **35, а не 36**: при `targetSdk 36` Android 16
игнорирует фиксацию ориентации на экранах от 600 dp. Подробности и последствия — в уставе.

## Что нужно установить

| Что | Версия | Зачем |
|---|---|---|
| Unity Hub → редактор | `6000.3.21f1`, сборка **Apple silicon** | сам проект |
| Модули редактора | Android Build Support + **Android SDK & NDK Tools** + **OpenJDK** | подмодули не выбираются вместе с родителем — отмечать все три явно |
| .NET SDK | 10.x | только ради быстрых `dotnet test` домена |
| IDE | Rider или VS Code + C# | |

Android Studio, отдельный JDK и Xcode для Android-сборки не нужны — всё приезжает
внутри редактора. Эмулятор не ставить: Unity официально не поддерживает Android-эмуляторы.

Проверка, что модули действительно встали (интерфейсу Hub не верить):

```bash
E=/Applications/Unity/Hub/Editor/6000.3.21f1
ls "$E/PlaybackEngines"                               # ожидается AndroidPlayer
ls "$E/PlaybackEngines/AndroidPlayer/SDK/platforms"   # ожидается android-36
```

## Тесты

Два набора гоняют **один и тот же** код домена — исходники линкуются, а не копируются.

```bash
dotnet test Tests.Net/Kosynka.Domain.Tests    # основной цикл, секунды
Tools/run-unity-tests.sh                      # EditMode headless, перед коммитом
```

`Tools/run-unity-tests.sh` требует **закрытого редактора**: открытый держит
`Temp/UnityLockfile`, и Unity в batchmode молча выходит с кодом 0. У Unity CLI код
возврата вообще ничего не доказывает — скрипт поэтому проверяет, что XML создан,
и разбирает `<test-run result>`. При открытом редакторе — Window > General > Test Runner.

Расхождения двух наборов, о которых надо помнить: `LangVersion 9.0` в csproj ограничивает
синтаксис, но **не** набор API — вызов метода BCL, которого нет в .NET Standard 2.1,
вскроется только в Unity. И наоборот: xUnit гоняет коллекции параллельно, а Unity Test
Framework последовательно, поэтому любой статик в домене даст флаки ровно в одном наборе.

## Сборка

Окна Build Settings в Unity 6 нет — всё в `File > Build Profiles`. Два профиля:
**debug** (Development Build ON) и **release-offline** (Development Build OFF, Custom
Keystore, Managed Stripping High, без INTERNET).

Development Build добавляет INTERNET независимо от Internet Access — **права проверяются
только на релизной сборке**:

```bash
aapt2 dump permissions kosynka.apk     # вывод должен быть ПУСТЫМ
unzip -l kosynka.apk | grep -i tests   # тестовых сборок внутри быть не должно
```

Гарантию даёт не галка Internet Access (это эвристика статического анализа), а
[Assets/Plugins/Android/AndroidManifest.xml](Assets/Plugins/Android/AndroidManifest.xml)
с `tools:node="remove"` и `android:allowBackup="false"`.

**Keystore хранится вне репозитория** (`~/keys/kosynka.keystore`) и требует офлайн-бэкапа.
Пароли Unity на диск не пишет; в `ProjectSettings.asset` попадают только путь и алиас.
Потерянный keystore = обновление не встанет поверх, игру придётся удалять вместе
с сохранённой партией.

## Пакеты

Запрета на модули и классы движка **нет**: Unity взят как движок, и `Animator`, `ParticleSystem`,
`AudioSource`, физика, спрайты и Timeline разрешены. `Packages/manifest.json` при этом лежит
в git и ревьюится как код — не «нельзя добавлять», а «видно, что добавлено»: любой пакет может
молча притащить разрешение в манифест Android. Транзитивные зависимости Unity разрешает сама.

| Строка манифеста | Зачем |
|---|---|
| `com.unity.ugui` | UI и TextMeshPro (в Unity 6 TMP входит сюда) |
| `com.unity.inputsystem` | как `InputSystemUIInputModule`; своих `.inputactions` в проекте нет |
| `com.unity.render-pipelines.universal` | шаблон Universal 2D; Built-In deprecated с Unity 6.5 |
| `com.unity.test-framework` | EditMode-тесты |
| `com.unity.ide.rider` | интеграция с IDE, только редактор |
| `com.unity.2d.sprite` | Sprite Editor |
| `com.unity.modules.accessibility` | `AccessibilitySettings.fontScale` — системный размер шрифта Android |
| `com.unity.modules.animation`, `.director` | `Animator` и рантайм Timeline |
| `com.unity.modules.audio` | звуковой отклик на нажатие и переворот карты |
| `com.unity.modules.particlesystem` | эффекты, в том числе при победе |
| `com.unity.modules.physics2d` | 2D-физика, если понадобится в анимациях |
| `com.unity.modules.ui`, `.imgui`, `.uielements`, `.hierarchycore` | требуются uGUI, Input System и редактором |
| `com.unity.modules.jsonserialize` | `JsonUtility` для сохранения партии |
| `com.unity.modules.physics`, `.terrain` | игрой не используются, но требуются `render-pipelines.core` |
| `com.unity.modules.video`, `.unitywebrequest` | видеоплеер; `unitywebrequest` — его зависимость |

Убраны `xr`/`vr`/`androidjni`/`adaptiveperformance` и 2D-пакеты `tilemap`/`tooling` — их никто
не просил и они ничего не решают.

**Про `unitywebrequest`.** Он приехал транзитивно вместе с `modules.video` и выписан в манифест
явной строкой, чтобы был виден в ревью, а не прятался за видеоплеером. На обещание «офлайн»
это не влияет: гарантию даёт не отсутствие сетевого кода, а отсутствие разрешения INTERNET —
без него `UnityWebRequest` никуда не достучится. Но если видео в игре так и не появится, обе
строки стоит убрать: это лишний вес в APK. Проверка после **любого** добавления пакета —
`aapt2 dump permissions` на релизной сборке, вывод обязан остаться пустым.

## CI

В CI живёт только то, что дёшево и не требует редактора. Всё, что требует Unity, гоняется
локально — осознанное решение, а не недоделка: см. «Почему Unity нет в CI» ниже.

**`.github/workflows/domain.yml`** — на каждый push и PR, укладывается в минуту, секретов
не требует: тесты домена через `dotnet test` плюс инварианты проекта. Те же проверки
запускаются локально:

```bash
Tools/ci/check-forbidden-packages.sh   # нет пакетов рекламы, аналитики, облака
Tools/ci/check-meta-files.sh           # ассет и .meta закоммичены парно
Tools/ci/audit-apk.sh <путь.apk>       # разрешения и тестовые сборки в APK
Tools/run-unity-tests.sh               # EditMode headless, требует закрытого редактора
```

Отдельно про формулировку аудита: устав говорит «`aapt2 dump permissions` — вывод должен
быть пустым», но `aapt2` печатает ещё и строку `package:`. Скрипт поэтому проверяет точнее —
что нет ни одной строки `permission`.

### Почему Unity нет в CI

Пайплайн с редактором дублировал бы то, что и так делается локально за секунды, и стоил бы
дорого: образ `unityci/editor` с модулем Android весит ~8.5 ГБ, а активация Personal требует
положить пароль от Unity ID в секреты **публичного** репозитория. Аудит APK при этом всё равно
имеет смысл только на релизной сборке, а она собирается локально — keystore по уставу машину
не покидает. Устав отвечает на это прямо: «Если на вырост, не добавляй».

Вернуться к вопросу имеет смысл, если появится второй разработчик. Чтобы не выяснять заново,
вот что уже проверено:

- Образ существует и покрывает нашу версию: **`unityci/editor:6000.3.21f1-android-3.2.2`**.
  Тега без хвостовой версии GameCI не бывает (`...-android` даёт 404), а для Unity 6 + Android
  нужна линейка **не ниже 3.2.1**: в 3.2.0 чинили «No sdkmanager found» на 6000.x. Образ
  собран только под `linux/amd64`.
- Внутри образа: обёртка `/usr/bin/unity-editor` (сама поднимает xvfb и добавляет `-batchmode`),
  `ANDROID_HOME=/opt/unity/Editor/Data/PlaybackEngines/AndroidPlayer/SDK`, `aapt2` — в
  `build-tools/36.0.0/`.
- **Ручная активация Personal через `.alf` закрыта Unity с 2023 года.** `Unity_lic.ulf` выдаёт
  только Unity Hub. Для Personal GameCI требует **все три** секрета: `UNITY_LICENSE`,
  `UNITY_EMAIL`, `UNITY_PASSWORD` — одного файла лицензии не хватает. В `unity-builder` v4
  `UNITY_USERNAME` переименован в `UNITY_EMAIL`.
- **На этой машине `.ulf` вообще нет** — Hub 3.x положил `~/Library/Unity/licenses/UnityEntitlementLicense.xml`
  (Named User Licensing). В нём нет элемента `<DeveloperData Value="…"/>`, из которого
  `unity-builder` достаёт серийник, то есть в `UNITY_LICENSE` его положить нельзя. Это первое,
  что придётся решить, если Unity в CI всё-таки понадобится.
- Код возврата Unity ничего не доказывает — в документации 6000.3 прямо сказано, что общего
  определения кодов нет. Единственный критерий: XML отчёта существует, `total > 0`,
  `result="Passed"`. Ровно это делает `Tools/run-unity-tests.sh`.
- `-quit` вместе с `-runTests` использовать нельзя: оборвёт прогон.

## Структура

```
Assets/Scripts/Domain/   Kosynka.Domain.asmdef — noEngineReferences: true
Assets/Scripts/App/      Kosynka.App.asmdef → Kosynka.Domain
Assets/Scripts/Editor/   Kosynka.Editor.asmdef, только Editor
Assets/Tests/EditMode/   Kosynka.Domain.Tests.asmdef
Tests.Net/               внешний xUnit-проект на тех же исходниках домена
Tools/                   скрипты прогона тестов
```

Ссылка идёт только `App → Domain`. Обратной нет и быть не может. Компилятор физически
не даст написать в домене `using UnityEngine`; инвариант продублирован тестами с двух
сторон — по метаданным собранной dll (Unity) и по тексту исходников и `.asmdef` (xUnit).

## Git

`.gitattributes` объявляет `merge=unityyamlmerge` для Unity-YAML, но это работает **только**
если в `~/.gitconfig` объявлен merge-**драйвер**. Без него git молча, без единого warning,
делает текстовый merge и ставит маркеры конфликта внутрь YAML сцены. Проверить:

```bash
git config --get merge.unityyamlmerge.driver   # должно быть непусто
```

Настройка (путь искать через `find /Applications/Unity -name UnityYAMLMerge -type f` —
в документации Unity указан устаревший):

```bash
U="/Applications/Unity/Hub/Editor/6000.3.21f1/Unity.app/Contents/Helpers/UnityYAMLMerge"
git config --global merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config --global merge.unityyamlmerge.driver "'$U' merge -p --force --fallback none %O %B %A %A"
git config --global merge.unityyamlmerge.recursive binary
```

`.meta`-файлы коммитятся **всегда вместе с ассетом**: потерянный `.meta` — это потерянный
GUID и «Missing (Mono Script)» во всей сцене.
