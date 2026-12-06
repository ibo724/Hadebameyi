using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Pure C# pixel processor for jam art consistency (A9): downscales, makes seamless tiles,
/// quantizes AI/raw textures into the active Palette with optional 4x4 Bayer ordered dithering,
/// and saves clean T_*.png assets with matching TextureImporter settings.
/// </summary>
public static class JamTextureProcessor
{
    public struct Options
    {
        public int TargetSize; // 0 = keep original, else power-of-two cap (64..1024)
        public bool PointDownscale;
        public bool QuantizeToPalette;
        public bool IncludePaletteShades;
        public float DitherStrength; // 0..1
        public bool MakeSeamless;
        public float SeamlessBlendWidth; // 0.05..0.45
        public bool PointFilterImport;

        public static Options DefaultStylized => new Options
        {
            TargetSize = 256,
            PointDownscale = false,
            QuantizeToPalette = true,
            IncludePaletteShades = true,
            DitherStrength = 0.25f,
            MakeSeamless = true,
            SeamlessBlendWidth = 0.2f,
            PointFilterImport = true,
        };
    }

    public sealed class ImageBuffer
    {
        public int Width;
        public int Height;
        public Color32[] Pixels;
    }

    private static readonly float[,] Bayer4x4 =
    {
        {  0f / 16f,  8f / 16f,  2f / 16f, 10f / 16f },
        { 12f / 16f,  4f / 16f, 14f / 16f,  6f / 16f },
        {  3f / 16f, 11f / 16f,  1f / 16f,  9f / 16f },
        { 15f / 16f,  7f / 16f, 13f / 16f,  5f / 16f },
    };

    /// <summary>Extracts base and optional shade colors from a Palette for quantization.</summary>
    public static Color[] CollectPaletteColors(Palette palette, bool includeShades)
    {
        if (palette == null || palette.entries == null || palette.entries.Length == 0)
            return Array.Empty<Color>();
        int mult = includeShades ? 2 : 1;
        var list = new Color[palette.entries.Length * mult];
        int k = 0;
        foreach (Palette.Entry e in palette.entries)
        {
            list[k++] = e.color;
            if (includeShades) list[k++] = Palette.ShadeOf(e);
        }
        return list;
    }

    /// <summary>Runs resize -> seamless tile blend -> palette quantization + Bayer dithering.</summary>
    public static ImageBuffer Process(Color32[] source, int width, int height, Color[] paletteColors, Options opt)
    {
        if (source == null || width <= 0 || height <= 0)
            throw new ArgumentException("Invalid source image buffer.");

        ImageBuffer buf = new ImageBuffer
        {
            Width = width,
            Height = height,
            Pixels = (Color32[])source.Clone(),
        };

        if (opt.TargetSize > 0 && (width != opt.TargetSize || height != opt.TargetSize))
        {
            int dstW = opt.TargetSize;
            int dstH = Mathf.Max(1, Mathf.RoundToInt((float)height * dstW / width));
            if (width < height)
            {
                dstH = opt.TargetSize;
                dstW = Mathf.Max(1, Mathf.RoundToInt((float)width * dstH / height));
            }
            buf = Resize(buf, dstW, dstH, opt.PointDownscale);
        }

        if (opt.MakeSeamless)
            buf = MakeSeamlessTile(buf, Mathf.Clamp(opt.SeamlessBlendWidth, 0.05f, 0.45f));

        if (opt.QuantizeToPalette && paletteColors != null && paletteColors.Length > 0)
            buf = Quantize(buf, paletteColors, Mathf.Clamp01(opt.DitherStrength));

        return buf;
    }

    public static ImageBuffer Resize(ImageBuffer src, int dstW, int dstH, bool point)
    {
        var dst = new Color32[dstW * dstH];
        for (int y = 0; y < dstH; y++)
        {
            float v = dstH > 1 ? (float)y / (dstH - 1) * (src.Height - 1) : 0f;
            for (int x = 0; x < dstW; x++)
            {
                float u = dstW > 1 ? (float)x / (dstW - 1) * (src.Width - 1) : 0f;
                if (point)
                {
                    int sx = Mathf.Clamp(Mathf.RoundToInt(u), 0, src.Width - 1);
                    int sy = Mathf.Clamp(Mathf.RoundToInt(v), 0, src.Height - 1);
                    dst[y * dstW + x] = src.Pixels[sy * src.Width + sx];
                }
                else
                {
                    int x0 = Mathf.Clamp((int)u, 0, src.Width - 1);
                    int y0 = Mathf.Clamp((int)v, 0, src.Height - 1);
                    int x1 = Mathf.Min(x0 + 1, src.Width - 1);
                    int y1 = Mathf.Min(y0 + 1, src.Height - 1);
                    float fx = u - x0;
                    float fy = v - y0;
                    Color c00 = src.Pixels[y0 * src.Width + x0];
                    Color c10 = src.Pixels[y0 * src.Width + x1];
                    Color c01 = src.Pixels[y1 * src.Width + x0];
                    Color c11 = src.Pixels[y1 * src.Width + x1];
                    Color c0 = Color.Lerp(c00, c10, fx);
                    Color c1 = Color.Lerp(c01, c11, fx);
                    dst[y * dstW + x] = (Color32)Color.Lerp(c0, c1, fy);
                }
            }
        }
        return new ImageBuffer { Width = dstW, Height = dstH, Pixels = dst };
    }

    /// <summary>
    /// Makes a texture tileable by blending the image with a half-offset wrapped copy using a
    /// smooth cosine weight that equals 1 at edges and 0 at the centre.
    /// </summary>
    public static ImageBuffer MakeSeamlessTile(ImageBuffer src, float blendWidth)
    {
        int w = src.Width;
        int h = src.Height;
        var dst = new Color32[w * h];
        int halfW = w / 2;
        int halfH = h / 2;

        for (int y = 0; y < h; y++)
        {
            float dy = Mathf.Min((float)y / h, (float)(h - 1 - y) / h);
            float wy = dy >= blendWidth ? 0f : 0.5f * (1f + Mathf.Cos(Mathf.PI * dy / blendWidth));
            int sy = (y + halfH) % h;
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Min((float)x / w, (float)(w - 1 - x) / w);
                float wx = dx >= blendWidth ? 0f : 0.5f * (1f + Mathf.Cos(Mathf.PI * dx / blendWidth));
                float weight = Mathf.Clamp01(Mathf.Max(wx, wy));
                int sx = (x + halfW) % w;
                Color a = src.Pixels[y * w + x];
                Color b = src.Pixels[sy * w + sx];
                dst[y * w + x] = (Color32)Color.Lerp(a, b, weight * 0.5f);
            }
        }
        return new ImageBuffer { Width = w, Height = h, Pixels = dst };
    }

    /// <summary>Maps each pixel to the nearest perceptual palette color with optional 4x4 Bayer dithering.</summary>
    public static ImageBuffer Quantize(ImageBuffer src, Color[] palette, float ditherStrength)
    {
        int w = src.Width;
        int h = src.Height;
        var dst = new Color32[w * h];
        float spread = ditherStrength * 0.22f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color32 p = src.Pixels[y * w + x];
                float bayer = (Bayer4x4[y & 3, x & 3] - 0.5f) * spread;
                float r = Mathf.Clamp01(p.r / 255f + bayer);
                float g = Mathf.Clamp01(p.g / 255f + bayer);
                float b = Mathf.Clamp01(p.b / 255f + bayer);

                Color best = NearestColor(r, g, b, palette);
                Color32 outPx = best;
                outPx.a = p.a;
                dst[y * w + x] = outPx;
            }
        }
        return new ImageBuffer { Width = w, Height = h, Pixels = dst };
    }

    public static Color NearestColor(float r, float g, float b, Color[] palette)
    {
        Color best = palette[0];
        float bestDist = float.MaxValue;
        for (int i = 0; i < palette.Length; i++)
        {
            Color c = palette[i];
            // Perceptual redmean weighted Euclidean distance in sRGB.
            float rm = 0.5f * (r + c.r);
            float dr = r - c.r;
            float dg = g - c.g;
            float db = b - c.b;
            float d = (2f + rm) * dr * dr + 4f * dg * dg + (3f - rm) * db * db;
            if (d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }
        return best;
    }

    /// <summary>Reads any Unity Texture2D (even non-readable or compressed) into CPU Color32 pixels.</summary>
    public static ImageBuffer ReadTexture(Texture2D tex)
    {
        if (tex == null) return null;
        int w = tex.width;
        int h = tex.height;
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture prev = RenderTexture.active;
        try
        {
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var readable = new Texture2D(w, h, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            readable.Apply();
            Color32[] pixels = readable.GetPixels32();
            UnityEngine.Object.DestroyImmediate(readable);
            return new ImageBuffer { Width = w, Height = h, Pixels = pixels };
        }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    public static Texture2D BufferToTexture(ImageBuffer buf, bool pointFilter)
    {
        var tex = new Texture2D(buf.Width, buf.Height, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = pointFilter ? FilterMode.Point : FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Repeat,
        };
        tex.SetPixels32(buf.Pixels);
        tex.Apply();
        return tex;
    }

    /// <summary>Writes processed image to PNG under Assets/_Game/Art/Textures and configures TextureImporter.</summary>
    public static Texture2D SavePng(ImageBuffer buf, string assetPath, Options opt)
    {
        string folder = Path.GetDirectoryName(assetPath).Replace('\\', '/');
        JamKitEditorUtil.EnsureFolder(folder);
        var tex = new Texture2D(buf.Width, buf.Height, TextureFormat.RGBA32, false);
        try
        {
            tex.SetPixels32(buf.Pixels);
            tex.Apply();
            string full = Path.Combine(JamStudioStyle.ProjectRoot, assetPath);
            File.WriteAllBytes(full, tex.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tex);
        }

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.filterMode = opt.PointFilterImport ? FilterMode.Point : FilterMode.Bilinear;
            importer.wrapMode = opt.MakeSeamless ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = opt.TargetSize > 0 ? Mathf.NextPowerOfTwo(opt.TargetSize) : 1024;
            importer.textureCompression = opt.PointFilterImport ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }
}
