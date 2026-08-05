using System;

namespace Kosynka.Domain.Cards
{
    /// <summary>
    /// Карта: масть, ранг и признак «открыта».
    ///
    /// readonly struct, а не class: карта не имеет личности, две тройки треф — одна и та же карта.
    /// Равенство написано руками — автоматики в C# 9 без record нет, а record в Unity
    /// требует самописного IsExternalInit (см. скилл domain-model).
    ///
    /// FaceUp входит в равенство намеренно: перевёрнутая карта — это другое состояние игры,
    /// и сравнение состояний обязано это замечать.
    /// </summary>
    public readonly struct Card : IEquatable<Card>
    {
        public Suit Suit { get; }
        public Rank Rank { get; }
        public bool FaceUp { get; }

        public Card(Suit suit, Rank rank, bool faceUp = false)
        {
            Suit = suit;
            Rank = rank;
            FaceUp = faceUp;
        }

        public CardColor Color => Suits.ColorOf(Suit);

        public Card WithFaceUp(bool faceUp)
        {
            return faceUp == FaceUp ? this : new Card(Suit, Rank, faceUp);
        }

        public Card FaceDown() => WithFaceUp(false);

        public Card Revealed() => WithFaceUp(true);

        /// <summary>
        /// Совпадение по «личности» карты, без учёта того, открыта она или нет.
        /// Нужно проверке целостности: 52 уникальные карты считаются независимо
        /// от того, какие из них перевёрнуты.
        /// </summary>
        public bool IsSameCard(Card other)
        {
            return Suit == other.Suit && Rank == other.Rank;
        }

        /// <summary>
        /// Каноническое представление: «AS» — открытый туз пик, «?AS» — он же рубашкой вверх.
        /// Ровно эта строка попадает в golden-тесты и в диффы при падении.
        /// </summary>
        public string ToCanonicalString()
        {
            return (FaceUp ? string.Empty : "?")
                   + Ranks.Letter(Rank)
                   + Suits.Letter(Suit);
        }

        public override string ToString() => ToCanonicalString();

        public bool Equals(Card other)
        {
            return Suit == other.Suit && Rank == other.Rank && FaceUp == other.FaceUp;
        }

        public override bool Equals(object obj) => obj is Card other && Equals(other);

        public override int GetHashCode()
        {
            // Масть 0..3, ранг 1..13, признак — один бит. Всё влезает в один int без коллизий.
            unchecked
            {
                return ((int)Suit * 16 + (int)Rank) * 2 + (FaceUp ? 1 : 0);
            }
        }

        public static bool operator ==(Card left, Card right) => left.Equals(right);

        public static bool operator !=(Card left, Card right) => !left.Equals(right);
    }
}
