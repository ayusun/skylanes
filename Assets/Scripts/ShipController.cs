using UnityEngine;

/// <summary>
/// Core controller for the Skylanes spaceship.
/// Handles steering, banking sprite animations, acceleration, braking, jumping, and collisions.
/// </summary>
public class ShipController : MonoBehaviour
{
    public static ShipController Instance { get; private set; }

    [Header("Speed Settings")]
    public float startSpeed = 0f;
    public float minSpeed = 0f;
    public float maxSpeed = 36f;
    public float currentSpeed = 0f;
    public float accelerationRate = 20f;
    public float decelerationRate = 24f;

    [Header("Steering Settings")]
    public float lateralSpeed = 13f;
    public float maxBankingAngle = 26f;
    public float bankingSmooth = 12f;

    [Header("Jump & Physics Settings")]
    public float jumpVelocity = 11f;
    public float gravity = -27f;
    public float fallDeathThreshold = -4f;
    public float groundCheckDistance = 0.55f;
    public float groundHeightOffset = 0.85f;
    public LayerMask groundLayer = ~0; // all layers by default

    [Header("Sprites")]
    public Sprite shipStraightSprite;
    public Sprite shipLeftSprite;
    public Sprite shipRightSprite;
    public Sprite thrusterFlameSprite;
    public Sprite shadowSprite;

    // Component References
    private SpriteRenderer shipRenderer;
    private Transform visualTransform;
    private GameObject thrusterObj;
    private SpriteRenderer thrusterRenderer;
    private GameObject shadowObj;

    // State Variables
    private float verticalVelocity = 0f;
    private bool isGrounded = true;
    private float currentBanking = 0f;
    private float boostTimer = 0f;
    private float hazardSlowTimer = 0f;
    private bool isInputLocked = false;
    private bool isCrashed = false;
    private bool isVictorious = false;
    private bool isAccelerating = false;

    public bool IsGrounded => isGrounded;
    public float CurrentSpeed => currentSpeed;
    public bool IsCrashed => isCrashed;
    public bool IsVictorious => isVictorious;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        SetupVisualComponents();
    }

    private void Start()
    {
        ResetToStart();
    }

    private void SetupVisualComponents()
    {
        // Find or create visual container
        visualTransform = transform.Find("Visual");
        if (visualTransform == null)
        {
            GameObject vis = new GameObject("Visual");
            vis.transform.parent = transform;
            vis.transform.localPosition = Vector3.zero;
            visualTransform = vis.transform;
        }

        // Spaceship SpriteRenderer
        shipRenderer = visualTransform.GetComponent<SpriteRenderer>();
        if (shipRenderer == null)
        {
            shipRenderer = visualTransform.gameObject.AddComponent<SpriteRenderer>();
        }

        LoadSpritesIfNull();
        if (shipStraightSprite != null)
        {
            shipRenderer.sprite = shipStraightSprite;
        }

        // Thruster flame child
        Transform tf = visualTransform.Find("ThrusterFlame");
        if (tf == null)
        {
            thrusterObj = new GameObject("ThrusterFlame");
            thrusterObj.transform.parent = visualTransform;
            thrusterObj.transform.localPosition = new Vector3(0f, -0.45f, -0.05f);
            thrusterRenderer = thrusterObj.AddComponent<SpriteRenderer>();
            thrusterRenderer.sortingOrder = -1;
            if (thrusterFlameSprite != null)
            {
                thrusterRenderer.sprite = thrusterFlameSprite;
            }
        }
        else
        {
            thrusterObj = tf.gameObject;
            thrusterRenderer = thrusterObj.GetComponent<SpriteRenderer>();
        }

        // Shadow child
        Transform sf = transform.Find("Shadow");
        if (sf == null)
        {
            shadowObj = new GameObject("Shadow");
            shadowObj.transform.parent = transform;
            shadowObj.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            shadowObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            SpriteRenderer sr = shadowObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;
            if (shadowSprite != null)
            {
                sr.sprite = shadowSprite;
            }
        }
        else
        {
            shadowObj = sf.gameObject;
        }

        // Put ship on Ignore Raycast layer (layer 2) so ground checks never hit the ship's own collider
        gameObject.layer = 2;

        // Collider & kinematic Rigidbody for reliable obstacle/trigger detection (BoxCollider covers wingspan)
        SphereCollider oldSphere = GetComponent<SphereCollider>();
        if (oldSphere != null) Destroy(oldSphere);

        BoxCollider col = GetComponent<BoxCollider>();
        if (col == null)
        {
            col = gameObject.AddComponent<BoxCollider>();
        }
        col.size = new Vector3(2.1f, 0.8f, 1.3f);
        col.center = Vector3.zero;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private void LoadSpritesIfNull()
    {
        if (shipStraightSprite == null) shipStraightSprite = LoadSpriteResourceOrFile("spaceship.png");
        if (shipLeftSprite == null) shipLeftSprite = LoadSpriteResourceOrFile("spaceship_left.png");
        if (shipRightSprite == null) shipRightSprite = LoadSpriteResourceOrFile("spaceship_right.png");
        if (thrusterFlameSprite == null) thrusterFlameSprite = LoadSpriteResourceOrFile("thruster_flame.png");
        if (shadowSprite == null) shadowSprite = LoadSpriteResourceOrFile("ship_shadow.png");
    }

    public static Sprite LoadSpriteResourceOrFile(string fileName)
    {
#if UNITY_EDITOR
        string assetPath = "Assets/Sprites/" + fileName;
        Sprite s = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (s != null) return s;
#endif

        string nameWithoutExt = System.IO.Path.GetFileNameWithoutExtension(fileName);
        Sprite resSprite = Resources.Load<Sprite>("Sprites/" + nameWithoutExt);
        if (resSprite != null) return resSprite;

        Texture2D tex = Resources.Load<Texture2D>("Sprites/" + nameWithoutExt);
        if (tex != null)
        {
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        return null;
    }

    public void ResetToStart()
    {
        transform.position = new Vector3(0f, groundHeightOffset, 0f);
        transform.rotation = Quaternion.identity;
        currentSpeed = startSpeed;
        verticalVelocity = 0f;
        isGrounded = true;
        isCrashed = false;
        isVictorious = false;
        isInputLocked = false;
        boostTimer = 0f;
        hazardSlowTimer = 0f;
        currentBanking = 0f;

        if (shipRenderer != null && shipStraightSprite != null)
        {
            shipRenderer.sprite = shipStraightSprite;
            shipRenderer.enabled = true;
        }
        if (thrusterObj != null) thrusterObj.SetActive(true);
        if (shadowObj != null) shadowObj.SetActive(true);
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.state == GameState.LevelSelect)
        {
            return;
        }

        if (isCrashed) return;

        if (isVictorious)
        {
            UpdateVictoryFlight();
            return;
        }

        HandleInput();
        UpdatePhysics();
        UpdateVisuals();
        CheckFallDeath();
    }

    private void HandleInput()
    {
        if (isInputLocked) return;

        // 1. Lateral Steering (A/D or Left/Right)
        float horizontal = Input.GetAxis("Horizontal");
        float deltaX = horizontal * lateralSpeed * Time.deltaTime;
        transform.position += new Vector3(deltaX, 0f, 0f);

        // Banking calculation
        float targetBanking = -horizontal * maxBankingAngle;
        currentBanking = Mathf.Lerp(currentBanking, targetBanking, Time.deltaTime * bankingSmooth);

        // Switch banking sprites
        if (shipRenderer != null)
        {
            if (horizontal < -0.2f && shipLeftSprite != null)
            {
                shipRenderer.sprite = shipLeftSprite;
            }
            else if (horizontal > 0.2f && shipRightSprite != null)
            {
                shipRenderer.sprite = shipRightSprite;
            }
            else if (shipStraightSprite != null)
            {
                shipRenderer.sprite = shipStraightSprite;
            }
        }

        // 2. Throttle & Braking (W/S or Up/Down)
        if (boostTimer > 0f)
        {
            isAccelerating = true;
            boostTimer -= Time.deltaTime;
            currentSpeed = Mathf.Lerp(currentSpeed, 48f, Time.deltaTime * 10f);
        }
        else if (hazardSlowTimer > 0f)
        {
            isAccelerating = false;
            hazardSlowTimer -= Time.deltaTime;
            currentSpeed = Mathf.Lerp(currentSpeed, Mathf.Max(8f, currentSpeed * 0.5f), Time.deltaTime * 8f);
        }
        else
        {
            float vertical = Input.GetAxis("Vertical");
            if (vertical > 0.1f)
            {
                // Accelerate
                isAccelerating = true;
                currentSpeed = Mathf.MoveTowards(currentSpeed, maxSpeed, accelerationRate * Time.deltaTime);
            }
            else if (vertical < -0.1f)
            {
                // Brake
                isAccelerating = false;
                currentSpeed = Mathf.MoveTowards(currentSpeed, minSpeed, decelerationRate * Time.deltaTime);
            }
            else
            {
                isAccelerating = false;
            }
            // When no throttle/brake input is pressed, maintain current cruising speed (classic Skyroads behavior)
        }

        // Inform audio of current engine speed
        if (ProceduralAudio.Instance != null)
        {
            float normSpeed = Mathf.InverseLerp(minSpeed, maxSpeed, currentSpeed);
            ProceduralAudio.Instance.SetEngineSpeedRatio(normSpeed);
        }

        // 3. Jump (Spacebar)
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            PerformJump();
        }
    }

    private void PerformJump()
    {
        verticalVelocity = jumpVelocity;
        isGrounded = false;
        if (ProceduralAudio.Instance != null)
        {
            ProceduralAudio.Instance.PlayJump();
        }
    }

    private void UpdatePhysics()
    {
        // Forward motion along Z
        float deltaZ = currentSpeed * Time.deltaTime;

        // Vertical motion (Gravity & Ground Detection)
        verticalVelocity += gravity * Time.deltaTime;
        float deltaY = verticalVelocity * Time.deltaTime;

        Vector3 nextPos = transform.position + new Vector3(0f, deltaY, deltaZ);

        // SphereCast down for reliable ground collision across tile seams (ignoring triggers and ship's own layer)
        RaycastHit hit;
        int mask = groundLayer.value & ~(1 << 2);
        Vector3 castOrigin = new Vector3(nextPos.x, transform.position.y + 0.45f, nextPos.z);
        bool hasRoadBelow = Physics.SphereCast(castOrigin, 0.25f, Vector3.down, out hit, 1.3f, mask, QueryTriggerInteraction.Ignore);

        if (hasRoadBelow && verticalVelocity <= 0f)
        {
            // Contact with road surface (allow slight snap tolerance while already grounded)
            float roadSurfaceY = hit.point.y + groundHeightOffset;
            float snapTolerance = isGrounded ? 0.08f : 0.0f;
            if (nextPos.y <= roadSurfaceY + snapTolerance)
            {
                nextPos.y = roadSurfaceY;
                verticalVelocity = 0f;
                isGrounded = true;

                RoadSegment seg = hit.collider.GetComponent<RoadSegment>();
                if (seg != null)
                {
                    if (seg.tileType == TileType.Boost) TriggerBoost();
                    else if (seg.tileType == TileType.Hazard) TriggerHazardSlow();
                    else if (seg.tileType == TileType.Finish && GameManager.Instance != null) GameManager.Instance.ClearRoad();
                }
            }
            else
            {
                isGrounded = false;
            }
        }
        else
        {
            isGrounded = false;
        }

        transform.position = nextPos;
    }

    private void UpdateVisuals()
    {
        // Visual roll tilt
        if (visualTransform != null)
        {
            visualTransform.localRotation = Quaternion.Euler(12f, 0f, currentBanking);
        }

        // Thruster flame animation and scale (visible only during acceleration/boost, anchored at rear exhaust)
        if (thrusterObj != null)
        {
            bool showThruster = isAccelerating && !isCrashed;
            if (thrusterObj.activeSelf != showThruster)
            {
                thrusterObj.SetActive(showThruster);
            }

            if (showThruster)
            {
                float speedRatio = Mathf.InverseLerp(minSpeed, 50f, currentSpeed);
                float flicker = Random.Range(0.85f, 1.15f);
                float flameScale = Mathf.Lerp(0.5f, 1.4f, speedRatio) * flicker;
                thrusterObj.transform.localRotation = Quaternion.Euler(80f, 0f, 0f);
                thrusterObj.transform.localScale = new Vector3(1f, flameScale, 1f);
                thrusterObj.transform.localPosition = new Vector3(0f, -0.12f, -0.35f - (0.45f * flameScale));
            }
        }

        // Drop shadow tracking
        if (shadowObj != null)
        {
            RaycastHit hit;
            int mask = groundLayer.value & ~(1 << 2);
            if (Physics.SphereCast(transform.position + Vector3.up * 0.2f, 0.2f, Vector3.down, out hit, 15f, mask, QueryTriggerInteraction.Ignore))
            {
                shadowObj.SetActive(true);
                shadowObj.transform.position = hit.point + Vector3.up * 0.05f;
                float heightAboveRoad = transform.position.y - hit.point.y;
                float shadowScale = Mathf.Clamp(1.0f - (heightAboveRoad * 0.15f), 0.3f, 1.2f);
                shadowObj.transform.localScale = new Vector3(shadowScale, shadowScale, shadowScale);
            }
            else
            {
                shadowObj.SetActive(false); // Deep space abyss below
            }
        }
    }

    private void CheckFallDeath()
    {
        if (transform.position.y < fallDeathThreshold)
        {
            TriggerCrash("Spaceship plunged into the cosmic abyss!");
        }
    }

    public void TriggerBoost()
    {
        boostTimer = 1.6f;
        if (ProceduralAudio.Instance != null)
        {
            ProceduralAudio.Instance.PlayBoost();
        }
    }

    public void TriggerHazardSlow()
    {
        hazardSlowTimer = 1.2f;
    }

    public void TriggerCrash(string reason)
    {
        if (isCrashed || isVictorious) return;
        isCrashed = true;
        isInputLocked = true;

        if (ProceduralAudio.Instance != null)
        {
            ProceduralAudio.Instance.PlayCrash();
        }

        // Hide visual ship and disable thruster
        if (shipRenderer != null) shipRenderer.enabled = false;
        if (thrusterObj != null) thrusterObj.SetActive(false);
        if (shadowObj != null) shadowObj.SetActive(false);

        GameManager.Instance.OnShipCrashed(reason);
    }

    public void OnRoadCleared()
    {
        if (isVictorious || isCrashed) return;
        isVictorious = true;
        isInputLocked = true;

        if (ProceduralAudio.Instance != null)
        {
            ProceduralAudio.Instance.PlayVictory();
        }

        if (GameManager.Instance != null && GameManager.Instance.state != GameState.Cleared)
        {
            GameManager.Instance.ClearRoad();
        }
    }

    private void UpdateVictoryFlight()
    {
        // Smoothly accelerate forward and climb into the stars!
        currentSpeed = Mathf.MoveTowards(currentSpeed, 65f, 35f * Time.deltaTime);
        transform.position += new Vector3(0f, 8f * Time.deltaTime, currentSpeed * Time.deltaTime);
        if (visualTransform != null)
        {
            visualTransform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
        }
    }
}
