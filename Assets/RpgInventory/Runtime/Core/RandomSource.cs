using System.Collections.Generic;

namespace RpgInventory
{
    public interface IRandomSource
    {
        float NextFloat();
        int NextInt(int minInclusive, int maxInclusive);
    }

    public sealed class SeededRandomSource : IRandomSource
    {
        #region State

        private readonly System.Random random;

        #endregion

        #region Public API

        public SeededRandomSource(int seed)
        {
            random = new System.Random(seed);
        }

        public float NextFloat()
        {
            return (float)random.NextDouble();
        }

        public int NextInt(int minInclusive, int maxInclusive)
        {
            return maxInclusive <= minInclusive ? minInclusive : random.Next(minInclusive, maxInclusive + 1);
        }

        #endregion
    }

    public sealed class UnityRandomSource : IRandomSource
    {
        #region Public API

        public float NextFloat()
        {
            return UnityEngine.Random.value;
        }

        public int NextInt(int minInclusive, int maxInclusive)
        {
            return maxInclusive <= minInclusive ? minInclusive : UnityEngine.Random.Range(minInclusive, maxInclusive + 1);
        }

        #endregion
    }

    public static class WeightedPicker
    {
        #region Public API

        public static int Pick(IReadOnlyList<float> weights, IRandomSource random)
        {
            float total = 0f;

            for (int i = 0; i < weights.Count; i++)
            {
                total += weights[i] > 0f ? weights[i] : 0f;
            }

            if (total <= 0f)
            {
                return -1;
            }

            float roll = random.NextFloat() * total;
            int last = -1;

            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f)
                {
                    continue;
                }

                last = i;
                roll -= weights[i];

                if (roll < 0f)
                {
                    return i;
                }
            }

            return last;
        }

        #endregion
    }
}
