using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Builds the kit's first-person player hierarchy in code (also used to bake the prefab).</summary>
public static class PlayerFactory
{
    public const string PlayerName = "Player_FPS";

    public static PlayerMotor Build(Vector3 feet, float yaw, PlayerData data)
    {
        var root = new GameObject(PlayerName);
        root.layer = GameLayers.Player;
        root.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
        root.AddComponent<CharacterController>();

        var cameraRoot = new GameObject("CameraRoot").transform;
        cameraRoot.SetParent(root.transform, false);
        cameraRoot.localPosition = new Vector3(0f, 1.62f, 0f);

        var cameraObject = new GameObject("Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(cameraRoot, false);
        var camera = cameraObject.AddComponent<Camera>();
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 300f;
        camera.cullingMask = ~GameLayers.Bit(GameLayers.Viewmodel);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<CameraShake>();

        var motor = root.AddComponent<PlayerMotor>();
        motor.data = data;
        motor.cameraRoot = cameraRoot;
        motor.viewCamera = camera;
        root.AddComponent<Health>();
        root.AddComponent<PlayerVitals>();
        root.AddComponent<PlayerMedkits>();
        root.AddComponent<PlayerReflex>();
        root.AddComponent<PlayerSlideKick>();
        root.AddComponent<Interactor>().eye = camera.transform;
        root.AddComponent<PlayerAudio>();
        root.AddComponent<PlayerInventory>();
        root.AddComponent<Carrier>();
        root.AddComponent<Flashlight>();
        root.AddComponent<PlayerCover>();
        root.AddComponent<PlayerWeapons>();
        return motor;
    }
}
