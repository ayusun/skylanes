using UnityEngine;

public enum GameState
{
    LevelSelect,
    Ready,
    Playing,
    Cleared,
    Crashed
}

/// <summary>
/// Controls the Skylanes game loop, level selection, scoring, completion check, and state transitions.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("State")]
    public GameState state = GameState.LevelSelect;
    public int currentLevel = 1;

    [Header("Run Stats")]
    public float elapsedTime = 0f;
    public float currentSpeed = 0f;
    public float topSpeed = 0f;
    public float progressPercent = 0f;
    public string crashReason = "";

    private float trackTotalZ = 520f;
    private float bestTime = float.MaxValue;
    private bool hasStartedMoving = false;

    public float BestTime => bestTime;
    public int TotalLevels => RoadBuilder.Levels.Length;
    public float TrackTotalZ => trackTotalZ;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        bestTime = GetBestTime(currentLevel);
    }

    private void Start()
    {
        OpenLevelSelector();
    }

    public float GetBestTime(int level)
    {
        return PlayerPrefs.GetFloat($"Skylanes_BestTime_L{level}", 999.99f);
    }

    public bool IsLevelCleared(int level)
    {
        return PlayerPrefs.GetInt($"Skylanes_Cleared_L{level}", 0) == 1;
    }

    public void OpenLevelSelector()
    {
        state = GameState.LevelSelect;
        elapsedTime = 0f;
        topSpeed = 0f;
        progressPercent = 0f;
        crashReason = "";
        hasStartedMoving = false;

        if (RoadBuilder.Instance != null)
        {
            RoadBuilder.Instance.BuildTrack(currentLevel);
            trackTotalZ = RoadBuilder.Instance.FinishZ;
        }

        if (ShipController.Instance != null)
        {
            ShipController.Instance.ResetToStart();
        }
    }

    public void SelectLevel(int level)
    {
        currentLevel = Mathf.Clamp(level, 1, TotalLevels);
        bestTime = GetBestTime(currentLevel);

        if (RoadBuilder.Instance != null)
        {
            RoadBuilder.Instance.BuildTrack(currentLevel);
            trackTotalZ = RoadBuilder.Instance.FinishZ;
        }

        StartGame();
    }

    public void NextLevel()
    {
        if (currentLevel < TotalLevels)
        {
            SelectLevel(currentLevel + 1);
        }
        else
        {
            OpenLevelSelector();
        }
    }

    public void StartGame()
    {
        state = GameState.Playing;
        elapsedTime = 0f;
        topSpeed = 0f;
        progressPercent = 0f;
        crashReason = "";
        hasStartedMoving = false;
        bestTime = GetBestTime(currentLevel);

        if (RoadBuilder.Instance != null)
        {
            trackTotalZ = RoadBuilder.Instance.FinishZ;
            if (trackTotalZ <= 0) trackTotalZ = 520f;
        }

        if (ShipController.Instance != null)
        {
            ShipController.Instance.ResetToStart();
        }

        LevelDefinition info = RoadBuilder.GetLevelInfo(currentLevel);
        Debug.Log($"Level {currentLevel} Started: {info.planetName} - {info.levelName} ({trackTotalZ:F0}m)");
    }

    private void Update()
    {
        // Level selector shortcuts when on LevelSelect screen
        if (state == GameState.LevelSelect)
        {
            for (int i = 1; i <= TotalLevels && i <= 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i))
                {
                    SelectLevel(i);
                    return;
                }
            }
            if (TotalLevels >= 10 && (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)))
            {
                SelectLevel(10);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                SelectLevel(currentLevel);
                return;
            }
            return;
        }

        // Global hotkey: Press [L] or [Escape] to open Level Selector
        if (Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.Escape))
        {
            OpenLevelSelector();
            return;
        }

        // Global hotkey: Press [R] to restart current level anytime
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
            return;
        }

        if (state == GameState.Playing)
        {
            if (ShipController.Instance != null)
            {
                currentSpeed = ShipController.Instance.CurrentSpeed;
                if (currentSpeed > 0.2f) hasStartedMoving = true;
                if (currentSpeed > topSpeed) topSpeed = currentSpeed;

                if (hasStartedMoving)
                {
                    elapsedTime += Time.deltaTime;
                }

                float shipZ = ShipController.Instance.transform.position.z;
                progressPercent = Mathf.Clamp01(shipZ / trackTotalZ) * 100f;

                // Check finish line threshold
                if (shipZ >= trackTotalZ - 1.0f)
                {
                    ClearRoad();
                }
            }
        }
    }

    public void ClearRoad()
    {
        if (state == GameState.Cleared || state == GameState.Crashed) return;

        state = GameState.Cleared;
        progressPercent = 100f;

        PlayerPrefs.SetInt($"Skylanes_Cleared_L{currentLevel}", 1);
        if (elapsedTime < bestTime)
        {
            bestTime = elapsedTime;
            PlayerPrefs.SetFloat($"Skylanes_BestTime_L{currentLevel}", bestTime);
        }
        PlayerPrefs.Save();

        if (ShipController.Instance != null)
        {
            ShipController.Instance.OnRoadCleared();
        }

        if (CameraController.Instance != null)
        {
            CameraController.Instance.Shake(0.5f, 0.15f);
        }

        Debug.Log($"★ LEVEL {currentLevel} CLEARED! ★ Time: {elapsedTime:F2}s, Top Speed: {topSpeed * 3.6f:F0} km/h");
    }

    public void OnRoadCleared()
    {
        ClearRoad();
    }

    public void OnShipCrashed(string reason)
    {
        if (state == GameState.Crashed || state == GameState.Cleared) return;

        state = GameState.Crashed;
        crashReason = reason;

        if (CameraController.Instance != null)
        {
            CameraController.Instance.Shake(0.8f, 0.45f);
        }

        Debug.Log($"Ship Crashed: {reason}");
    }

    public void RestartGame()
    {
        if (RoadBuilder.Instance != null)
        {
            RoadBuilder.Instance.BuildTrack(currentLevel);
        }
        StartGame();
    }
}
