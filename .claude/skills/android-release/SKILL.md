---
name: android-release
description: >-
  Сборка Android-APK «Косынки» и обязательный аудит прав. Настройки Build Profiles и Player Settings,
  сборка без android.permission.INTERNET, проверка собранного APK через aapt2, keystore,
  установка на телефон через adb.
  Используй при любой работе со сборкой под Android, правкой Player Settings, разрешениями,
  манифестом, keystore, а также перед отдачей сборки пользователю.
  Триггеры: собрать APK, Build Profiles, Player Settings, targetSdk, IL2CPP, ARM64, aapt2,
  разрешения, манифест, adb install, keystore.
license: Unlicense
---

## Обещание проекта, которое стережёт эта сборка

Релизный APK собирается **вообще без `android.permission.INTERNET`**. Это не перестраховка:
рантайм Unity — закрытый бинарник, и обещание «ноль трекинга» нельзя доказать чтением
зависимостей, как это делалось одним `build.gradle` в нативном проекте. Отсутствие разрешения
переводит гарантию с уровня доверия на уровень песочницы Android.

Отсюда следует главное правило: **сборка не считается готовой, пока не пройден аудит прав.**

## Аудит APK — обязательный шаг

```bash
E=/Applications/Unity/Hub/Editor/6000.3.21f1
"$E/PlaybackEngines/AndroidPlayer/SDK/build-tools/36.0.0/aapt2" dump permissions kosynka.apk
```

Вывод должен быть **пустым**. Непустой означает, что какой-то пакет притащил разрешение через
слияние манифестов — манифест в Unity не пишется руками, он собирается из манифестов движка,
плагинов и пакетов, поэтому «мы ничего не включали» гарантией не является.

Заодно убедиться, что тестовая сборка не уехала в APK:

```bash
unzip -l kosynka.apk | grep -i tests    # ожидается пусто
```

`Internet Access = Auto` — статический анализ Unity, а не гарантия. Страховка — Custom Main
Manifest с `tools:node="remove"`.

## Порядок настройки

**Switch Platform идёт первым.** Player Settings у каждой платформы свои: настроенное до
переключения относится к другой платформе.

`File > Build Profiles > Android > Switch Platform`

Дальше — Player Settings. Внимание: в Unity 6 профили сборки умеют **переопределять** Player
Settings, и галку легко снять не в том месте. Проверять результат в собранном APK, а не в UI.

| Настройка | Значение | Зачем |
|---|---|---|
| Default Orientation | Portrait | не Auto Rotation с одной галкой |
| Scripting Backend | IL2CPP | ARM64 доступен только с ним |
| Target Architectures | только ARM64 | ARMv7 снять |
| Api Compatibility Level | .NET Standard 2.1 | |
| Managed Stripping Level | High | вес APK |
| Target API Level | **35, не 36** | при `targetSdk 36` Android 16 игнорирует фиксацию ориентации на экранах от 600 dp, а целевой планшет — 960 dp |
| Minimum API Level | 25 и не ниже | ниже Unity 6.3 не умеет |
| Show Splash Screen | снять | на Personal в Unity 6 законно |
| Internet Access | Auto | плюс манифест ниже |

**Development Build — общая настройка профилей:** включив её для одного профиля, включаешь для
всех платформ. Она добавляет INTERNET независимо от Internet Access, поэтому права проверяются
только на релизной сборке.

## Custom Main Manifest

`Player > Publishing Settings > Custom Main Manifest`. В проекте он уже включён, файл лежит
в `Assets/Plugins/Android/AndroidManifest.xml` — правьте его, а не пишите новый.

**Активити должна совпадать с точкой входа.** Кастомный главный манифест заменяет собой
сгенерированный движком, а не дополняет его: объявите не ту активити — у приложения не
останется launcher-активити. В проекте `androidApplicationEntry: 2`, то есть **GameActivity**,
поэтому в манифесте `com.unity3d.player.UnityPlayerGameActivity` с темой
`BaseUnityGameActivityTheme` и `meta-data android.app.lib_name = game`. Классическая
`com.unity3d.player.UnityPlayerActivity` — это другой режим, для него блок надо менять парно.

Не сочиняйте манифест с нуля: эталон лежит в самом редакторе,
`<редактор>/PlaybackEngines/AndroidPlayer/Apk/UnityManifest.xml`, и в нём комментариями
размечено, какой блок под какую точку входа.

Обязательное содержимое поверх эталона:

```xml
<application android:allowBackup="false">
    <activity ... android:screenOrientation="portrait" />
</application>
<uses-permission android:name="android.permission.INTERNET" tools:node="remove" />
<uses-permission android:name="android.permission.ACCESS_NETWORK_STATE" tools:node="remove" />
```

`android:allowBackup="false"` — не косметика. Без него Android Auto Backup выгружает сохранённую
партию в Google Drive **силами системы**, и отсутствие разрешения INTERNET этому не мешает.
Без этого флага обещание «данные не покидают телефон» неверно.

## Keystore

`Player > Publishing Settings > Keystore Manager > Create New`. Хранить **вне репозитория**
(`~/keys/kosynka.keystore`) и держать офлайн-бэкап. Пароли Unity на диск не пишет — вводить
после каждого перезапуска редактора; в `ProjectSettings.asset` попадают только путь и алиас.

**Keystore не терять:** обновление, подписанное другим ключом, поверх не встанет — придётся
удалять игру с телефона вместе с сохранёнкой.

## Установка на телефон

`Build And Run` (Cmd+B) ставит и запускает на подключённом устройстве. Отдельно — `adb install -r`.

На машине два `adb`: свой у Unity (36.0.0) и системный от Android Studio (37.0.0). При смешивании
будет `adb server version doesn't match this client`. Использовать юнитивский — тот же, что зовёт
Unity при Build And Run:

```
/Applications/Unity/Hub/Editor/6000.3.21f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb
```

Целевое устройство известно: **Galaxy Tab S10 FE, Android 16, arm64-v8a, ~960 dp ширины**.
Проверить по факту при первом же подключении — числа ниже влияют на ориентацию и раскладку,
а не только на minSdk:

```bash
adb shell getprop ro.product.cpu.abi          # ожидается arm64-v8a, иначе APK не встанет
adb shell getprop ro.build.version.sdk        # ожидается 36 (Android 16)
adb shell wm size                             # ожидается 1440x2304
adb shell wm density                          # ширина в dp = ширина px / (density/160)
```

Ширина от 600 dp — это порог, на котором Android 16 отменяет фиксацию ориентации у приложений
с `targetSdk 36`. Поэтому в проекте таргет 35, см. таблицу выше.

Логи: `adb logcat -s Unity:V CRASH:V DEBUG:V`.

## Чего не покроют тесты

И `dotnet test`, и EditMode гоняют домен на десктопном рантайме. На телефоне будет IL2CPP + AOT +
stripping High, где ломаются рефлексия, `JsonUtility` по generic-типам и вырезанный код
(лечится `link.xml`). Перед релизом — хотя бы один прогон на устройстве.

Связанное: [[unity-headless]], [[unity-traps]].
