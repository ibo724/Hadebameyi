using UnityEditor;
using UnityEngine;

/// <summary>Bakes the default player data asset and the Player_FPS prefab from PlayerFactory.</summary>
public static class JamKitPlayerAssets
{
    public const string DataPath = "Assets/_JamKit/Settings/PlayerData_Varsayilan.asset";
    public const string PrefabPath = "Assets/_JamKit/Prefabs/Player/Player_FPS.prefab";

    [MenuItem("Tools/Hadebameyi/Kurulum/Oyuncu prefab'ını yeniden kur")]
    public static void Build()
    {
        var data = AssetDatabase.LoadAssetAtPath<PlayerData>(DataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<PlayerData>();
            AssetDatabase.CreateAsset(data, DataPath);
        }
        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Prefabs/Player");
        PlayerMotor motor = PlayerFactory.Build(Vector3.zero, 0f, data);
        var audio = motor.GetComponent<PlayerAudio>();
        audio.footstep = JamKitAudioSetup.Cue("Adim");
        audio.land = JamKitAudioSetup.Cue("Adim_Yumusak");
        audio.hurt = JamKitAudioSetup.Cue("Oyuncu_Hasar");
        var weapons = motor.GetComponent<PlayerWeapons>();
        weapons.meleeSound = JamKitAudioSetup.Cue("Dipcik");
        weapons.grenadeSound = JamKitAudioSetup.Cue("Patlama");
        weapons.grenadeBounceSound = JamKitAudioSetup.Cue("Bomba_Sekme");
        weapons.grenadeModel = AssetDatabase.LoadAssetAtPath<GameObject>(KitArt.Pack + "Prefabs/14_Oynanis_Poligon/AP_EQP_ElBombasi.prefab");
        weapons.knife = JamKitWeaponAssets.Get("WPN_Bicak");
        weapons.hitSound = JamKitAudioSetup.Cue("Isabet");
        weapons.headshotSound = JamKitAudioSetup.Cue("Isabet_Kafa");
        weapons.killSound = JamKitAudioSetup.Cue("Oldurme");
        motor.GetComponent<Flashlight>().toggleSound = JamKitAudioSetup.Cue("Fener_Dugme");
        motor.GetComponent<PlayerMedkits>().useSound = JamKitAudioSetup.Cue("Toplama");
        var reflex = motor.GetComponent<PlayerReflex>();
        reflex.startSound = JamKitAudioSetup.Cue("Kalp_Atisi");
        reflex.endSound = JamKitAudioSetup.Cue("Silah_Hazir");
        motor.GetComponent<PlayerSlideKick>().hitSound = JamKitAudioSetup.Cue("Dipcik");
        try
        {
            PrefabUtility.SaveAsPrefabAsset(motor.gameObject, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(motor.gameObject);
        }
        AssetDatabase.SaveAssets();
    }

    public static PlayerMotor Prefab => AssetDatabase.LoadAssetAtPath<PlayerMotor>(PrefabPath);
    public static PlayerData DefaultData => AssetDatabase.LoadAssetAtPath<PlayerData>(DataPath);
}
