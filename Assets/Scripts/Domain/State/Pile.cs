using System;
using System.Text;
using Kosynka.Domain.Cards;

namespace Kosynka.Domain.State
{
    /// <summary>
    /// Стопка карт: столбец, дом, колода или сброс. Иммутабельна — любой метод-мутатор
    /// возвращает новый экземпляр.
    ///
    /// Индекс 0 — низ стопки, Count - 1 — верх. «Верх» здесь означает доступную карту:
    /// в столбце это визуально нижняя карта веера, в колоде — та, что перевернётся следующей.
    ///
    /// НЕ реализует IEnumerable, и это не упущение. Если реализовать, NUnit Is.EqualTo
    /// и xUnit Assert.Equal молча переключатся на поэлементное сравнение коллекций
    /// и проигнорируют написанный ниже Equals — тесты начнут проходить и падать
    /// не по тем причинам, по которым кажется. См. скилл domain-model.
    /// </summary>
    public sealed class Pile : IEquatable<Pile>
    {
        private static readonly Card[] NoCards = new Card[0];

        public static readonly Pile Empty = new Pile(NoCards);

        private readonly Card[] _cards;

        private Pile(Card[] ownedCards)
        {
            _cards = ownedCards;
        }

        /// <summary>Создать стопку из карт. Массив копируется — снаружи его можно менять безнаказанно.</summary>
        public static Pile Of(params Card[] cards)
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            return cards.Length == 0 ? Empty : new Pile((Card[])cards.Clone());
        }

        public int Count => _cards.Length;

        public bool IsEmpty => _cards.Length == 0;

        public Card this[int index] => _cards[index];

        /// <summary>Верхняя (доступная) карта. Бросает, если стопка пуста, — молчаливая заглушка тут опаснее.</summary>
        public Card Top
        {
            get
            {
                if (_cards.Length == 0)
                {
                    throw new InvalidOperationException("Стопка пуста, верхней карты нет.");
                }

                return _cards[_cards.Length - 1];
            }
        }

        public bool TryGetTop(out Card card)
        {
            if (_cards.Length == 0)
            {
                card = default;
                return false;
            }

            card = _cards[_cards.Length - 1];
            return true;
        }

        public Pile Push(Card card)
        {
            var next = new Card[_cards.Length + 1];
            Array.Copy(_cards, next, _cards.Length);
            next[_cards.Length] = card;
            return new Pile(next);
        }

        /// <summary>Положить сверху несколько карт, сохраняя их порядок.</summary>
        public Pile PushRange(Card[] cards)
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            if (cards.Length == 0) return this;

            var next = new Card[_cards.Length + cards.Length];
            Array.Copy(_cards, next, _cards.Length);
            Array.Copy(cards, 0, next, _cards.Length, cards.Length);
            return new Pile(next);
        }

        /// <summary>Снять сверху count карт.</summary>
        public Pile PopTop(int count = 1)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "Количество не может быть отрицательным.");
            if (count == 0) return this;
            if (count > _cards.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(count), count, $"В стопке {_cards.Length} карт, снять {count} нельзя.");
            }

            int remaining = _cards.Length - count;
            if (remaining == 0) return Empty;

            var next = new Card[remaining];
            Array.Copy(_cards, next, remaining);
            return new Pile(next);
        }

        /// <summary>Копия верхних count карт в порядке снизу вверх.</summary>
        public Card[] TopCards(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "Количество не может быть отрицательным.");
            if (count > _cards.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(count), count, $"В стопке {_cards.Length} карт, взять {count} нельзя.");
            }

            if (count == 0) return NoCards;

            var taken = new Card[count];
            Array.Copy(_cards, _cards.Length - count, taken, 0, count);
            return taken;
        }

        /// <summary>Перевернуть верхнюю карту лицом вверх. Пустая стопка возвращается как есть.</summary>
        public Pile WithTopFaceUp()
        {
            if (_cards.Length == 0) return this;
            if (_cards[_cards.Length - 1].FaceUp) return this;

            var next = (Card[])_cards.Clone();
            next[next.Length - 1] = next[next.Length - 1].Revealed();
            return new Pile(next);
        }

        /// <summary>Все карты, все указанной стороной вверх. Нужно возврату сброса в колоду.</summary>
        public Pile WithAllFaceUp(bool faceUp)
        {
            if (_cards.Length == 0) return this;

            var next = new Card[_cards.Length];
            for (int i = 0; i < _cards.Length; i++)
            {
                next[i] = _cards[i].WithFaceUp(faceUp);
            }

            return new Pile(next);
        }

        /// <summary>Копия содержимого. Именно копия — внутренний массив наружу не отдаётся никогда.</summary>
        public Card[] ToArray()
        {
            return _cards.Length == 0 ? NoCards : (Card[])_cards.Clone();
        }

        public string ToCanonicalString()
        {
            if (_cards.Length == 0) return "-";

            var sb = new StringBuilder();
            for (int i = 0; i < _cards.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(_cards[i].ToCanonicalString());
            }

            return sb.ToString();
        }

        public override string ToString() => ToCanonicalString();

        public bool Equals(Pile other)
        {
            if (ReferenceEquals(other, null)) return false;
            if (ReferenceEquals(other, this)) return true;
            if (_cards.Length != other._cards.Length) return false;

            for (int i = 0; i < _cards.Length; i++)
            {
                if (!_cards[i].Equals(other._cards[i])) return false;
            }

            return true;
        }

        public override bool Equals(object obj) => Equals(obj as Pile);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < _cards.Length; i++)
                {
                    hash = hash * 31 + _cards[i].GetHashCode();
                }

                return hash;
            }
        }
    }
}
