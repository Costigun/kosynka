using Kosynka.Domain.Cards;
using Xunit;

namespace Kosynka.Domain.Tests.Net
{
    public class CardTests
    {
        [Fact]
        public void SameSuitRankAndFaceAreEqual()
        {
            var a = new Card(Suit.Spades, Rank.Ace, faceUp: true);
            var b = new Card(Suit.Spades, Rank.Ace, faceUp: true);

            Assert.Equal(a, b);
            Assert.True(a == b);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        /// <summary>
        /// Перевёрнутая карта — это другое состояние игры. Если бы FaceUp не входил
        /// в равенство, тест «N ходов и N отмен вернули исходное» проходил бы,
        /// не заметив незакрытую карту.
        /// </summary>
        [Fact]
        public void FaceUpIsPartOfEquality()
        {
            var up = new Card(Suit.Hearts, Rank.Seven, faceUp: true);
            var down = new Card(Suit.Hearts, Rank.Seven, faceUp: false);

            Assert.NotEqual(up, down);
            Assert.True(up != down);
            Assert.True(up.IsSameCard(down), "Личность карты от переворота не меняется.");
        }

        [Theory]
        [InlineData(Suit.Clubs, CardColor.Black)]
        [InlineData(Suit.Spades, CardColor.Black)]
        [InlineData(Suit.Diamonds, CardColor.Red)]
        [InlineData(Suit.Hearts, CardColor.Red)]
        public void ColorFollowsSuit(Suit suit, CardColor expected)
        {
            Assert.Equal(expected, new Card(suit, Rank.Two).Color);
        }

        [Theory]
        [InlineData(Suit.Spades, Rank.Ace, true, "AS")]
        [InlineData(Suit.Spades, Rank.Ace, false, "?AS")]
        [InlineData(Suit.Diamonds, Rank.Ten, true, "TD")]
        [InlineData(Suit.Clubs, Rank.King, true, "KC")]
        [InlineData(Suit.Hearts, Rank.Nine, false, "?9H")]
        public void CanonicalStringIsStable(Suit suit, Rank rank, bool faceUp, string expected)
        {
            Assert.Equal(expected, new Card(suit, rank, faceUp).ToCanonicalString());
        }

        [Fact]
        public void EveryCardHasDistinctHash()
        {
            var hashes = new System.Collections.Generic.HashSet<int>();

            foreach (Suit suit in Suits.All())
            {
                foreach (Rank rank in Ranks.All())
                {
                    Assert.True(hashes.Add(new Card(suit, rank, false).GetHashCode()));
                    Assert.True(hashes.Add(new Card(suit, rank, true).GetHashCode()));
                }
            }

            Assert.Equal(104, hashes.Count);
        }

        [Fact]
        public void WithFaceUpDoesNotChangeIdentity()
        {
            var card = new Card(Suit.Clubs, Rank.Five);

            Assert.True(card.Revealed().FaceUp);
            Assert.False(card.Revealed().FaceDown().FaceUp);
            Assert.Equal(Suit.Clubs, card.Revealed().Suit);
            Assert.Equal(Rank.Five, card.Revealed().Rank);
        }
    }
}
