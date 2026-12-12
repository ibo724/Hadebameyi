using System;
using UnityEngine;

/// <summary>The level exit: hidden until every room is cleared, then the player walks into it to end the level.</summary>
[RequireComponent(typeof(BoxCollider))]
[AddComponentMenu("Hadebameyi/Roguelike/Çıkış")]
public sealed class RoguelikeExit : MonoBehaviour
{
    [Tooltip("Çıkış açılınca görünen nesne (ışık, işaret).")] public GameObject visual;

    public event Action Reached;

    public bool Open { get; private set; }

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        gameObject.layer = GameLayers.Trigger;
        SetOpen(false);
    }

    public void SetOpen(bool open)
    {
        Open = open;
        if (visual != null) visual.SetActive(open);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!Open || other.GetComponentInParent<PlayerMotor>() == null) return;
        Open = false;
        Reached?.Invoke();
    }
}
