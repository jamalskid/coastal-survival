using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class OpenSourceExportSetup
{
    const string ScenePath = "Assets/Scenes/IslandSurvival.unity";
    const string Folder = "Assets/Assets/Models/Survivor";

    static Material Material(string name, Color color)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        material.color = color;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Transform Joint(Transform parent, string name, Vector3 position)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    static void Part(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = material;
    }

    [MenuItem("Tools/Open Source/Install Original Survivor")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var player = GameObject.Find("Player");
        if (!player) throw new System.Exception("Player not found");
        var movement = player.GetComponent<PlayerMovement>();
        if (!movement) throw new System.Exception("PlayerMovement not found");
        var old = player.transform.Find("PlayerModel");
        if (old) Object.DestroyImmediate(old.gameObject);
        var prior = player.transform.Find("SurvivorVisual");
        if (prior) Object.DestroyImmediate(prior.gameObject);
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Assets/Models", "Survivor");
        var coat = Material("Coat", new Color(.09f,.32f,.30f));
        var trim = Material("Trim", new Color(.76f,.48f,.17f));
        var skin = Material("Skin", new Color(.61f,.37f,.23f));
        var dark = Material("Leather", new Color(.17f,.13f,.11f));
        var cloth = Material("Cloth", new Color(.22f,.25f,.24f));
        var visual = Joint(player.transform, "SurvivorVisual", Vector3.zero);
        var animator = visual.gameObject.AddComponent<Animator>();
        animator.applyRootMotion = false;
        movement.animator = animator;
        var rig = visual.gameObject.AddComponent<ProceduralSurvivor>();
        Part(visual, "Jacket", PrimitiveType.Capsule, new Vector3(0,1.23f,0), new Vector3(.49f,.23f,.32f), coat);
        Part(visual, "Belt", PrimitiveType.Cube, new Vector3(0,.99f,0), new Vector3(.45f,.09f,.29f), dark);
        Part(visual, "Buckle", PrimitiveType.Cube, new Vector3(0,.99f,.15f), new Vector3(.10f,.075f,.035f), trim);
        Part(visual, "Head", PrimitiveType.Sphere, new Vector3(0,1.70f,.01f), new Vector3(.28f,.34f,.28f), skin);
        Part(visual, "Cap", PrimitiveType.Sphere, new Vector3(0,1.82f,0), new Vector3(.31f,.17f,.31f), dark);
        Part(visual, "Pack", PrimitiveType.Cube, new Vector3(0,1.28f,-.23f), new Vector3(.36f,.43f,.19f), dark);
        Part(visual, "Pack flap", PrimitiveType.Cube, new Vector3(0,1.44f,-.27f), new Vector3(.38f,.13f,.18f), trim);
        foreach (int side in new int[] {-1,1})
        {
            string label = side < 0 ? "Left" : "Right";
            Part(visual, label+" eye", PrimitiveType.Sphere, new Vector3(side*.065f,1.73f,.137f), new Vector3(.035f,.033f,.022f), dark);
            Part(visual, label+" strap", PrimitiveType.Cube, new Vector3(side*.15f,1.29f,.15f), new Vector3(.045f,.33f,.035f), trim);
            var hip = Joint(visual, label+" hip", new Vector3(side*.115f,.96f,0));
            Part(hip, "Thigh", PrimitiveType.Capsule, new Vector3(0,-.22f,0), new Vector3(.19f,.22f,.19f), cloth);
            var knee = Joint(hip, "Knee", new Vector3(0,-.43f,0));
            Part(knee, "Shin", PrimitiveType.Capsule, new Vector3(0,-.20f,0), new Vector3(.16f,.20f,.16f), cloth);
            Part(knee, "Boot", PrimitiveType.Cube, new Vector3(0,-.46f,.055f), new Vector3(.18f,.16f,.32f), dark);
            var shoulder = Joint(visual, label+" shoulder", new Vector3(side*.245f,1.48f,0));
            shoulder.localRotation = Quaternion.Euler(0,0,side*5f);
            Part(shoulder, "Sleeve", PrimitiveType.Capsule, new Vector3(0,-.20f,0), new Vector3(.17f,.22f,.17f), coat);
            Part(shoulder, "Hand", PrimitiveType.Sphere, new Vector3(0,-.43f,0), new Vector3(.13f,.17f,.13f), skin);
            if(side < 0) { rig.leftHip=hip; rig.leftKnee=knee; rig.leftShoulder=shoulder; }
            else { rig.rightHip=hip; rig.rightKnee=knee; rig.rightShoulder=shoulder; }
        }
        EditorUtility.SetDirty(movement);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Original survivor installed in public scene.");
    }
}
