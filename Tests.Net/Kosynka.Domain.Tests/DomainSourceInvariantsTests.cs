using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Kosynka.Domain.Cards;
using Xunit;

namespace Kosynka.Domain.Tests.Net
{
    /// <summary>
    /// Инварианты домена, проверяемые вне Unity.
    ///
    /// Unity стережёт тот же контракт по метаданным собранной dll
    /// (<c>AssemblyStructureTests</c>), но там он проверяется постфактум и только
    /// после того, как кто-то реально написал <c>using UnityEngine</c>.
    /// Здесь проверяется первопричина — галка в .asmdef и текст исходников.
    /// </summary>
    public class DomainSourceInvariantsTests
    {
        private static readonly string RepoRoot = ResolveRepoRoot();

        private static string ResolveRepoRoot()
        {
            var value = typeof(DomainSourceInvariantsTests).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => a.Key == "RepoRoot")?.Value;

            Assert.False(string.IsNullOrEmpty(value),
                "В сборку не попал AssemblyMetadata RepoRoot — сломан csproj.");

            return Path.GetFullPath(value);
        }

        private static string DomainDir => Path.Combine(RepoRoot, "Assets", "Scripts", "Domain");

        private static string[] DomainSources =>
            Directory.GetFiles(DomainDir, "*.cs", SearchOption.AllDirectories);

        /// <summary>
        /// Страхует от молчаливой поломки: если glob в csproj перестанет
        /// цеплять исходники домена, все остальные тесты пройдут на пустом наборе.
        /// Ссылка на тип домена ловит это на этапе компиляции.
        /// </summary>
        [Fact]
        public void DomainSourcesAreLinkedIntoTestAssembly()
        {
            Assert.Equal(typeof(DomainSourceInvariantsTests).Assembly,
                typeof(Card).Assembly);

            Assert.NotEmpty(DomainSources);
        }

        /// <summary>
        /// Эквивалент правила «Rules.kt не импортирует android.*».
        /// В Unity это стережёт компилятор, здесь — текст исходников: расхождение
        /// между двумя проверками означает, что кто-то снял галку в .asmdef.
        ///
        /// Сканируется КОД, а не проза: комментарии и строковые литералы вырезаются.
        /// Иначе тест запрещал бы объяснять в комментарии, почему нельзя брать
        /// UnityEngine.Random, — а такие объяснения как раз и нужны. Ни комментарий,
        /// ни строка зависимости в сборку не добавляют.
        /// </summary>
        [Theory]
        [InlineData("using UnityEngine")]
        [InlineData("using UnityEditor")]
        [InlineData("UnityEngine.")]
        [InlineData("UnityEditor.")]
        public void DomainSourcesDoNotMentionEngine(string forbidden)
        {
            var offenders = DomainSources
                .Where(f => StripCommentsAndStrings(File.ReadAllText(f))
                    .Contains(forbidden, StringComparison.Ordinal))
                .Select(f => Path.GetRelativePath(RepoRoot, f))
                .ToArray();

            Assert.True(offenders.Length == 0,
                $"Домен не должен знать о движке, но «{forbidden}» встречается в коде: "
                + string.Join(", ", offenders));
        }

        /// <summary>
        /// Страховка от вырождения проверки выше. Вырезая комментарии, легко случайно
        /// вырезать заодно и код — тогда DomainSourcesDoNotMentionEngine перестанет
        /// ловить что бы то ни было и будет вечно зелёным.
        /// </summary>
        [Fact]
        public void StripperKeepsCodeAndDropsProse()
        {
            const string source =
                "// про UnityEngine.Random в комментарии\n" +
                "/* и UnityEngine.Debug в блочном */\n" +
                "var s = \"UnityEngine.Object в строке\";\n" +
                "var v = @\"UnityEngine.Mesh в verbatim\";\n" +
                "UnityEngine.Debug.Log(x);\n";

            string stripped = StripCommentsAndStrings(source);

            // Из пяти упоминаний движка выжить обязано ровно одно — настоящее обращение.
            int mentions = stripped.Split(new[] { "UnityEngine." }, StringSplitOptions.None).Length - 1;
            Assert.Equal(1, mentions);

            Assert.DoesNotContain("Random", stripped);
            Assert.DoesNotContain("в строке", stripped);
            Assert.DoesNotContain("verbatim", stripped);
            Assert.Contains("UnityEngine.Debug.Log", stripped);
        }

        /// <summary>
        /// Вырезает комментарии, строковые и символьные литералы, заменяя их пробелами.
        /// Не полноценный лексер C#, но домен — простой код без препроцессора
        /// и интерполяции, и для «есть ли обращение к движку» этого достаточно.
        /// </summary>
        private static string StripCommentsAndStrings(string source)
        {
            var result = new System.Text.StringBuilder(source.Length);
            int i = 0;

            while (i < source.Length)
            {
                char c = source[i];

                // Строчный комментарий
                if (c == '/' && i + 1 < source.Length && source[i + 1] == '/')
                {
                    while (i < source.Length && source[i] != '\n') i++;
                    continue;
                }

                // Блочный комментарий
                if (c == '/' && i + 1 < source.Length && source[i + 1] == '*')
                {
                    i += 2;
                    while (i + 1 < source.Length && !(source[i] == '*' && source[i + 1] == '/')) i++;
                    i = Math.Min(i + 2, source.Length);
                    result.Append(' ');
                    continue;
                }

                // Verbatim-строка: @"...", внутри "" — экранированная кавычка
                if (c == '@' && i + 1 < source.Length && source[i + 1] == '"')
                {
                    i += 2;
                    while (i < source.Length)
                    {
                        if (source[i] == '"')
                        {
                            if (i + 1 < source.Length && source[i + 1] == '"') { i += 2; continue; }
                            i++;
                            break;
                        }

                        i++;
                    }

                    result.Append(' ');
                    continue;
                }

                // Обычная строка или символьный литерал
                if (c == '"' || c == '\'')
                {
                    char quote = c;
                    i++;
                    while (i < source.Length && source[i] != quote)
                    {
                        if (source[i] == '\\') i++;
                        i++;
                    }

                    i++;
                    result.Append(' ');
                    continue;
                }

                result.Append(c);
                i++;
            }

            return result.ToString();
        }

        /// <summary>
        /// Первопричина инварианта. Проверка по метаданным dll её не ловит:
        /// снятая галка сама по себе ссылок в сборку не добавляет — они появятся
        /// только когда кто-то воспользуется движком.
        /// </summary>
        [Fact]
        public void DomainAsmdefKeepsNoEngineReferences()
        {
            var asmdefPath = Path.Combine(DomainDir, "Kosynka.Domain.asmdef");
            Assert.True(File.Exists(asmdefPath), $"Не найден {asmdefPath}");

            using var doc = JsonDocument.Parse(File.ReadAllText(asmdefPath));
            var root = doc.RootElement;

            Assert.Equal("Kosynka.Domain", root.GetProperty("name").GetString());

            Assert.True(root.TryGetProperty("noEngineReferences", out var flag)
                        && flag.GetBoolean(),
                "В Kosynka.Domain.asmdef снят noEngineReferences — домен получил доступ к движку.");

            // Домен ни на кого не ссылается: ни на App, ни на пакеты Unity.
            var references = root.GetProperty("references").EnumerateArray()
                .Select(e => e.GetString())
                .ToArray();

            Assert.True(references.Length == 0,
                "У домена появились ссылки на другие сборки: " + string.Join(", ", references));
        }
    }
}
