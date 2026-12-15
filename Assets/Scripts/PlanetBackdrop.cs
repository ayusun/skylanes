using UnityEngine;

/// <summary>
/// Renders the planetary backdrop (Mercury, Venus, Earth, Mars, Jupiter) in the distant sky horizon.
/// Odd levels (1, 3, 5, 7, 9) show the planet at normal orbital distance;
/// Even levels (2, 4, 6, 8, 10) show a dramatic zoomed-in low-orbit view.
/// </summary>
public class PlanetBackdrop : MonoBehaviour
{
    public static PlanetBackdrop Instance { get; private set; }

    private SpriteRenderer planetRenderer;
    private bool isZoomedIn = false;
    private float startScale = 24f;
    private float endScale = 58f;
    private float startDistance = 430f;
    private float endDistance = 210f;

    public static PlanetBackdrop EnsureExists()
    {
        if (Instance != null) return Instance;
        PlanetBackdrop existing = FindObjectOfType<PlanetBackdrop>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject obj = new GameObject("PlanetBackdrop");
        return obj.AddComponent<PlanetBackdrop>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        SetupRenderer();
    }

    private void SetupRenderer()
    {
        planetRenderer = GetComponent<SpriteRenderer>();
        if (planetRenderer == null)
        {
            planetRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        Shader spriteShader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Transparent");
        if (spriteShader != null)
        {
            planetRenderer.material = new Material(spriteShader);
        }
        planetRenderer.sortingOrder = -500;
    }

    public void SetPlanetForLevel(LevelDefinition level)
    {
        if (planetRenderer == null) SetupRenderer();

        string fileName = $"planet_{level.planetName.ToLower()}.png";
        Sprite planetSprite = ShipController.LoadSpriteResourceOrFile(fileName);
        if (planetSprite != null)
        {
            planetRenderer.sprite = planetSprite;
            planetRenderer.enabled = true;
        }

        isZoomedIn = (level.levelNumber % 2 == 0);

        if (isZoomedIn)
        {
            // Even levels continue the journey with a closer, larger orbital view.
            startScale = 45f;
            endScale = 90f;
            startDistance = 340f;
            endDistance = 145f;
            planetRenderer.color = new Color(1f, 1f, 1f, 0.96f);
        }
        else
        {
            // Odd levels begin farther out and grow toward the destination.
            startScale = 24f;
            endScale = 58f;
            startDistance = 430f;
            endDistance = 210f;
            planetRenderer.color = new Color(1f, 1f, 1f, 0.95f);
        }

        EnsureCameraFarPlane();
        UpdateBackdropTransform();
    }

    private void EnsureCameraFarPlane()
    {
        Camera cam = Camera.main;
        if (cam != null && cam.farClipPlane < 700f)
        {
            cam.farClipPlane = 700f;
        }
    }

    private void LateUpdate()
    {
        UpdateBackdropTransform();
    }

    private void UpdateBackdropTransform()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        if (cam.farClipPlane < 700f) cam.farClipPlane = 700f;

        float shipParallax = 0f;
        float progress = 0f;
        if (ShipController.Instance != null)
        {
            shipParallax = -ShipController.Instance.transform.position.x * 0.35f;
        }
        if (GameManager.Instance != null)
        {
            progress = Mathf.Clamp01(GameManager.Instance.progressPercent / 100f);
        }

        // Keep the planet framed above the road while moving it perceptibly closer
        // and enlarging it throughout the level.
        float distance = Mathf.Lerp(startDistance, endDistance, progress);
        float scale = Mathf.Lerp(startScale, endScale, progress);
        transform.position = cam.transform.position
            + cam.transform.forward * distance
            + cam.transform.right * (distance * 0.08f + shipParallax)
            + cam.transform.up * (distance * 0.13f);

        // Billboard gently toward camera orientation
        transform.rotation = cam.transform.rotation;

        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
