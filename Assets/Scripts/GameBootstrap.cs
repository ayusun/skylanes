using UnityEngine;

/// <summary>
/// Skylanes project bootstrap and fail-safe initializer.
/// Automatically sets up scene lighting, camera, spaceship, track builder,
/// audio system, starfield, and UI if they are not already present in the scene.
/// Ensures the game runs instantly upon pressing Play in the Unity Editor even in an empty scene!
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void AutoBootstrapOnPlay()
    {
        if (FindObjectOfType<GameBootstrap>() == null)
        {
            GameObject bootObj = new GameObject("_GameBootstrap");
            bootObj.AddComponent<GameBootstrap>();
            Debug.Log("[Skylanes] Auto-bootstrapped game environment on Play!");
        }
    }

    private void Awake()
    {
        EnsureLighting();
        EnsureManagers();
        EnsurePlayer();
        EnsureCamera();
        PlanetBackdrop.EnsureExists();
        EnsureTrack();
        EnsureStarfield();
        EnsureAudio();
    }

    private void EnsureLighting()
    {
        Light dirLight = FindObjectOfType<Light>();
        if (dirLight == null)
        {
            GameObject lightObj = new GameObject("Directional Light");
            dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.85f, 0.95f, 1.0f);
            dirLight.intensity = 1.15f;
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        // Ambient space lighting
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.12f, 0.16f, 0.28f);
    }

    private void EnsureManagers()
    {
        if (GameManager.Instance == null)
        {
            GameObject gm = new GameObject("GameManager");
            gm.AddComponent<GameManager>();
        }

        if (UIManager.Instance == null)
        {
            GameObject ui = new GameObject("UIManager");
            ui.AddComponent<UIManager>();
        }
    }

    private void EnsurePlayer()
    {
        if (ShipController.Instance == null)
        {
            GameObject ship = new GameObject("Spaceship");
            ship.transform.position = new Vector3(0f, 0.38f, 0f);
            ship.AddComponent<ShipController>();
        }
    }

    private void EnsureCamera()
    {
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            mainCam = FindObjectOfType<Camera>();
        }
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            mainCam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.02f, 0.03f, 0.08f);
            mainCam.nearClipPlane = 0.1f;
            mainCam.farClipPlane = 700f;
            mainCam.fieldOfView = 60f;
        }

        CameraController cc = mainCam.GetComponent<CameraController>();
        if (cc == null)
        {
            cc = mainCam.gameObject.AddComponent<CameraController>();
        }
        if (ShipController.Instance != null)
        {
            cc.target = ShipController.Instance.transform;
        }
    }

    private void EnsureTrack()
    {
        if (RoadBuilder.Instance == null)
        {
            GameObject track = new GameObject("RoadTrack");
            track.AddComponent<RoadBuilder>();
        }
    }

    private void EnsureStarfield()
    {
        if (FindObjectOfType<StarfieldEffect>() == null)
        {
            GameObject stars = new GameObject("Starfield");
            stars.AddComponent<StarfieldEffect>();
        }
    }

    private void EnsureAudio()
    {
        if (ProceduralAudio.Instance == null)
        {
            GameObject audioObj = new GameObject("ProceduralAudio");
            audioObj.AddComponent<ProceduralAudio>();
        }
    }
}
