using System;
using System.Collections.Generic;
using System.Linq;
using Kosynka.Domain.Cards;
using Kosynka.Domain.Rng;
using Xunit;

namespace Kosynka.Domain.Tests.Net
{
    public class XorShift32Tests
    {
        [Fact]
        public void SameSeedGivesSameSequence()
        {
            var a = new XorShift32(12345);
            var b = new XorShift32(12345);

            for (int i = 0; i < 1000; i++)
            {
                Assert.Equal(a.Next(52), b.Next(52));
            }
        }

        [Fact]
        public void DifferentSeedsDiverge()
        {
            var a = new XorShift32(1);
            var b = new XorShift32(2);

            bool diverged = false;
            for (int i = 0; i < 100 && !diverged; i++)
            {
                if (a.Next(1000) != b.Next(1000)) diverged = true;
            }

            Assert.True(diverged, "Разные seed дали одинаковую последовательность на 100 шагах.");
        }

        /// <summary>
        /// Нулевое состояние xorshift вырождается: генератор навсегда остаётся в нуле.
        /// Проверяем, что подмена seed сработала и последовательность живая.
        /// </summary>
        [Fact]
        public void ZeroSeedDoesNotDegenerate()
        {
            var rng = new XorShift32(0);
            var values = new HashSet<int>();

            for (int i = 0; i < 100; i++)
            {
                values.Add(rng.Next(1000));
            }

            Assert.True(values.Count > 1, "Генератор с seed = 0 выдал одно и то же значение — состояние выродилось.");
        }

        [Fact]
        public void SeedIsRemembered()
        {
            Assert.Equal(-777, new XorShift32(-777).Seed);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(int.MinValue)]
        public void NonPositiveBoundThrows(int bound)
        {
            var rng = new XorShift32(7);
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.Next(bound));
        }

        [Fact]
        public void ResultAlwaysInsideBounds()
        {
            var rng = new XorShift32(2024);

            for (int bound = 1; bound <= 60; bound++)
            {
                for (int i = 0; i < 200; i++)
                {
                    int value = rng.Next(bound);
                    Assert.InRange(value, 0, bound - 1);
                }
            }
        }

        [Fact]
        public void NegativeSeedWorks()
        {
            var rng = new XorShift32(-12345);
            var values = new HashSet<int>();
            for (int i = 0; i < 100; i++) values.Add(rng.Next(1000));

            Assert.True(values.Count > 1);
        }
    }

    public class ShuffleTests
    {
        /// <summary>Генератор-протокол: запоминает, с какими границами его звали.</summary>
        private sealed class RecordingRng : IRng
        {
            private readonly IRng _inner;

            public RecordingRng(IRng inner)
            {
                _inner = inner;
            }

            public List<int> Bounds { get; } = new List<int>();

            public int Next(int maxExclusive)
            {
                Bounds.Add(maxExclusive);
                return _inner.Next(maxExclusive);
            }
        }

        /// <summary>
        /// Ловит классическую ошибку тасовки: rng.Next(n) вместо rng.Next(i + 1).
        /// Раздача при ней перестаёт быть равномерной, и глазами это не заметно —
        /// только по границам вызовов или по статистике на миллионах прогонов.
        /// </summary>
        [Fact]
        public void FisherYatesWalksBoundsDownward()
        {
            var recorder = new RecordingRng(new XorShift32(5));
            var items = new int[10];
            for (int i = 0; i < items.Length; i++) items[i] = i;

            Shuffle.FisherYates(items, recorder);

            Assert.Equal(new[] { 10, 9, 8, 7, 6, 5, 4, 3, 2 }, recorder.Bounds);
        }

        [Fact]
        public void ShufflePreservesExactlyTheSameCards()
        {
            Card[] deck = Deck.Full();
            Card[] original = Deck.Full();

            Shuffle.FisherYates(deck, new XorShift32(99));

            Assert.Equal(original.Length, deck.Length);
            Assert.Equal(
                original.Select(c => c.ToCanonicalString()).OrderBy(s => s, StringComparer.Ordinal),
                deck.Select(c => c.ToCanonicalString()).OrderBy(s => s, StringComparer.Ordinal));
        }

        [Fact]
        public void ShuffleActuallyChangesOrder()
        {
            Card[] deck = Deck.Full();
            Card[] original = Deck.Full();

            Shuffle.FisherYates(deck, new XorShift32(1));

            bool changed = false;
            for (int i = 0; i < deck.Length && !changed; i++)
            {
                if (!deck[i].Equals(original[i])) changed = true;
            }

            Assert.True(changed, "Тасовка не изменила порядок ни одной карты.");
        }

        [Fact]
        public void SingleCardAndEmptyArrayAreSafe()
        {
            var one = new[] { 42 };
            Shuffle.FisherYates(one, new XorShift32(3));
            Assert.Equal(42, one[0]);

            Shuffle.FisherYates(new int[0], new XorShift32(3));
        }

        [Fact]
        public void NullArgumentsThrow()
        {
            Assert.Throws<ArgumentNullException>(() => Shuffle.FisherYates<int>(null, new XorShift32(1)));
            Assert.Throws<ArgumentNullException>(() => Shuffle.FisherYates(new int[1], null));
        }
    }
}
