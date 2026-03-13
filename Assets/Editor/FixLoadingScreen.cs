using UnityEngine;
using UnityEditor;

public class FixLoadingScreen
{
    public static string Execute()
    {
        var allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        GameObject loadingScreen = null;

        foreach (var go in allObjects)
        {
            if (go.name == "LoadingScreen" && go.scene.isLoaded)
            {
                loadingScreen = go;
                break;
            }
        }

        if (loadingScreen == null)
            return "ERROR: LoadingScreen not found in scene!";

        bool wasBefore = loadingScreen.activeSelf;
        loadingScreen.SetActive(true);
        EditorUtility.SetDirty(loadingScreen);

        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

        return $"LoadingScreen activated (was: {wasBefore}) and scene saved.";
    }
}
