using NUnit.Framework;
using Kosynka.Domain.Cards;
using Kosynka.Domain.Rules;
using Kosynka.Domain.State;

namespace Kosynka.Domain.Tests
{
    /// <summary>
    /// Домен под компилятором Unity. Полный набор тестов домена живёт во внешнем
    /// xUnit-проекте — он гоняется за секунды и не требует закрывать редактор.
    /// Здесь ровно то, ради чего нужен второй прогон: убедиться, что тот же код,
    /// собранный Unity, ведёт себя так же.
    ///
    /// Чего не покрывает и этот прогон: поведение под IL2CPP и managed stripping.
    /// Оба набора гоняют домен на десктопном Mono/CoreCLR — на телефоне ломается
    /// другое. Перед релизом нужен хотя бы один прогон на устройстве.
    /// </summary>
    public class DomainSmokeTests
    {
        [Test]
        public void DealSatisfiesInvariants()
        {
            GameState state = Dealer.Deal(2024);

            for (int column = 0; column < GameState.TableauCount; column++)
            {
                Pile pile = state.Tableau(column);
                Assert.That(pile.Count, Is.EqualTo(column + 1), $"Размер столбца {column}");
                Assert.That(pile.Top.FaceUp, Is.True, $"Верхняя карта столбца {column} закрыта");
            }

            Assert.That(state.Stock.Count, Is.EqualTo(24));
            Assert.That(state.Waste.IsEmpty, Is.True);

            foreach (Suit suit in Suits.All())
            {
                Assert.That(state.Foundation(suit).IsEmpty, Is.True, $"Дом {suit} не пуст");
            }
        }

        [Test]
        public void IntegrityHoldsAfterDeal()
        {
            Assert.That(Dealer.Deal(7).CheckIntegrity(), Is.Null);
        }

        /// <summary>
        /// Тот же эталон, что и во внешнем наборе, — файл общий. Расхождение здесь
        /// означало бы, что Unity собирает домен иначе, чем dotnet: это стоит знать
        /// до того, как на seed начнут опираться сохранения.
        /// </summary>
        [Test]
        public void DealForSeed42MatchesGolden()
        {
            Assert.That(Dealer.Deal(42).ToCanonicalString(), Is.EqualTo(GoldenDeals.Seed42));
        }

        [Test]
        public void StateComparisonUsesCanonicalString()
        {
            // Сравнение состояний в тестах идёт строками намеренно: если на GameState
            // появится IEnumerable, NUnit молча переключится на поэлементное сравнение
            // и перестанет звать Equals.
            Assert.That(typeof(System.Collections.IEnumerable).IsAssignableFrom(typeof(GameState)),
                Is.False, "GameState стал перечислимым — сравнение состояний поедет");

            Assert.That(Dealer.Deal(5).ToCanonicalString(),
                Is.EqualTo(Dealer.Deal(5).ToCanonicalString()));
        }
    }
}
