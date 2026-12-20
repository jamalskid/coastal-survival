using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class OpenSourceValidation
{
    public static void Validate()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/IslandSurvival.unity");
        int missing = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
        var player = GameObject.Find("Player");
        if (missing != 0 || !player || !player.GetComponent<PlayerMovement>() ||
            !player.GetComponentInChildren<ProceduralSurvivor>() ||
            !Object.FindFirstObjectByType<SurvivalGame>())
            throw new System.Exception("Scene validation failed. Missing scripts: " + missing);
        Debug.Log("OPEN_SOURCE_VALIDATION_OK");
    }

    public static void Build()
    {
        Validate();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Scenes/IslandSurvival.unity" },
            locationPathName = System.IO.Path.GetFullPath("../SmokeBuild/CoastalSurvival.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Build failed: " + report.summary.result);
        Debug.Log("OPEN_SOURCE_BUILD_OK");
    }
}
