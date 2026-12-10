using UnityEngine;

namespace AshAndIron.Scale.Render
{
    /// <summary>Procedural, original "cheap good looks" assets (ai-150 2.12): a tileable painted detail texture for the terrain splat and a colour-grading LUT.</summary>
    public static class ScaleLooks
    {
        /// <summary>Tileable RGBA detail: r = grass strokes, g = dirt grain, b = rock cracks, a = water ripple. Deterministic.</summary>
        public static Texture2D BuildDetail(int size = 128)
        {
            var px = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                // Grass: short diagonal brush strokes over soft value noise.
                var strokes = Fbm(u, v, 7, 24, 2);
                var grass = Mathf.Clamp01(0.25f + 0.55f * Fbm(u, v, 1, 4, 3) + 0.35f * (strokes - 0.5f));
                var dirt = Mathf.Clamp01(0.2f + 0.7f * Fbm(u, v, 2, 16, 3));
                var cell = Fbm(u, v, 3, 5, 2);
                var crack = Mathf.Abs(cell - 0.5f) < 0.04f ? 0.15f : 0.55f + 0.4f * Fbm(u, v, 4, 12, 2);
                var ripple = 0.5f + 0.5f * Mathf.Sin((u * 4f + Fbm(u, v, 5, 3, 2) * 1.5f) * Mathf.PI * 2f) * Mathf.Sin((v * 3f) * Mathf.PI * 2f);
                px[y * size + x] = new Color32((byte)(grass * 255), (byte)(dirt * 255), (byte)(Mathf.Clamp01(crack) * 255), (byte)(Mathf.Clamp01(ripple) * 255));
            }
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "ScaleTerrainDetail", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 2 };
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }

        /// <summary>Strip LUT (size^2 x size) for URP ColorLookup: gentle S-curve, warm highlights, cool shadows, +12 % saturation. Painted, not photographic.</summary>
        public static Texture2D BuildLut(int size = 16)
        {
            var t = new Texture2D(size * size, size, TextureFormat.RGBA32, false, true) { name = "ScaleGradeLut", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size * size];
            for (var b = 0; b < size; b++)
            for (var g = 0; g < size; g++)
            for (var r = 0; r < size; r++)
            {
                var c = new Vector3(r, g, b) / (size - 1);
                var l = c.x * 0.2126f + c.y * 0.7152f + c.z * 0.0722f;
                c = Vector3.Lerp(new Vector3(l, l, l), c, 1.0f);                        // saturation (1.12 washed the grass to lime)
                c = new Vector3(S(c.x), S(c.y), S(c.z));                                    // contrast
                var warm = Mathf.SmoothStep(0.45f, 1f, l); var cool = 1f - Mathf.SmoothStep(0f, 0.45f, l);
                c += new Vector3(0.035f, 0.015f, -0.03f) * warm + new Vector3(-0.02f, 0.0f, 0.035f) * cool;
                px[g * size * size + b * size + r] = new Color(Mathf.Clamp01(c.x), Mathf.Clamp01(c.y), Mathf.Clamp01(c.z), 1f);
            }
            t.SetPixels(px); t.Apply(false, true);
            return t;
        }

        static float S(float x) => Mathf.Clamp01(x + 0.12f * Mathf.Sin((x - 0.5f) * Mathf.PI * 2f) * 0.5f * (x > 0.5f ? 1f : 1f));

        /// <summary>Periodic value-noise fBm on the unit square (period = freq at octave 0, so it tiles).</summary>
        static float Fbm(float u, float v, int seed, int freq, int octaves)
        {
            float sum = 0, amp = 0.5f, norm = 0;
            for (var o = 0; o < octaves; o++) { sum += amp * Noise(u, v, seed + o * 31, freq << o); norm += amp; amp *= 0.5f; }
            return sum / norm;
        }

        static float Noise(float u, float v, int seed, int freq)
        {
            float x = u * freq, y = v * freq;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = H(x0, y0, seed, freq), b = H(x0 + 1, y0, seed, freq), c = H(x0, y0 + 1, seed, freq), d = H(x0 + 1, y0 + 1, seed, freq);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float H(int x, int y, int seed, int period)
        {
            x = ((x % period) + period) % period; y = ((y % period) + period) % period;
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
    }
}
