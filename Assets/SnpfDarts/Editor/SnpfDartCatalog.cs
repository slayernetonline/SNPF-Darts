using UnityEngine;

namespace SnpfDartsEditor
{
    // Editor-side source of truth for the dart catalog (research-based, tunable). Baked into SnpfDartLoadout by the prefab builder.
    public static class SnpfDartCatalog
    {
        public static readonly string[] BarrelNames = { "Brass", "Nickel Silver", "Tungsten 80%", "Tungsten 90%", "Tungsten 95%" };
        public static readonly float[] BarrelDensity = { 8.5f, 8.7f, 15.4f, 17.0f, 18.0f };
        public static readonly float[] BarrelMassG = { 18f, 20f, 22f, 24f, 26f };
        public static readonly Color[] BarrelColor =
        {
            new Color(0.82f, 0.61f, 0.20f), new Color(0.80f, 0.80f, 0.82f), new Color(0.44f, 0.45f, 0.47f),
            new Color(0.37f, 0.38f, 0.41f), new Color(0.31f, 0.32f, 0.35f)
        };
        public static readonly float[] BarrelMetallic = { 0.95f, 0.95f, 0.90f, 0.90f, 0.90f };
        public static readonly float[] BarrelSmooth = { 0.78f, 0.72f, 0.50f, 0.46f, 0.42f };
        public const float BarrelLengthMm = 47f;
        public const float BarrelFill = 0.85f;

        public static readonly string[] ShapeNames = { "Standard", "No.6", "Kite", "Pear", "Slim" };
        public static readonly float[] ShapeArea = { 1.00f, 0.90f, 0.78f, 0.68f, 0.56f };
        public static readonly float[] ShapeStability = { 1.00f, 0.94f, 0.84f, 0.74f, 0.62f };
        public static readonly float[] ShapeDrag = { 1.00f, 0.93f, 0.82f, 0.74f, 0.62f };

        // One vane outline per shape: (axial mm from the flight front, radial mm from the dart axis). Convex, fan-triangulated.
        public static readonly float[][] ShapeOutline =
        {
            new float[] { 0, 2.5f, 3, 11.0f, 9, 22.0f, 16, 27.0f, 24, 26.0f, 32, 21.0f, 32, 2.5f },
            new float[] { 0, 2.5f, 4, 10.4f, 10, 20.9f, 17, 25.1f, 25, 24.0f, 32, 19.8f, 32, 2.5f },
            new float[] { 0, 2.5f, 7, 16.0f, 15, 23.8f, 30, 19.9f, 30, 2.5f },
            new float[] { 0, 2.5f, 4, 11.8f, 10, 20.4f, 18, 23.3f, 24, 19.0f, 28, 10.4f, 28, 2.5f },
            new float[] { 0, 2.5f, 5, 9.7f, 12, 16.3f, 22, 17.6f, 30, 13.7f, 30, 2.5f }
        };

        public static readonly string[] FMatNames = { "Poly 75um", "Poly 100um", "Nylon", "Rigid Moulded" };
        public static readonly float[] FMatStability = { 0.92f, 1.00f, 1.05f, 1.08f };
        public static readonly float[] FMatDrag = { 0.97f, 1.00f, 1.03f, 1.08f };
        public static readonly float[] FMatThickness = { 0.75f, 1.00f, 1.20f, 1.50f };
        public static readonly float[] FMatFlutter = { 1.12f, 1.00f, 0.97f, 0.95f };
        public static readonly float[] FMatGloss = { 0.85f, 0.80f, 0.45f, 0.60f };

        public static float BarrelDiameterMm(int i)
        {
            float volumeCm3 = BarrelMassG[i] / BarrelDensity[i];
            float meanAreaCm2 = volumeCm3 / ((BarrelLengthMm / 10f) * BarrelFill);
            return 2f * Mathf.Sqrt(meanAreaCm2 / Mathf.PI) * 10f;
        }

        // 8 hues x 3 tones + 8 neutrals = 32 curated swatches. Index 0 is the default colour.
        public static Color[] Swatches()
        {
            float[] hues = { 0.00f, 0.07f, 0.14f, 0.35f, 0.48f, 0.60f, 0.75f, 0.90f };
            float[] sat = { 0.85f, 0.95f, 0.42f };
            float[] val = { 0.95f, 0.62f, 0.97f };
            Color[] result = new Color[32];
            int n = 0;
            for (int row = 0; row < 3; row++)
            {
                for (int h = 0; h < 8; h++) result[n++] = Color.HSVToRGB(hues[h], sat[row], val[row]);
            }
            result[n++] = new Color(0.96f, 0.96f, 0.96f);
            result[n++] = new Color(0.75f, 0.76f, 0.78f);
            result[n++] = new Color(0.50f, 0.51f, 0.53f);
            result[n++] = new Color(0.22f, 0.23f, 0.25f);
            result[n++] = new Color(0.07f, 0.07f, 0.08f);
            result[n++] = new Color(0.96f, 0.91f, 0.76f);
            result[n++] = new Color(0.92f, 0.72f, 0.20f);
            result[n++] = new Color(0.76f, 0.42f, 0.22f);
            return result;
        }
    }
}
