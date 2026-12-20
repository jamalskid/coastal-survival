using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ForageInstaller
{
    const string Folder="Assets/Assets/Environment/Expedition";
    public static void Install()
    {
        if(GameObject.Find("Berry patches")) return;
        var ground=GameObject.Find("Walkable terrain").GetComponent<MeshCollider>();
        var foliage=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Assets/Environment/CoastalGround/BroadleafCrown.asset");
        var leaf=AssetDatabase.LoadAssetAtPath<Material>("Assets/Assets/Environment/CoastalGround/Leaf Sage.mat");
        var berry=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ColorUtility.TryParseHtmlString("#B95140",out Color color);
        berry.SetColor("_BaseColor",color);berry.SetFloat("_Smoothness",.43f);
        AssetDatabase.CreateAsset(berry,Folder+"/Berry red.mat");
        var temp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var sphere=temp.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(temp);
        var rng=new System.Random(274);
        var combine=new CombineInstance[18];
        for(int i=0;i<18;i++) {
            float a=i*2.39996f,r=.42f+(float)rng.NextDouble()*.27f;
            Vector3 p=new Vector3(Mathf.Cos(a)*r,.37f+(float)rng.NextDouble()*.4f,Mathf.Sin(a)*r);
            float s=.115f+(float)rng.NextDouble()*.045f;
            combine[i]=new CombineInstance {mesh=sphere,transform=Matrix4x4.TRS(p,Quaternion.identity,Vector3.one*s)};
        }
        var cluster=new Mesh();cluster.name="BerryCluster";cluster.CombineMeshes(combine,true,true);
        AssetDatabase.CreateAsset(cluster,Folder+"/BerryCluster.asset");
        var root=new GameObject("Berry patches");
        Vector2[] locations={new Vector2(-3,-5),new Vector2(5,-4),new Vector2(-8,2),new Vector2(7,7),
            new Vector2(-7,10),new Vector2(12,-8),new Vector2(-15,-10),new Vector2(15,12),
            new Vector2(-18,15),new Vector2(4,22),new Vector2(-21,3),new Vector2(20,-16)};
        int count=0;
        foreach(var p in locations) {
            Vector3 at=new Vector3(p.x,20,p.y);
            if(!ground.Raycast(new Ray(at,Vector3.down),out RaycastHit hit,35)) continue;
            bool clear=true;
            foreach(var c in Physics.OverlapSphere(hit.point+Vector3.up*.5f,.9f))
                if(c!=ground) {clear=false;break;}
            if(!clear) continue;
            var bush=new GameObject("Berry patch");bush.transform.SetParent(root.transform,false);
            bush.transform.position=hit.point;bush.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);
            var plant=new GameObject("Foliage",typeof(MeshFilter),typeof(MeshRenderer));
            plant.transform.SetParent(bush.transform,false);plant.transform.localPosition=new Vector3(0,.32f,0);
            plant.transform.localScale=new Vector3(.62f,.38f,.62f);
            plant.GetComponent<MeshFilter>().sharedMesh=foliage;plant.GetComponent<MeshRenderer>().sharedMaterial=leaf;
            var fruit=new GameObject("Berries",typeof(MeshFilter),typeof(MeshRenderer));
            fruit.transform.SetParent(bush.transform,false);
            fruit.GetComponent<MeshFilter>().sharedMesh=cluster;fruit.GetComponent<MeshRenderer>().sharedMaterial=berry;
            var col=bush.AddComponent<SphereCollider>();col.center=new Vector3(0,.4f,0);col.radius=.75f;
            var forage=bush.AddComponent<ForageBush>();var so=new SerializedObject(forage);
            so.FindProperty("persistentId").stringValue="berry-"+count++;
            so.FindProperty("berries").objectReferenceValue=fruit;so.ApplyModifiedPropertiesWithoutUndo();
        }
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
}

