using UnityEngine;

/// <summary>
/// Where the player starts. Spawns the player prefab if the scene has none, keeps only the
/// player's camera and AudioListener active, and takes over a LD-kit 'ScaleRef' capsule so the
/// old playtest bootstrap does not spawn a second player.
/// </summary>
[DefaultExecutionOrder(-300)]
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Oyuncu/Oyuncu Doğma Noktası")]
public sealed class PlayerSpawn : MonoBehaviour
{
    [Tooltip("Doğacak oyuncu prefab'ı. Boşsa kit oyuncusu koddan kurulur.")]
    public PlayerMotor playerPrefab;
    [Tooltip("Oyuncu ayarları. Boşsa prefab'dakiler kullanılır.")]
    public PlayerData data;
    [Tooltip("Ölünce oyunu kaybetmek yerine son kontrol noktasında yeniden doğ.")]
    public bool respawnAtCheckpoints;
    [Tooltip("Yeniden doğma hakkı (-1 = sınırsız).")]
    public int lives = -1;
    [Tooltip("Oyuncu bu silahlarla başlar (boşsa silahsız).")]
    public WeaponData[] startingWeapons = new WeaponData[0];

    private static readonly string[] ScaleRefNames = { "ScaleRef", "ScaleReference" };

    private void Awake()
    {
        AdoptScaleRefs();
        PlayerMotor player = Spawn(transform.position, transform.eulerAngles.y, playerPrefab, data);
        var vitals = player.GetComponent<PlayerVitals>();
        if (vitals != null)
        {
            vitals.respawnAtCheckpoint = respawnAtCheckpoints;
            vitals.lives = lives;
        }
        var weapons = player.GetComponent<PlayerWeapons>();
        if (weapons != null)
            foreach (WeaponData w in startingWeapons) weapons.Give(w);
    }

    /// <summary>Spawns (or moves) the player at a point. Returns the active player.</summary>
    public static PlayerMotor Spawn(Vector3 feet, float yaw, PlayerMotor prefab, PlayerData data)
    {
        PlayerMotor player = FindFirstObjectByType<PlayerMotor>();
        if (player == null)
        {
            player = prefab != null
                ? Instantiate(prefab, feet, Quaternion.Euler(0f, yaw, 0f))
                : PlayerFactory.Build(feet, yaw, data);
            player.name = PlayerFactory.PlayerName;
            if (data != null) player.data = data;
        }
        else
        {
            player.Teleport(feet, yaw);
        }
        player.SetSpawn(feet, yaw);
        // Players baked before medkits, reflex and the slide kick get them here.
        if (!player.TryGetComponent(out PlayerMedkits _)) player.gameObject.AddComponent<PlayerMedkits>();
        if (!player.TryGetComponent(out PlayerReflex _)) player.gameObject.AddComponent<PlayerReflex>();
        if (!player.TryGetComponent(out PlayerSlideKick _)) player.gameObject.AddComponent<PlayerSlideKick>();
        KeepOnlyPlayerCamera(player);
        return player;
    }

    /// <summary>Used by GameLoop when a scene has no PlayerSpawn: the LD kit's ScaleRef becomes the spawn.</summary>
    public static void SpawnAtScaleRefIfNeeded()
    {
        if (FindFirstObjectByType<PlayerSpawn>() != null || FindFirstObjectByType<PlayerMotor>() != null) return;
        Transform scaleRef = AdoptScaleRefs();
        if (scaleRef != null) Spawn(FeetOf(scaleRef), scaleRef.eulerAngles.y, null, null);
    }

    private static Transform AdoptScaleRefs()
    {
        Transform first = null;
        foreach (string name in ScaleRefNames)
        {
            GameObject found;
            while ((found = GameObject.Find(name)) != null)
            {
                found.name = name + "_JamKit";
                foreach (Renderer r in found.GetComponentsInChildren<Renderer>()) r.enabled = false;
                foreach (Collider c in found.GetComponentsInChildren<Collider>()) c.enabled = false;
                if (first == null) first = found.transform;
            }
        }
        return first;
    }

    private static Vector3 FeetOf(Transform t)
    {
        var r = t.GetComponentInChildren<Renderer>();
        return r != null ? new Vector3(t.position.x, r.bounds.min.y, t.position.z) : t.position;
    }

    private static void KeepOnlyPlayerCamera(PlayerMotor player)
    {
        foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (c.CompareTag("MainCamera") && !c.transform.IsChildOf(player.transform)) c.gameObject.SetActive(false);
        foreach (AudioListener l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            l.enabled = l.transform.IsChildOf(player.transform);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.85f, 0.4f, 0.8f);
        Vector3 p = transform.position;
        Gizmos.DrawWireCube(p + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f));
        Gizmos.DrawLine(p + Vector3.up * 1.6f, p + Vector3.up * 1.6f + transform.forward * 0.8f);
    }
}
