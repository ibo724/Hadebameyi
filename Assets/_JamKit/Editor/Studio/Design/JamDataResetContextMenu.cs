using UnityEditor;
using UnityEngine;

/// <summary>
/// Tuning profile Inspector enhancements (A22): adds a "Varsayılana dön" button and quick summary
/// header to PlayerData, WeaponData and EnemyData Inspectors without touching runtime code.
/// </summary>
public static class JamDataResetUtil
{
    public static void ResetToFreshDefaults<T>(T target) where T : ScriptableObject
    {
        if (target == null) return;
        T fresh = ScriptableObject.CreateInstance<T>();
        try
        {
            Undo.RecordObject(target, "Varsayılana dön");
            string json = EditorJsonUtility.ToJson(fresh);
            EditorJsonUtility.FromJsonOverwrite(json, target);
            EditorUtility.SetDirty(target);
        }
        finally
        {
            Object.DestroyImmediate(fresh);
        }
    }
}

[CustomEditor(typeof(WeaponData))]
public sealed class JamWeaponDataInspector : Editor
{
    public override void OnInspectorGUI()
    {
        var w = (WeaponData)target;
        JamCombatMath.WeaponMetrics m = JamCombatMath.EvaluateWeapon(w);
        EditorGUILayout.HelpBox(
            $"Atış başı: {m.ShotDamage:0.#} hasar · Anlık DPS: {m.BurstDps:0.#} · Şarjör toplamı: {m.MagDamage:0.#} · Sürekli DPS (doldurma dahil): {m.SustainedDps:0.#}",
            MessageType.Info);
        DrawDefaultInspector();
        EditorGUILayout.Space(6f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Oynanış Stüdyosu'nda TTK Karşılaştır")) JamDesignStudioWindow.Open();
        if (GUILayout.Button("Varsayılana dön", GUILayout.Width(130f)) &&
            EditorUtility.DisplayDialog("Varsayılana dön", $"'{w.name}' değerleri başlangıç varsayılanlarına sıfırlansın mı?", "Evet", "Vazgeç"))
            JamDataResetUtil.ResetToFreshDefaults(w);
        EditorGUILayout.EndHorizontal();
    }
}

[CustomEditor(typeof(EnemyData))]
public sealed class JamEnemyDataInspector : Editor
{
    public override void OnInspectorGUI()
    {
        var e = (EnemyData)target;
        JamCombatMath.EnemyMetrics m = JamCombatMath.EvaluateEnemy(e);
        EditorGUILayout.HelpBox(
            $"Can: {e.maxHealth:0} · Etkin DPS: {m.EffectiveDps:0.#} · 100 canla dayanma: {m.PlayerSurvivalSeconds:0.0} sn · Tehdit Puanı: {m.ThreatScore:0}",
            MessageType.Info);
        DrawDefaultInspector();
        EditorGUILayout.Space(6f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Oynanış Stüdyosu'nda Dengele")) JamDesignStudioWindow.Open();
        if (GUILayout.Button("Varsayılana dön", GUILayout.Width(130f)) &&
            EditorUtility.DisplayDialog("Varsayılana dön", $"'{e.name}' değerleri başlangıç varsayılanlarına sıfırlansın mı?", "Evet", "Vazgeç"))
            JamDataResetUtil.ResetToFreshDefaults(e);
        EditorGUILayout.EndHorizontal();
    }
}

[CustomEditor(typeof(PlayerData))]
public sealed class JamPlayerDataInspector : Editor
{
    public override void OnInspectorGUI()
    {
        var p = (PlayerData)target;
        JamCombatMath.PlayerMetrics m = JamCombatMath.EvaluatePlayer(p);
        string status = (m.ClearsLibraryBlock1m ? "✓ 1m bloğa çıkar" : "✗ 1m bloğa çıkamaz!") + "   ·   " +
                        (m.FitsLibraryTunnel110cm ? "✓ 1,1m tünele sığar" : "✗ 1,1m tünele sığmaz!");
        EditorGUILayout.HelpBox(
            $"Zıplama havada: {m.JumpAirTimeSeconds:0.00} sn · Koşarak atlama açıklığı: {m.SprintJumpGapMeters:0.1} m · Güvenli düşüş: {m.SafeFallHeightMeters:0.1} m\n{status}",
            m.ClearsLibraryBlock1m && m.FitsLibraryTunnel110cm ? MessageType.Info : MessageType.Warning);
        DrawDefaultInspector();
        EditorGUILayout.Space(6f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Oynanış Stüdyosu'nda Ön Ayarlar")) JamDesignStudioWindow.Open();
        if (GUILayout.Button("Varsayılana dön", GUILayout.Width(130f)) &&
            EditorUtility.DisplayDialog("Varsayılana dön", $"'{p.name}' değerleri başlangıç varsayılanlarına sıfırlansın mı?", "Evet", "Vazgeç"))
            JamDataResetUtil.ResetToFreshDefaults(p);
        EditorGUILayout.EndHorizontal();
    }
}
