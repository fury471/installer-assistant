using UnityEngine;

namespace InstallerAssistant.AR
{
    /// <summary>Looks for the terminal block in a small region around its AR projection.</summary>
    internal sealed class ArPinImageMatcher
    {
        const int Radius = 28;
        const int Side = 2 * Radius + 1;
        readonly float[] scores = new float[Side * Side];
        readonly int[] indices;
        readonly float[] reference;
        readonly float referenceEnergy;

        internal ArPinImageMatcher(byte[] intensities)
        {
            reference = new float[intensities.Length];
            indices = new int[intensities.Length];
            float mean = 0;
            foreach (byte value in intensities) mean += value;
            mean /= intensities.Length;
            for (int i = 0; i < reference.Length; i++)
            {
                float centered = intensities[i] - mean;
                reference[i] = centered;
                referenceEnergy += centered * centered;
            }
        }

        internal bool TryMatch(byte[] image, int width, int height, Vector2[] predicted, out Vector2 offset)
        {
            offset = Vector2.zero;
            if (referenceEnergy < 144 * reference.Length) return false;

            int minX = width, minY = height, maxX = -1, maxY = -1;
            for (int i = 0; i < predicted.Length; i++)
            {
                int x = Mathf.RoundToInt(predicted[i].x), y = Mathf.RoundToInt(predicted[i].y);
                indices[i] = y * width + x;
                minX = Mathf.Min(minX, x);
                minY = Mathf.Min(minY, y);
                maxX = Mathf.Max(maxX, x);
                maxY = Mathf.Max(maxY, y);
            }

            float best = -1f;
            int bestX = 0, bestY = 0;
            for (int y = -Radius; y <= Radius; y++)
            for (int x = -Radius; x <= Radius; x++)
            {
                float score = -1f;
                if (minX + x >= 0 && maxX + x < width && minY + y >= 0 && maxY + y < height)
                    score = Score(image, y * width + x);
                scores[(y + Radius) * Side + x + Radius] = score;
                if (score <= best) continue;
                best = score;
                bestX = x;
                bestY = y;
            }
            if (best < .82f) return false;

            // Ignore nearby samples of the same peak, but reject a second plausible location.
            for (int y = -Radius; y <= Radius; y++)
            for (int x = -Radius; x <= Radius; x++)
            {
                if (Mathf.Abs(bestX - x) < 4 && Mathf.Abs(bestY - y) < 4) continue;
                if (scores[(y + Radius) * Side + x + Radius] > best - .07f) return false;
            }
            offset = new Vector2(bestX, bestY);
            return true;
        }

        float Score(byte[] image, int shift)
        {
            int sum = 0, squares = 0;
            float dot = 0;
            for (int i = 0; i < indices.Length; i++)
            {
                int value = image[indices[i] + shift];
                sum += value;
                squares += value * value;
                dot += reference[i] * value;
            }
            float energy = squares - (float)sum * sum / indices.Length;
            return energy < 64 * indices.Length ? -1f : dot / Mathf.Sqrt(referenceEnergy * energy);
        }
    }
}
