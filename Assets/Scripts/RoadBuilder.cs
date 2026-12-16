using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct LevelDefinition
{
    public int levelNumber;
    public string planetName;
    public string levelName;
    public string subtitle;
    public string difficulty;
    public Color skyColor;
    public Color roadTint;
    public Color accentColor;
}

/// <summary>
/// Builds and manages the Skylanes floating 3D track across 10 planetary levels:
/// Levels 1-2: Mercury | 3-4: Venus | 5-6: Earth | 7-8: Mars | 9-10: Jupiter.
/// Each track spans 209 rows (520m) with gaps, boost pads, hazards, obstacles, and a Finish Gate Arch.
/// </summary>
public class RoadBuilder : MonoBehaviour
{
    public static RoadBuilder Instance { get; private set; }

    public static readonly LevelDefinition[] Levels = new LevelDefinition[]
    {
        // 1-2: Mercury
        new LevelDefinition
        {
            levelNumber = 1, planetName = "Mercury", levelName = "Sunward Orbit",
            subtitle = "Training gaps, steering lanes & solar boost canyon", difficulty = "EASY",
            skyColor = new Color(0.07f, 0.03f, 0.02f),
            roadTint = new Color(0.95f, 0.72f, 0.45f),
            accentColor = new Color(1.0f, 0.62f, 0.22f)
        },
        new LevelDefinition
        {
            levelNumber = 2, planetName = "Mercury", levelName = "Crater Run",
            subtitle = "Twin outer bridges, crater splits & solar leaps", difficulty = "EASY",
            skyColor = new Color(0.08f, 0.035f, 0.015f),
            roadTint = new Color(1.0f, 0.65f, 0.35f),
            accentColor = new Color(1.0f, 0.55f, 0.18f)
        },
        // 3-4: Venus
        new LevelDefinition
        {
            levelNumber = 3, planetName = "Venus", levelName = "Cloudline Drift",
            subtitle = "Sulfur cloud weaves, dual highways & crossovers", difficulty = "NORMAL",
            skyColor = new Color(0.08f, 0.06f, 0.015f),
            roadTint = new Color(1.0f, 0.88f, 0.45f),
            accentColor = new Color(1.0f, 0.84f, 0.25f)
        },
        new LevelDefinition
        {
            levelNumber = 4, planetName = "Venus", levelName = "Acid Storm",
            subtitle = "Hazard storm corridors & boost-assisted leaps", difficulty = "NORMAL",
            skyColor = new Color(0.07f, 0.055f, 0.01f),
            roadTint = new Color(0.92f, 0.82f, 0.38f),
            accentColor = new Color(0.95f, 0.78f, 0.15f)
        },
        // 5-6: Earth
        new LevelDefinition
        {
            levelNumber = 5, planetName = "Earth", levelName = "Orbital Ring",
            subtitle = "High-orbit cyberway with balanced barricade slaloms", difficulty = "MEDIUM",
            skyColor = new Color(0.015f, 0.035f, 0.10f),
            roadTint = new Color(0.55f, 0.85f, 1.0f),
            accentColor = new Color(0.0f, 0.85f, 1.0f)
        },
        new LevelDefinition
        {
            levelNumber = 6, planetName = "Earth", levelName = "Stratosphere Leap",
            subtitle = "Dark orbital segments, double jumps & boost rails", difficulty = "MEDIUM",
            skyColor = new Color(0.01f, 0.045f, 0.12f),
            roadTint = new Color(0.45f, 0.80f, 1.0f),
            accentColor = new Color(0.15f, 0.92f, 1.0f)
        },
        // 7-8: Mars
        new LevelDefinition
        {
            levelNumber = 7, planetName = "Mars", levelName = "Valles Marineris",
            subtitle = "Red canyon bridges, checkerboard pads & barricades", difficulty = "HARD",
            skyColor = new Color(0.09f, 0.02f, 0.025f),
            roadTint = new Color(1.0f, 0.55f, 0.42f),
            accentColor = new Color(1.0f, 0.38f, 0.24f)
        },
        new LevelDefinition
        {
            levelNumber = 8, planetName = "Mars", levelName = "Dust Devil Blitz",
            subtitle = "Precision island hops, hazard strips & canyon chasms", difficulty = "HARD",
            skyColor = new Color(0.10f, 0.025f, 0.02f),
            roadTint = new Color(0.96f, 0.48f, 0.36f),
            accentColor = new Color(1.0f, 0.32f, 0.18f)
        },
        // 9-10: Jupiter
        new LevelDefinition
        {
            levelNumber = 9, planetName = "Jupiter", levelName = "Storm Eye",
            subtitle = "Tightrope boost beams, storm shifts & slalom blitz", difficulty = "EXPERT",
            skyColor = new Color(0.055f, 0.02f, 0.10f),
            roadTint = new Color(0.84f, 0.62f, 1.0f),
            accentColor = new Color(0.78f, 0.45f, 1.0f)
        },
        new LevelDefinition
        {
            levelNumber = 10, planetName = "Jupiter", levelName = "Great Red Finale",
            subtitle = "Hyperdrive boost chains, narrow rails & mega-chasms", difficulty = "EXPERT",
            skyColor = new Color(0.07f, 0.015f, 0.085f),
            roadTint = new Color(0.92f, 0.55f, 0.96f),
            accentColor = new Color(0.95f, 0.38f, 0.90f)
        }
    };

    [Header("Track Configuration")]
    public int currentLevel = 1;
    public int totalRows = 209;     // 208 * 2.5 = 520m
    public int laneCount = 5;       // -2, -1, 0, 1, 2
    public float laneWidth = 1.6f;
    public float rowLength = 2.5f;
    public float tileThickness = 0.4f;

    [Header("Sprites")]
    public Sprite roadNormalSprite;
    public Sprite roadDarkSprite;
    public Sprite roadBoostSprite;
    public Sprite roadHazardSprite;
    public Sprite roadFinishSprite;
    public Sprite obstacleSprite;
    public Sprite finishArchSprite;

    [Header("Materials (Optional fallback)")]
    public Material roadMaterial;
    public Material obstacleMaterial;

    private readonly List<GameObject> spawnedTiles = new List<GameObject>();
    private float finishZ = 520f;
    private bool hasBuiltOnce = false;
    private LevelDefinition activeTheme;

    public float FinishZ => (totalRows - 1) * rowLength;
    public float StartZ => 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        finishZ = (totalRows - 1) * rowLength;
        activeTheme = GetLevelInfo(currentLevel);
    }

    private void Start()
    {
        if (!hasBuiltOnce)
        {
            BuildTrack(currentLevel);
        }
    }

    public static LevelDefinition GetLevelInfo(int levelNumber)
    {
        int idx = Mathf.Clamp(levelNumber - 1, 0, Levels.Length - 1);
        return Levels[idx];
    }

    private void LoadSpritesIfNull()
    {
        if (roadNormalSprite == null) roadNormalSprite = ShipController.LoadSpriteResourceOrFile("road_tile.png");
        if (roadDarkSprite == null) roadDarkSprite = ShipController.LoadSpriteResourceOrFile("road_tile_dark.png");
        if (roadBoostSprite == null) roadBoostSprite = ShipController.LoadSpriteResourceOrFile("road_tile_boost.png");
        if (roadHazardSprite == null) roadHazardSprite = ShipController.LoadSpriteResourceOrFile("road_tile_hazard.png");
        if (roadFinishSprite == null) roadFinishSprite = ShipController.LoadSpriteResourceOrFile("road_tile_finish.png");
        if (obstacleSprite == null) obstacleSprite = ShipController.LoadSpriteResourceOrFile("obstacle.png");
        if (finishArchSprite == null) finishArchSprite = ShipController.LoadSpriteResourceOrFile("finish_arch.png");
    }

    private static Material CreateSafeMaterial()
    {
        Shader shader = Shader.Find("Standard")
            ?? Shader.Find("Universal Render Pipeline/Lit")
            ?? Shader.Find("Mobile/Diffuse")
            ?? Shader.Find("Diffuse")
            ?? Shader.Find("Unlit/Texture")
            ?? Shader.Find("Sprites/Default");
        return new Material(shader);
    }

    public void ClearTrack()
    {
        foreach (var tile in spawnedTiles)
        {
            if (tile != null) Destroy(tile);
        }
        spawnedTiles.Clear();
    }

    public void BuildTrack()
    {
        BuildTrack(currentLevel);
    }

    public void BuildTrack(int levelNumber)
    {
        currentLevel = Mathf.Clamp(levelNumber, 1, Levels.Length);
        activeTheme = GetLevelInfo(currentLevel);

        ApplyPlanetAtmosphere(activeTheme);
        ClearTrack();
        LoadSpritesIfNull();

        finishZ = (totalRows - 1) * rowLength;

        for (int row = 0; row < totalRows; row++)
        {
            float zPos = row * rowLength;
            GenerateRowForLevel(currentLevel, row, zPos);
        }

        SpawnFinishArch(finishZ - 2f);
        hasBuiltOnce = true;

        Debug.Log($"Skylanes Level {currentLevel} ({activeTheme.planetName}: {activeTheme.levelName}) built: {totalRows} rows, finish at Z={finishZ}m");
    }

    private void ApplyPlanetAtmosphere(LevelDefinition theme)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.backgroundColor = theme.skyColor;
            if (cam.farClipPlane < 700f) cam.farClipPlane = 700f;
        }
        RenderSettings.fog = false;
        RenderSettings.fogColor = theme.skyColor;

        PlanetBackdrop backdrop = PlanetBackdrop.EnsureExists();
        if (backdrop != null)
        {
            backdrop.SetPlanetForLevel(theme);
        }
    }

    private void GenerateRowForLevel(int level, int row, float zPos)
    {
        // Safe starting pad (rows 0..9) and final finish runway (rows 200..208)
        if (row < 10)
        {
            SpawnLaneRange(-2, 2, row, zPos, (level == 5 || level == 6 || level == 9) ? TileType.Dark : TileType.Normal);
            return;
        }
        if (row >= totalRows - 9)
        {
            TileType endType = (row >= totalRows - 5) ? TileType.Finish : TileType.Normal;
            SpawnLaneRange(-2, 2, row, zPos, endType);
            return;
        }

        switch (level)
        {
            case 1: GenerateLevel1Row(row, zPos); break; // Mercury 1
            case 2: GenerateLevel2Row(row, zPos); break; // Mercury 2
            case 3: GenerateLevel3Row(row, zPos); break; // Venus 1
            case 4: GenerateLevel4Row(row, zPos); break; // Venus 2
            case 5: GenerateLevel5Row(row, zPos); break; // Earth 1
            case 6: GenerateLevel6Row(row, zPos); break; // Earth 2
            case 7: GenerateLevel7Row(row, zPos); break; // Mars 1
            case 8: GenerateLevel8Row(row, zPos); break; // Mars 2
            case 9: GenerateLevel9Row(row, zPos); break; // Jupiter 1
            case 10: GenerateLevel10Row(row, zPos); break; // Jupiter 2
            default: GenerateLevel1Row(row, zPos); break;
        }
    }

    // LEVEL 1 (Mercury 1): Sunward Orbit
    private void GenerateLevel1Row(int row, float zPos)
    {
        if (row < 18) SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
        else if (row <= 19) { /* Training jump gap */ }
        else if (row < 35) SpawnLaneRange(-1, 1, row, zPos, TileType.Normal);
        else if (row <= 36)
        {
            SpawnTile(-2, row, zPos, TileType.Normal);
            SpawnTile(-1, row, zPos, TileType.Normal);
            SpawnTile(1, row, zPos, TileType.Normal);
            SpawnTile(2, row, zPos, TileType.Normal);
        }
        else if (row < 52) SpawnLaneRange(-2, 0, row, zPos, TileType.Normal);
        else if (row <= 53) { /* Jump gap */ }
        else if (row < 70) SpawnLaneRange(0, 2, row, zPos, TileType.Dark);
        else if (row < 92)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
            if (row == 75) SpawnObstacle(0, zPos);
            if (row == 81) { SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); }
            if (row == 87) { SpawnObstacle(-2, zPos); SpawnObstacle(0, zPos); }
        }
        else if (row < 102)
        {
            SpawnTile(-1, row, zPos, TileType.Normal);
            SpawnTile(0, row, zPos, TileType.Boost);
            SpawnTile(1, row, zPos, TileType.Normal);
        }
        else if (row <= 105) { /* Solar boost canyon */ }
        else if (row < 126)
        {
            if (row % 2 == 0) { SpawnTile(-1, row, zPos, TileType.Normal); SpawnTile(1, row, zPos, TileType.Normal); }
            else SpawnTile(0, row, zPos, TileType.Normal);
        }
        else if (row <= 127) { /* Gap */ }
        else if (row < 150)
        {
            SpawnTile(-2, row, zPos, TileType.Hazard);
            SpawnTile(-1, row, zPos, TileType.Normal);
            SpawnTile(0, row, zPos, TileType.Normal);
            SpawnTile(1, row, zPos, TileType.Normal);
            SpawnTile(2, row, zPos, TileType.Hazard);
        }
        else if (row < 174)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
            if (row == 156) SpawnObstacle(0, zPos);
            if (row == 163) { SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); }
            if (row == 170) { SpawnObstacle(-2, zPos); SpawnObstacle(2, zPos); }
        }
        else if (row <= 175) { /* Gap */ }
        else SpawnLaneRange(-1, 1, row, zPos, TileType.Normal);
    }

    // LEVEL 2 (Mercury 2): Crater Run
    private void GenerateLevel2Row(int row, float zPos)
    {
        if (row < 34)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
            if (row == 18 || row == 28) { SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); }
        }
        else if (row <= 35) { /* Crater gap */ }
        else if (row < 66)
        {
            SpawnTile(-2, row, zPos, TileType.Normal);
            SpawnTile(-1, row, zPos, TileType.Normal);
            SpawnTile(1, row, zPos, TileType.Normal);
            SpawnTile(2, row, zPos, TileType.Normal);
            if (row == 46) SpawnObstacle(-1, zPos);
            if (row == 56) SpawnObstacle(1, zPos);
        }
        else if (row <= 67) { /* Gap */ }
        else if (row < 92)
        {
            SpawnTile(-1, row, zPos, TileType.Dark);
            SpawnTile(0, row, zPos, row >= 84 ? TileType.Boost : TileType.Normal);
            SpawnTile(1, row, zPos, TileType.Dark);
        }
        else if (row <= 95) { /* Solar chasm */ }
        else if (row < 130)
        {
            int shift = ((row / 8) % 2 == 0) ? -1 : 1;
            SpawnLaneRange(shift - 1, shift + 1, row, zPos, TileType.Normal);
            if (row % 11 == 0) SpawnObstacle(shift, zPos);
        }
        else if (row <= 131) { /* Gap */ }
        else if (row < 164)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row == 140) { SpawnObstacle(-2, zPos); SpawnObstacle(0, zPos); }
            if (row == 148) { SpawnObstacle(0, zPos); SpawnObstacle(2, zPos); }
            if (row == 156) { SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); }
        }
        else if (row < 176)
        {
            SpawnTile(-1, row, zPos, TileType.Normal);
            SpawnTile(0, row, zPos, TileType.Boost);
            SpawnTile(1, row, zPos, TileType.Normal);
        }
        else if (row <= 178) { /* Final crater jump */ }
        else SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
    }

    // LEVEL 3 (Venus 1): Cloudline Drift
    private void GenerateLevel3Row(int row, float zPos)
    {
        if (row < 36)
        {
            SpawnTile(-2, row, zPos, TileType.Normal);
            SpawnTile(-1, row, zPos, TileType.Normal);
            SpawnTile(1, row, zPos, TileType.Normal);
            SpawnTile(2, row, zPos, TileType.Normal);
            if (row == 20) SpawnObstacle(-2, zPos);
            if (row == 28) SpawnObstacle(2, zPos);
        }
        else if (row <= 37) { /* Gap */ }
        else if (row < 62)
        {
            int shift = ((row / 6) % 3) - 1;
            SpawnLaneRange(shift - 1, shift + 1, row, zPos, TileType.Normal);
        }
        else if (row <= 64) { /* Cloud gap */ }
        else if (row < 94)
        {
            if ((row / 6) % 2 == 0)
            {
                SpawnTile(-2, row, zPos, TileType.Normal);
                SpawnTile(2, row, zPos, TileType.Normal);
            }
            else
            {
                SpawnTile(-1, row, zPos, TileType.Dark);
                SpawnTile(1, row, zPos, TileType.Dark);
            }
        }
        else if (row <= 95) { /* Gap */ }
        else if (row < 126)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
            if (row % 6 == 0)
            {
                int blocked = ((row / 6) % 3) - 1;
                SpawnObstacle(blocked, zPos);
                SpawnObstacle(blocked == 0 ? 2 : 0, zPos);
            }
        }
        else if (row <= 128) { /* Gap */ }
        else if (row < 156)
        {
            SpawnTile(-2, row, zPos, TileType.Boost);
            SpawnTile(-1, row, zPos, TileType.Hazard);
            SpawnTile(0, row, zPos, TileType.Normal);
            SpawnTile(1, row, zPos, TileType.Hazard);
            SpawnTile(2, row, zPos, TileType.Boost);
        }
        else if (row <= 159) { /* Long leap */ }
        else if (row < 186)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row == 168 || row == 178) { SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); }
        }
        else if (row <= 187) { /* Gap */ }
        else SpawnLaneRange(-1, 1, row, zPos, TileType.Normal);
    }

    // LEVEL 4 (Venus 2): Acid Storm
    private void GenerateLevel4Row(int row, float zPos)
    {
        if (row < 32)
        {
            SpawnTile(-2, row, zPos, TileType.Hazard);
            SpawnTile(-1, row, zPos, TileType.Normal);
            SpawnTile(0, row, zPos, TileType.Normal);
            SpawnTile(1, row, zPos, TileType.Normal);
            SpawnTile(2, row, zPos, TileType.Hazard);
            if (row == 20) SpawnObstacle(0, zPos);
        }
        else if (row <= 34) { /* Storm gap */ }
        else if (row < 66)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row == 42) { SpawnObstacle(-2, zPos); SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); }
            if (row == 50) { SpawnObstacle(-1, zPos); SpawnObstacle(0, zPos); SpawnObstacle(2, zPos); }
            if (row == 58) { SpawnObstacle(-2, zPos); SpawnObstacle(1, zPos); SpawnObstacle(2, zPos); }
        }
        else if (row <= 67) { /* Gap */ }
        else if (row < 96)
        {
            SpawnTile(-1, row, zPos, TileType.Hazard);
            SpawnTile(0, row, zPos, row >= 84 ? TileType.Boost : TileType.Normal);
            SpawnTile(1, row, zPos, TileType.Hazard);
        }
        else if (row <= 99) { /* Acid canyon jump */ }
        else if (row < 134)
        {
            if ((row / 5) % 2 == 0)
            {
                SpawnLaneRange(-2, 0, row, zPos, TileType.Normal);
                if (row % 10 == 2) SpawnObstacle(-1, zPos);
            }
            else
            {
                SpawnLaneRange(0, 2, row, zPos, TileType.Normal);
                if (row % 10 == 7) SpawnObstacle(1, zPos);
            }
        }
        else if (row <= 135) { /* Gap */ }
        else if (row < 168)
        {
            int boostLane = ((row / 4) % 3) - 1;
            for (int lane = -2; lane <= 2; lane++)
            {
                SpawnTile(lane, row, zPos, lane == boostLane ? TileType.Boost : TileType.Hazard);
            }
        }
        else if (row <= 171) { /* Storm leap */ }
        else if (row < 188)
        {
            SpawnLaneRange(-1, 1, row, zPos, TileType.Normal);
            if (row == 179) SpawnObstacle(0, zPos);
        }
        else if (row <= 189) { /* Gap */ }
        else SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
    }

    // LEVEL 5 (Earth 1): Orbital Ring
    private void GenerateLevel5Row(int row, float zPos)
    {
        if (row < 35)
        {
            int shift = ((row / 7) % 3) - 1;
            SpawnLaneRange(shift - 1, shift + 1, row, zPos, TileType.Dark);
            if (row % 9 == 0) SpawnObstacle(shift, zPos);
        }
        else if (row <= 36) { /* Gap */ }
        else if (row < 70)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row == 42) { SpawnObstacle(-2, zPos); SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); }
            if (row == 48) { SpawnObstacle(-1, zPos); SpawnObstacle(0, zPos); SpawnObstacle(2, zPos); }
            if (row == 54) { SpawnObstacle(-2, zPos); SpawnObstacle(0, zPos); SpawnObstacle(1, zPos); }
            if (row == 60) { SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); SpawnObstacle(2, zPos); }
            if (row == 66) { SpawnObstacle(-2, zPos); SpawnObstacle(0, zPos); SpawnObstacle(2, zPos); }
        }
        else if (row <= 72) { /* Gap */ }
        else if (row < 92)
        {
            SpawnTile(-1, row, zPos, TileType.Dark);
            SpawnTile(0, row, zPos, row >= 84 ? TileType.Boost : TileType.Dark);
            SpawnTile(1, row, zPos, TileType.Dark);
        }
        else if (row <= 95) { /* 4-row orbital gap */ }
        else if (row < 112) SpawnLaneRange(-1, 1, row, zPos, TileType.Dark);
        else if (row <= 113) { /* Double jump 1 */ }
        else if (row < 120) SpawnLaneRange(-1, 1, row, zPos, TileType.Normal);
        else if (row <= 121) { /* Double jump 2 */ }
        else if (row < 155)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row % 6 == 0)
            {
                int safe = ((row / 6) % 5) - 2;
                for (int l = -2; l <= 2; l++)
                {
                    if (l != safe && l != safe + 1) SpawnObstacle(l, zPos);
                }
            }
        }
        else if (row < 168)
        {
            SpawnTile(0, row, zPos, TileType.Boost);
            SpawnTile(-1, row, zPos, TileType.Hazard);
            SpawnTile(1, row, zPos, TileType.Hazard);
        }
        else if (row <= 171) { /* Boost jump */ }
        else if (row < 190)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row == 178 || row == 185) { SpawnObstacle(-1, zPos); SpawnObstacle(0, zPos); SpawnObstacle(1, zPos); }
        }
        else if (row <= 191) { /* Final gap */ }
        else SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
    }

    // LEVEL 6 (Earth 2): Stratosphere Leap
    private void GenerateLevel6Row(int row, float zPos)
    {
        if (row < 30)
        {
            SpawnLaneRange(-1, 1, row, zPos, TileType.Dark);
            if (row == 20) SpawnObstacle(0, zPos);
        }
        else if (row <= 32) { /* Gap */ }
        else if (row < 64)
        {
            // Double jump cadence across orbital rings
            int cycle = (row - 33) % 8;
            if (cycle < 5)
            {
                int side = ((row - 33) / 8) % 2 == 0 ? -1 : 1;
                SpawnLaneRange(side - 1, side + 1, row, zPos, TileType.Normal);
            }
        }
        else if (row < 94)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row % 7 == 0)
            {
                SpawnObstacle(-2, zPos);
                SpawnObstacle(0, zPos);
                SpawnObstacle(2, zPos);
            }
            else if (row % 7 == 3)
            {
                SpawnObstacle(-1, zPos);
                SpawnObstacle(1, zPos);
            }
        }
        else if (row < 104)
        {
            SpawnTile(-2, row, zPos, TileType.Boost);
            SpawnTile(0, row, zPos, TileType.Boost);
            SpawnTile(2, row, zPos, TileType.Boost);
        }
        else if (row <= 107) { /* Stratosphere chasm */ }
        else if (row < 142)
        {
            SpawnTile(-2, row, zPos, TileType.Dark);
            SpawnTile(0, row, zPos, TileType.Normal);
            SpawnTile(2, row, zPos, TileType.Dark);
            if (row == 118 || row == 134) SpawnObstacle(0, zPos);
            if (row == 126) { SpawnObstacle(-2, zPos); SpawnObstacle(2, zPos); }
        }
        else if (row <= 144) { /* Gap */ }
        else if (row < 176)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
            if (row == 152 || row == 168) { SpawnObstacle(-2, zPos); SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); SpawnObstacle(2, zPos); }
            if (row == 160) { SpawnObstacle(-1, zPos); SpawnObstacle(0, zPos); SpawnObstacle(1, zPos); }
        }
        else if (row < 186)
        {
            SpawnTile(-1, row, zPos, TileType.Normal);
            SpawnTile(0, row, zPos, TileType.Boost);
            SpawnTile(1, row, zPos, TileType.Normal);
        }
        else if (row <= 189) { /* Final orbital leap */ }
        else SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
    }

    // LEVEL 7 (Mars 1): Valles Marineris
    private void GenerateLevel7Row(int row, float zPos)
    {
        if (row < 30)
        {
            int block = (row - 10) / 6;
            int offset = (row - 10) % 6;
            if (offset < 4)
            {
                int center = (block % 2 == 0) ? -1 : 1;
                SpawnLaneRange(center - 1, center + 1, row, zPos, TileType.Normal);
            }
        }
        else if (row < 60)
        {
            SpawnTile(-2, row, zPos, row % 2 == 0 ? TileType.Normal : TileType.Hazard);
            SpawnTile(-1, row, zPos, row % 2 == 1 ? TileType.Normal : TileType.Dark);
            SpawnTile(0, row, zPos, row % 2 == 0 ? TileType.Normal : TileType.Dark);
            SpawnTile(1, row, zPos, row % 2 == 1 ? TileType.Normal : TileType.Dark);
            SpawnTile(2, row, zPos, row % 2 == 0 ? TileType.Normal : TileType.Hazard);
            if (row == 42 || row == 52) SpawnObstacle(0, zPos);
        }
        else if (row <= 62) { /* Canyon gap */ }
        else if (row < 90)
        {
            if ((row / 4) % 2 == 0)
            {
                SpawnTile(-1, row, zPos, TileType.Normal);
                SpawnTile(0, row, zPos, TileType.Boost);
                SpawnTile(1, row, zPos, TileType.Normal);
            }
            else
            {
                SpawnTile(-2, row, zPos, TileType.Hazard);
                SpawnTile(2, row, zPos, TileType.Hazard);
            }
        }
        else if (row <= 93) { /* Chasm */ }
        else if (row < 130)
        {
            if (row % 8 < 5)
            {
                SpawnTile(0, row, zPos, TileType.Normal);
                SpawnTile(-1, row, zPos, TileType.Hazard);
                SpawnTile(1, row, zPos, TileType.Hazard);
            }
            else if (row % 8 == 5)
            {
                SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
                SpawnObstacle(0, zPos);
            }
        }
        else if (row < 165)
        {
            int cycle = (row - 130) % 7;
            if (cycle < 4)
            {
                SpawnTile(-1, row, zPos, TileType.Boost);
                SpawnTile(0, row, zPos, TileType.Normal);
                SpawnTile(1, row, zPos, TileType.Boost);
            }
        }
        else if (row < 192)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
            if (row == 170) { SpawnObstacle(-2, zPos); SpawnObstacle(0, zPos); SpawnObstacle(2, zPos); }
            if (row == 178) { SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); }
            if (row == 186) { SpawnObstacle(-2, zPos); SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); SpawnObstacle(2, zPos); }
        }
        else if (row <= 193) { /* Final leap */ }
        else SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
    }

    // LEVEL 8 (Mars 2): Dust Devil Blitz
    private void GenerateLevel8Row(int row, float zPos)
    {
        if (row < 36)
        {
            // Zigzag single/double lane red ridges
            int lane = ((row / 5) % 5) - 2;
            SpawnTile(lane, row, zPos, TileType.Normal);
            if (lane < 2) SpawnTile(lane + 1, row, zPos, TileType.Dark);
            if (lane > -2) SpawnTile(lane - 1, row, zPos, TileType.Hazard);
        }
        else if (row <= 38) { /* Gap */ }
        else if (row < 74)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row % 5 == 0)
            {
                int safe = ((row / 5) * 3 % 5) - 2;
                for (int l = -2; l <= 2; l++)
                {
                    if (l != safe) SpawnObstacle(l, zPos);
                }
            }
        }
        else if (row <= 76) { /* Gap */ }
        else if (row < 112)
        {
            // Island hops with central boost
            int phase = (row - 77) % 7;
            if (phase < 4)
            {
                SpawnTile(-1, row, zPos, TileType.Normal);
                SpawnTile(0, row, zPos, TileType.Boost);
                SpawnTile(1, row, zPos, TileType.Normal);
            }
        }
        else if (row <= 115) { /* Dust chasm */ }
        else if (row < 152)
        {
            SpawnTile(-2, row, zPos, TileType.Hazard);
            SpawnTile(-1, row, zPos, TileType.Normal);
            SpawnTile(1, row, zPos, TileType.Normal);
            SpawnTile(2, row, zPos, TileType.Hazard);
            if (row % 8 == 0) { SpawnObstacle(-1, zPos); SpawnObstacle(2, zPos); }
            if (row % 8 == 4) { SpawnObstacle(-2, zPos); SpawnObstacle(1, zPos); }
        }
        else if (row < 168)
        {
            SpawnTile(0, row, zPos, TileType.Boost);
            SpawnTile(-1, row, zPos, TileType.Normal);
            SpawnTile(1, row, zPos, TileType.Normal);
        }
        else if (row <= 171) { /* Mega leap */ }
        else if (row < 192)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
            if (row == 176 || row == 184) { SpawnObstacle(-2, zPos); SpawnObstacle(0, zPos); SpawnObstacle(2, zPos); }
        }
        else if (row <= 193) { /* Final hop */ }
        else SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
    }

    // LEVEL 9 (Jupiter 1): Storm Eye
    private void GenerateLevel9Row(int row, float zPos)
    {
        if (row < 34)
        {
            SpawnTile(-1, row, zPos, TileType.Dark);
            SpawnTile(0, row, zPos, row >= 24 ? TileType.Boost : TileType.Dark);
            SpawnTile(1, row, zPos, TileType.Dark);
            if (row == 18) SpawnObstacle(0, zPos);
        }
        else if (row <= 37) { /* Storm eye gap */ }
        else if (row < 74)
        {
            // Swirling outer rails with alternating center pads
            SpawnTile(-2, row, zPos, TileType.Dark);
            SpawnTile(2, row, zPos, TileType.Dark);
            if ((row / 6) % 2 == 0)
            {
                SpawnTile(-1, row, zPos, TileType.Hazard);
                SpawnTile(0, row, zPos, TileType.Boost);
                SpawnTile(1, row, zPos, TileType.Hazard);
            }
            if (row % 9 == 0) { SpawnObstacle(-2, zPos); SpawnObstacle(2, zPos); }
        }
        else if (row <= 76) { /* Gap */ }
        else if (row < 114)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row % 5 == 0)
            {
                int open1 = ((row / 5) % 5) - 2;
                int open2 = (open1 + 2 > 2) ? open1 - 2 : open1 + 2;
                for (int l = -2; l <= 2; l++)
                {
                    if (l != open1 && l != open2) SpawnObstacle(l, zPos);
                }
            }
        }
        else if (row <= 117) { /* Boost jump */ }
        else if (row < 156)
        {
            // Narrow tightrope switching lanes every 6 rows
            int lane = ((row / 6) % 3) - 1;
            SpawnTile(lane, row, zPos, TileType.Boost);
            SpawnTile(lane == 0 ? 1 : 0, row, zPos, TileType.Hazard);
        }
        else if (row <= 159) { /* Chasm */ }
        else if (row < 190)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row == 168 || row == 182) { SpawnObstacle(-2, zPos); SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); SpawnObstacle(2, zPos); }
            if (row == 175) { SpawnObstacle(-1, zPos); SpawnObstacle(0, zPos); SpawnObstacle(1, zPos); }
        }
        else if (row <= 192) { /* Final storm jump */ }
        else SpawnLaneRange(-2, 2, row, zPos, TileType.Boost);
    }

    // LEVEL 10 (Jupiter 2): Great Red Finale
    private void GenerateLevel10Row(int row, float zPos)
    {
        if (row < 28)
        {
            SpawnTile(-1, row, zPos, TileType.Dark);
            SpawnTile(0, row, zPos, TileType.Boost);
            SpawnTile(1, row, zPos, TileType.Dark);
            if (row == 18) SpawnObstacle(0, zPos);
        }
        else if (row <= 31) { /* Boost chasm */ }
        else if (row < 64)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Dark);
            if (row % 5 == 0)
            {
                int openLane = ((row / 5) * 2 % 5) - 2;
                for (int l = -2; l <= 2; l++)
                {
                    if (l != openLane) SpawnObstacle(l, zPos);
                }
            }
        }
        else if (row <= 66) { /* Gap */ }
        else if (row < 96)
        {
            int lane = ((row / 6) % 3) - 1;
            SpawnTile(lane, row, zPos, TileType.Boost);
            if (lane > -2) SpawnTile(lane - 1, row, zPos, TileType.Hazard);
            if (lane < 2) SpawnTile(lane + 1, row, zPos, TileType.Hazard);
        }
        else if (row <= 99) { /* Chasm 2 */ }
        else if (row < 136)
        {
            SpawnTile(-2, row, zPos, TileType.Normal);
            SpawnTile(-1, row, zPos, TileType.Boost);
            SpawnTile(1, row, zPos, TileType.Boost);
            SpawnTile(2, row, zPos, TileType.Normal);
            if (row % 8 == 0)
            {
                SpawnObstacle(-2, zPos);
                SpawnObstacle(-1, zPos);
                SpawnObstacle(1, zPos);
                SpawnObstacle(2, zPos);
            }
        }
        else if (row <= 139) { /* Mega gap 3 */ }
        else if (row < 172)
        {
            int phase = (row - 140) % 6;
            if (phase < 3)
            {
                int target = ((row - 140) / 6) % 2 == 0 ? -1 : 1;
                SpawnTile(target, row, zPos, TileType.Boost);
                SpawnTile(0, row, zPos, TileType.Normal);
            }
        }
        else if (row < 194)
        {
            SpawnLaneRange(-2, 2, row, zPos, TileType.Normal);
            if (row == 176) { SpawnObstacle(-2, zPos); SpawnObstacle(-1, zPos); SpawnObstacle(1, zPos); SpawnObstacle(2, zPos); }
            if (row == 182) { SpawnObstacle(-1, zPos); SpawnObstacle(0, zPos); SpawnObstacle(1, zPos); }
            if (row == 188) { SpawnObstacle(-2, zPos); SpawnObstacle(0, zPos); SpawnObstacle(2, zPos); }
        }
        else if (row <= 196) { /* Final victory leap */ }
        else SpawnLaneRange(-2, 2, row, zPos, TileType.Boost);
    }

    private void SpawnLaneRange(int minLane, int maxLane, int row, float zPos, TileType type)
    {
        for (int lane = minLane; lane <= maxLane; lane++)
        {
            SpawnTile(lane, row, zPos, type);
        }
    }

    private void SpawnTile(int lane, int row, float zPos, TileType type)
    {
        float xPos = lane * laneWidth;
        GameObject tileObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tileObj.name = $"Tile_{row}_{lane}_{type}";
        tileObj.transform.parent = transform;
        tileObj.transform.position = new Vector3(xPos, -tileThickness * 0.5f, zPos);
        tileObj.transform.localScale = new Vector3(laneWidth * 0.96f, tileThickness, rowLength * 0.96f);

        BoxCollider boxCol = tileObj.GetComponent<BoxCollider>();
        if (boxCol != null)
        {
            boxCol.size = new Vector3(1f, 1f, 1.0f / 0.96f);
        }

        tileObj.tag = (type == TileType.Boost) ? "BoostPad" : (type == TileType.Finish ? "FinishLine" : "RoadTile");
        RoadSegment seg = tileObj.AddComponent<RoadSegment>();
        seg.tileType = type;
        seg.laneIndex = lane;
        seg.rowIndex = row;

        ApplyTileVisuals(tileObj, type);

        spawnedTiles.Add(tileObj);
    }

    private void ApplyTileVisuals(GameObject tileObj, TileType type)
    {
        Renderer rend = tileObj.GetComponent<Renderer>();
        if (rend == null) return;

        Material mat = CreateSafeMaterial();
        mat.SetFloat("_Glossiness", 0.7f);
        mat.SetFloat("_Metallic", 0.3f);

        Sprite spriteToUse = null;
        Color baseColor = Color.white;
        Color emitColor = Color.black;

        switch (type)
        {
            case TileType.Normal:
                spriteToUse = roadNormalSprite;
                baseColor = activeTheme.roadTint;
                emitColor = activeTheme.accentColor * 0.45f;
                break;
            case TileType.Dark:
                spriteToUse = roadDarkSprite;
                baseColor = activeTheme.roadTint * 0.65f;
                emitColor = activeTheme.accentColor * 0.25f;
                break;
            case TileType.Boost:
                spriteToUse = roadBoostSprite;
                baseColor = new Color(0.1f, 0.85f, 0.35f, 1f);
                emitColor = new Color(0f, 0.9f, 0.4f, 1f);
                break;
            case TileType.Hazard:
                spriteToUse = roadHazardSprite;
                baseColor = new Color(0.95f, 0.65f, 0f, 1f);
                emitColor = new Color(0.8f, 0.4f, 0f, 1f);
                break;
            case TileType.Finish:
                spriteToUse = roadFinishSprite;
                baseColor = new Color(0f, 0.95f, 0.7f, 1f);
                emitColor = new Color(0f, 1.0f, 0.8f, 1f);
                break;
        }

        if (spriteToUse != null && spriteToUse.texture != null)
        {
            mat.mainTexture = spriteToUse.texture;
        }
        mat.color = baseColor;

        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emitColor * 0.4f);
        rend.material = mat;
    }

    private void SpawnObstacle(int lane, float zPos)
    {
        float xPos = lane * laneWidth;
        GameObject obsObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obsObj.name = $"Obstacle_{lane}_{zPos}";
        obsObj.transform.parent = transform;
        obsObj.transform.position = new Vector3(xPos, 0.65f, zPos);
        obsObj.transform.localScale = new Vector3(laneWidth * 0.8f, 1.3f, 0.8f);
        obsObj.tag = "Obstacle";

        BoxCollider obsCol = obsObj.GetComponent<BoxCollider>();
        if (obsCol != null) obsCol.isTrigger = true;

        RoadSegment seg = obsObj.AddComponent<RoadSegment>();
        seg.tileType = TileType.Obstacle;

        Renderer rend = obsObj.GetComponent<Renderer>();
        if (rend != null)
        {
            Material mat = CreateSafeMaterial();
            if (obstacleSprite != null && obstacleSprite.texture != null)
            {
                mat.mainTexture = obstacleSprite.texture;
            }
            mat.color = new Color(1f, 0.15f, 0.25f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.9f, 0.1f, 0.2f) * 0.7f);
            rend.material = mat;
        }

        spawnedTiles.Add(obsObj);
    }

    private void SpawnFinishArch(float zPos)
    {
        GameObject arch = new GameObject("FinishGateArch");
        arch.transform.parent = transform;
        arch.transform.position = new Vector3(0f, 0f, zPos);

        float totalSpan = (laneCount + 0.8f) * laneWidth;
        float archHeight = 4.5f;

        CreatePillar(arch.transform, new Vector3(-totalSpan * 0.5f, archHeight * 0.5f, 0f), new Vector3(0.6f, archHeight, 0.6f));
        CreatePillar(arch.transform, new Vector3(totalSpan * 0.5f, archHeight * 0.5f, 0f), new Vector3(0.6f, archHeight, 0.6f));
        CreatePillar(arch.transform, new Vector3(0f, archHeight, 0f), new Vector3(totalSpan, 0.7f, 0.6f));

        GameObject banner = GameObject.CreatePrimitive(PrimitiveType.Quad);
        banner.name = "FinishHologramBanner";
        banner.transform.parent = arch.transform;
        banner.transform.localPosition = new Vector3(0f, archHeight * 0.55f, 0f);
        banner.transform.localScale = new Vector3(totalSpan * 0.85f, archHeight * 0.7f, 1f);
        Collider bc = banner.GetComponent<Collider>();
        if (bc != null) bc.isTrigger = true;

        RoadSegment bannerSeg = banner.AddComponent<RoadSegment>();
        bannerSeg.tileType = TileType.Finish;

        Renderer rend = banner.GetComponent<Renderer>();
        if (rend != null)
        {
            Material mat = CreateSafeMaterial();
            if (finishArchSprite != null && finishArchSprite.texture != null)
            {
                mat.mainTexture = finishArchSprite.texture;
            }
            mat.color = new Color(0f, 1f, 0.8f, 0.85f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0f, 1f, 0.8f) * 0.6f);
            rend.material = mat;
        }

        spawnedTiles.Add(arch);
    }

    private void CreatePillar(Transform parent, Vector3 localPos, Vector3 localScale)
    {
        GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pillar.transform.parent = parent;
        pillar.transform.localPosition = localPos;
        pillar.transform.localScale = localScale;
        Renderer rend = pillar.GetComponent<Renderer>();
        if (rend != null)
        {
            Material mat = CreateSafeMaterial();
            mat.color = activeTheme.roadTint * 0.55f;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", activeTheme.accentColor * 0.5f);
            rend.material = mat;
        }
    }
}
