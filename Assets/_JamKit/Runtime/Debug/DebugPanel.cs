#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Developer cheats (F1) and a status overlay (F3). Exists only in the editor and in development
/// builds. Keys are read directly from the keyboard so they work even while gameplay is locked.
/// </summary>
public sealed class DebugPanel : MonoBehaviour
{
    private static DebugPanel instance;
    private bool panelOpen, overlay, noclip, god;
    private float timeScale = 1f;
    private readonly object timeOwner = new object();
    private float fps, fpsTimer;
    private int frames;
    private Vector2 scroll;
    private GUIStyle box, label, button;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("[DebugPanel]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DebugPanel>();
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.f1Key.wasPressedThisFrame) SetPanel(!panelOpen);
            if (kb.f3Key.wasPressedThisFrame) overlay = !overlay;
        }
        frames++;
        fpsTimer += Time.unscaledDeltaTime;
        if (fpsTimer >= 0.5f)
        {
            fps = frames / fpsTimer;
            frames = 0;
            fpsTimer = 0f;
        }
        if (noclip) Fly();
    }

    /// <summary>Writes invincibility only when the toggle changes, so other systems (cutscenes) keep control otherwise.</summary>
    private void SetGod(bool value)
    {
        if (value == god) return;
        god = value;
        PlayerMotor player = PlayerMotor.Current;
        if (player != null && player.GetComponent<Health>() is Health h) h.Invincible = value;
    }

    private void SetPanel(bool open)
    {
        panelOpen = open;
        if (open)
        {
            GameInput.PushLock(this);
            GameInput.SetCursorLocked(false);
        }
        else
        {
            GameInput.PopLock(this);
            if (GameLoop.Current != null && GameLoop.Current.IsRunning) GameInput.SetCursorLocked(true);
        }
    }

    private void Fly()
    {
        PlayerMotor player = PlayerMotor.Current;
        Keyboard kb = Keyboard.current;
        if (player == null || kb == null) return;
        Transform view = player.ViewCamera != null ? player.ViewCamera.transform : player.transform;
        Vector3 move = Vector3.zero;
        if (kb.wKey.isPressed) move += view.forward;
        if (kb.sKey.isPressed) move -= view.forward;
        if (kb.dKey.isPressed) move += view.right;
        if (kb.aKey.isPressed) move -= view.right;
        if (kb.spaceKey.isPressed) move += Vector3.up;
        if (kb.leftCtrlKey.isPressed) move -= Vector3.up;
        float speed = kb.leftShiftKey.isPressed ? 20f : 8f;
        player.transform.position += move.normalized * (speed * Time.unscaledDeltaTime);
        Vector2 look = GameInput.ComputeLook(Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero,
            false, 0f, GameInput.MouseSensitivity, 0f, GameInput.InvertY);
        if (!panelOpen)
        {
            player.transform.Rotate(0f, look.x, 0f, Space.World);
            player.SetPitch(player.Pitch - look.y);
        }
    }

    private void SetNoclip(bool value)
    {
        noclip = value;
        PlayerMotor player = PlayerMotor.Current;
        if (player == null) return;
        player.ExternalControl = value;
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = !value;
        if (!value) player.Teleport(player.transform.position, player.transform.eulerAngles.y);
    }

    private void OnGUI()
    {
        if (!panelOpen && !overlay) return;
        if (box == null)
        {
            box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14, padding = new RectOffset(10, 10, 8, 8) };
            label = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            button = new GUIStyle(GUI.skin.button) { fontSize = 14 };
        }
        if (overlay) DrawOverlay();
        if (panelOpen) DrawPanel();
    }

    private void DrawOverlay()
    {
        PlayerMotor p = PlayerMotor.Current;
        GameLoop loop = GameLoop.Current;
        var lines = new List<string>
        {
            $"FPS {fps:0}   timeScale {Time.timeScale:0.##}",
            $"Durum: {(loop != null ? loop.State.ToString() : "-")}   Süre {(loop != null ? loop.RunTime : 0f):0.0}",
        };
        if (p != null)
        {
            lines.Add($"Konum {p.transform.position:F1}   Hız {p.HorizontalSpeed:0.0}");
            lines.Add($"Yerde {p.Grounded}   Çömelik {p.IsCrouching}   Koşu {p.IsSprinting}");
            if (p.GetComponent<Health>() is Health h) lines.Add($"Can {h.Current:0}/{h.maximum:0}{(god ? "  (ölümsüz)" : "")}");
        }
        var objectives = FindFirstObjectByType<ObjectiveSequence>();
        if (objectives != null && objectives.Current != null) lines.Add($"Hedef {objectives.CurrentIndex + 1}: {objectives.Current.text}");
        GUI.Box(new Rect(Screen.width - 430, 10, 420, 22 * lines.Count + 16), string.Join("\n", lines), box);
    }

    private void DrawPanel()
    {
        GUILayout.BeginArea(new Rect(10, 10, 300, Screen.height - 20), GUI.skin.box);
        GUILayout.Label("HİLE PANELİ (F1 kapat · F3 durum)", label);
        scroll = GUILayout.BeginScrollView(scroll);
        SetGod(GUILayout.Toggle(god, " Ölümsüzlük", button));
        bool fly = GUILayout.Toggle(noclip, " Uçma / duvardan geçme (noclip)", button);
        if (fly != noclip) SetNoclip(fly);
        GUILayout.Label($"Zaman ölçeği: {timeScale:0.##}", label);
        GUILayout.BeginHorizontal();
        foreach (float s in new[] { 0.25f, 0.5f, 1f, 2f })
            if (GUILayout.Button(s.ToString("0.##"), button))
            {
                timeScale = s;
                if (Mathf.Approximately(s, 1f)) GameTime.ClearFactor(timeOwner);
                else GameTime.SetFactor(timeOwner, s);
            }
        GUILayout.EndHorizontal();

        PlayerMotor player = PlayerMotor.Current;
        if (player != null)
        {
            if (GUILayout.Button("Canı doldur", button)) player.GetComponent<Health>()?.Restore();
            if (GUILayout.Button("Doğma noktasına ışınlan", button)) player.ResetToSpawn();
            if (GUILayout.Button("Baktığım yere ışınlan", button) && player.ViewCamera != null
                && Physics.Raycast(player.ViewCamera.transform.position, player.ViewCamera.transform.forward, out RaycastHit hit, 200f, GameLayers.ShotMask, QueryTriggerInteraction.Ignore))
                player.Teleport(hit.point + hit.normal * 0.3f, player.transform.eulerAngles.y);
        }
        if (GUILayout.Button("Bütün düşmanları öldür", button)) KillEnemies();
        var objectives = FindFirstObjectByType<ObjectiveSequence>();
        if (objectives != null && GUILayout.Button("Hedefi atla", button)) objectives.CompleteCurrent();
        GameLoop loop = GameLoop.Current;
        if (loop != null)
        {
            if (GUILayout.Button("Kazan", button)) loop.Win("Hile paneli");
            if (GUILayout.Button("Kaybet", button)) loop.Lose("Hile paneli");
            if (GUILayout.Button("Sahneyi yeniden başlat", button)) { SetPanel(false); loop.Restart(); }
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private static void KillEnemies()
    {
        foreach (Health h in FindObjectsByType<Health>(FindObjectsSortMode.None))
            if (h.Alive && (h.gameObject.layer == GameLayers.Enemy || h.transform.root.gameObject.layer == GameLayers.Enemy))
                h.Kill();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
#endif
