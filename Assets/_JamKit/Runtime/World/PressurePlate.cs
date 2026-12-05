using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Pressed while the player or a heavy enough physics object stands on it ("put the box on the button").</summary>
[RequireComponent(typeof(BoxCollider))]
[AddComponentMenu("Hadebameyi/Dünya/Basınç Plakası")]
public sealed class PressurePlate : MonoBehaviour
{
    [Tooltip("Oyuncu basınca çalışsın.")] public bool player = true;
    [Tooltip("Bu kütlenin üstündeki fizik nesneleri basınca çalışsın (0 = fizik nesneleri sayılmaz).")] public float minimumMass = 5f;
    [Tooltip("Aşağı inen görsel parça.")] public Transform visual;
    public float pressDepth = 0.05f;
    public SoundCue sound;
    public UnityEvent onPressed = new UnityEvent();
    public UnityEvent onReleased = new UnityEvent();

    public bool Pressed => inside.Count > 0;
    private readonly HashSet<Collider> inside = new HashSet<Collider>();
    private Vector3 visualHome;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        if (visual != null) visualHome = visual.localPosition;
    }

    private bool Counts(Collider other)
    {
        if (player && other.GetComponentInParent<PlayerMotor>() != null) return true;
        Rigidbody body = other.attachedRigidbody;
        return minimumMass > 0f && body != null && !body.isKinematic && body.mass >= minimumMass;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!Counts(other)) return;
        bool was = Pressed;
        inside.Add(other);
        if (!was) Changed(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!inside.Remove(other) || Pressed) return;
        Changed(false);
    }

    private void FixedUpdate()
    {
        Bounds bounds = GetComponent<BoxCollider>().bounds;
        // Teleports switch colliders off without an exit event, so also drop anything no longer overlapping.
        if (inside.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy || !bounds.Intersects(c.bounds)) > 0 && !Pressed)
            Changed(false);
    }

    private void Changed(bool pressed)
    {
        if (visual != null) visual.localPosition = visualHome + (pressed ? Vector3.down * pressDepth : Vector3.zero);
        if (sound != null) AudioService.Play(sound, transform.position);
        if (pressed) onPressed.Invoke();
        else onReleased.Invoke();
    }
}
