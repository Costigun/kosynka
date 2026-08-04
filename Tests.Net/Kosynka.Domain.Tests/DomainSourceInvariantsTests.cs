using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Kosynka.Domain;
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
                typeof(DomainAssemblyMarker).Assembly);

            Assert.NotEmpty(DomainSources);
        }

        /// <summary>
        /// Эквивалент правила «Rules.kt не импортирует android.*».
        /// В Unity это стережёт компилятор, здесь — текст исходников: расхождение
        /// между двумя проверками означает, что кто-то снял галку в .asmdef.
        /// </summary>
        [Theory]
        [InlineData("using UnityEngine")]
        [InlineData("using UnityEditor")]
        [InlineData("UnityEngine.")]
        [InlineData("UnityEditor.")]
        public void DomainSourcesDoNotMentionEngine(string forbidden)
        {
            var offenders = DomainSources
                .Where(f => File.ReadAllText(f).Contains(forbidden, StringComparison.Ordinal))
                .Select(f => Path.GetRelativePath(RepoRoot, f))
                .ToArray();

            Assert.True(offenders.Length == 0,
                $"Домен не должен знать о движке, но «{forbidden}» встречается в: "
                + string.Join(", ", offenders));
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
