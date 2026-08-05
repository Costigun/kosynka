using System.Collections.Generic;
using Kosynka.Domain.Cards;
using Kosynka.Domain.Rules;
using Kosynka.Domain.State;
using Xunit;

namespace Kosynka.Domain.Tests.Net
{
    public class DealTests
    {
        /// <summary>Инварианты раздачи — обязательный минимум номер один из устава.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(42)]
        [InlineData(-1)]
        [InlineData(int.MaxValue)]
        [InlineData(int.MinValue)]
        public void DealSatisfiesAllInvariants(int seed)
        {
            GameState state = Dealer.Deal(seed);

            for (int column = 0; column < GameState.TableauCount; column++)
            {
                Pile pile = state.Tableau(column);

                Assert.Equal(column + 1, pile.Count);
                Assert.True(pile.Top.FaceUp, $"Верхняя карта столбца {column} должна быть открыта.");

                for (int i = 0; i < pile.Count - 1; i++)
                {
                    Assert.False(pile[i].FaceUp, $"Карта {i} в столбце {column} должна быть закрыта.");
                }
            }

            Assert.Equal(24, state.Stock.Count);
            for (int i = 0; i < state.Stock.Count; i++)
            {
                Assert.False(state.Stock[i].FaceUp, "Колода должна лежать рубашкой вверх.");
            }

            Assert.True(state.Waste.IsEmpty);

            foreach (Suit suit in Suits.All())
            {
                Assert.True(state.Foundation(suit).IsEmpty, $"Дом {suit} должен быть пуст.");
            }

            Assert.Equal(seed, state.Seed);
            Assert.Equal(0, state.MoveCount);
            Assert.False(state.IsWon);
            Assert.Null(state.CheckIntegrity());
        }

        [Fact]
        public void DealContainsEachOfFiftyTwoCardsExactlyOnce()
        {
            GameState state = Dealer.Deal(7);
            var seen = new HashSet<string>();

            void Collect(Pile pile)
            {
                for (int i = 0; i < pile.Count; i++)
                {
                    Card c = pile[i];
                    Assert.True(seen.Add(Ranks.Letter(c.Rank).ToString() + Suits.Letter(c.Suit)),
                        $"Карта {c.ToCanonicalString()} встретилась дважды.");
                }
            }

            for (int i = 0; i < GameState.TableauCount; i++) Collect(state.Tableau(i));
            foreach (Suit suit in Suits.All()) Collect(state.Foundation(suit));
            Collect(state.Stock);
            Collect(state.Waste);

            Assert.Equal(52, seen.Count);
        }

        [Fact]
        public void SameSeedGivesIdenticalDeal()
        {
            Assert.Equal(
                Dealer.Deal(2024).ToCanonicalString(),
                Dealer.Deal(2024).ToCanonicalString());
        }

        [Fact]
        public void DifferentSeedsGiveDifferentDeals()
        {
            Assert.NotEqual(
                Dealer.Deal(1).ToCanonicalString(),
                Dealer.Deal(2).ToCanonicalString());
        }

        /// <summary>
        /// Golden-тест. Он не про правильность раздачи, а про то, что алгоритм
        /// не поменялся незаметно: и кнопка «Заново», и восстановление сохранённой
        /// партии опираются на то, что seed разворачивается в ту же раскладку.
        ///
        /// Если этот тест упал — значит кто-то тронул генератор, тасовку, порядок
        /// колоды или порядок раздачи. Это не повод обновить строку не глядя.
        /// </summary>
        [Fact]
        public void DealForSeed42IsFrozen()
        {
            const string expected = GoldenDeals.Seed42;

            Assert.Equal(expected, Dealer.Deal(42).ToCanonicalString());
        }
    }
}
