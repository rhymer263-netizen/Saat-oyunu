using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Deterministik rastgele sayı üreteci (SplitMix64).
    /// Aynı tohum her cihazda aynı sonucu verir. Böylece oyunu kapatıp açmak
    /// müşterileri ya da toptancı tekliflerini "yeniden zarlatmaz".
    /// </summary>
    public sealed class Rng
    {
        private ulong _state;

        public Rng(ulong seed)
        {
            _state = seed;
        }

        /// <summary>Oyun tohumu + gün + amaç (salt) bilgisinden yeni bir üreteç oluşturur.</summary>
        public static Rng For(int seed, int day, int salt)
        {
            unchecked
            {
                ulong s = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL;
                s ^= (ulong)(uint)day * 0xC2B2AE3D27D4EB4FUL;
                s ^= (ulong)(uint)salt * 0x165667B19E3779F9UL;
                var rng = new Rng(s);
                rng.NextULong(); // ilk değeri at, tohumlar daha iyi karışsın
                return rng;
            }
        }

        public ulong NextULong()
        {
            unchecked
            {
                ulong z = _state += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>[0, 1) aralığında ondalıklı sayı.</summary>
        public double NextDouble()
        {
            return (NextULong() >> 11) * (1.0 / 9007199254740992.0);
        }

        /// <summary>[min, max) aralığında ondalıklı sayı.</summary>
        public double NextRange(double min, double max)
        {
            return min + (max - min) * NextDouble();
        }

        /// <summary>[minInclusive, maxExclusive) aralığında tam sayı.</summary>
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            ulong span = (ulong)((long)maxExclusive - minInclusive);
            return (int)(minInclusive + (long)(NextULong() % span));
        }

        public bool Chance(double probability)
        {
            return NextDouble() < probability;
        }

        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items == null || items.Count == 0) throw new ArgumentException("Boş listeden seçim yapılamaz.");
            return items[NextInt(0, items.Count)];
        }

        /// <summary>Ağırlıklara göre bir indeks seçer (ağırlığı 0 olanlar hiç seçilmez).</summary>
        public int WeightedIndex(IReadOnlyList<int> weights)
        {
            int total = 0;
            for (int i = 0; i < weights.Count; i++) total += Math.Max(0, weights[i]);
            if (total <= 0) return 0;

            int roll = NextInt(0, total);
            for (int i = 0; i < weights.Count; i++)
            {
                int w = Math.Max(0, weights[i]);
                if (roll < w) return i;
                roll -= w;
            }
            return weights.Count - 1;
        }
    }
}
