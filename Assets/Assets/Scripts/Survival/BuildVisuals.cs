using UnityEngine;

public static class BuildVisuals
{
    static Material wood, darkWood, stone, rope, cloth, water, iron, flame, lightMat, ghost;
    static Texture2D grain;
    static Mesh cone;
    static Material Make(string color, float metallic=0f, float smooth=.2f)
    {
        ColorUtility.TryParseHtmlString("#"+color,out Color c);
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor",c); m.SetFloat("_Metallic",metallic); m.SetFloat("_Smoothness",smooth);
        return m;
    }
    static void Init()
    {
        if(wood) return;
        wood=Make("A16D3B"); darkWood=Make("583B27"); stone=Make("707469");
        rope=Make("C19A61"); cloth=Make("788B51"); water=Make("34858B",.15f,.8f);
        iron=Make("53666A",.65f,.45f); flame=Make("F8A13A"); lightMat=Make("F3CF76");
        flame.EnableKeyword("_EMISSION"); flame.SetColor("_EmissionColor",new Color(1f,.29f,.035f)*1.8f);
        lightMat.EnableKeyword("_EMISSION"); lightMat.SetColor("_EmissionColor",new Color(1f,.63f,.19f)*1.5f);
        ghost=Make("7ACB9B");
        grain=new Texture2D(64,128,TextureFormat.RGBA32,true);
        var pixels=new Color[64*128];
        for(int y=0;y<128;y++) for(int x=0;x<64;x++)
        {
            float n=Mathf.PerlinNoise(x*.28f,y*.025f);
            float streak=Mathf.Sin(x*1.5f+n*7f)*.04f;
            float v=Mathf.Clamp01(.75f+n*.23f+streak);
            pixels[y*64+x]=new Color(v,v*.94f,v*.83f,1);
        }
        grain.SetPixels(pixels); grain.Apply();
        wood.SetTexture("_BaseMap",grain); darkWood.SetTexture("_BaseMap",grain);
    }
    static GameObject Shape(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale,
        Quaternion rotation, Material material, bool preview)
    {
        var o=GameObject.CreatePrimitive(type);
        o.name=type.ToString(); o.transform.SetParent(parent,false);
        o.transform.localPosition=pos; o.transform.localScale=scale; o.transform.localRotation=rotation;
        var col=o.GetComponent<Collider>();
        if(col) { col.enabled=false; Object.Destroy(col); }
        o.GetComponent<Renderer>().sharedMaterial=preview?ghost:material;
        return o;
    }
    static void Box(Transform p, Vector3 at, Vector3 size, Material m, bool preview, float x=0, float y=0, float z=0)
        => Shape(p,PrimitiveType.Cube,at,size,Quaternion.Euler(x,y,z),m,preview);
    static void Round(Transform p, Vector3 at, Vector3 size, Material m, bool preview, float x=0, float z=0)
        => Shape(p,PrimitiveType.Cylinder,at,size,Quaternion.Euler(x,0,z),m,preview);
    static void Rock(Transform p, Vector3 at, Vector3 size, Material m, bool preview)
        => Shape(p,PrimitiveType.Sphere,at,size,Quaternion.identity,m,preview);
    public static void SetPreviewValid(bool valid)
    {
        Init(); ghost.SetColor("_BaseColor",valid?new Color(.27f,.73f,.45f):new Color(.83f,.24f,.13f));
    }
    public static GameObject Create(StructureKind kind, bool preview)
    {
        Init();
        var root=new GameObject(kind.ToString());
        Transform p=root.transform;
        switch(kind)
        {
            case StructureKind.Campfire:
                for(int i=0;i<9;i++) {
                    float a=i*Mathf.PI*2/9;
                    Rock(p,new Vector3(Mathf.Cos(a)*.62f,.17f,Mathf.Sin(a)*.62f),
                        new Vector3(.39f,.32f,.36f),stone,preview);
                }
                Box(p,new Vector3(0,.22f,0),new Vector3(.85f,.16f,.18f),darkWood,preview,0,32);
                Box(p,new Vector3(0,.29f,0),new Vector3(.85f,.16f,.18f),wood,preview,0,-32);
                var f=RockFlame(p,preview);
                if(!preview) {
                    var l=new GameObject("Firelight").AddComponent<Light>();
                    l.transform.SetParent(p,false); l.transform.localPosition=new Vector3(0,.75f,0);
                    l.type=LightType.Point; l.color=new Color(1f,.48f,.15f); l.range=6; l.intensity=2.3f;
                    var glow=root.AddComponent<FireGlow>(); glow.flame=f.transform; glow.lightSource=l;
                }
                break;
            case StructureKind.Workbench:
                for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                    Box(p,new Vector3(x*.83f,.49f,z*.36f),new Vector3(.16f,.98f,.16f),darkWood,preview);
                Box(p,new Vector3(0,.35f,0),new Vector3(1.8f,.11f,.12f),wood,preview);
                for(int i=0;i<5;i++)
                    Box(p,new Vector3(0,1.04f,(i-2)*.22f),new Vector3(2.1f,.18f,.205f),wood,preview);
                Box(p,new Vector3(-.75f,1.16f,0),new Vector3(.12f,.06f,1.12f),iron,preview);
                Box(p,new Vector3(.75f,1.16f,0),new Vector3(.12f,.06f,1.12f),iron,preview);
                break;
            case StructureKind.Shelter:
                for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                    Box(p,new Vector3(x*1.28f,1.02f,z*1.02f),new Vector3(.16f,2.04f,.16f),darkWood,preview);
                for(int i=0;i<6;i++)
                    Box(p,new Vector3((i-2.5f)*.43f,.12f,0),new Vector3(.41f,.16f,2.35f),wood,preview);
                for(int side=-1;side<=1;side+=2) for(int i=0;i<6;i++)
                    Box(p,new Vector3(side*(.13f+i*.255f),2.49f-i*.105f,0),
                        new Vector3(.32f,.12f,2.7f),cloth,preview,0,0,-side*23);
                for(int i=0;i<5;i++)
                    Box(p,new Vector3((i-2)*.49f,1.05f,1.04f),new Vector3(.46f,1.8f,.09f),wood,preview);
                break;
            case StructureKind.RainCollector:
                Round(p,new Vector3(0,.34f,0),new Vector3(1.35f,.33f,1.35f),darkWood,preview);
                Round(p,new Vector3(0,.68f,0),new Vector3(1.22f,.025f,1.22f),water,preview);
                for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                    Box(p,new Vector3(x*.64f,.91f,z*.64f),new Vector3(.11f,1.82f,.11f),wood,preview);
                Box(p,new Vector3(0,1.77f,0),new Vector3(1.68f,.1f,1.68f),cloth,preview,8);
                break;
            case StructureKind.SignalBeacon:
                Round(p,new Vector3(0,.17f,0),new Vector3(1.8f,.17f,1.8f),stone,preview);
                for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                    Box(p,new Vector3(x*.43f,1.24f,z*.43f),new Vector3(.13f,2.2f,.13f),darkWood,preview);
                for(int y=1;y<=2;y++) {
                    Box(p,new Vector3(0,y*.82f,0),new Vector3(1.05f,.12f,1.05f),wood,preview);
                }
                Box(p,new Vector3(0,2.36f,0),new Vector3(1.28f,.15f,1.28f),iron,preview);
                Rock(p,new Vector3(0,2.68f,0),new Vector3(.62f,.62f,.62f),lightMat,preview);
                Box(p,new Vector3(0,3.03f,0),new Vector3(1.12f,.13f,1.12f),iron,preview);
                break;
        }
        return root;
    }
    static GameObject RockFlame(Transform p,bool preview)
        => Shape(p,PrimitiveType.Capsule,new Vector3(0,.56f,0),new Vector3(.3f,.34f,.3f),
            Quaternion.Euler(0,0,12),flame,preview);
}

