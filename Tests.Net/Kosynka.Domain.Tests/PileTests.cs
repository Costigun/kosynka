using System;
using Kosynka.Domain.Cards;
using Kosynka.Domain.State;
using Xunit;

namespace Kosynka.Domain.Tests.Net
{
    public class PileTests
    {
        private static Card Up(Suit suit, Rank rank) => new Card(suit, rank, true);
        private static Card Down(Suit suit, Rank rank) => new Card(suit, rank, false);

        [Fact]
        public void EmptyPileHasNoTop()
        {
            Assert.True(Pile.Empty.IsEmpty);
            Assert.Equal(0, Pile.Empty.Count);
            Assert.False(Pile.Empty.TryGetTop(out _));
            Assert.Throws<InvalidOperationException>(() => Pile.Empty.Top);
        }

        [Fact]
        public void TopIsTheLastCard()
        {
            var pile = Pile.Of(Up(Suit.Clubs, Rank.Two), Up(Suit.Hearts, Rank.Three));

            Assert.Equal(Up(Suit.Hearts, Rank.Three), pile.Top);
            Assert.True(pile.TryGetTop(out Card top));
            Assert.Equal(Up(Suit.Hearts, Rank.Three), top);
        }

        /// <summary>Главное свойство: исходная стопка не меняется ни одним методом.</summary>
        [Fact]
        public void MutatorsReturnNewPileAndLeaveOriginalIntact()
        {
            var original = Pile.Of(Up(Suit.Clubs, Rank.Two));
            string before = original.ToCanonicalString();

            original.Push(Up(Suit.Spades, Rank.Ace));
            original.PopTop();
            original.WithTopFaceUp();
            original.WithAllFaceUp(false);
            original.PushRange(new[] { Up(Suit.Hearts, Rank.Four) });

            Assert.Equal(before, original.ToCanonicalString());
            Assert.Equal(1, original.Count);
        }

        [Fact]
        public void ExternalArrayCannotMutatePile()
        {
            var cards = new[] { Up(Suit.Clubs, Rank.Two) };
            var pile = Pile.Of(cards);

            cards[0] = Up(Suit.Spades, Rank.King);

            Assert.Equal("2C", pile.ToCanonicalString());
        }

        [Fact]
        public void ToArrayReturnsCopy()
        {
            var pile = Pile.Of(Up(Suit.Clubs, Rank.Two));
            Card[] copy = pile.ToArray();
            copy[0] = Up(Suit.Spades, Rank.King);

            Assert.Equal("2C", pile.ToCanonicalString());
        }

        [Fact]
        public void PushAndPopAreInverse()
        {
            var pile = Pile.Of(Up(Suit.Clubs, Rank.Two));
            var card = Up(Suit.Hearts, Rank.Five);

            Assert.Equal(pile, pile.Push(card).PopTop());
        }

        [Fact]
        public void PushRangeKeepsOrder()
        {
            var pile = Pile.Empty.PushRange(new[]
            {
                Up(Suit.Clubs, Rank.Two),
                Up(Suit.Hearts, Rank.Three)
            });

            Assert.Equal("2C,3H", pile.ToCanonicalString());
        }

        [Fact]
        public void TopCardsReturnsBottomUpSlice()
        {
            var pile = Pile.Of(
                Up(Suit.Clubs, Rank.Two),
                Up(Suit.Hearts, Rank.Three),
                Up(Suit.Spades, Rank.Four));

            Card[] two = pile.TopCards(2);

            Assert.Equal(2, two.Length);
            Assert.Equal(Up(Suit.Hearts, Rank.Three), two[0]);
            Assert.Equal(Up(Suit.Spades, Rank.Four), two[1]);
            Assert.Empty(pile.TopCards(0));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(3)]
        public void OutOfRangeCountsThrow(int count)
        {
            var pile = Pile.Of(Up(Suit.Clubs, Rank.Two), Up(Suit.Hearts, Rank.Three));

            Assert.Throws<ArgumentOutOfRangeException>(() => pile.PopTop(count));
            Assert.Throws<ArgumentOutOfRangeException>(() => pile.TopCards(count));
        }

        [Fact]
        public void PopAllGivesEmptyPile()
        {
            var pile = Pile.Of(Up(Suit.Clubs, Rank.Two), Up(Suit.Hearts, Rank.Three));
            Assert.True(pile.PopTop(2).IsEmpty);
        }

        [Fact]
        public void WithTopFaceUpTouchesOnlyTop()
        {
            var pile = Pile.Of(Down(Suit.Clubs, Rank.Two), Down(Suit.Hearts, Rank.Three));
            var flipped = pile.WithTopFaceUp();

            Assert.Equal("?2C,3H", flipped.ToCanonicalString());
            Assert.Same(flipped, flipped.WithTopFaceUp());
            Assert.Same(Pile.Empty, Pile.Empty.WithTopFaceUp());
        }

        [Fact]
        public void WithAllFaceUpFlipsEverything()
        {
            var pile = Pile.Of(Down(Suit.Clubs, Rank.Two), Up(Suit.Hearts, Rank.Three));

            Assert.Equal("2C,3H", pile.WithAllFaceUp(true).ToCanonicalString());
            Assert.Equal("?2C,?3H", pile.WithAllFaceUp(false).ToCanonicalString());
        }

        [Fact]
        public void EqualityIsStructural()
        {
            var a = Pile.Of(Up(Suit.Clubs, Rank.Two), Down(Suit.Hearts, Rank.Three));
            var b = Pile.Of(Up(Suit.Clubs, Rank.Two), Down(Suit.Hearts, Rank.Three));
            var different = Pile.Of(Up(Suit.Clubs, Rank.Two), Up(Suit.Hearts, Rank.Three));

            Assert.Equal(a, b);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
            Assert.NotEqual(a, different);
            Assert.False(a.Equals(null));
        }

        /// <summary>
        /// Если на Pile появится IEnumerable, xUnit молча переключится на поэлементное
        /// сравнение и перестанет звать Equals. Тест фиксирует, что этого не произошло.
        /// </summary>
        [Fact]
        public void PileIsNotEnumerable()
        {
            Assert.False(typeof(System.Collections.IEnumerable).IsAssignableFrom(typeof(Pile)),
                "Pile стал перечислимым — сравнение состояний в тестах поедет.");
            Assert.False(typeof(System.Collections.IEnumerable).IsAssignableFrom(typeof(GameState)),
                "GameState стал перечислимым — сравнение состояний в тестах поедет.");
        }

        [Fact]
        public void EmptyPileCanonicalStringIsDash()
        {
            Assert.Equal("-", Pile.Empty.ToCanonicalString());
        }
    }
}
