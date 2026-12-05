using UnityEngine;

/// <summary>An item the player can carry: key card, fuse, battery, collectible.</summary>
[CreateAssetMenu(fileName = "ITM_Yeni", menuName = "Hadebameyi/Eşya")]
public sealed class ItemDefinition : ScriptableObject
{
    [Tooltip("Ekranda görünen ad: \"Kırmızı anahtar kartı\".")] public string displayName = "Eşya";
    [Tooltip("İsteğe bağlı simge.")] public Sprite icon;
    [Tooltip("Kullanılınca (kapı açınca) envanterden düşsün.")] public bool consumeOnUse;
}
