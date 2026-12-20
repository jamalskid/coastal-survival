using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class CoastalSceneBuilder
{
    const string Folder = "Assets/Assets/Environment/CoastalGround";
    const string RootName = "Coastal Landscape";
    static System.Random random;
    static float R(float a,float b) => a+(b-a)*(float)random.NextDouble();
    static float Smooth(float a,float b,float x) {
        float t=Mathf.Clamp01((x-a)/(b-a)); return t*t*(3-2*t);
    }
    static float Height(float x,float z) {
        float r=Mathf.Sqrt(x*x+z*z), a=Mathf.Atan2(z,x);
        float coast=39+2*Mathf.Sin(a*3)+1.5f*Mathf.Cos(a*5);
        float hills=Smooth(13,25,r)*(.25f+1.45f*Mathf.PerlinNoise(x*.067f+14,z*.067f+8));
        return Mathf.Lerp(hills,-3.6f,Smooth(coast-5,coast+4,r));
    }
    static Color C(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out Color c); return c; }
    static Material Mat(string name,string color,Texture tex=null,float smooth=.12f) {
        string path=Folder+"/"+name+".mat";
        Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m) return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name=name; m.SetColor("_BaseColor",C(color)); m.SetFloat("_Smoothness",smooth);
        if(tex) m.SetTexture("_BaseMap",tex);
        AssetDatabase.CreateAsset(m,path); return m;
    }
    static Mesh Store(Mesh mesh,string name) {
        string path=Folder+"/"+name+".asset";
        Mesh old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old) { Object.DestroyImmediate(mesh); return old; }
        mesh.name=name; AssetDatabase.CreateAsset(mesh,path); return mesh;
    }
    static GameObject Part(Transform parent,string name,Mesh mesh,Material mat,Vector3 pos,Vector3 scale) {
        GameObject o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        o.transform.SetParent(parent,false); o.transform.localPosition=pos; o.transform.localScale=scale;
        o.GetComponent<MeshFilter>().sharedMesh=mesh; o.GetComponent<MeshRenderer>().sharedMaterial=mat;
        return o;
    }
    static Mesh TerrainMesh() {
        const int n=193;
        var v=new Vector3[n*n]; var uv=new Vector2[n*n]; var t=new int[(n-1)*(n-1)*6];
        for(int j=0;j<n;j++) for(int i=0;i<n;i++) {
            float x=-60+120f*i/(n-1),z=-60+120f*j/(n-1); int k=j*n+i;
            v[k]=new Vector3(x,Height(x,z),z); uv[k]=new Vector2((x+60)/120,(z+60)/120);
        }
        int q=0;
        for(int j=0;j<n-1;j++) for(int i=0;i<n-1;i++) {
            int k=j*n+i; t[q++]=k; t[q++]=k+n; t[q++]=k+1;
            t[q++]=k+1; t[q++]=k+n; t[q++]=k+n+1;
        }
        var m=new Mesh(); m.indexFormat=IndexFormat.UInt32; m.vertices=v; m.uv=uv; m.triangles=t;
        m.RecalculateNormals(); m.RecalculateBounds(); return Store(m,"CoastalTerrain");
    }
    static void Tri(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c) {
        int i=v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(i); t.Add(i+1); t.Add(i+2);
    }
    static Mesh From(List<Vector3> v,List<int> t) {
        Mesh m=new Mesh(); m.indexFormat=IndexFormat.UInt32; m.SetVertices(v); m.SetTriangles(t,0);
        m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    static Mesh Trunk() {
        var v=new List<Vector3>(); var t=new List<int>();
        for(int i=0;i<7;i++) {
            float a=i*Mathf.PI*2/7,b=(i+1)*Mathf.PI*2/7;
            Vector3 p=new Vector3(Mathf.Cos(a)*.22f,0,Mathf.Sin(a)*.22f);
            Vector3 q=new Vector3(Mathf.Cos(b)*.22f,0,Mathf.Sin(b)*.22f);
            Vector3 r=new Vector3(Mathf.Cos(a)*.10f,1,Mathf.Sin(a)*.10f);
            Vector3 s=new Vector3(Mathf.Cos(b)*.10f,1,Mathf.Sin(b)*.10f);
            Tri(v,t,p,r,q); Tri(v,t,q,r,s);
        }
        return Store(From(v,t),"PineTrunk");
    }
    static Mesh Crown() {
        var v=new List<Vector3>(); var t=new List<int>();
        for(int tier=0;tier<4;tier++) {
            float y=tier*.46f,radius=1.2f-tier*.21f;
            Vector3 top=new Vector3(.05f,y+1.05f,0);
            var ring=new Vector3[9];
            for(int i=0;i<9;i++) {
                float a=i*Mathf.PI*2/9+tier*.25f,r=radius*R(.82f,1.15f);
                ring[i]=new Vector3(Mathf.Cos(a)*r,y+R(-.12f,.08f),Mathf.Sin(a)*r);
            }
            for(int i=0;i<9;i++) Tri(v,t,ring[i],top,ring[(i+1)%9]);
        }
        return Store(From(v,t),"PineCanopy");
    }
    static Mesh Rock() {
        var v=new List<Vector3>(); var t=new List<int>(); var rings=new Vector3[4][];
        for(int j=0;j<4;j++) {
            rings[j]=new Vector3[8];
            float y=new[]{-.45f,-.12f,.42f,.68f}[j],rad=new[]{.55f,1f,.8f,.33f}[j];
            for(int i=0;i<8;i++) {
                float a=(i+j*.27f)*Mathf.PI/4,r=rad*R(.78f,1.15f);
                rings[j][i]=new Vector3(Mathf.Cos(a)*r,y+R(-.1f,.1f),Mathf.Sin(a)*r);
            }
        }
        for(int j=0;j<3;j++) for(int i=0;i<8;i++) {
            int k=(i+1)%8;
            Tri(v,t,rings[j][i],rings[j+1][i],rings[j][k]);
            Tri(v,t,rings[j][k],rings[j+1][i],rings[j+1][k]);
        }
        for(int i=0;i<8;i++) Tri(v,t,rings[3][i],new Vector3(0,.75f,0),rings[3][(i+1)%8]);
        return Store(From(v,t),"CoastalRock");
    }
    static Mesh Water() {
        var v=new List<Vector3>(); var t=new List<int>();
        Vector3 a=new Vector3(-140,0,-140),b=new Vector3(-140,0,140),
            c=new Vector3(140,0,-140),d=new Vector3(140,0,140);
        Tri(v,t,a,b,c); Tri(v,t,c,b,d); return Store(From(v,t),"SeaSurface");
    }
    [MenuItem("Tools/Survival/Build Coastal Landscape")]
    static void BuildFromMenu() { Debug.Log(Build()); }
    public static string Build() {
        if(GameObject.Find(RootName)) return "Landscape already exists.";
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/IslandSurvival.unity") return "Open IslandSurvival first.";
        random=new System.Random(718);
        var soil=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/CoastalSoil.png");
        if(!soil) return "Missing ground texture.";
        Material ground=Mat("Coastal Soil","FFFFFF",soil),sea=Mat("Sea Teal","397E83",null,.73f);
        Material bark=Mat("Pine Bark","715337");
        Material[] needles={Mat("Pine Deep","365F42"),Mat("Pine Moss","587944"),Mat("Pine Sun","70894C")};
        Material stone=Mat("Weathered Slate","686D62"),stone2=Mat("Warm Slate","827A64");
        Material[] grass={Mat("Grass Olive","788C40"),Mat("Grass Fern","58773B"),Mat("Grass Straw","A2994C")};
        Mesh land=TerrainMesh(),trunk=Trunk(),crown=Crown(),rock=Rock();
        GameObject root=new GameObject(RootName);
        GameObject landObj=Part(root.transform,"Walkable terrain",land,ground,Vector3.zero,Vector3.one);
        landObj.AddComponent<MeshCollider>().sharedMesh=land;
        Part(root.transform,"Sea",Water(),sea,new Vector3(0,-1.35f,0),Vector3.one);
        GameObject plane=GameObject.Find("Plane");
        if(plane) {
            var renderer=plane.GetComponent<Renderer>(); if(renderer) renderer.enabled=false;
            var collider=plane.GetComponent<Collider>(); if(collider) collider.enabled=false;
        }
        Transform trees=new GameObject("Pine groves").transform; trees.SetParent(root.transform,false);
        var placed=new List<Vector2>();
        for(int attempt=0;attempt<220 && placed.Count<48;attempt++) {
            float x=R(-35,35),z=R(-35,35),r=Mathf.Sqrt(x*x+z*z);
            if(r<9 || r>35 || Mathf.Abs(x-(3*Mathf.Sin(z*.14f)+.045f*z))<3.5f) continue;
            Vector2 p=new Vector2(x,z);
            bool close=false; foreach(var old in placed) if(Vector2.Distance(p,old)<3.4f) {close=true;break;}
            if(close) continue; placed.Add(p);
            float y=Height(x,z),h=R(1.5f,2.5f);
            var tree=new GameObject("Coastal pine"); tree.transform.SetParent(trees,false);
            tree.transform.localPosition=new Vector3(x,y-.08f,z);
            tree.transform.localRotation=Quaternion.Euler(0,R(0,360),0);
            Part(tree.transform,"Trunk",trunk,bark,Vector3.zero,new Vector3(1,h,1));
            Part(tree.transform,"Needles",crown,needles[random.Next(3)],new Vector3(0,h*.68f,0),
                new Vector3(h*.78f,h*.82f,h*.78f));
            var col=tree.AddComponent<CapsuleCollider>(); col.radius=.22f; col.height=h; col.center=new Vector3(0,h*.5f,0);
        }
        Transform rocks=new GameObject("Rock outcrops").transform; rocks.SetParent(root.transform,false);
        for(int i=0;i<55;i++) {
            float a=R(0,Mathf.PI*2),r=R(7,37),x=Mathf.Cos(a)*r,z=Mathf.Sin(a)*r;
            if(Mathf.Abs(x-(3*Mathf.Sin(z*.14f)+.045f*z))<2.6f) continue;
            float size=R(.3f,1.35f);
            var o=Part(rocks,"Slate outcrop",rock,random.Next(2)==0?stone:stone2,
                new Vector3(x,Height(x,z),z),new Vector3(size*R(.8f,1.5f),size*R(.55f,1.1f),size));
            o.transform.localRotation=Quaternion.Euler(0,R(0,360),0);
            if(size>.85f) { var col=o.AddComponent<MeshCollider>(); col.sharedMesh=rock; col.convex=true; }
        }
        for(int group=0;group<3;group++) {
            var v=new List<Vector3>(); var t=new List<int>();
            for(int i=0;i<2600;i++) {
                float x=R(-36,36),z=R(-36,36),r=Mathf.Sqrt(x*x+z*z);
                if(r>35 || Mathf.Abs(x-(3*Mathf.Sin(z*.14f)+.045f*z))<1.65f) continue;
                float y=Height(x,z)-.03f;
                for(int j=0;j<5;j++) {
                    float a=R(0,6.283f),dx=Mathf.Cos(a)*.045f,dz=Mathf.Sin(a)*.045f;
                    Vector3 p=new Vector3(x+dx,y,z+dz);
                    Tri(v,t,p+new Vector3(dz,0,-dx)*.65f,p-new Vector3(dz,0,-dx)*.65f,
                        p+new Vector3(dx*2,R(.13f,.34f),dz*2));
                }
            }
            Part(root.transform,"Grass patches "+group,Store(From(v,t),"GrassPatch"+group),grass[group],Vector3.zero,Vector3.one);
        }
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=root;
        return "Coastal landscape created with "+placed.Count+" pines.";
    }
}


