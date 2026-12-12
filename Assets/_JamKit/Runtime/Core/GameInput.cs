using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The only place gameplay code reads input from. Wraps the project-wide actions
/// (Assets/_JamKit/Settings/JamKit_Input.inputactions) and adds look sensitivity,
/// invert-Y and a lock stack for menus and cutscenes.
/// </summary>
public static class GameInput
{
    /// <summary>Mouse look in degrees per pixel of mouse movement.</summary>
    public static float MouseSensitivity = 0.1f;
    /// <summary>Gamepad look in degrees per second at full stick.</summary>
    public static float GamepadLookSpeed = 180f;
    public static bool InvertY;

    private static readonly List<object> locks = new List<object>();
    private static InputActionAsset asset;
    private static InputAction move, look, jump, sprint, crouch, interact, attack, aim, reload, melee, use,
        flashlight, next, previous, pause, scroll, leanLeft, leanRight, heal, reflex;
    private static readonly InputAction[] slots = new InputAction[4];

    /// <summary>False while any owner holds a lock: gameplay queries then read as idle.</summary>
    public static bool GameplayEnabled => locks.Count == 0;

    public static Vector2 Move => Gameplay ? move.ReadValue<Vector2>() : Vector2.zero;

    /// <summary>Look change for this frame in degrees (x = yaw, y = pitch, positive = up).</summary>
    public static Vector2 LookDelta
    {
        get
        {
            if (!Gameplay) return Vector2.zero;
            bool gamepad = look.activeControl != null && look.activeControl.device is Gamepad;
            return ComputeLook(look.ReadValue<Vector2>(), gamepad, Time.unscaledDeltaTime,
                MouseSensitivity, GamepadLookSpeed, InvertY);
        }
    }

    public static bool JumpPressed => Gameplay && jump.WasPressedThisFrame();
    public static bool JumpHeld => Gameplay && jump.IsPressed();
    public static bool SprintHeld => Gameplay && sprint.IsPressed();
    public static bool CrouchHeld => Gameplay && crouch.IsPressed();
    public static bool CrouchPressed => Gameplay && crouch.WasPressedThisFrame();
    public static bool InteractPressed => Gameplay && interact.WasPressedThisFrame();
    public static bool InteractHeld => Gameplay && interact.IsPressed();
    public static bool AttackPressed => Gameplay && attack.WasPressedThisFrame();
    public static bool AttackHeld => Gameplay && attack.IsPressed();
    public static bool AimHeld => Gameplay && aim.IsPressed();
    public static bool ReloadPressed => Gameplay && reload.WasPressedThisFrame();
    public static bool MeleePressed => Gameplay && melee.WasPressedThisFrame();
    public static bool MeleeHeld => Gameplay && melee.IsPressed();
    public static bool MeleeReleased => Gameplay && melee.WasReleasedThisFrame();
    public static bool UsePressed => Gameplay && use.WasPressedThisFrame();
    public static bool FlashlightPressed => Gameplay && flashlight.WasPressedThisFrame();
    /// <summary>Use a carried medkit (5).</summary>
    public static bool HealPressed => Gameplay && heal != null && heal.WasPressedThisFrame();
    /// <summary>Start or stop reflex time (X).</summary>
    public static bool ReflexPressed => Gameplay && reflex != null && reflex.WasPressedThisFrame();
    /// <summary>-1 lean left, +1 lean right, 0 upright (both held cancel out).</summary>
    public static float Lean => !Gameplay ? 0f : (leanRight != null && leanRight.IsPressed() ? 1f : 0f) - (leanLeft != null && leanLeft.IsPressed() ? 1f : 0f);
    public static bool NextPressed => Gameplay && next.WasPressedThisFrame();
    public static bool PreviousPressed => Gameplay && previous.WasPressedThisFrame();
    public static float Scroll => Gameplay ? scroll.ReadValue<float>() : 0f;

    /// <summary>Pause works even while gameplay is locked, so menus can close themselves.</summary>
    public static bool PausePressed => Ready && pause.WasPressedThisFrame();

    /// <summary>Index (0-3) of the slot key pressed this frame, or -1.</summary>
    public static int SlotPressed
    {
        get
        {
            if (!Gameplay) return -1;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] != null && slots[i].WasPressedThisFrame()) return i;
            return -1;
        }
    }

    public static void PushLock(object owner)
    {
        if (owner != null && !locks.Contains(owner)) locks.Add(owner);
    }

    public static void PopLock(object owner) => locks.Remove(owner);

    public static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    /// <summary>Pure look math: mouse delta is already per frame, stick input is scaled by time.</summary>
    public static Vector2 ComputeLook(Vector2 raw, bool gamepad, float deltaTime, float mouseSensitivity,
        float gamepadSpeed, bool invertY)
    {
        Vector2 degrees = gamepad ? raw * (gamepadSpeed * deltaTime) : raw * mouseSensitivity;
        if (invertY) degrees.y = -degrees.y;
        if (float.IsNaN(degrees.x) || float.IsNaN(degrees.y)) return Vector2.zero;
        return degrees;
    }

    private static bool Gameplay => Ready && locks.Count == 0;

    private static bool Ready
    {
        get
        {
            if (asset != null && asset == InputSystem.actions) return true;
            Bind(InputSystem.actions);
            return asset != null;
        }
    }

    private static void Bind(InputActionAsset actions)
    {
        asset = null;
        if (actions == null) return;
        InputActionMap map = actions.FindActionMap("Player");
        if (map == null)
        {
            Debug.LogError("GameInput: proje genelindeki eylem dosyasında 'Player' haritası yok.");
            return;
        }
        move = map.FindAction("Move"); look = map.FindAction("Look"); jump = map.FindAction("Jump");
        sprint = map.FindAction("Sprint"); crouch = map.FindAction("Crouch"); interact = map.FindAction("Interact");
        attack = map.FindAction("Attack"); aim = map.FindAction("Aim"); reload = map.FindAction("Reload");
        melee = map.FindAction("Melee"); use = map.FindAction("Use"); flashlight = map.FindAction("Flashlight");
        next = map.FindAction("Next"); previous = map.FindAction("Previous"); pause = map.FindAction("Pause");
        scroll = map.FindAction("Scroll");
        leanLeft = map.FindAction("LeanLeft"); leanRight = map.FindAction("LeanRight"); heal = map.FindAction("Heal"); reflex = map.FindAction("Reflex");
        for (int i = 0; i < slots.Length; i++) slots[i] = map.FindAction("Slot" + (i + 1));
        if (move == null || look == null || jump == null || interact == null || pause == null)
        {
            Debug.LogError("GameInput: 'Player' haritasında temel eylemler eksik (Move, Look, Jump, Interact, Pause).");
            return;
        }
        map.Enable();
        actions.FindActionMap("UI")?.Enable();
        asset = actions;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        locks.Clear();
        asset = null;
    }
}
