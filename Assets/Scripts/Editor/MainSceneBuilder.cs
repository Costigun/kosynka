using System.IO;
using Kosynka.App.View;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kosynka.Editor
{
    /// <summary>
    /// Собирает главный экран кодом, а не мышкой.
    ///
    /// Почему так: сцена — это YAML, который правится редактором и почти не читается
    /// в диффах. Пока экран простой, держать его сборку в коде дешевле: видно, какие
    /// именно значения выставлены, и повторить их на другой машине можно одной командой.
    /// Когда экран станет сложным, сцена станет источником правды, а этот скрипт уйдёт.
    ///
    /// Запуск из CLI:
    ///   Unity -batchmode -quit -projectPath . -executeMethod Kosynka.Editor.MainSceneBuilder.Build
    /// </summary>
    public static class MainSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string FontAssetPath = "Assets/Fonts/Kosynka SDF.asset";
        private const string DragonPath = "Assets/Art/dragon_gold.png";

        // Дракон нарисован золотым, поэтому цвет здесь не красит, а приглушает:
        // Unity умножает пиксели на него. Тёплый оттенок уводит золото от оливкового,
        // в который оно уходит на зелёном фоне, а альфа делает орнамент блеклым —
        // он не должен спорить с заголовком. Читаемость надписи важнее украшения.
        private static readonly Color DragonTint = new Color(1.000f, 0.886f, 0.698f, 0.46f);

        // Исходник 501x800: шире 390 единиц не растягиваем, иначе на планшете полезет мыло.
        private const float DragonWidth = 390f;
        private const float DragonHeight = 623f;
        private const float DragonOffsetX = 330f;

        // ВСЁ НА ЭКРАНЕ ОТСЧИТЫВАЕТСЯ ОТ ВЕРХНЕГО КРАЯ, а не от центра, и это не вкусовщина.
        // При match = 0 ширина канваса всегда 1080 единиц, а высота считается от пропорций
        // окна: 1728 на планшете, но заметно меньше в непортретном окне Game view. Привязка
        // к центру означает, что вся вёрстка едет вместе с высотой — заголовок уезжает
        // за край, а подпись остаётся. Привязка к верху от высоты не зависит вообще.
        private const float DragonTopOffset = 70f;

        // У картинки сверху прозрачные поля: непрозрачное начинается с 6-го пикселя из 800,
        // то есть примерно через 5 единиц после верхней кромки спрайта.
        private const float DragonTransparentTop = 5f;

        // Заголовок стоит НА УРОВНЕ верхней кромки рисунка — выше голов, между рогами.
        // Отсюда и производная формула: сдвинете драконов, заголовок поедет вместе с ними.
        private const float TitleTopOffset = DragonTopOffset + DragonTransparentTop;
        private const float SubtitleTopOffset = TitleTopOffset + 150f;

        // Тёмный зелёный — цвет карточного сукна. Тёмный фон со светлым текстом
        // даёт максимальный контраст, а он для пожилого глаза важнее любой стилистики.
        private static readonly Color Background = new Color(0.067f, 0.180f, 0.137f, 1f);
        private static readonly Color TitleColor = new Color(0.96f, 0.96f, 0.94f, 1f);

        // «Тусклее» — это прозрачность, а не другой цвет: подпись остаётся того же
        // семейства, что заголовок, и не выглядит ошибкой вёрстки.
        private static readonly Color SubtitleColor = new Color(0.96f, 0.96f, 0.94f, 0.45f);

        [MenuItem("Косынка/Собрать главный экран")]
        public static void Build()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (font == null)
            {
                Debug.LogError($"Не найден шрифт {FontAssetPath}. Сначала выполните «Косынка/Шрифт».");
                return;
            }

            Sprite dragon = PrepareDragonSprite();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            GameObject canvas = CreateCanvas();
            GameObject safeArea = CreateSafeArea(canvas.transform);

            // Драконы создаются первыми: в uGUI порядок отрисовки — это порядок в иерархии,
            // и орнамент обязан оказаться ПОД текстом, а не поверх него.
            if (dragon != null)
            {
                CreateDragon(safeArea.transform, "DragonLeft", dragon, mirrored: true);
                CreateDragon(safeArea.transform, "DragonRight", dragon, mirrored: false);
            }

            CreateText(
                safeArea.transform,
                name: "Title",
                text: "Косынка",
                font: font,
                fontSize: 130f,
                color: TitleColor,
                topOffset: TitleTopOffset);

            CreateText(
                safeArea.transform,
                name: "Subtitle",
                text: "by Maksim",
                font: font,
                fontSize: 46f,
                color: SubtitleColor,
                topOffset: SubtitleTopOffset);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);

            // В сборку идёт только этот экран. Шаблонная SampleScene остаётся в проекте,
            // но в билд не попадает.
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            Debug.Log($"Главный экран собран: {ScenePath}");
        }

        /// <summary>
        /// Приводит импорт картинки к тому, что нужно интерфейсу, и возвращает спрайт.
        /// Настройки задаются кодом, а не только в .meta: так видно, почему они такие,
        /// и повторная генерация не зависит от того, что кто-то нажал в инспекторе.
        /// </summary>
        private static Sprite PrepareDragonSprite()
        {
            if (AssetImporter.GetAtPath(DragonPath) is not TextureImporter importer)
            {
                Debug.LogWarning($"Не найдена картинка {DragonPath} — экран соберётся без орнамента.");
                return null;
            }

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            // Unity импортировал картинку как Multiple — нарезку на атлас, которой здесь нет.
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            // Мип-уровни интерфейсу не нужны: он рисуется в своём масштабе, а память они едят.
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DragonPath);
            if (sprite == null)
            {
                Debug.LogWarning($"Спрайт из {DragonPath} не загрузился.");
            }

            return sprite;
        }

        private static void CreateDragon(Transform parent, string name, Sprite sprite, bool mirrored)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = DragonTint;
            image.preserveAspect = true;

            // Орнамент не должен перехватывать тап: под ним будут карты.
            image.raycastTarget = false;

            var rect = go.GetComponent<RectTransform>();
            AnchorToTop(rect);
            rect.sizeDelta = new Vector2(DragonWidth, DragonHeight);
            rect.anchoredPosition = new Vector2(
                mirrored ? -DragonOffsetX : DragonOffsetX,
                -DragonTopOffset);

            // Зеркалим отрицательным масштабом: второй файл ради отражения заводить незачем.
            if (mirrored)
            {
                rect.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        private static void CreateCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera));
            go.tag = "MainCamera";

            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            camera.orthographic = true;

            // Канвас рисуется в Screen Space - Overlay и камере не подчиняется;
            // камера нужна только чтобы залить фон и не ловить «No cameras rendering».
            go.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static GameObject CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            // Match = 0 (Width): ширина канваса всегда ровно 1080 единиц независимо
            // от экрана — прямой аналог BoxWithConstraints. Reference Resolution задаёт
            // только ширину: на планшете 1440×2304 канвас выходит 1080×1728, а не 1080×1920.
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;

            // ВНИМАНИЕ на будущее: в сохранённой сцене у канваса будет localScale = 0.
            // Это артефакт batchmode — Screen там нулевой при любых флагах, и CanvasScaler
            // считает scaleFactor от нуля. Ставить масштаб руками бесполезно: скейлер
            // перезапишет его тут же. При открытии сцены в редакторе и в рантайме он
            // пересчитывается корректно, так что ноль в файле ни на что не влияет.

            return go;
        }

        private static GameObject CreateSafeArea(Transform parent)
        {
            var go = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaPanel));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            return go;
        }

        /// <summary>
        /// Привязка к верхней кромке родителя: pivot и якоря сверху по центру.
        /// Тогда anchoredPosition.y — это просто отступ вниз от верхнего края,
        /// и он не зависит от высоты канваса.
        /// </summary>
        private static void AnchorToTop(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
        }

        private static void CreateText(
            Transform parent,
            string name,
            string text,
            TMP_FontAsset font,
            float fontSize,
            Color color,
            float topOffset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(SystemFontScale));
            go.transform.SetParent(parent, false);

            var label = go.GetComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;

            // Top, а не Center: при верхней привязке текст должен начинаться от кромки
            // своего прямоугольника, иначе он поедет при изменении кегля системой.
            label.alignment = TextAlignmentOptions.Top;
            label.textWrappingMode = TextWrappingModes.NoWrap;

            // Подписи не должны перехватывать тап: под ними лежат карты.
            label.raycastTarget = false;

            var rect = go.GetComponent<RectTransform>();
            AnchorToTop(rect);
            rect.sizeDelta = new Vector2(1000f, fontSize * 1.6f);
            rect.anchoredPosition = new Vector2(0f, -topOffset);
        }
    }
}
