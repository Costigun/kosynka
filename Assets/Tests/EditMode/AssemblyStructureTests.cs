using System.Linq;
using NUnit.Framework;
using Kosynka.Domain;

namespace Kosynka.Domain.Tests
{
    /// <summary>
    /// Тесты каркаса сборок, а не игры. Стерегут главный инвариант проекта:
    /// доменный слой не знает о движке, а тесты его видят.
    ///
    /// Здесь проверяются метаданные УЖЕ СОБРАННОЙ библиотеки. Первопричину —
    /// галку в .asmdef и текст исходников — стережёт внешний проект
    /// Tests.Net/Kosynka.Domain.Tests: снятая галка сама по себе ссылок
    /// в сборку не добавляет, и одними метаданными её не поймать.
    /// </summary>
    public class AssemblyStructureTests
    {
        /// <summary>Имена сборок, на которые ссылается собранный Kosynka.Domain.dll.</summary>
        private static string[] DomainReferences =>
            typeof(DomainAssemblyMarker).Assembly
                .GetReferencedAssemblies()
                .Select(a => a.Name)
                .ToArray();

        [Test]
        public void DomainAssemblyIsVisibleFromTests()
        {
            var name = typeof(DomainAssemblyMarker).Assembly.GetName().Name;
            Assert.That(name, Is.EqualTo("Kosynka.Domain"));
        }

        [Test]
        public void DomainDoesNotReferenceEngine()
        {
            // Эквивалент правила «Rules.kt не импортирует android.*» из прошлого плана.
            // Проверка по префиксу, а не по двум точным именам: движок разложен
            // на десятки модулей (UnityEngine.UIModule, UnityEngine.TextRenderingModule…),
            // и список перечислить нельзя — он меняется от версии к версии.
            var engine = DomainReferences
                .Where(n => n == "UnityEngine"
                            || n == "UnityEditor"
                            || n.StartsWith("UnityEngine.")
                            || n.StartsWith("UnityEditor."))
                .ToArray();

            Assert.That(engine, Is.Empty,
                "Домен получил доступ к движку — снята галка No Engine References "
                + "в Kosynka.Domain.asmdef. Ссылки: " + string.Join(", ", engine));
        }

        [Test]
        public void DomainDoesNotReferenceUnityPackages()
        {
            // Тот же инвариант с другой стороны: домен не должен видеть и пакеты Unity
            // (Input System, TextMeshPro, тестовый фреймворк). Их сборки называются
            // не UnityEngine.*, поэтому проверка выше их не ловит.
            var packages = DomainReferences
                .Where(n => n.StartsWith("Unity.") || n.StartsWith("TMPro"))
                .ToArray();

            Assert.That(packages, Is.Empty,
                "Домен ссылается на пакеты Unity: " + string.Join(", ", packages));
        }

        [Test]
        public void DomainDoesNotReferenceUpperLayers()
        {
            // Ссылка идёт только App → Domain. Обратной нет и быть не может:
            // домен не знает ни о вью, ни о сохранении, ни о синхронизации.
            var upper = DomainReferences
                .Where(n => n == "Kosynka.App" || n == "Kosynka.Editor")
                .ToArray();

            Assert.That(upper, Is.Empty,
                "Домен ссылается на верхние слои: " + string.Join(", ", upper));
        }
    }
}
