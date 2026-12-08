using UnityEngine;

public enum HudMessageKind
{
    [InspectorName("Bildirim (kısa yazı)")] Toast,
    [InspectorName("Altyazı (konuşan + yazı)")] Subtitle,
    [InspectorName("Hedef yazısı")] Objective
}

/// <summary>
/// Shows a HUD message without code: hook Show() to any event (trigger, button, door, signal).
/// Toast for short notes, subtitle for radio lines and dialogue, objective for the goal line.
/// Several lines play one after another (dialogue).
/// </summary>
[AddComponentMenu("Hadebameyi/Arayüz/HUD Mesajı")]
public sealed class HudMessage : MonoBehaviour
{
    public HudMessageKind kind = HudMessageKind.Toast;
    [Tooltip("Altyazıda konuşanın adı (\"Telsiz\", \"Komutan\").")] public string speaker = "Telsiz";
    [TextArea(1, 3), Tooltip("Gösterilecek satırlar; birden çoksa sırayla.")] public string[] lines = { "Mesaj" };
    [Min(0.5f), Tooltip("Satır başına süre (sn).")] public float seconds = 3f;
    [Tooltip("İsteğe bağlı ses (telsiz cızırtısı).")] public SoundCue sound;
    [Tooltip("Yalnız ilk seferde gösterilsin.")] public bool once;

    private bool shown;

    public void Show()
    {
        if (once && shown) return;
        shown = true;
        StopAllCoroutines();
        StartCoroutine(Play());
    }

    private System.Collections.IEnumerator Play()
    {
        foreach (string line in lines)
        {
            if (string.IsNullOrEmpty(line)) continue;
            AudioService.Play2D(sound);
            switch (kind)
            {
                case HudMessageKind.Subtitle: HudController.ShowSubtitle(speaker, line, seconds); break;
                case HudMessageKind.Objective: HudController.SetObjective(line); break;
                default: HudController.Toast(line, seconds); break;
            }
            yield return new WaitForSeconds(seconds);
        }
    }
}
