using UnityEngine;

/// <summary>
/// Utility class to generate sprite shapes at runtime.
/// </summary>
public static class ProceduralSprites
{
    public static Sprite CreateCircle(int radius, Color color)
    {
        int size = radius * 2;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[size * size];
        var clear = Color.clear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                if (dist < radius - 1f)
                    pixels[y * size + x] = color;
                else if (dist < radius)
                    pixels[y * size + x] = new Color(color.r, color.g, color.b, color.a * Mathf.Clamp01(radius - dist));
                else
                    pixels[y * size + x] = clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
    }

    public static Sprite CreateRect(int width, int height, Color color)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = color;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100);
    }

    public static Sprite CreateRoundedRect(int width, int height, int corner, Color color)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool inside = true;
                if (x < corner && y < corner)
                    inside = Vector2.Distance(new Vector2(x, y), new Vector2(corner, corner)) <= corner;
                else if (x >= width - corner && y < corner)
                    inside = Vector2.Distance(new Vector2(x, y), new Vector2(width - corner - 1, corner)) <= corner;
                else if (x < corner && y >= height - corner)
                    inside = Vector2.Distance(new Vector2(x, y), new Vector2(corner, height - corner - 1)) <= corner;
                else if (x >= width - corner && y >= height - corner)
                    inside = Vector2.Distance(new Vector2(x, y), new Vector2(width - corner - 1, height - corner - 1)) <= corner;

                pixels[y * width + x] = inside ? color : Color.clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100);
    }

    public static Sprite CreateGradientRect(int width, int height, Color top, Color bottom)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            Color rowColor = Color.Lerp(bottom, top, (float)y / height);
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = rowColor;
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100);
    }

    public static Sprite CreateSemiCircle(int radius, Color color)
    {
        int w = radius * 2;
        int h = radius;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, 0));
                pixels[y * w + x] = dist <= radius ? color : Color.clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 100);
    }

    public static Sprite CreateFishSprite(int width, int height, Color bodyColor)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[width * height];

        float cx = width * 0.4f;
        float cy = height * 0.5f;
        float rx = width * 0.35f;
        float ry = height * 0.4f;
        Color darker = bodyColor * 0.7f;
        darker.a = 1f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                bool isBody = (dx * dx + dy * dy) <= 1f;

                // Tail
                bool isTail = false;
                if (x > width * 0.65f)
                {
                    float tp = (x - width * 0.65f) / (width * 0.35f);
                    float tailH = height * 0.45f * tp;
                    isTail = Mathf.Abs(y - cy) < tailH;
                }

                if (isBody || isTail)
                {
                    // Belly lighter
                    float bellyBlend = Mathf.Clamp01((cy - y) / (height * 0.3f));
                    Color c = Color.Lerp(bodyColor, Color.Lerp(bodyColor, Color.white, 0.3f), bellyBlend);
                    pixels[y * width + x] = c;
                }
                else
                {
                    pixels[y * width + x] = Color.clear;
                }

                // Eye
                float eyeX = width * 0.25f;
                float eyeY = height * 0.6f;
                if (Vector2.Distance(new Vector2(x, y), new Vector2(eyeX, eyeY)) < height * 0.09f)
                    pixels[y * width + x] = Color.black;
                // Eye highlight
                if (Vector2.Distance(new Vector2(x, y), new Vector2(eyeX - 1, eyeY + 1)) < height * 0.04f)
                    pixels[y * width + x] = Color.white;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100);
    }

    public static Sprite CreateWaveStrip(int width, int height, Color color, float phase)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Repeat;
        var pixels = new Color[width * height];

        for (int x = 0; x < width; x++)
        {
            float wave = Mathf.Sin((float)x / width * Mathf.PI * 4f + phase) * 0.3f + 0.5f;
            int waveY = Mathf.RoundToInt(wave * height);

            for (int y = 0; y < height; y++)
            {
                if (y < waveY)
                    pixels[y * width + x] = color;
                else if (y < waveY + 2)
                    pixels[y * width + x] = new Color(1, 1, 1, 0.5f);
                else
                    pixels[y * width + x] = Color.clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 1f), 100);
    }

    public static Sprite CreateBobber(int size, Color topColor, Color bottomColor)
    {
        var tex = new Texture2D(size, size * 2, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[size * size * 2];
        int h = size * 2;
        float cx = size / 2f;
        float cy = h / 2f;
        float r = size * 0.4f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - cx) / r;
                float dy = (y - cy) / (r * 1.5f);
                if (dx * dx + dy * dy <= 1f)
                {
                    Color c = y > cy ? topColor : bottomColor;
                    pixels[y * size + x] = c;
                }
                else
                {
                    pixels[y * size + x] = Color.clear;
                }

                // Stick on top
                if (x >= size / 2 - 1 && x <= size / 2 + 1 && y > cy + r * 1.3f && y < h - 2)
                    pixels[y * size + x] = new Color(0.4f, 0.3f, 0.2f);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, h), new Vector2(0.5f, 0.5f), 100);
    }

    public static Sprite CreateCloud(int width, int height)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[width * height];
        Color white = new Color(1, 1, 1, 0.8f);

        // 3 overlapping circles
        Vector2[] centers = {
            new Vector2(width * 0.3f, height * 0.4f),
            new Vector2(width * 0.5f, height * 0.55f),
            new Vector2(width * 0.7f, height * 0.4f)
        };
        float[] radii = { height * 0.38f, height * 0.45f, height * 0.35f };

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool inside = false;
                for (int i = 0; i < 3; i++)
                {
                    if (Vector2.Distance(new Vector2(x, y), centers[i]) < radii[i])
                    {
                        inside = true;
                        break;
                    }
                }
                pixels[y * width + x] = inside ? white : Color.clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100);
    }

    public static GameObject CreateSpriteObject(string name, Sprite sprite, Vector3 position, Transform parent = null, int sortingOrder = 0)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent);
        go.transform.localPosition = position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        return go;
    }
}
