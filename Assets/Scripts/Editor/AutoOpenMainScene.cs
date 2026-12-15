#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor utility that automatically opens Assets/Scenes/MainGame.unity
/// if Unity starts with an empty/untitled scene, and ensures the Game View
/// is visible and focused when entering Play Mode.
/// </summary>
[InitializeOnLoad]
public static class AutoOpenMainScene
{
    private const string MainScenePath = "Assets/Scenes/MainGame.unity";

    static AutoOpenMainScene()
    {
        EditorApplication.delayCall += CheckAndOpenMainScene;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void CheckAndOpenMainScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(activeScene.path) || activeScene.name == "Untitled" || string.IsNullOrEmpty(activeScene.name))
        {
            if (System.IO.File.Exists(MainScenePath))
            {
                EditorSceneManager.OpenScene(MainScenePath);
                UnityEngine.Debug.Log("[Skylanes] Automatically opened " + MainScenePath);
            }
        }
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            // Focus the Game View so the player sees the running game immediately
            EditorApplication.ExecuteMenuItem("Window/General/Game");
        }
    }
}
#endif
