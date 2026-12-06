using NUnit.Framework;
using UnityEngine;

public sealed class JamTextureProcessorTests
{
    [Test]
    public void Quantize_ZeroDither_MapsEveryPixelToExactPaletteColor()
    {
        Color[] palette = { new Color(1f, 0f, 0f, 1f), new Color(0f, 0f, 1f, 1f) };
        var src = new Color32[4];
        src[0] = new Color32(230, 40, 20, 255);  // near red
        src[1] = new Color32(30, 20, 220, 255);  // near blue
        src[2] = new Color32(180, 50, 50, 128);  // near red, half alpha preserved
        src[3] = new Color32(10, 60, 200, 255);  // near blue

        var opt = new JamTextureProcessor.Options
        {
            TargetSize = 0,
            QuantizeToPalette = true,
            DitherStrength = 0f,
            MakeSeamless = false,
        };

        JamTextureProcessor.ImageBuffer result = JamTextureProcessor.Process(src, 2, 2, palette, opt);
        Assert.AreEqual(new Color32(255, 0, 0, 255), result.Pixels[0]);
        Assert.AreEqual(new Color32(0, 0, 255, 255), result.Pixels[1]);
        Assert.AreEqual(new Color32(255, 0, 0, 128), result.Pixels[2]);
        Assert.AreEqual(new Color32(0, 0, 255, 255), result.Pixels[3]);
    }

    [Test]
    public void Process_ResizesAndMakesSeamlessTileWithoutErrors()
    {
        int w = 32, h = 32;
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = new Color32((byte)(x * 8), (byte)(y * 8), 100, 255);

        var opt = new JamTextureProcessor.Options
        {
            TargetSize = 16,
            PointDownscale = false,
            QuantizeToPalette = false,
            MakeSeamless = true,
            SeamlessBlendWidth = 0.25f,
        };

        JamTextureProcessor.ImageBuffer result = JamTextureProcessor.Process(pixels, w, h, null, opt);
        Assert.AreEqual(16, result.Width);
        Assert.AreEqual(16, result.Height);
        // Opposite border pixels become closer in luminance after half-shift seamless blending
        int diffBefore = Mathf.Abs(pixels[0].r - pixels[w - 1].r);
        int diffAfter = Mathf.Abs(result.Pixels[0].r - result.Pixels[result.Width - 1].r);
        Assert.Less(diffAfter, diffBefore);
    }

    [Test]
    public void GreyboxArtMap_InfersExpectedPaletteRoles()
    {
        Assert.AreEqual("Zemin", JamGreyboxArtMap.InferPaletteRole("M_LVL_Zemin_Beton", "ZMN_8x8"));
        Assert.AreEqual("Siper", JamGreyboxArtMap.InferPaletteRole("M_LVL_Siper", "SPR_Alcak"));
        Assert.AreEqual("Metal", JamGreyboxArtMap.InferPaletteRole("M_LVL_Metal", "KPI_Kapi"));
        Assert.AreEqual("Tehlike", JamGreyboxArtMap.InferPaletteRole("Default-Material", "VRL_Varil_Patlayici"));
        Assert.AreEqual("Duvar", JamGreyboxArtMap.InferPaletteRole("BilinmeyenMat", "Kutu"));
    }
}
