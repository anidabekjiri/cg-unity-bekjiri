using UnityEngine;

/// <summary>
/// PROCEDURAL TEXTURE (Lecture 03) generated from C# code.
/// Tree bark = Perlin noise stretched vertically (long stripes) + fine noise for detail,
/// mapped to brown colours. Used for the pine trunks and the firewood.
/// </summary>
public static class BarkTexture
{
    public static Texture2D Generate(int size = 256)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.name = "ProceduralBark";
        texture.wrapMode = TextureWrapMode.Repeat;

        Color dark = new Color(0.20f, 0.13f, 0.08f);
        Color light = new Color(0.45f, 0.31f, 0.19f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float v = (float)y / size;

                // Stretched noise: changes fast along x, slowly along y -> vertical grooves.
                float grooves = Mathf.PerlinNoise(u * 24f, v * 3f);
                float detail = Mathf.PerlinNoise(u * 60f + 10f, v * 60f + 10f);
                float value = Mathf.Clamp01(grooves * 0.75f + detail * 0.25f);

                // Deep cracks where the groove noise is low.
                if (grooves < 0.35f) value *= 0.5f;

                texture.SetPixel(x, y, Color.Lerp(dark, light, value));
            }
        }

        texture.Apply(true);   // true = also build the mipmaps
        return texture;
    }
}
