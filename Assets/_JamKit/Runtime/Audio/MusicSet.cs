using System;
using UnityEngine;

/// <summary>
/// One piece of layered music: loops of the same length that play in sync, each heard from a given
/// intensity level up (0 calm, 1 tension, 2 combat). Used by MusicDirector.
/// </summary>
[CreateAssetMenu(fileName = "MSET_Yeni", menuName = "Hadebameyi/Müzik Seti")]
public sealed class MusicSet : ScriptableObject
{
    [Serializable]
    public sealed class Layer
    {
        public string name = "Katman";
        [Tooltip("Döngü. Bütün katmanlar aynı uzunlukta olmalı (aynı tempo ve ölçü sayısı).")] public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.7f;
        [Range(0, 3), Tooltip("Bu düzeyden itibaren duyulur: 0 sakin, 1 gerilim, 2 çatışma.")] public int minLevel;
        [Range(0, 3), Tooltip("Bu düzeyin üstünde susar (sakin melodiyi çatışmada kapatmak için).")] public int maxLevel = 3;

        public bool ActiveAt(int level) => level >= minLevel && level <= maxLevel;
    }

    public Layer[] layers = new Layer[0];
    [Min(0.05f), Tooltip("Katman açılırken geçiş (sn).")] public float fadeIn = 1.2f;
    [Min(0.05f), Tooltip("Katman kapanırken geçiş (sn); yavaş inmesi gerilimi korur.")] public float fadeOut = 4f;
    [Min(0.05f), Tooltip("Başka sete geçerken çapraz geçiş (sn).")] public float crossfade = 2.5f;

    [Header("Vurgular")]
    [Tooltip("Çatışma başlayınca bir kez.")] public SoundCue combatStinger;
    public SoundCue victoryStinger;
    public SoundCue defeatStinger;
}
