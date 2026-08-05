using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Kosynka.Editor
{
    /// <summary>
    /// Подготовка TextMeshPro без единого клика: импорт Essential Resources
    /// и запекание Font Asset с нужным набором символов.
    ///
    /// Зачем скриптом, а не руками через Font Asset Creator: набор символов
    /// зафиксирован уставом, и повторить его мышкой одинаково на другой машине
    /// или через полгода — источник расхождений. Здесь он в коде и в git.
    ///
    /// Запуск из CLI:
    ///   Unity -batchmode -quit -projectPath . -executeMethod Kosynka.Editor.TmpSetup.ImportEssentials
    ///   Unity -batchmode -quit -projectPath . -executeMethod Kosynka.Editor.TmpSetup.BakeFontAsset
    /// Двумя отдельными запусками: импортированные ассеты не видны в том же прогоне.
    /// </summary>
    public static class TmpSetup
    {
        private const string EssentialsFolder = "Assets/TextMesh Pro";
        private const string SourceFontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string FontAssetFolder = "Assets/Fonts";
        private const string FontAssetPath = FontAssetFolder + "/Kosynka SDF.asset";

        /// <summary>
        /// Набор символов из устава: печатная латиница, четыре масти, кириллица и Ё/ё.
        /// Atlas Population Mode = Static: динамический режим поставил бы вид игры
        /// в зависимость от шрифтов конкретного телефона.
        /// </summary>
        private const string CharacterRanges = "20-7E,2660,2663,2665,2666,0410-044F,0401,0451";

        [MenuItem("Косынка/Шрифт/1. Импортировать TMP Essential Resources")]
        public static void ImportEssentials()
        {
            if (Directory.Exists(EssentialsFolder))
            {
                Debug.Log($"TMP Essential Resources уже на месте: {EssentialsFolder}");
                return;
            }

            string package = FindEssentialsPackage();
            if (package == null)
            {
                Debug.LogError("Не найден TMP Essential Resources.unitypackage внутри пакета com.unity.ugui.");
                return;
            }

            Debug.Log($"Импортирую {package}");
            AssetDatabase.ImportPackage(package, interactive: false);
            AssetDatabase.Refresh();
        }

        private static string FindEssentialsPackage()
        {
            foreach (string root in new[] { "Library/PackageCache", "Packages" })
            {
                if (!Directory.Exists(root)) continue;

                string found = Directory
                    .GetFiles(root, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories)
                    .FirstOrDefault();

                if (found != null) return found;
            }

            return null;
        }

        [MenuItem("Косынка/Шрифт/2. Запечь Font Asset")]
        public static void BakeFontAsset()
        {
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (sourceFont == null)
            {
                Debug.LogError($"Не найден исходный шрифт {SourceFontPath}. Сначала выполните шаг 1.");
                return;
            }

            if (!Directory.Exists(FontAssetFolder))
            {
                Directory.CreateDirectory(FontAssetFolder);
                AssetDatabase.Refresh();
            }

            string characters = ExpandRanges(CharacterRanges);

            // Динамический режим на время запекания — иначе глифы не добавить.
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);

            fontAsset.name = "Kosynka SDF";

            fontAsset.TryAddCharacters(characters, out string missing);

            if (!string.IsNullOrEmpty(missing))
            {
                var codes = new StringBuilder();
                foreach (char c in missing)
                {
                    codes.Append("U+").Append(((int)c).ToString("X4")).Append(' ');
                }

                Debug.LogWarning(
                    $"В {Path.GetFileName(SourceFontPath)} нет {missing.Length} символов: {codes}");
            }
            else
            {
                Debug.Log("Все символы из устава найдены в исходном шрифте.");
            }

            // Статический атлас: вид игры не должен зависеть от шрифтов телефона.
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;

            AssetDatabase.DeleteAsset(FontAssetPath);
            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);

            foreach (Texture2D atlas in fontAsset.atlasTextures)
            {
                atlas.name = fontAsset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, fontAsset);
            }

            fontAsset.material.name = fontAsset.name + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Font Asset запечён: {FontAssetPath}, глифов {fontAsset.characterTable.Count}");
        }

        /// <summary>Разворачивает «20-7E,2660,0410-044F» в строку символов.</summary>
        private static string ExpandRanges(string ranges)
        {
            var sb = new StringBuilder();

            foreach (string part in ranges.Split(','))
            {
                string chunk = part.Trim();
                if (chunk.Length == 0) continue;

                int dash = chunk.IndexOf('-');
                if (dash > 0)
                {
                    int from = int.Parse(chunk.Substring(0, dash), System.Globalization.NumberStyles.HexNumber);
                    int to = int.Parse(chunk.Substring(dash + 1), System.Globalization.NumberStyles.HexNumber);
                    for (int c = from; c <= to; c++) sb.Append((char)c);
                }
                else
                {
                    sb.Append((char)int.Parse(chunk, System.Globalization.NumberStyles.HexNumber));
                }
            }

            return sb.ToString();
        }
    }
}
