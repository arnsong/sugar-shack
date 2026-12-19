using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SugarShack.Editor
{
    /// <summary>
    /// First-open setup: creates the main scene, adds it to the build, and sets
    /// the product name. Safe to run again; it only fills in what is missing.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static ProjectSetup()
        {
            EditorApplication.delayCall += EnsureSetup;
        }

        static void EnsureSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[SugarShack] Created " + ScenePath + ". Press Play to start the game.");
            }

            var scenes = EditorBuildSettings.scenes;
            bool listed = false;
            foreach (var s in scenes) if (s.path == ScenePath) listed = true;
            if (!listed)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            if (PlayerSettings.productName != "Sugar Shack")
                PlayerSettings.productName = "Sugar Shack";
        }

        [MenuItem("Sugar Shack/Open Main Scene")]
        static void OpenMainScene()
        {
            EnsureSetup();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Sugar Shack/Erase Save Data")]
        static void EraseSave()
        {
            if (EditorUtility.DisplayDialog("Erase save?", "Delete the Sugar Shack save file and start fresh next time you press Play?", "Erase", "Cancel"))
            {
                SaveSystem.Delete();
                Debug.Log("[SugarShack] Save erased.");
            }
        }
    }
}
