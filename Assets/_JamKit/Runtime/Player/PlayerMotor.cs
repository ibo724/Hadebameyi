using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person CharacterController motor: acceleration, sprint, crouch, slide, coyote time,
/// jump buffering, head bob, landing dip, FOV kick, look kick (recoil) and moving ground.
/// Reads input only from <see cref="GameInput"/>. Set ExternalControl for cutscenes.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[DisallowMultipleComponent]
[DefaultExecutionOrder(-50)]
[AddComponentMenu("Hadebameyi/Oyuncu/Oyuncu Hareketi")]
public sealed class PlayerMotor : MonoBehaviour
{
    [Tooltip("Hareket ayarları. Boşsa varsayılan değerler kullanılır.")]
    public PlayerData data;
    [Tooltip("Bakış yüksekliğinde duran, yukarı-aşağı dönen kamera kökü.")]
    public Transform cameraRoot;
    public Camera viewCamera;

    /// <summary>The active player, or null.</summary>
    public static PlayerMotor Current { get; private set; }

    public event Action Jumped;
    /// <summary>Fall speed (m/s, positive) at the moment of landing.</summary>
    public event Action<float> Landed;
    public event Action Footstep;
    /// <summary>A slide began (crouch pressed while sprinting).</summary>
    public event Action Slid;

    /// <summary>When true the motor neither reads input nor moves (cutscenes, ladders, stuns).</summary>
    public bool ExternalControl { get; set; }
    /// <summary>Extra camera offset in body space (lean, peeking over cover). Set every frame by its owner.</summary>
    public Vector3 ViewOffset { get; set; }
    /// <summary>Extra camera roll in degrees (lean).</summary>
    public float ViewRoll { get; set; }
    /// <summary>Extra view rotation in degrees (x = pitch up, y = yaw right): scope sway. Bullets follow it.</summary>
    public Vector2 ViewSway { get; set; }
    /// <summary>Eye position without lean or peek offsets (for collision checks of those offsets).</summary>
    public Vector3 BaseEyePosition => transform.TransformPoint(new Vector3(0f, height * Data.eyeRatio, 0f));
    public bool Grounded { get; private set; }
    /// <summary>What the player stands on (null in the air); used for surface footsteps.</summary>
    public Collider GroundCollider { get; private set; }
    public bool IsCrouching { get; private set; }
    public bool IsSprinting { get; private set; }
    /// <summary>Sliding: crouched, carried by the run's speed, slowing down.</summary>
    public bool IsSliding { get; private set; }
    /// <summary>Set by the weapons while aiming: Shift then holds breath in the scope instead of sprinting.</summary>
    public bool SprintBlocked { get; set; }
    public Vector3 Velocity => planarVelocity + externalVelocity + Vector3.up * verticalSpeed;
    public float HorizontalSpeed => new Vector2(planarVelocity.x + externalVelocity.x, planarVelocity.z + externalVelocity.z).magnitude;
    public float Pitch => pitch;
    public Camera ViewCamera => viewCamera;
    public Vector3 EyePosition => cameraRoot != null ? cameraRoot.position : transform.position + Vector3.up * 1.6f;
    public Vector3 SpawnPosition => spawnPosition;
    public PlayerData Data => data != null ? data : PlayerData.Default;

    private CharacterController character;
    private readonly Dictionary<object, float> speedMultipliers = new Dictionary<object, float>();
    private readonly Dictionary<object, float> fovOffsets = new Dictionary<object, float>();
    private Vector3 planarVelocity, externalVelocity;
    private float verticalSpeed, pitch, height, bobDistance, landOffset, fovKick;
    private float slideStartedAt, nextSlideTime, slideRollShown;
    private float lastGroundedTime = float.NegativeInfinity, lastJumpPressTime = float.NegativeInfinity;
    private Vector2 lookKick;
    private Vector3 spawnPosition;
    private float spawnYaw;
    private Transform ground;
    private Vector3 groundLocalPoint;
    private float groundLastYaw;
    private int lastStep;
    private readonly RaycastHit[] hits = new RaycastHit[8];

    private void Awake()
    {
        character = GetComponent<CharacterController>();
        if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
        PlayerData d = Data;
        height = d.standHeight;
        character.radius = d.radius;
        character.stepOffset = d.stepOffset;
        character.slopeLimit = d.slopeLimit;
        character.skinWidth = 0.03f;
        character.minMoveDistance = 0f;
        ApplyHeight(height);
        SetSpawn(transform.position, transform.eulerAngles.y);
        if (viewCamera != null) viewCamera.fieldOfView = d.fieldOfView;
    }

    private void OnEnable()
    {
        if (Current == null || Current == this) Current = this;
    }

    private void OnDisable()
    {
        if (Current == this) Current = null;
    }

    private void Update()
    {
        if (ExternalControl) return;
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (dt <= 0f) return;
        PlayerData d = Data;

        Look(GameInput.LookDelta, d);
        CarryWithGround();

        if (GameInput.JumpPressed) lastJumpPressTime = Time.time;
        Vector2 move = Vector2.ClampMagnitude(GameInput.Move, 1f);
        // Crouch pressed while running (last frame's sprint) starts a slide.
        if (!IsSliding && GameInput.CrouchPressed && IsSprinting && Grounded && d.slideBoost > 0f
            && HorizontalSpeed > d.walkSpeed + 0.5f && Time.time >= nextSlideTime)
            StartSlide(d);
        UpdateCrouch(GameInput.CrouchHeld || IsSliding, d, dt);

        if (IsSliding)
        {
            IsSprinting = false;
            Slide(move, d, dt);
        }
        else
        {
            IsSprinting = GameInput.SprintHeld && !IsCrouching && move.y > 0.1f && !SprintBlocked;
            float speed = (IsCrouching ? d.crouchSpeed : IsSprinting ? d.sprintSpeed : d.walkSpeed) * SpeedMultiplier();
            Vector3 wish = (transform.right * move.x + transform.forward * move.y) * speed;
            planarVelocity = Accelerate(planarVelocity, wish, Grounded ? d.groundAcceleration : d.airAcceleration, dt);
        }

        if (CanJump(Time.time, lastGroundedTime, lastJumpPressTime, d.coyoteTime, d.jumpBuffer, verticalSpeed))
        {
            if (IsSliding) EndSlide(d); // a slide jump keeps the speed
            verticalSpeed = Mathf.Sqrt(2f * d.jumpHeight * -d.gravity);
            lastGroundedTime = float.NegativeInfinity;
            lastJumpPressTime = float.NegativeInfinity;
            Jumped?.Invoke();
        }

        if (Grounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed += d.gravity * dt;
        externalVelocity = Vector3.MoveTowards(externalVelocity, Vector3.zero, (Grounded ? 12f : 2f) * dt);

        float fallSpeed = -verticalSpeed;
        Vector3 before = transform.position;
        CollisionFlags flags = character.Move(Velocity * dt);
        if (IsSliding)
        {
            // Sliding into a wall or crate: the slide keeps only the speed that actually moved the body.
            Vector3 moved = transform.position - before;
            float actual = new Vector2(moved.x, moved.z).magnitude / dt;
            if (actual < planarVelocity.magnitude * 0.6f) planarVelocity = planarVelocity.normalized * actual;
        }
        if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;

        bool wasGrounded = Grounded;
        Grounded = character.isGrounded;
        if (Grounded)
        {
            lastGroundedTime = Time.time;
            FindGround();
            if (!wasGrounded)
            {
                landOffset = -Mathf.Clamp01((fallSpeed - 3f) / 9f) * d.landingDip;
                Landed?.Invoke(Mathf.Max(0f, fallSpeed));
            }
        }
        else
        {
            ground = null;
            GroundCollider = null;
        }

        UpdateCamera(d, dt);
        if (transform.position.y < spawnPosition.y - d.fallResetDepth) ResetToSpawn();
    }

    private void Look(Vector2 delta, PlayerData d)
    {
        transform.Rotate(0f, delta.x, 0f, Space.World);
        pitch = Mathf.Clamp(pitch - delta.y, d.minPitch, d.maxPitch);
    }

    private void StartSlide(PlayerData d)
    {
        Vector3 flat = new Vector3(planarVelocity.x, 0f, planarVelocity.z);
        Vector3 dir = flat.sqrMagnitude > 0.01f ? flat.normalized : transform.forward;
        planarVelocity = dir * (Mathf.Max(flat.magnitude, d.sprintSpeed * SpeedMultiplier()) + d.slideBoost);
        IsSliding = true;
        slideStartedAt = Time.time;
        Slid?.Invoke();
    }

    /// <summary>Slows the slide down; looking (and the move keys) bend it a little.</summary>
    private void Slide(Vector2 move, PlayerData d, float dt)
    {
        float speed = Mathf.MoveTowards(planarVelocity.magnitude, 0f, d.slideFriction * dt);
        Vector3 dir = planarVelocity.sqrMagnitude > 1e-4f ? planarVelocity.normalized : transform.forward;
        Vector3 wish = transform.right * move.x + transform.forward * move.y;
        if (wish.sqrMagnitude > 0.01f) dir = Vector3.RotateTowards(dir, wish.normalized, d.slideSteer * Mathf.Deg2Rad * dt, 0f);
        planarVelocity = dir * speed;
        bool airborne = !Grounded && Time.time - lastGroundedTime > 0.2f;
        if (speed <= d.slideEndSpeed || airborne || Time.time - slideStartedAt > d.slideMaxSeconds) EndSlide(d);
    }

    private void EndSlide(PlayerData d)
    {
        IsSliding = false;
        nextSlideTime = Time.time + d.slideCooldown;
    }

    private void UpdateCrouch(bool wantCrouch, PlayerData d, float dt)
    {
        bool crouch = wantCrouch || (IsCrouching && !CanStand(d));
        IsCrouching = crouch;
        float target = crouch ? d.crouchHeight : d.standHeight;
        if (Mathf.Abs(height - target) < 0.001f) return;
        height = Mathf.MoveTowards(height, target, d.crouchLerp * dt);
        ApplyHeight(height);
    }

    private bool CanStand(PlayerData d)
    {
        float radius = character.radius * 0.95f;
        Vector3 origin = transform.position + Vector3.up * (height - radius);
        float distance = d.standHeight - height;
        int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.up, hits, distance + 0.02f,
            ~GameLayers.Bit(GameLayers.Player), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (!hits[i].transform.IsChildOf(transform)) return false;
        return true;
    }

    private void ApplyHeight(float h)
    {
        character.height = h;
        character.center = new Vector3(0f, h * 0.5f, 0f);
    }

    private void UpdateCamera(PlayerData d, float dt)
    {
        float horizontal = HorizontalSpeed;
        if (Grounded && horizontal > 0.2f && !IsSliding)
        {
            bobDistance += horizontal * dt;
            int step = Mathf.FloorToInt(bobDistance * d.stepsPerMeter);
            if (step != lastStep)
            {
                lastStep = step;
                Footstep?.Invoke();
            }
        }
        float bob = -Mathf.Abs(Mathf.Sin(bobDistance * d.stepsPerMeter * Mathf.PI)) * d.headBobAmount
            * Mathf.Clamp01(horizontal / d.walkSpeed);
        landOffset = Mathf.MoveTowards(landOffset, 0f, 0.6f * dt);
        lookKick = Vector2.MoveTowards(lookKick, Vector2.zero, d.kickRecovery * dt);
        slideRollShown = Mathf.MoveTowards(slideRollShown, IsSliding ? d.slideRoll : 0f, 30f * dt);

        if (cameraRoot != null)
        {
            cameraRoot.localPosition = new Vector3(0f, height * d.eyeRatio + bob + landOffset, 0f) + ViewOffset;
            cameraRoot.localRotation = Quaternion.Euler(Mathf.Clamp(pitch + lookKick.x - ViewSway.x, -89f, 89f), lookKick.y + ViewSway.y, ViewRoll + slideRollShown);
        }
        if (viewCamera != null)
        {
            float target = GameSettings.FieldOfView + (IsSprinting && horizontal > d.walkSpeed + 0.2f ? d.sprintFovKick : 0f)
                + (IsSliding ? d.slideFovKick : 0f) + FovOffset();
            fovKick = Mathf.Lerp(fovKick, target, 1f - Mathf.Exp(-10f * dt));
            viewCamera.fieldOfView = fovKick;
        }
    }

    private void FindGround()
    {
        Vector3 origin = transform.position + Vector3.up * 0.2f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.5f, ~GameLayers.Bit(GameLayers.Player),
                QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(transform))
        {
            ground = hit.transform;
            GroundCollider = hit.collider;
            groundLocalPoint = ground.InverseTransformPoint(transform.position);
            groundLastYaw = ground.eulerAngles.y;
        }
        else
        {
            ground = null;
            GroundCollider = null;
        }
    }

    private void CarryWithGround()
    {
        if (ground == null) return;
        Vector3 delta = ground.TransformPoint(groundLocalPoint) - transform.position;
        float yaw = Mathf.DeltaAngle(groundLastYaw, ground.eulerAngles.y);
        if (delta.sqrMagnitude > 1e-8f && delta.sqrMagnitude < 4f) character.Move(delta);
        if (Mathf.Abs(yaw) > 1e-4f) transform.Rotate(0f, yaw, 0f, Space.World);
    }

    /// <summary>Moves planar velocity toward the wished velocity at a fixed acceleration.</summary>
    public static Vector3 Accelerate(Vector3 current, Vector3 wish, float acceleration, float deltaTime)
    {
        current.y = 0f;
        wish.y = 0f;
        return Vector3.MoveTowards(current, wish, acceleration * deltaTime);
    }

    /// <summary>Jump rule with coyote time and input buffering.</summary>
    public static bool CanJump(float now, float lastGrounded, float lastPress, float coyote, float buffer, float verticalSpeed)
    {
        return now - lastGrounded <= coyote && now - lastPress <= buffer && verticalSpeed <= 0.01f;
    }

    /// <summary>Recoil-style camera kick in degrees (up, right) that recovers over time.</summary>
    /// <summary>Moves the aim itself (recoil climb): positive up raises the view, positive right turns right.</summary>
    public void AddAim(float up, float right)
    {
        PlayerData d = Data;
        pitch = Mathf.Clamp(pitch - up, d.minPitch, d.maxPitch);
        transform.Rotate(0f, right, 0f, Space.World);
    }

    public void AddLookKick(float up, float right)
    {
        lookKick.x -= up;
        lookKick.y += right;
    }

    /// <summary>Pushes the player (knockback, jump pads, explosions).</summary>
    public void AddImpulse(Vector3 velocity)
    {
        verticalSpeed = Mathf.Max(verticalSpeed, 0f) + velocity.y;
        externalVelocity += new Vector3(velocity.x, 0f, velocity.z);
        if (velocity.y > 0f) Grounded = false;
    }

    public void SetSpeedMultiplier(object owner, float multiplier) => speedMultipliers[owner] = Mathf.Max(0f, multiplier);
    public void ClearSpeedMultiplier(object owner) => speedMultipliers.Remove(owner);
    public void SetFovOffset(object owner, float degrees) => fovOffsets[owner] = degrees;
    public void ClearFovOffset(object owner) => fovOffsets.Remove(owner);

    private float SpeedMultiplier()
    {
        float m = 1f;
        foreach (float v in speedMultipliers.Values) m *= v;
        return m;
    }

    private float FovOffset()
    {
        float sum = 0f;
        foreach (float v in fovOffsets.Values) sum += v;
        return sum;
    }

    /// <summary>Points the camera up or down (degrees, positive = down), e.g. after a teleport or cutscene.</summary>
    public void SetPitch(float degrees)
    {
        PlayerData d = Data;
        pitch = Mathf.Clamp(degrees, d.minPitch, d.maxPitch);
        if (cameraRoot != null) cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    public void SetSpawn(Vector3 feet, float yaw)
    {
        spawnPosition = feet;
        spawnYaw = yaw;
    }

    public void ResetToSpawn() => Teleport(spawnPosition, spawnYaw);

    public void Teleport(Vector3 feet, float yaw)
    {
        character.enabled = false;
        transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
        character.enabled = true;
        planarVelocity = externalVelocity = Vector3.zero;
        verticalSpeed = 0f;
        IsSliding = false;
        pitch = 0f;
        lookKick = Vector2.zero;
        ground = null;
        Physics.SyncTransforms();
    }
}
