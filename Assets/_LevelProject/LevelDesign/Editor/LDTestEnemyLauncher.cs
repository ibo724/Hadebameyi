using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>When switched on, puts a test enemy on every enemy entrance as Play starts. The first holds, the rest flank.</summary>
[InitializeOnLoad]
public static class LDTestEnemyLauncher
{
    static LDTestEnemyLauncher() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

    public static bool Enabled
    {
        get => EditorPrefs.GetBool(LDProgress.Key("testenemy"), false);
        set => EditorPrefs.SetBool(LDProgress.Key("testenemy"), value);
    }

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode && Enabled) SpawnAll();
    }

    /// <summary>Spawns one enemy per active enemy entrance; returns how many.</summary>
    public static int SpawnAll()
    {
        var entrances = Object.FindObjectsByType<LDRole>(FindObjectsSortMode.None)
            .Where(r => r.role == LDRoleType.DusmanGirisi && r.gameObject.activeInHierarchy)
            .OrderBy(r => r.name).ToList();
        if (entrances.Count == 0)
        {
            Debug.Log("Test düşmanı: sahnede düşman girişi yok.");
            return 0;
        }
        if (Object.FindObjectsByType<LDCoverPoint>(FindObjectsSortMode.None).Length == 0)
            Debug.LogWarning("Test düşmanı: siper noktası yok. Ders 2'deki 'Siper noktalarını üret' ile ekle; düşmanlar siper bulamayıp bekleyecek.");

        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_LevelProject/LevelDesign/Materials/LD_Kirmizi.mat");
        for (int i = 0; i < entrances.Count; i++)
            LDTestEnemy.Spawn(entrances[i].transform.position, i > 0, material, i + 1);
        return entrances.Count;
    }
}
