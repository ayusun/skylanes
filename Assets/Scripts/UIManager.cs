using UnityEngine;

/// <summary>
/// Retro sci-fi HUD, Planetary Level Selector (Mercury -> Jupiter), and modal UI system for Skylanes.
/// Features a self-contained OnGUI renderer with cached textures across all resolutions.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    private GUIStyle headerStyle;
    private GUIStyle titleStyle;
    private GUIStyle normalStyle;
    private GUIStyle smallRichStyle;
    private GUIStyle richCenterStyle;
    private GUIStyle boldStyle;
    private GUIStyle victoryStyle;
    private GUIStyle defeatStyle;
    private GUIStyle buttonStyle;
    private GUIStyle smallButtonStyle;
    private GUIStyle levelCardStyle;
    private GUIStyle levelCardHoverStyle;
    private GUIStyle boxStyle;
    private bool stylesInitialized = false;

    private Texture2D texDarkBox;
    private Texture2D texBackdrop;
    private Texture2D texCardBg;
    private Texture2D texCardHoverBg;
    private Texture2D texCyanBar;
    private Texture2D texGreenBar;
    private Texture2D texButton;
    private Texture2D texButtonHover;
    private Texture2D texBorderCyan;
    private Texture2D texBorderGreen;
    private Texture2D texBorderRed;
    private Texture2D texBorderSubtle;

    private Vector2 levelScrollPos = Vector2.zero;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void InitTexturesAndStyles()
    {
        if (stylesInitialized) return;

        texDarkBox = MakeColorTexture(new Color(0.04f, 0.08f, 0.16f, 0.92f));
        texBackdrop = MakeColorTexture(new Color(0.01f, 0.03f, 0.07f, 0.82f));
        texCardBg = MakeColorTexture(new Color(0.06f, 0.13f, 0.25f, 0.94f));
        texCardHoverBg = MakeColorTexture(new Color(0.11f, 0.24f, 0.44f, 0.98f));
        texCyanBar = MakeColorTexture(new Color(0f, 0.85f, 1f, 1f));
        texGreenBar = MakeColorTexture(new Color(0f, 1f, 0.65f, 1f));
        texButton = MakeColorTexture(new Color(0.08f, 0.25f, 0.48f, 0.96f));
        texButtonHover = MakeColorTexture(new Color(0.16f, 0.50f, 0.88f, 1f));

        texBorderCyan = MakeColorTexture(new Color(0f, 0.78f, 1f, 0.85f));
        texBorderGreen = MakeColorTexture(new Color(0f, 1f, 0.7f, 1f));
        texBorderRed = MakeColorTexture(new Color(1f, 0.2f, 0.3f, 1f));
        texBorderSubtle = MakeColorTexture(new Color(0f, 0.5f, 0.8f, 0.5f));

        headerStyle = new GUIStyle
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        headerStyle.normal.textColor = new Color(0f, 0.9f, 1f);

        titleStyle = new GUIStyle
        {
            fontSize = 26,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = new Color(0f, 0.95f, 1f);

        normalStyle = new GUIStyle
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleLeft,
            richText = true
        };
        normalStyle.normal.textColor = new Color(0.85f, 0.92f, 1f);

        smallRichStyle = new GUIStyle(normalStyle)
        {
            fontSize = 12
        };

        richCenterStyle = new GUIStyle(normalStyle)
        {
            alignment = TextAnchor.MiddleCenter
        };

        boldStyle = new GUIStyle
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            richText = true
        };
        boldStyle.normal.textColor = Color.white;

        victoryStyle = new GUIStyle
        {
            fontSize = 30,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        victoryStyle.normal.textColor = new Color(0f, 1f, 0.7f);

        defeatStyle = new GUIStyle
        {
            fontSize = 30,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        defeatStyle.normal.textColor = new Color(1f, 0.2f, 0.3f);

        buttonStyle = new GUIStyle
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.hover.textColor = new Color(0f, 1f, 0.9f);
        buttonStyle.normal.background = texButton;
        buttonStyle.hover.background = texButtonHover;

        smallButtonStyle = new GUIStyle(buttonStyle)
        {
            fontSize = 12
        };

        levelCardStyle = new GUIStyle
        {
            alignment = TextAnchor.MiddleLeft
        };
        levelCardStyle.normal.background = texCardBg;
        levelCardStyle.hover.background = texCardHoverBg;

        levelCardHoverStyle = new GUIStyle(levelCardStyle);
        levelCardHoverStyle.normal.background = texCardHoverBg;

        boxStyle = new GUIStyle();
        boxStyle.normal.background = texDarkBox;

        stylesInitialized = true;
    }

    private Texture2D MakeColorTexture(Color col)
    {
        Texture2D t = new Texture2D(2, 2);
        Color[] cols = new Color[4] { col, col, col, col };
        t.SetPixels(cols);
        t.Apply();
        return t;
    }

    private void OnGUI()
    {
        InitTexturesAndStyles();

        float screenW = Screen.width;
        float screenH = Screen.height;

        if (GameManager.Instance != null && GameManager.Instance.state == GameState.LevelSelect)
        {
            DrawLevelSelectPanel(screenW, screenH);
            return;
        }

        // 1. Top HUD Bar
        DrawTopHUD(screenW);

        // 2. Bottom Controls Bar
        DrawBottomControls(screenW, screenH);

        // 3. Launch hint when stationary at 0 km/h
        if (GameManager.Instance != null && GameManager.Instance.state == GameState.Playing &&
            ShipController.Instance != null && ShipController.Instance.CurrentSpeed < 0.5f &&
            ShipController.Instance.transform.position.z < 1.0f)
        {
            float promptW = 420f;
            float promptH = 44f;
            Rect promptRect = new Rect((screenW - promptW) * 0.5f, screenH * 0.25f, promptW, promptH);
            GUI.Box(promptRect, GUIContent.none, boxStyle);
            DrawBorder(promptRect, texBorderCyan, 2);
            GUI.Label(promptRect, "HOLD [W] OR [▲] TO ACCELERATE", headerStyle);
        }

        // 4. Victory or Defeat Modal Panels
        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.state == GameState.Cleared)
            {
                DrawVictoryPanel(screenW, screenH);
            }
            else if (GameManager.Instance.state == GameState.Crashed)
            {
                DrawCrashPanel(screenW, screenH);
            }
        }
    }

    private string GetPlanetBadgeColor(string planet)
    {
        switch (planet)
        {
            case "Mercury": return "#ffaa44";
            case "Venus": return "#ffe055";
            case "Earth": return "#33d6ff";
            case "Mars": return "#ff6b4a";
            case "Jupiter": return "#cc77ff";
            default: return "#00e5ff";
        }
    }

    private string GetDifficultyColor(string difficulty)
    {
        switch (difficulty)
        {
            case "EASY": return "#00ffaa";
            case "NORMAL": return "#00d8ff";
            case "MEDIUM": return "#ffd24c";
            case "HARD": return "#ff944d";
            default: return "#ff4d6d";
        }
    }

    private void DrawLevelSelectPanel(float screenW, float screenH)
    {
        GUI.DrawTexture(new Rect(0, 0, screenW, screenH), texBackdrop);

        float panelW = Mathf.Min(880f, screenW - 24f);
        float panelH = Mathf.Min(screenH - 24f, 610f);
        float px = (screenW - panelW) * 0.5f;
        float py = (screenH - panelH) * 0.5f;

        GUI.Box(new Rect(px, py, panelW, panelH), GUIContent.none, boxStyle);
        DrawBorder(new Rect(px, py, panelW, panelH), texBorderCyan, 2);

        float y = py + 12f;
        GUI.Label(new Rect(px, y, panelW, 34f), "✦ SKYLANES — SOLAR SYSTEM TOUR ✦", titleStyle);
        y += 34f;
        GUI.Label(new Rect(px, y, panelW, 20f),
            "<color=#90c8ff>Mercury → Venus → Earth → Mars → Jupiter  •  10 Tracks (520m Each)  •  Press [1–9, 0] or Click PLAY</color>",
            richCenterStyle);
        y += 26f;

        int planetCount = RoadBuilder.Levels.Length / 2;
        float planetHeaderH = 20f;
        float cardH = 62f;
        float rowGap = 10f;
        float groupH = planetHeaderH + cardH + rowGap;
        float contentTotalH = planetCount * groupH + 4f;

        float viewX = px + 14f;
        float viewW = panelW - 28f;
        float viewH = panelH - (y - py) - 34f;

        Rect viewRect = new Rect(viewX, y, viewW, viewH);
        bool needsScroll = contentTotalH > viewH;
        Rect contentRect = new Rect(0, 0, needsScroll ? viewW - 18f : viewW, contentTotalH);

        levelScrollPos = GUI.BeginScrollView(viewRect, levelScrollPos, contentRect);

        int activeLvl = GameManager.Instance != null ? GameManager.Instance.currentLevel : 1;
        float colGap = 12f;
        float colW = (contentRect.width - colGap) * 0.5f;

        for (int p = 0; p < planetCount; p++)
        {
            int idxA = p * 2;
            int idxB = p * 2 + 1;
            LevelDefinition lvlA = RoadBuilder.Levels[idxA];
            LevelDefinition lvlB = RoadBuilder.Levels[idxB];

            float gy = p * groupH;
            string pColor = GetPlanetBadgeColor(lvlA.planetName);

            // Planet Section Header
            GUI.Label(new Rect(4f, gy, contentRect.width - 8f, planetHeaderH),
                $"<color={pColor}><b>◆ SECTOR {p + 1}: {lvlA.planetName.ToUpper()}</b></color>   <color=#7fa0c4>(Levels {lvlA.levelNumber} & {lvlB.levelNumber})</color>",
                boldStyle);

            // Draw two side-by-side level cards for this planet
            DrawLevelCard(new Rect(0f, gy + planetHeaderH, colW, cardH), lvlA, activeLvl);
            DrawLevelCard(new Rect(colW + colGap, gy + planetHeaderH, colW, cardH), lvlB, activeLvl);
        }

        GUI.EndScrollView();

        // Footer hint
        GUI.Label(new Rect(px, py + panelH - 28f, panelW, 22f),
            "<color=#8fb3d9>[W/S] Accelerate/Brake  •  [A/D] Steer  •  [SPACE] Jump  •  [L] Levels</color>",
            richCenterStyle);
    }

    private void DrawLevelCard(Rect cardRect, LevelDefinition lvl, int activeLvl)
    {
        bool isSelected = (lvl.levelNumber == activeLvl);
        GUI.Box(cardRect, GUIContent.none, isSelected ? levelCardHoverStyle : levelCardStyle);
        DrawBorder(cardRect, isSelected ? texBorderGreen : texBorderSubtle, isSelected ? 2 : 1);

        string diffColor = GetDifficultyColor(lvl.difficulty);
        string keyLabel = lvl.levelNumber == 10 ? "0" : lvl.levelNumber.ToString();

        // Title line
        GUI.Label(new Rect(cardRect.x + 10f, cardRect.y + 6f, cardRect.width - 84f, 20f),
            $"<b>{lvl.levelNumber}. {lvl.levelName}</b> <color={diffColor}>[{lvl.difficulty}]</color>",
            boldStyle);

        // Subtitle / Record line
        bool cleared = GameManager.Instance != null && GameManager.Instance.IsLevelCleared(lvl.levelNumber);
        float best = GameManager.Instance != null ? GameManager.Instance.GetBestTime(lvl.levelNumber) : 999.99f;
        string statusStr = cleared
            ? $"<color=#00ffaa>★ {best:F2}s</color>  <color=#9ebad8>• {lvl.subtitle}</color>"
            : $"<color=#9ebad8>{lvl.subtitle}</color>";

        GUI.Label(new Rect(cardRect.x + 10f, cardRect.y + 28f, cardRect.width - 86f, 28f),
            statusStr,
            smallRichStyle);

        // Play button
        Rect playBtnRect = new Rect(cardRect.x + cardRect.width - 70f, cardRect.y + 13f, 60f, 36f);
        if (GUI.Button(playBtnRect, $"PLAY\n[{keyLabel}]", smallButtonStyle))
        {
            GameManager.Instance.SelectLevel(lvl.levelNumber);
        }
    }

    private void DrawTopHUD(float screenW)
    {
        float hudW = Mathf.Min(780f, screenW - 30f);
        float hudH = 88f;
        float hudX = (screenW - hudW) * 0.5f;
        float hudY = 12f;

        GUI.Box(new Rect(hudX, hudY, hudW, hudH), GUIContent.none, boxStyle);
        DrawBorder(new Rect(hudX, hudY, hudW, hudH), texBorderCyan, 2);

        int lvlNum = GameManager.Instance != null ? GameManager.Instance.currentLevel : 1;
        int totalLvls = GameManager.Instance != null ? GameManager.Instance.TotalLevels : 10;
        LevelDefinition info = RoadBuilder.GetLevelInfo(lvlNum);
        string pColor = GetPlanetBadgeColor(info.planetName);

        // Top mini-header: Planet + Level name + Levels button
        Rect lvlLabelRect = new Rect(hudX + 15f, hudY + 6f, hudW - 245f, 22f);
        GUI.Label(lvlLabelRect,
            $"<color={pColor}><b>{info.planetName.ToUpper()}</b></color>  •  <color=#00e5ff>LEVEL {lvlNum}/{totalLvls}:</color> <b>{info.levelName.ToUpper()}</b> <color=#8fb3d9>(520m)</color>",
            normalStyle);

        Rect soundBtnRect = new Rect(hudX + hudW - 225f, hudY + 5f, 102f, 24f);
        if (ProceduralAudio.Instance != null && GUI.Button(soundBtnRect,
            ProceduralAudio.Instance.IsMuted ? "SOUND OFF [M]" : "SOUND ON [M]", smallButtonStyle))
        {
            ProceduralAudio.Instance.ToggleMute();
        }

        Rect lvlBtnRect = new Rect(hudX + hudW - 115f, hudY + 5f, 102f, 24f);
        if (GUI.Button(lvlBtnRect, "LEVELS [L]", smallButtonStyle))
        {
            if (GameManager.Instance != null) GameManager.Instance.OpenLevelSelector();
        }

        float speed = 0f;
        bool grounded = true;
        if (ShipController.Instance != null)
        {
            speed = ShipController.Instance.CurrentSpeed * 3.6f;
            grounded = ShipController.Instance.IsGrounded;
        }

        float progress = GameManager.Instance != null ? GameManager.Instance.progressPercent : 0f;
        float time = GameManager.Instance != null ? GameManager.Instance.elapsedTime : 0f;

        float rowY = hudY + 32f;
        float colW = hudW / 3f;

        // Left: Speedometer
        GUI.Label(new Rect(hudX + 15f, rowY, colW - 20f, 22f), $"SPEED: {speed:F0} KM/H", boldStyle);
        float speedRatio = Mathf.InverseLerp(0f, 180f, speed);
        Rect speedBarBg = new Rect(hudX + 15f, rowY + 25f, colW - 30f, 14f);
        GUI.Box(speedBarBg, GUIContent.none, boxStyle);
        Rect speedBarFill = new Rect(speedBarBg.x + 2, speedBarBg.y + 2, (speedBarBg.width - 4) * Mathf.Clamp01(speedRatio), speedBarBg.height - 4);
        GUI.DrawTexture(speedBarFill, texCyanBar);

        // Center: Road Clearance Progress
        GUI.Label(new Rect(hudX + colW + 10f, rowY, colW - 20f, 22f), $"ROAD: {progress:F0}%", boldStyle);
        Rect progBarBg = new Rect(hudX + colW + 10f, rowY + 25f, colW - 20f, 14f);
        GUI.Box(progBarBg, GUIContent.none, boxStyle);
        Rect progBarFill = new Rect(progBarBg.x + 2, progBarBg.y + 2, (progBarBg.width - 4) * Mathf.Clamp01(progress / 100f), progBarBg.height - 4);
        GUI.DrawTexture(progBarFill, texGreenBar);

        // Right: Time & Flight Status
        GUI.Label(new Rect(hudX + colW * 2f + 10f, rowY, colW - 20f, 22f), $"TIME: {time:F1}s", boldStyle);
        string statusText = grounded ? "<color=#00ff88>● ROAD CONTACT</color>" : "<color=#ffcc00>▲ AIRBORNE (JUMP)</color>";
        GUI.Label(new Rect(hudX + colW * 2f + 10f, rowY + 23f, colW - 20f, 20f), statusText, normalStyle);
    }

    private void DrawBottomControls(float screenW, float screenH)
    {
        float barW = Mathf.Min(780f, screenW - 20f);
        float barH = 34f;
        float barX = (screenW - barW) * 0.5f;
        float barY = screenH - barH - 12f;

        GUI.Box(new Rect(barX, barY, barW, barH), GUIContent.none, boxStyle);
        DrawBorder(new Rect(barX, barY, barW, barH), texBorderSubtle, 1);

        GUIStyle tipStyle = new GUIStyle(normalStyle)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 13
        };
        GUI.Label(new Rect(barX, barY, barW, barH),
            "<b>[A/D]</b> Steer   |   <b>[W/S]</b> Throttle/Brake   |   <b>[SPACE]</b> Jump   |   <b>[R]</b> Restart   |   <b>[L]</b> Levels   |   <b>[M]</b> Sound",
            tipStyle);
    }

    private void DrawVictoryPanel(float screenW, float screenH)
    {
        float panelW = 510f;
        float panelH = 345f;
        float px = (screenW - panelW) * 0.5f;
        float py = (screenH - panelH) * 0.5f;

        GUI.DrawTexture(new Rect(0, 0, screenW, screenH), texBackdrop);
        GUI.Box(new Rect(px, py, panelW, panelH), GUIContent.none, boxStyle);
        DrawBorder(new Rect(px, py, panelW, panelH), texBorderGreen, 3);

        int lvlNum = GameManager.Instance.currentLevel;
        int totalLvls = GameManager.Instance.TotalLevels;
        LevelDefinition info = RoadBuilder.GetLevelInfo(lvlNum);
        string pColor = GetPlanetBadgeColor(info.planetName);

        float yOffset = py + 24f;
        string headline = (lvlNum == totalLvls) ? "✦ SOLAR TOUR COMPLETE! ✦" : "✦ ROAD CLEARED! ✦";
        GUI.Label(new Rect(px, yOffset, panelW, 42f), headline, victoryStyle);

        yOffset += 46f;
        string subMsg = (lvlNum == totalLvls)
            ? $"<color={pColor}><b>{info.planetName}</b></color> — {info.levelName} conquered! All {totalLvls} planetary tracks cleared!"
            : $"<color={pColor}><b>{info.planetName}</b></color> — Level {lvlNum}: {info.levelName} conquered!";
        GUI.Label(new Rect(px + 15f, yOffset, panelW - 30f, 24f), subMsg, richCenterStyle);

        yOffset += 38f;
        float time = GameManager.Instance.elapsedTime;
        float topSpd = GameManager.Instance.topSpeed * 3.6f;
        float best = GameManager.Instance.BestTime;

        GUI.Label(new Rect(px + 50f, yOffset, panelW - 100f, 25f), $"Final Clear Time:   <b>{time:F2}s</b>", boldStyle);
        yOffset += 28f;
        GUI.Label(new Rect(px + 50f, yOffset, panelW - 100f, 25f), $"Top Speed:          <b>{topSpd:F0} km/h</b>", boldStyle);
        yOffset += 28f;
        GUI.Label(new Rect(px + 50f, yOffset, panelW - 100f, 25f), $"Best Record Time:   <b>{best:F2}s</b>", boldStyle);

        yOffset += 48f;
        float btnH = 44f;
        if (lvlNum < totalLvls)
        {
            float btnW = 144f;
            float gap = 14f;
            float startX = px + (panelW - (btnW * 3f + gap * 2f)) * 0.5f;
            if (GUI.Button(new Rect(startX, yOffset, btnW, btnH), "NEXT LEVEL", buttonStyle))
            {
                GameManager.Instance.NextLevel();
            }
            if (GUI.Button(new Rect(startX + btnW + gap, yOffset, btnW, btnH), "REPLAY [R]", buttonStyle))
            {
                GameManager.Instance.RestartGame();
            }
            if (GUI.Button(new Rect(startX + (btnW + gap) * 2f, yOffset, btnW, btnH), "LEVELS [L]", buttonStyle))
            {
                GameManager.Instance.OpenLevelSelector();
            }
        }
        else
        {
            float btnW = 180f;
            float gap = 20f;
            float startX = px + (panelW - (btnW * 2f + gap)) * 0.5f;
            if (GUI.Button(new Rect(startX, yOffset, btnW, btnH), "PLAY AGAIN [R]", buttonStyle))
            {
                GameManager.Instance.RestartGame();
            }
            if (GUI.Button(new Rect(startX + btnW + gap, yOffset, btnW, btnH), "LEVELS [L]", buttonStyle))
            {
                GameManager.Instance.OpenLevelSelector();
            }
        }
    }

    private void DrawCrashPanel(float screenW, float screenH)
    {
        float panelW = 460f;
        float panelH = 295f;
        float px = (screenW - panelW) * 0.5f;
        float py = (screenH - panelH) * 0.5f;

        GUI.DrawTexture(new Rect(0, 0, screenW, screenH), texBackdrop);
        GUI.Box(new Rect(px, py, panelW, panelH), GUIContent.none, boxStyle);
        DrawBorder(new Rect(px, py, panelW, panelH), texBorderRed, 3);

        float yOffset = py + 24f;
        GUI.Label(new Rect(px, yOffset, panelW, 40f), "✖ SHIP CRASHED ✖", defeatStyle);

        yOffset += 46f;
        string reason = GameManager.Instance.crashReason;
        if (string.IsNullOrEmpty(reason)) reason = "Lost in the deep space vacuum!";
        GUI.Label(new Rect(px + 20f, yOffset, panelW - 40f, 36f), reason, richCenterStyle);

        yOffset += 46f;
        float progress = GameManager.Instance.progressPercent;
        GUI.Label(new Rect(px + 50f, yOffset, panelW - 100f, 25f), $"Distance Reached:   <b>{progress:F0}%</b>", boldStyle);

        yOffset += 48f;
        float btnW = 175f;
        float gap = 18f;
        float startX = px + (panelW - (btnW * 2f + gap)) * 0.5f;
        if (GUI.Button(new Rect(startX, yOffset, btnW, 44f), "RETRY [R]", buttonStyle))
        {
            GameManager.Instance.RestartGame();
        }
        if (GUI.Button(new Rect(startX + btnW + gap, yOffset, btnW, 44f), "LEVELS [L]", buttonStyle))
        {
            GameManager.Instance.OpenLevelSelector();
        }
    }

    private void DrawBorder(Rect r, Texture2D borderTex, int thickness)
    {
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, thickness), borderTex);
        GUI.DrawTexture(new Rect(r.x, r.y + r.height - thickness, r.width, thickness), borderTex);
        GUI.DrawTexture(new Rect(r.x, r.y, thickness, r.height), borderTex);
        GUI.DrawTexture(new Rect(r.x + r.width - thickness, r.y, thickness, r.height), borderTex);
    }
}
