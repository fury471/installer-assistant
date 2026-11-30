using UnityEngine;

namespace InstallerAssistant.AR
{
    /// <summary>Looks for the terminal block in a small region around its AR projection.</summary>
    internal sealed class ArPinImageMatcher
    {
        const int Radius = 28;
        const int RecoveryRadius = 96;
        const int RecoverySampleStep = 5;
        float[] scores = new float[(2 * Radius + 1) * (2 * Radius + 1)];
        readonly int[] indices;
        readonly float[] reference;
        readonly float referenceEnergy;
        readonly float recoveryMean, recoveryEnergy;
        readonly int recoveryCount;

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
            recoveryCount = (reference.Length + RecoverySampleStep - 1) / RecoverySampleStep;
            float sum = 0, squares = 0;
            for (int i = 0; i < reference.Length; i += RecoverySampleStep)
            {
                sum += reference[i];
                squares += reference[i] * reference[i];
            }
            recoveryMean = sum / recoveryCount;
            recoveryEnergy = squares - sum * recoveryMean;
        }

        internal bool TryMatch(byte[] image, int width, int height, Vector2[] predicted, out Vector2 offset, bool recovering = false)
        {
            offset = Vector2.zero;
            if (referenceEnergy < 144 * reference.Length) return false;
            int radius = recovering ? RecoveryRadius : Radius;
            int side = 2 * radius + 1;
            if (scores.Length < side * side) scores = new float[side * side];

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
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                float score = -1f;
                int shift = y * width + x;
                if (minX + x >= 0 && maxX + x < width && minY + y >= 0 && maxY + y < height &&
                    (!recovering || MayMatch(image, shift)))
                    score = Score(image, shift);
                scores[(y + radius) * side + x + radius] = score;
                if (score <= best) continue;
                best = score;
                bestX = x;
                bestY = y;
            }
            if (best < .82f) return false;

            // Ignore nearby samples of the same peak, but reject a second plausible location.
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                if (Mathf.Abs(bestX - x) < 4 && Mathf.Abs(bestY - y) < 4) continue;
                if (scores[(y + radius) * side + x + radius] > best - .07f) return false;
            }
            offset = new Vector2(bestX, bestY);
            return true;
        }

        // Screen far-away positions cheaply before applying the same full correlation and ambiguity checks.
        bool MayMatch(byte[] image, int shift)
        {
            if (recoveryEnergy <= 0f) return true;
            int sum = 0, squares = 0;
            float dot = 0;
            for (int i = 0; i < indices.Length; i += RecoverySampleStep)
            {
                int value = image[indices[i] + shift];
                sum += value;
                squares += value * value;
                dot += reference[i] * value;
            }
            float energy = squares - (float)sum * sum / recoveryCount;
            float covariance = dot - sum * recoveryMean;
            return energy > 0f && covariance > 0f && covariance * covariance >= .55f * .55f * recoveryEnergy * energy;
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
