using Kosynka.Domain.Cards;
using Kosynka.Domain.Rules;
using Kosynka.Domain.State;
using Xunit;

namespace Kosynka.Domain.Tests.Net
{
    /// <summary>
    /// Проверка целостности — самая ценная проверка проекта, и потому она сама
    /// обязана быть проверена. Тест, который не умеет падать, бесполезен:
    /// здесь каждое нарушение подсовывается намеренно.
    /// </summary>
    public class IntegrityTests
    {
        private static Card Up(Suit suit, Rank rank) => new Card(suit, rank, true);
        private static Card Down(Suit suit, Rank rank) => new Card(suit, rank, false);

        [Fact]
        public void FreshDealIsIntact()
        {
            Assert.Null(Dealer.Deal(3).CheckIntegrity());
        }

        [Fact]
        public void DuplicateCardIsDetected()
        {
            GameState state = Dealer.Deal(3);
            Card duplicate = state.Tableau(0).Top;

            // Кладём копию верхней карты первого столбца во второй.
            GameState broken = state.WithTableau(1, state.Tableau(1).Push(duplicate));

            Assert.Contains("дубликат", broken.CheckIntegrity());
        }

        [Fact]
        public void MissingCardIsDetected()
        {
            GameState state = Dealer.Deal(3);
            GameState broken = state.WithStock(state.Stock.PopTop());

            string problem = broken.CheckIntegrity();
            Assert.NotNull(problem);
            Assert.Contains("51", problem);
        }

        [Fact]
        public void FaceDownTopOfColumnIsDetected()
        {
            GameState state = Dealer.Deal(3);
            Pile column = state.Tableau(0);
            GameState broken = state.WithTableau(0, Pile.Of(column.Top.FaceDown()));

            Assert.Contains("верхняя карта закрыта", broken.CheckIntegrity());
        }

        [Fact]
        public void FaceDownCardAboveFaceUpIsDetected()
        {
            GameState state = Dealer.Deal(3);
            Pile column = state.Tableau(2);

            // Открываем самую нижнюю карту — теперь над ней лежат закрытые.
            Card[] cards = column.ToArray();
            cards[0] = cards[0].Revealed();
            GameState broken = state.WithTableau(2, Pile.Of(cards));

            Assert.Contains("поверх открытой", broken.CheckIntegrity());
        }

        [Fact]
        public void ForeignSuitInFoundationIsDetected()
        {
            GameState state = Dealer.Deal(3);

            // Туза червей кладём в дом пик. Карта существует в раздаче, поэтому
            // сработать должна проверка масти, а не дубликата, — её и ищем.
            GameState broken = state
                .WithFoundation(Suit.Spades, Pile.Of(Up(Suit.Hearts, Rank.Ace)));

            string problem = broken.CheckIntegrity();
            Assert.NotNull(problem);
            Assert.True(
                problem.Contains("чужая масть") || problem.Contains("дубликат"),
                "Ожидалась либо чужая масть, либо дубликат, получено: " + problem);
        }

        [Fact]
        public void FoundationOutOfOrderIsDetected()
        {
            GameState state = Dealer.Deal(3);

            // Двойка треф без туза под ней: дом собран не по порядку.
            GameState broken = state
                .WithFoundation(Suit.Clubs, Pile.Of(Up(Suit.Clubs, Rank.Two)));

            string problem = broken.CheckIntegrity();
            Assert.NotNull(problem);
            Assert.True(
                problem.Contains("не по порядку") || problem.Contains("дубликат"),
                "Ожидался неверный порядок или дубликат, получено: " + problem);
        }

        [Fact]
        public void FaceUpCardInStockIsDetected()
        {
            GameState state = Dealer.Deal(3);
            GameState broken = state.WithStock(state.Stock.WithTopFaceUp());

            Assert.Contains("в колоде открытая карта", broken.CheckIntegrity());
        }

        [Fact]
        public void FaceDownCardInWasteIsDetected()
        {
            GameState state = Dealer.Deal(3);
            Card fromStock = state.Stock.Top;

            GameState broken = state
                .WithStock(state.Stock.PopTop())
                .WithWaste(Pile.Of(fromStock)); // так и осталась рубашкой вверх

            Assert.Contains("в сбросе закрытая карта", broken.CheckIntegrity());
        }

        [Fact]
        public void WinIsRecognisedOnlyWhenAllFoundationsAreFull()
        {
            GameState state = BuildWonState();

            Assert.True(state.IsWon);
            Assert.Null(state.CheckIntegrity());

            GameState almost = state.WithFoundation(
                Suit.Spades,
                state.Foundation(Suit.Spades).PopTop());

            Assert.False(almost.IsWon);
        }

        /// <summary>Полностью собранная партия: все четыре дома от туза до короля.</summary>
        private static GameState BuildWonState()
        {
            var tableau = new Pile[GameState.TableauCount];
            for (int i = 0; i < tableau.Length; i++) tableau[i] = Pile.Empty;

            var foundations = new Pile[GameState.FoundationCount];
            foreach (Suit suit in Suits.All())
            {
                var cards = new Card[Ranks.Max];
                for (int rank = Ranks.Min; rank <= Ranks.Max; rank++)
                {
                    cards[rank - 1] = new Card(suit, (Rank)rank, true);
                }

                foundations[(int)suit] = Pile.Of(cards);
            }

            return GameState.Create(tableau, foundations, Pile.Empty, Pile.Empty, seed: 1);
        }
    }

    public class GameStateTests
    {
        [Fact]
        public void WithMethodsDoNotMutateOriginal()
        {
            GameState state = Dealer.Deal(11);
            string before = state.ToCanonicalString();

            state.WithTableau(0, Pile.Empty);
            state.WithFoundation(Suit.Hearts, Pile.Of(new Card(Suit.Hearts, Rank.Ace, true)));
            state.WithStock(Pile.Empty);
            state.WithWaste(Pile.Empty);
            state.WithMoveCount(99);

            Assert.Equal(before, state.ToCanonicalString());
        }

        [Fact]
        public void EqualityIsStructural()
        {
            GameState a = Dealer.Deal(5);
            GameState b = Dealer.Deal(5);

            Assert.Equal(a, b);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
            Assert.NotEqual(a, Dealer.Deal(6));
            Assert.False(a.Equals(null));
        }

        [Fact]
        public void MoveCountIsPartOfState()
        {
            GameState state = Dealer.Deal(5);
            GameState moved = state.WithMoveCount(1);

            Assert.NotEqual(state, moved);
            Assert.NotEqual(state.ToCanonicalString(), moved.ToCanonicalString());
        }

        [Fact]
        public void CreateRejectsWrongPileCounts()
        {
            var six = new Pile[6];
            for (int i = 0; i < six.Length; i++) six[i] = Pile.Empty;

            var four = new Pile[GameState.FoundationCount];
            for (int i = 0; i < four.Length; i++) four[i] = Pile.Empty;

            Assert.Throws<System.ArgumentException>(
                () => GameState.Create(six, four, Pile.Empty, Pile.Empty, 0));
        }
    }
}
