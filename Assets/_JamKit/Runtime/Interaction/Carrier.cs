using UnityEngine;

/// <summary>
/// The player's hands for Carryable objects. Holds the object in front of the camera with physics
/// (walls stop it; pulled too far, it drops), E drops it or places it into a nearby Socket, left
/// click throws it. Weapons are lowered while carrying. Also shoves physics objects the player
/// walks into: light ones at walking speed, heavy ones slowly.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMotor))]
[AddComponentMenu("Hadebameyi/Etkileşim/Taşıyıcı (oyuncu)")]
public sealed class Carrier : MonoBehaviour
{
    [Min(1f), Tooltip("Bundan ağır nesneler taşınamaz (kg).")] public float maxMass = 40f;
    [Min(0.3f), Tooltip("Nesnenin gözden uzaklığı, nesnenin kendi boyuna eklenir (m).")] public float holdDistance = 1.1f;
    [Min(0f), Tooltip("Fırlatma itkisi (kg·m/sn): hafif nesne hızlı, ağır nesne yavaş gider.")] public float throwImpulse = 40f;
    [Min(1f)] public float maxThrowSpeed = 14f;
    [Min(0f), Tooltip("Yürürken çarptığı fizik nesnelerini itme gücü (0 = itmez).")] public float pushStrength = 1.5f;
    [Min(0.2f), Tooltip("Yuvaya yerleştirme için yuvanın yarıçapına eklenen pay (m).")] public float socketReach = 0.6f;
    public SoundCue pickUpSound, throwSound;

    public static Carrier Current { get; private set; }
    public Carryable Holding { get; private set; }
    /// <summary>The empty socket E would place the held object into (or a socket that refuses it).</summary>
    public Socket TargetSocket { get; private set; }
    /// <summary>Weapons stay down while carrying and until the fire button is let go after a throw.</summary>
    public bool BlocksWeapons => Holding != null || waitForRelease;

    public string Prompt
    {
        get
        {
            if (Holding == null) return "";
            if (TargetSocket != null) return TargetSocket.Accepts(Holding) ? "Yerleştir" : "Bırak (buraya uymuyor)";
            return Holding.throwable ? "Bırak  ·  sol tık: fırlat" : "Bırak";
        }
    }

    private PlayerMotor motor;
    private CharacterController character;
    private Quaternion holdRotation;
    private float stuckTime;
    private bool waitForRelease;

    private void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        character = GetComponent<CharacterController>();
    }

    private void OnEnable() => Current = this;

    private void OnDisable()
    {
        ForceDrop();
        if (Current == this) Current = null;
    }

    public bool CanCarry(Carryable c) => c != null && c.Body != null && c.Body.mass <= maxMass;

    public void PickUp(Carryable c)
    {
        if (Holding != null || !CanCarry(c) || c.Held) return;
        if (c.Socket != null)
        {
            if (c.Socket.lockContents) return;
            c.Socket.Remove(c);
        }
        Holding = c;
        holdRotation = Quaternion.Inverse(Yaw) * c.Body.rotation;
        stuckTime = 0f;
        waitForRelease = true;
        c.BeginHold(this, character);
        AudioService.Play2D(pickUpSound);
    }

    /// <summary>E while carrying: into the targeted socket if it fits, otherwise drop.</summary>
    public void Release()
    {
        if (Holding == null) return;
        Carryable c = Holding;
        Socket socket = TargetSocket != null && TargetSocket.Accepts(c) ? TargetSocket : null;
        LetGo(motor.Velocity * 0.5f, false);
        if (socket != null) socket.Insert(c);
    }

    public void Throw()
    {
        if (Holding == null) return;
        float speed = Mathf.Min(maxThrowSpeed, throwImpulse / Mathf.Max(0.1f, Holding.Body.mass));
        LetGo(Eye.forward * speed + motor.Velocity, true);
        waitForRelease = true;
        AudioService.Play2D(throwSound);
    }

    /// <summary>Drops without throwing (object disabled, player died, cutscene).</summary>
    public void ForceDrop()
    {
        if (Holding != null) LetGo(Vector3.zero, false);
    }

    private void LetGo(Vector3 velocity, bool thrown)
    {
        Carryable c = Holding;
        Holding = null;
        TargetSocket = null;
        if (c != null) c.EndHold(character, velocity, thrown);
    }

    private void Update()
    {
        if (Holding == null)
        {
            if (waitForRelease && !GameInput.AttackHeld) waitForRelease = false;
            return;
        }
        if (!Holding.isActiveAndEnabled)
        {
            ForceDrop();
            return;
        }
        TargetSocket = Socket.Nearest(Holding, Holding.Body.worldCenterOfMass, socketReach);
        if (!GameInput.GameplayEnabled || motor.ExternalControl) return;
        if (GameInput.AttackPressed && Holding.throwable && !waitForRelease) Throw();
        // The press that picked the object up must be let go before it can throw.
        if (waitForRelease && !GameInput.AttackHeld) waitForRelease = false;
    }

    private void FixedUpdate()
    {
        if (Holding == null) return;
        Rigidbody body = Holding.Body;
        Vector3 target = HoldPoint(Holding);
        Vector3 delta = target - body.worldCenterOfMass;
        body.linearVelocity = Vector3.ClampMagnitude(delta * 14f, 18f) + motor.Velocity * 0.2f;

        Quaternion want = Yaw * holdRotation;
        (want * Quaternion.Inverse(body.rotation)).ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;
        body.angularVelocity = float.IsNaN(axis.x) || Mathf.Abs(angle) < 0.01f ? Vector3.zero : axis * (angle * Mathf.Deg2Rad * 10f);

        // Pulled behind a wall or snagged: let go instead of tugging forever.
        stuckTime = delta.magnitude > 1.2f ? stuckTime + Time.fixedDeltaTime : 0f;
        if (stuckTime > 0.4f) ForceDrop();
    }

    /// <summary>Where a carried object is held: in front of the eye, further for big objects.</summary>
    public Vector3 HoldPoint(Carryable c) => Eye.position + Eye.forward * (holdDistance + (c != null ? c.Radius : 0f));

    private Transform Eye => motor.ViewCamera != null ? motor.ViewCamera.transform : transform;
    private Quaternion Yaw => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody body = hit.collider.attachedRigidbody;
        if (pushStrength <= 0f || body == null || body.isKinematic || hit.moveDirection.y < -0.3f) return;
        if (Holding != null && body == Holding.Body) return;
        var push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
        if (push.sqrMagnitude < 0.01f) return;
        push.Normalize();
        // Up to about 15 kg moves at walking speed; heavier bodies move proportionally slower.
        float want = motor.HorizontalSpeed * Mathf.Clamp01(pushStrength * 10f / Mathf.Max(0.1f, body.mass));
        float along = Vector3.Dot(body.linearVelocity, push);
        if (along < want) body.linearVelocity += push * (want - along);
    }
}
