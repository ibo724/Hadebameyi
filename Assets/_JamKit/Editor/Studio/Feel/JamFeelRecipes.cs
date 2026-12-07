using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Curated game-feel ("juice") presets for JamKit's Feedback component plus curve sampling helpers
/// for the Ease library visualizer.
/// </summary>
public static class JamFeelRecipes
{
    public enum PresetKind
    {
        [InspectorName("Patlama / Ağır Darbe")] HeavyExplosion,
        [InspectorName("Hasar Alma Tepkisi")] PlayerHit,
        [InspectorName("Kapı / Şalter Mekanik Tıkı")] MechanicalClick,
        [InspectorName("Eşya Toplama Parıltısı")] PickupSparkle,
        [InspectorName("Korku / Ani Şok")] JumpScare,
        [InspectorName("Görev Tamamlanma Kutlaması")] VictoryConfetti,
    }

    public sealed class EaseCurveInfo
    {
        public string Name;
        public string BestFor;
        public string CodeSnippet;
        public Func<float, float> Evaluate;
    }

    public static readonly EaseCurveInfo[] Curves =
    {
        new EaseCurveInfo { Name = "Ease.Linear", BestFor = "Sabit hız (sayaç, dönen pervane, sabit tarama)", CodeSnippet = "Ease.Tween(0.4f, t => ..., Ease.Linear)", Evaluate = Ease.Linear },
        new EaseCurveInfo { Name = "Ease.OutCubic", BestFor = "Hızlı başla yumuşak dur (kapı, UI giriş, kamera geçişi)", CodeSnippet = "Ease.Tween(0.35f, t => ..., Ease.OutCubic)", Evaluate = Ease.OutCubic },
        new EaseCurveInfo { Name = "Ease.InOutSine", BestFor = "Doğal salınım (asansör, nefes alan ışık, yumuşak döngü)", CodeSnippet = "Ease.Tween(0.6f, t => ..., Ease.InOutSine)", Evaluate = Ease.InOutSine },
        new EaseCurveInfo { Name = "Ease.OutBack", BestFor = "Hafif taşmalı yaylanma (toplanabilir pop-up, bildirim kartı)", CodeSnippet = "Ease.Tween(0.3f, t => ..., Ease.OutBack)", Evaluate = Ease.OutBack },
        new EaseCurveInfo { Name = "Ease.OutElastic", BestFor = "Elastik vurgu (ödül, düğme basışı, abartılı tepki)", CodeSnippet = "Ease.Tween(0.5f, t => ..., Ease.OutElastic)", Evaluate = Ease.OutElastic },
    };

    public static string DescriptionOf(PresetKind kind)
    {
        switch (kind)
        {
            case PresetKind.HeavyExplosion: return "Güçlü sarsıntı (0,75), 0,06 sn hit-stop, sıcak flaş, Patlama efekti ve patlama sesi.";
            case PresetKind.PlayerHit: return "Orta sarsıntı (0,35), tehlike kırmızısı flaş, -6° FOV vuruşu ve hasar sesi.";
            case PresetKind.MechanicalClick: return "Hafif sarsıntı (0,08), %12 ölçek vuruşu ve mekanik tık sesi (kapı/şalter/düğme).";
            case PresetKind.PickupSparkle: return "%25 ölçek vuruşu, Toplama Parıltısı efekti ve toplama sesi.";
            case PresetKind.JumpScare: return "Sert sarsıntı (0,85), ani +12° FOV sıçraması, koyu flaş ve elektrik/siren sesi.";
            case PresetKind.VictoryConfetti: return "Konfeti efekti, parlak vurgu flaşı ve görev tamamlanma sesi.";
            default: return "";
        }
    }

    public static void ApplyPreset(Feedback fb, PresetKind kind)
    {
        if (fb == null) return;
        Undo.RecordObject(fb, "His ön ayarı uygula");

        Palette p = Palette.Active;
        Color accent = p != null ? p.uiAccent : new Color(1f, 0.72f, 0.3f, 1f);
        Color danger = p != null ? p.uiDanger : new Color(0.9f, 0.25f, 0.2f, 1f);

        // Reset all fields first so switching presets is clean.
        fb.shake = 0f;
        fb.fovKick = 0f;
        fb.fovKickDuration = 0.25f;
        fb.hitStop = 0f;
        fb.flashColor = new Color(1f, 1f, 1f, 0f);
        fb.flashDuration = 0.2f;
        fb.punchScale = 0f;
        fb.punchDuration = 0.18f;
        fb.sound = null;
        fb.vfx = VfxKind.None;

        switch (kind)
        {
            case PresetKind.HeavyExplosion:
                fb.shake = 0.75f;
                fb.fovKick = 8f;
                fb.fovKickDuration = 0.3f;
                fb.hitStop = 0.06f;
                fb.flashColor = new Color(accent.r, accent.g, accent.b, 0.35f);
                fb.flashDuration = 0.25f;
                fb.vfx = VfxKind.Explosion;
                fb.sound = JamKitAudioSetup.Cue("Patlama");
                break;

            case PresetKind.PlayerHit:
                fb.shake = 0.35f;
                fb.fovKick = -6f;
                fb.fovKickDuration = 0.2f;
                fb.hitStop = 0.03f;
                fb.flashColor = new Color(danger.r, danger.g, danger.b, 0.4f);
                fb.flashDuration = 0.22f;
                fb.vfx = VfxKind.Splash;
                fb.sound = JamKitAudioSetup.Cue("Oyuncu_Hasar");
                break;

            case PresetKind.MechanicalClick:
                fb.shake = 0.08f;
                fb.punchScale = 0.12f;
                fb.punchDuration = 0.14f;
                fb.vfx = VfxKind.Sparks;
                fb.sound = JamKitAudioSetup.Cue("Silah_Hazir");
                break;

            case PresetKind.PickupSparkle:
                fb.punchScale = 0.25f;
                fb.punchDuration = 0.22f;
                fb.flashColor = new Color(accent.r, accent.g, accent.b, 0.16f);
                fb.flashDuration = 0.16f;
                fb.vfx = VfxKind.PickupBurst;
                fb.sound = JamKitAudioSetup.Cue("Toplama");
                break;

            case PresetKind.JumpScare:
                fb.shake = 0.85f;
                fb.fovKick = 12f;
                fb.fovKickDuration = 0.35f;
                fb.hitStop = 0.05f;
                fb.flashColor = new Color(danger.r, danger.g, danger.b, 0.5f);
                fb.flashDuration = 0.3f;
                fb.vfx = VfxKind.Sparks;
                fb.sound = JamKitAudioSetup.Cue("Elektrik") ?? JamKitAudioSetup.Cue("Siren");
                break;

            case PresetKind.VictoryConfetti:
                fb.shake = 0.15f;
                fb.flashColor = new Color(accent.r, accent.g, accent.b, 0.25f);
                fb.flashDuration = 0.35f;
                fb.vfx = VfxKind.Confetti;
                fb.sound = JamKitAudioSetup.Cue("Gorev_Tamam") ?? JamKitAudioSetup.Cue("Kazanma");
                break;
        }
        EditorUtility.SetDirty(fb);
    }

    public static float[] SampleCurve(Func<float, float> fn, int steps)
    {
        int n = Mathf.Max(2, steps);
        var values = new float[n];
        for (int i = 0; i < n; i++)
            values[i] = fn((float)i / (n - 1));
        return values;
    }
}
