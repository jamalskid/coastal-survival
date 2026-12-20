using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class CoastalSceneFinisher
{
    const string Folder="Assets/Assets/Environment/CoastalGround";
    static System.Random rng;
    static float R(float a,float b) => a+(b-a)*(float)rng.NextDouble();
    static float Smooth(float a,float b,float x) { float t=Mathf.Clamp01((x-a)/(b-a)); return t*t*(3-2*t); }
    static float H(float x,float z) {
        float r=Mathf.Sqrt(x*x+z*z),a=Mathf.Atan2(z,x),coast=39+2*Mathf.Sin(a*3)+1.5f*Mathf.Cos(a*5);
        return Mathf.Lerp(Smooth(13,25,r)*(.25f+1.45f*Mathf.PerlinNoise(x*.067f+14,z*.067f+8)),-3.6f,Smooth(coast-5,coast+4,r));
    }
    static Color C(string h) { ColorUtility.TryParseHtmlString("#"+h,out Color c); return c; }
    static Material Mat(string name,string hex,bool doubleSide=false) {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m) return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name=name;
        m.SetColor("_BaseColor",C(hex)); m.SetFloat("_Smoothness",.12f);
        if(doubleSide) m.SetFloat("_Cull",0);
        AssetDatabase.CreateAsset(m,path); return m;
    }
    static void Tri(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c) {
        int i=v.Count; v.Add(a);v.Add(b);v.Add(c);t.Add(i);t.Add(i+1);t.Add(i+2);
    }
    static Mesh Save(List<Vector3> v,List<int> t,string name) {
        string path=Folder+"/"+name+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path); if(old) return old;
        var m=new Mesh();m.name=name;m.indexFormat=IndexFormat.UInt32;
        m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static GameObject Part(Transform parent,string name,Mesh mesh,Material mat,Vector3 p,Vector3 s) {
        var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(parent,false);
        o.transform.localPosition=p;o.transform.localScale=s;o.GetComponent<MeshFilter>().sharedMesh=mesh;
        o.GetComponent<MeshRenderer>().sharedMaterial=mat;return o;
    }
    static Mesh Foliage() {
        var v=new List<Vector3>();var t=new List<int>();
        for(int l=0;l<7;l++) {
            float a=l*2.39996f,rad=l==0?0:R(.48f,.86f);
            var center=new Vector3(Mathf.Cos(a)*rad,l==0 ? .55f : R(-.12f,.34f),Mathf.Sin(a)*rad);
            float sx=R(.62f,.9f),sy=R(.47f,.73f),sz=R(.62f,.9f);
            var ring=new Vector3[3][];
            for(int j=0;j<3;j++) {
                ring[j]=new Vector3[8];
                for(int i=0;i<8;i++) {
                    float b=(i+j*.23f)*Mathf.PI/4,r=new[]{.67f,1f,.65f}[j]*R(.85f,1.1f);
                    ring[j][i]=center+new Vector3(Mathf.Cos(b)*sx*r,(-.63f+j*.63f)*sy,Mathf.Sin(b)*sz*r);
                }
            }
            for(int j=0;j<2;j++) for(int i=0;i<8;i++) {
                int k=(i+1)%8;
                Tri(v,t,ring[j][i],ring[j+1][i],ring[j][k]);
                Tri(v,t,ring[j][k],ring[j+1][i],ring[j+1][k]);
            }
            for(int i=0;i<8;i++) {
                Tri(v,t,ring[2][i],center+Vector3.up*sy*1.06f,ring[2][(i+1)%8]);
                Tri(v,t,ring[0][(i+1)%8],center-Vector3.up*sy,ring[0][i]);
            }
        }
        return Save(v,t,"BroadleafCrown");
    }
    public static string Finish() {
        var root=GameObject.Find("Coastal Landscape");
        if(!root) return "Landscape missing.";
        if(root.transform.Find("Understory")) return "Already finished.";
        rng=new System.Random(301);
        Mesh foliage=Foliage(),trunk=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/PineTrunk.asset");
        var bark=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Pine Bark.mat");
        Material[] leaf={Mat("Leaf Sage","71864B",true),Mat("Leaf Olive","647B3B",true),Mat("Leaf Light","87974F",true)};
        var groves=root.transform.Find("Pine groves");
        int index=0;
        foreach(Transform tree in groves) {
            index++; if(index%3==0) continue;
            var needles=tree.Find("Needles"); if(!needles) continue;
            float h=tree.GetComponent<CapsuleCollider>().height;
            needles.GetComponent<MeshFilter>().sharedMesh=foliage;
            needles.GetComponent<MeshRenderer>().sharedMaterial=leaf[rng.Next(3)];
            needles.name="Broadleaf crown";
            needles.localPosition=new Vector3(0,h*1.36f,0);
            needles.localScale=Vector3.one*h*R(.72f,.9f);
            for(int j=0;j<3;j++) {
                float a=j*2.094f+R(-.3f,.3f);
                Vector3 start=new Vector3(0,h*.52f,0);
                Vector3 dir=new Vector3(Mathf.Cos(a)*h*.43f,h*.78f,Mathf.Sin(a)*h*.43f);
                var branch=Part(tree,"Branch",trunk,bark,start,new Vector3(.42f,dir.magnitude,.42f));
                branch.transform.localRotation=Quaternion.FromToRotation(Vector3.up,dir.normalized);
            }
        }
        var under=new GameObject("Understory").transform;under.SetParent(root.transform,false);
        for(int i=0;i<36;i++) {
            float a=R(0,6.283f),r=R(6,34),x=Mathf.Cos(a)*r,z=Mathf.Sin(a)*r;
            if(Mathf.Abs(x-(3*Mathf.Sin(z*.14f)+.045f*z))<2.8f) continue;
            float size=R(.32f,.75f);
            var shrub=Part(under,"Low shrub",foliage,leaf[rng.Next(3)],new Vector3(x,H(x,z)+size*.38f,z),
                new Vector3(size*1.3f,size*.72f,size*1.3f));
            shrub.transform.localRotation=Quaternion.Euler(0,R(0,360),0);
        }
        var stems=new List<Vector3>();var st=new List<int>();var petals=new List<Vector3>();var pt=new List<int>();
        for(int patch=0;patch<30;patch++) {
            float z=R(-25,25),path=3*Mathf.Sin(z*.14f)+.045f*z,x=path+(rng.Next(2)==0?-1:1)*R(2.1f,7.5f);
            for(int j=0;j<7;j++) {
                float xx=x+R(-.65f,.65f),zz=z+R(-.65f,.65f),y=H(xx,zz)-.015f,h=R(.19f,.39f);
                Vector3 p=new Vector3(xx,y,zz),top=p+new Vector3(.025f,h,0);
                Tri(stems,st,p+Vector3.left*.012f,p+Vector3.right*.012f,top);
                for(int k=0;k<5;k++) {
                    float a=k*1.256637f;Vector3 d=new Vector3(Mathf.Cos(a),.22f,Mathf.Sin(a))*.075f;
                    Vector3 side=new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a))*.026f;
                    Tri(petals,pt,top,top+d+side,top+d*1.25f);
                    Tri(petals,pt,top,top+d*1.25f,top+d-side);
                }
            }
        }
        Part(under,"Flower stems",Save(stems,st,"FlowerStems"),Mat("Stem Green","6E8646",true),Vector3.zero,Vector3.one);
        Part(under,"Golden wildflowers",Save(petals,pt,"WildflowerPetals"),Mat("Flower Ochre","DBAD55",true),Vector3.zero,Vector3.one);
        var test=GameObject.Find("Interaction Test Cube");
        if(test) {
            test.transform.position=new Vector3(2.3f,.6f,3.3f);
            var temp=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cube=temp.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(temp);
            var trim=Mat("Switch Trim","574631");
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                Part(test.transform,"Frame post",cube,trim,new Vector3(x*.49f,0,z*.49f),new Vector3(.065f,1.06f,.065f));
            for(int y=-1;y<=1;y+=2) {
                for(int z=-1;z<=1;z+=2)
                    Part(test.transform,"Frame rail",cube,trim,new Vector3(0,y*.49f,z*.49f),new Vector3(1.06f,.065f,.065f));
                for(int x=-1;x<=1;x+=2)
                    Part(test.transform,"Frame rail",cube,trim,new Vector3(x*.49f,y*.49f,0),new Vector3(.065f,.065f,1.06f));
            }
        }
        AssetDatabase.SaveAssets();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Added broadleaf trees, shrubs, flowers and switch trim.";
    }
}


