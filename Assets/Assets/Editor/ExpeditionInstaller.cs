using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ExpeditionInstaller
{
    const string Folder="Assets/Assets/Environment/Expedition";
    const string ScenePath="Assets/Scenes/IslandSurvival.unity";
    static void Configure(ResourceNode n,string id,ResourceType type,int amount,float seconds)
    {
        var so=new SerializedObject(n);
        so.FindProperty("persistentId").stringValue=id;
        so.FindProperty("resourceType").enumValueIndex=(int)type;
        so.FindProperty("amount").intValue=amount;
        so.FindProperty("respawnTime").floatValue=seconds;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(n);
    }
    static Material Material(string name,string color,float metal=0,float smooth=.15f)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(m) return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ColorUtility.TryParseHtmlString("#"+color,out Color c);
        m.SetColor("_BaseColor",c);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static GameObject Part(Transform root,string name,Mesh mesh,Material mat,Vector3 p,Vector3 scale)
    {
        var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(root,false);
        o.transform.localPosition=p;o.transform.localScale=scale;
        o.GetComponent<MeshFilter>().sharedMesh=mesh;o.GetComponent<MeshRenderer>().sharedMaterial=mat;return o;
    }
    [MenuItem("Tools/Survival/Install Expedition")]
    public static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath) { Debug.LogError("Open IslandSurvival first.");return; }
        if(GameObject.Find("Expedition Systems")) return;
        System.IO.Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        var world=GameObject.Find("Coastal Landscape");
        if(!world) { Debug.LogError("Coastal Landscape is missing.");return; }
        int count=0;
        foreach(var n in Object.FindObjectsByType<ResourceNode>()) {
            Configure(n,"pickup-"+count++,ResourceType.Wood,5,40);
        }
        var trees=world.transform.Find("Pine groves");
        int i=0;
        foreach(Transform tree in trees) Configure(tree.gameObject.AddComponent<ResourceNode>(),
            "tree-"+i++,ResourceType.Wood,5,100);
        var rocks=world.transform.Find("Rock outcrops");i=0;
        foreach(Transform rock in rocks) {
            if(!rock.GetComponent<Collider>()) {
                var col=rock.gameObject.AddComponent<MeshCollider>();
                col.sharedMesh=rock.GetComponent<MeshFilter>().sharedMesh;col.convex=true;
            }
            Configure(rock.gameObject.AddComponent<ResourceNode>(),"stone-"+i++,ResourceType.Stone,3,90);
        }
        var under=world.transform.Find("Understory");i=0;
        foreach(Transform child in under) if(child.name=="Low shrub") {
            var col=child.gameObject.AddComponent<SphereCollider>();col.radius=1.05f;
            Configure(child.gameObject.AddComponent<ResourceNode>(),"leaf-"+i++,ResourceType.Leaf,4,65);
        }
        var deposits=new GameObject("Mineral deposits");deposits.transform.SetParent(world.transform,false);
        var ground=GameObject.Find("Walkable terrain").GetComponent<MeshCollider>();
        var rockMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Assets/Environment/CoastalGround/CoastalRock.asset");
        var iron=Material("Iron stone","52636A",.28f,.35f);
        var ironVein=Material("Iron seams","9A684A",.15f);
        var sulfur=Material("Sulfur stone","B49A45",.05f);
        var sulfurVein=Material("Sulfur seams","DDC56B",.08f);
        var rng=new System.Random(813);
        for(int kind=0;kind<2;kind++) {
            int placed=0;
            for(int attempt=0;attempt<160 && placed<10;attempt++) {
                float a=(float)rng.NextDouble()*Mathf.PI*2,r=12+(float)rng.NextDouble()*21;
                float x=Mathf.Cos(a)*r,z=Mathf.Sin(a)*r;
                if(Mathf.Abs(x-(3*Mathf.Sin(z*.14f)+.045f*z))<3.2f) continue;
                if(!ground.Raycast(new Ray(new Vector3(x,20,z),Vector3.down),out RaycastHit hit,35)) continue;
                var overlaps=Physics.OverlapSphere(hit.point+Vector3.up*.6f,1.7f);
                bool clear=true;foreach(var c in overlaps) if(c!=ground) { clear=false;break; }
                if(!clear) continue;
                var node=new GameObject(kind==0?"Iron deposit":"Sulfur deposit");
                node.transform.SetParent(deposits.transform,false);node.transform.position=hit.point;
                node.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);
                Part(node.transform,"Main stone",rockMesh,kind==0?iron:sulfur,new Vector3(0,.25f,0),new Vector3(1.15f,1.15f,1.1f));
                for(int j=0;j<3;j++) {
                    float b=j*2.094f;
                    Part(node.transform,"Mineral seam",rockMesh,kind==0?ironVein:sulfurVein,
                        new Vector3(Mathf.Cos(b)*.72f,.19f,Mathf.Sin(b)*.72f),new Vector3(.43f,.7f,.48f));
                }
                var box=node.AddComponent<BoxCollider>();box.size=new Vector3(2.3f,1.2f,2.3f);box.center=new Vector3(0,.45f,0);
                Configure(node.AddComponent<ResourceNode>(),(kind==0?"iron-":"sulfur-")+placed,
                    kind==0?ResourceType.Iron:ResourceType.Sulfur,4,100);
                placed++;
            }
        }
        var water=Material("Spring water","369AA1",.12f,.8f);
        var rim=Material("Spring stone","69736B");
        var spring=new GameObject("Freshwater spring");spring.transform.position=new Vector3(-5.8f,0,-1.8f);
        var temp=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        var cylinder=temp.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(temp);
        Part(spring.transform,"Pool",cylinder,water,new Vector3(0,.13f,0),new Vector3(2.5f,.055f,2.5f));
        for(int j=0;j<12;j++) {
            float a=j*Mathf.PI*2/12;
            Part(spring.transform,"Stone rim",rockMesh,rim,
                new Vector3(Mathf.Cos(a)*1.26f,.10f,Mathf.Sin(a)*1.26f),new Vector3(.48f,.35f,.47f));
        }
        var sc=spring.AddComponent<BoxCollider>();sc.size=new Vector3(2.8f,.5f,2.8f);sc.center=new Vector3(0,.22f,0);
        spring.AddComponent<FreshwaterSpring>();
        var systems=new GameObject("Expedition Systems");systems.AddComponent<SurvivalGame>();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var list=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s=>s.path==ScenePath);list.Insert(0,new EditorBuildSettingsScene(ScenePath,true));
        EditorBuildSettings.scenes=list.ToArray();
        AssetDatabase.SaveAssets();
    }
}

