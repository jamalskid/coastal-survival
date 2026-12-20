using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class SurvivalHud : MonoBehaviour
{
    SurvivalGame game;
    RectTransform root, hud, modal, menu, craftDetails, craftList, toastPlate, promptPlate;
    TextMeshProUGUI objective, clock, prompt, toast, modalNotice;
    Image[] fills=new Image[4];
    TextMeshProUGUI[] values=new TextMeshProUGUI[4];
    int selected, quantity=1;
    bool buildingTab, inventoryOpen, confirmNew;
    static readonly Color Ink=Hex("182E30"), Cream=Hex("F3E8D1"), Muted=Hex("A7BEB2"),
        Gold=Hex("F0B75F"), Green=Hex("83B67C"), Blue=Hex("65B6C2"), Red=Hex("D47D65");
    static Color Hex(string s) { ColorUtility.TryParseHtmlString("#"+s,out Color c); return c; }
    RectTransform Rect(string name,Transform parent)
    {
        var o=new GameObject(name,typeof(RectTransform));o.layer=5;
        var r=(RectTransform)o.transform;r.SetParent(parent,false);return r;
    }
    void Center(RectTransform r,Vector2 size,Vector2 pos)
    {
        r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.pivot=new Vector2(.5f,.5f);
        r.sizeDelta=size;r.anchoredPosition=pos;
    }
    void Anchor(RectTransform r,Vector2 anchor,Vector2 pivot,Vector2 size,Vector2 pos)
    {
        r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.sizeDelta=size;r.anchoredPosition=pos;
    }
    void Stretch(RectTransform r,float inset=0)
    {
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.one*inset;r.offsetMax=-Vector2.one*inset;
    }
    Image Img(RectTransform r,Color c,bool ray=false)
    {
        var i=r.gameObject.AddComponent<Image>();i.color=c;i.raycastTarget=ray;return i;
    }
    Image Skin(RectTransform r,string sprite="Panel",bool ray=false)
    {
        var i=Img(r,Color.white,ray);i.sprite=InventoryUI.ThemeSprite(sprite);i.type=Image.Type.Sliced;return i;
    }
    TextMeshProUGUI Text(Transform p,string value,Vector2 size,Vector2 pos,float font,Color c,
        TextAlignmentOptions align=TextAlignmentOptions.Left,bool bold=false)
    {
        var r=Rect("Text",p);Center(r,size,pos);
        var t=r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text=value;t.fontSize=font;t.color=c;t.alignment=align;t.raycastTarget=false;
        if(bold) t.fontStyle=FontStyles.Bold;
        t.textWrappingMode=TextWrappingModes.Normal;return t;
    }
    void Rule(Transform p,Vector2 size,Vector2 pos,Color c)
    {
        var r=Rect("Rule",p);Center(r,size,pos);Img(r,c);
    }
    Button Button(Transform p,string label,Vector2 size,Vector2 pos,UnityAction action,bool active=false)
    {
        var r=Rect(label,p);Center(r,size,pos);
        var image=Skin(r,active?"Selected":"Slot",true);
        var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;
        var colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.88f,.65f);
        colors.pressedColor=new Color(.75f,.69f,.55f);b.colors=colors;
        b.onClick.AddListener(action);
        Text(r,label,size- new Vector2(12,4),Vector2.zero,20,Cream,TextAlignmentOptions.Center,true);
        return b;
    }
    public void Initialize(SurvivalGame owner)
    {
        game=owner;
        var canvasObject=new GameObject("Expedition interface",typeof(RectTransform),typeof(Canvas),
            typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvasObject.layer=5;canvasObject.transform.SetParent(transform,false);
        var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=80;
        var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
        root=(RectTransform)canvasObject.transform;
        hud=Rect("Field HUD",root);Stretch(hud);
        var status=Rect("Vitals",hud);
        Anchor(status,new Vector2(0,1),new Vector2(0,1),new Vector2(340,236),new Vector2(18,-18));
        Skin(status);
        Text(status,"FIELD STATUS",new Vector2(185,30),new Vector2(-65,95),22,Cream,TextAlignmentOptions.Left,true);
        clock=Text(status,"",new Vector2(85,28),new Vector2(111,95),18,Gold,TextAlignmentOptions.Right,true);
        Rule(status,new Vector2(302,2),new Vector2(0,75),Gold);
        string[] names={"HEALTH","FOOD","WATER","STAMINA"};
        Color[] colors={Red,Gold,Blue,Green};
        for(int i=0;i<4;i++) {
            float y=51-i*40;
            Text(status,names[i],new Vector2(100,22),new Vector2(-105,y),15,Muted,TextAlignmentOptions.Left,true);
            values[i]=Text(status,"",new Vector2(50,22),new Vector2(130,y),15,Cream,TextAlignmentOptions.Right,true);
            var track=Rect("Track",status);Center(track,new Vector2(172,10),new Vector2(22,y));
            Img(track,Hex("102223"));
            var fill=Rect("Fill",track);Stretch(fill,1);
            fills[i]=Img(fill,colors[i]);
        }
        var task=Rect("Objective",hud);
        Anchor(task,new Vector2(0,1),new Vector2(0,1),new Vector2(340,98),new Vector2(18,-264));Skin(task);
        Text(task,"CURRENT OBJECTIVE",new Vector2(290,23),new Vector2(0,28),15,Gold,TextAlignmentOptions.Left,true);
        objective=Text(task,"",new Vector2(290,52),new Vector2(0,-12),19,Cream,TextAlignmentOptions.Left,true);
        var controls=Rect("Controls",hud);
        Anchor(controls,new Vector2(1,0),new Vector2(1,0),new Vector2(355,82),new Vector2(-18,18));Skin(controls);
        Text(controls,"TAB  Pack    C  Craft    B  Build\nE  Use    H  Eat    ESC  Menu",
            new Vector2(320,60),Vector2.zero,17,Muted,TextAlignmentOptions.Center,true);
        promptPlate=Rect("Interaction prompt",hud);
        Center(promptPlate,new Vector2(620,48),new Vector2(0,-250));Skin(promptPlate,"Slot");
        prompt=Text(promptPlate,"",new Vector2(585,38),Vector2.zero,22,Cream,TextAlignmentOptions.Center,true);
        toastPlate=Rect("Notification",hud);
        Center(toastPlate,new Vector2(720,48),new Vector2(0,350));Skin(toastPlate,"Slot");
        toast=Text(toastPlate,"",new Vector2(680,38),Vector2.zero,20,Gold,TextAlignmentOptions.Center,true);
        var cross=Rect("Reticle",hud);Center(cross,new Vector2(5,5),Vector2.zero);Img(cross,Cream);
        modal=Rect("Modal",root);Stretch(modal);Img(modal,Hex("102326E8"),true);
        SetMode(game.Mode);
    }
    public void SetInventoryOpen(bool value)
    {
        if(inventoryOpen==value) return;
        inventoryOpen=value;
        if(hud) hud.gameObject.SetActive(!value && game.Mode==ExpeditionMode.Playing);
    }
    public void SetMode(ExpeditionMode mode)
    {
        if(!modal) return;
        modalNotice=null;
        hud.gameObject.SetActive(mode==ExpeditionMode.Playing && !inventoryOpen);
        modal.gameObject.SetActive(mode!=ExpeditionMode.Playing);
        if(menu) { menu.gameObject.SetActive(false);Destroy(menu.gameObject);menu=null; }
        if(mode==ExpeditionMode.Playing) return;
        menu=Rect("Expedition menu",modal);Center(menu,new Vector2(1050,640),Vector2.zero);Skin(menu);
        if(mode==ExpeditionMode.Crafting) { buildingTab=false;selected=0;BuildCraftMenu(); return; }
        if(mode==ExpeditionMode.Title) { confirmNew=false;BuildTitle();return; }
        if(mode==ExpeditionMode.Paused) { BuildPause();return; }
        if(mode==ExpeditionMode.Complete) { BuildComplete(); }
    }
    void Header(string title,string subtitle)
    {
        Text(menu,title,new Vector2(930,52),new Vector2(0,265),36,Cream,TextAlignmentOptions.Left,true);
        Text(menu,subtitle,new Vector2(930,26),new Vector2(0,227),17,Gold,TextAlignmentOptions.Left,true);
        Rule(menu,new Vector2(930,2),new Vector2(0,203),Hex("527669"));
    }
    void BuildTitle()
    {
        Header("COASTAL SURVIVAL","EXPEDITION  /  SINGLE PLAYER");
        var art=Rect("Crest",menu);Center(art,new Vector2(105,105),new Vector2(-395,103));
        var ai=Img(art,Color.white);ai.sprite=InventoryUI.ThemeSprite("Survivor");
        Text(menu,"Land on the coast. Gather supplies, establish camp, and light the signal beacon.",
            new Vector2(395,95),new Vector2(-125,100),23,Cream);
        Button(menu,confirmNew?"CONFIRM NEW GAME":"NEW EXPEDITION",new Vector2(380,54),new Vector2(-245,-60),
            ()=>{ if(game.HasSave && !confirmNew) { confirmNew=true;BuildTitleConfirm(); } else game.NewGame(); },true);
        if(game.HasSave) Button(menu,"CONTINUE",new Vector2(380,54),new Vector2(-245,-128),()=>game.ContinueGame());
        Text(menu,"FIELD CONTROLS",new Vector2(330,32),new Vector2(296,143),22,Gold,TextAlignmentOptions.Left,true);
        Text(menu,"W A S D   Move\nMouse   Look\nShift   Sprint     Space   Jump\nE   Gather / interact\nTab   Inventory\nC   Craft     B   Build\nH   Eat leaves     X   Dismantle\nEsc   Pause     F5 / F9   Save / load",
            new Vector2(345,245),new Vector2(300,-7),20,Muted);
        Text(menu,"Gather, build, and activate the beacon to finish the expedition.",
            new Vector2(930,35),new Vector2(0,-255),17,Muted,TextAlignmentOptions.Left);
    }
    void BuildTitleConfirm()
    {
        if(menu) { menu.gameObject.SetActive(false);Destroy(menu.gameObject); }
        menu=Rect("Expedition menu",modal);Center(menu,new Vector2(1050,640),Vector2.zero);Skin(menu);
        Header("START A NEW EXPEDITION?","YOUR CURRENT LOCAL SAVE WILL BE REPLACED WHEN YOU SAVE.");
        Text(menu,"This starts a fresh island and resets your progress.",new Vector2(860,70),new Vector2(0,60),25,Cream);
        Button(menu,"START NEW",new Vector2(300,56),new Vector2(-170,-55),()=>game.NewGame(),true);
        Button(menu,"BACK",new Vector2(300,56),new Vector2(170,-55),()=>SetMode(ExpeditionMode.Title));
    }
    void BuildPause()
    {
        Header("EXPEDITION PAUSED","LOCAL GAME  /  SETTINGS");
        Button(menu,"RESUME",new Vector2(340,54),new Vector2(-245,125),()=>game.CloseMenu(),true);
        Button(menu,"SAVE GAME",new Vector2(340,54),new Vector2(-245,58),()=>{if(game.SaveTo(SurvivalGame.SavePath)) game.Notify("Game saved.");});
        Button(menu,"LOAD SAVE",new Vector2(340,54),new Vector2(-245,-9),()=>game.ContinueGame());
        Button(menu,"RETURN TO TITLE",new Vector2(340,54),new Vector2(-245,-76),()=>game.ReturnToTitle());
        Text(menu,"AUDIO VOLUME",new Vector2(350,32),new Vector2(265,130),20,Gold,TextAlignmentOptions.Left,true);
        Text(menu,"MOUSE SENSITIVITY",new Vector2(350,32),new Vector2(265,10),20,Gold,TextAlignmentOptions.Left,true);
        Button(menu,"−",new Vector2(65,44),new Vector2(140,84),()=>{game.SetVolume(game.Volume-.1f);RefreshPause();});
        Button(menu,"+",new Vector2(65,44),new Vector2(385,84),()=>{game.SetVolume(game.Volume+.1f);RefreshPause();});
        Text(menu,Mathf.RoundToInt(game.Volume*100)+"%",new Vector2(130,36),new Vector2(264,84),22,Cream,TextAlignmentOptions.Center,true);
        Button(menu,"−",new Vector2(65,44),new Vector2(140,-36),()=>{game.SetMouseScale(game.MouseScale-.1f);RefreshPause();});
        Button(menu,"+",new Vector2(65,44),new Vector2(385,-36),()=>{game.SetMouseScale(game.MouseScale+.1f);RefreshPause();});
        Text(menu,Mathf.RoundToInt(game.MouseScale*100)+"%",new Vector2(130,36),new Vector2(264,-36),22,Cream,TextAlignmentOptions.Center,true);
        Text(menu,"Autosave runs every minute while playing.",new Vector2(930,32),new Vector2(0,-250),18,Muted);
    }
    void RefreshPause() => SetMode(ExpeditionMode.Paused);
    void BuildComplete()
    {
        Header("EXPEDITION COMPLETE","SIGNAL BEACON  /  ACTIVE");
        Text(menu,"You established camp and activated the beacon.",new Vector2(850,100),new Vector2(0,75),30,Cream,TextAlignmentOptions.Center,true);
        Text(menu,"Your completed expedition has been saved.",new Vector2(800,45),new Vector2(0,8),21,Muted,TextAlignmentOptions.Center);
        Button(menu,"RETURN TO TITLE",new Vector2(330,58),new Vector2(0,-90),()=>game.ReturnToTitle(),true);
    }
    public void ShowBuildTab()
    {
        if(game.Mode!=ExpeditionMode.Crafting) return;
        buildingTab=true;selected=0;BuildCraftMenu();
    }
    void BuildCraftMenu()
    {
        modalNotice=null;
        for(int i=menu.childCount-1;i>=0;i--) {
            var child=menu.GetChild(i).gameObject;child.SetActive(false);Destroy(child);
        }
        Header("FIELD CRAFTING","SELECT A RECIPE  /  CRAFT OR PLACE");
        Button(menu,"ITEMS",new Vector2(190,42),new Vector2(-365,169),()=>{buildingTab=false;selected=0;quantity=1;BuildCraftMenu();},!buildingTab);
        Button(menu,"STRUCTURES",new Vector2(190,42),new Vector2(-165,169),()=>{buildingTab=true;selected=0;quantity=1;BuildCraftMenu();},buildingTab);
        craftList=Rect("Recipes",menu);Center(craftList,new Vector2(380,386),new Vector2(-270,-62));
        int count=buildingTab?SurvivalRecipes.Structures.Length:SurvivalRecipes.Crafts.Length;
        for(int i=0;i<count;i++) {
            int j=i;
            string n=buildingTab?SurvivalRecipes.Structures[i].name:SurvivalRecipes.Crafts[i].name;
            Button(craftList,n,new Vector2(360,62),new Vector2(0,150-i*73),()=>{selected=j;quantity=1;BuildCraftMenu();},selected==i);
        }
        craftDetails=Rect("Recipe details",menu);Center(craftDetails,new Vector2(520,394),new Vector2(205,-62));Skin(craftDetails,"Warm");
        RefreshCraft();
        Button(menu,"CLOSE",new Vector2(150,38),new Vector2(385,-272),()=>game.CloseMenu());
    }
    public void RefreshCraft()
    {
        if(!craftDetails || game.Mode!=ExpeditionMode.Crafting) return;
        for(int i=craftDetails.childCount-1;i>=0;i--) {
            var child=craftDetails.GetChild(i).gameObject;child.SetActive(false);Destroy(child);
        }
        ResourceCost[] costs;string name,description;bool needs=false;
        if(buildingTab) {
            var r=SurvivalRecipes.Structures[selected];name=r.name;description=r.description;costs=r.costs;
        } else {
            var r=SurvivalRecipes.Crafts[selected];name=r.name;description=r.description;costs=r.costs;needs=r.needsWorkbench;
            var art=Rect("Resource art",craftDetails);Center(art,new Vector2(65,65),new Vector2(-195,143));
            var img=Img(art,Color.white);img.sprite=game.ResourceIcon(r.output);img.preserveAspect=true;
        }
        Text(craftDetails,name.ToUpperInvariant(),new Vector2(390,38),new Vector2(48,145),27,Cream,TextAlignmentOptions.Left,true);
        Text(craftDetails,description,new Vector2(455,60),new Vector2(0,92),19,Muted);
        Rule(craftDetails,new Vector2(450,2),new Vector2(0,56),Hex("A87D52"));
        Text(craftDetails,buildingTab?"MATERIALS":"MATERIALS  /  BATCH "+quantity,
            new Vector2(400,26),new Vector2(-25,35),16,Gold,TextAlignmentOptions.Left,true);
        for(int i=0;i<costs.Length;i++) {
            var c=costs[i];int have=game.Inventory.Count(c.type);
            int required=c.amount*(buildingTab?1:quantity);
            Text(craftDetails,ResourceIconLibrary.DisplayName(c.type)+"    "+have+" / "+required,
                new Vector2(450,29),new Vector2(0,6-i*31),20,have>=required?Cream:Red,TextAlignmentOptions.Left,true);
        }
        if(needs) Text(craftDetails,game.HasWorkbenchNearby?"WORKBENCH IN RANGE":"REQUIRES NEARBY WORKBENCH",
            new Vector2(450,25),new Vector2(0,-95),15,game.HasWorkbenchNearby?Green:Gold,TextAlignmentOptions.Left,true);
        if(!buildingTab) {
            Button(craftDetails,"-",new Vector2(46,44),new Vector2(-207,-152),
                ()=>{quantity=Mathf.Max(1,quantity-1);RefreshCraft();});
            Button(craftDetails,"+",new Vector2(46,44),new Vector2(207,-152),
                ()=>{quantity=Mathf.Min(10,quantity+1);RefreshCraft();});
        }
        Button(craftDetails,buildingTab?"PLACE STRUCTURE":"CRAFT x"+quantity,
            new Vector2(buildingTab?330:345,48),new Vector2(0,-152),
            ()=>{if(buildingTab) game.BeginPlacement((StructureKind)selected);else game.Craft(selected,quantity);},true);
    }
    public void SetMessage(string message)
    {
        if(toast) toast.text=message;
        if(game && game.Mode!=ExpeditionMode.Playing && menu) {
            if(!modalNotice) modalNotice=Text(menu,"",new Vector2(650,28),new Vector2(-140,-290),
                17,Gold,TextAlignmentOptions.Left,true);
            modalNotice.text=message;
        }
    }
    public void RefreshHud(string message)
    {
        if(!hud) return;
        float[] v={game.Health,game.Food,game.Water,game.Stamina};
        for(int i=0;i<4;i++) if(fills[i]) {
            var r=fills[i].rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=new Vector2(Mathf.Clamp01(v[i]/100),1);
            r.offsetMin=new Vector2(1,1);r.offsetMax=new Vector2(-1,-1);
            values[i].text=Mathf.CeilToInt(v[i]).ToString();
        }
        clock.text=game.ClockText;objective.text=game.Objective;toast.text=message;
        if(game.Placing.HasValue) prompt.text=game.PlacementValid?"LEFT CLICK  Place   /   R  Rotate   /   RIGHT CLICK  Cancel":"Move to clear, level ground   /   R  Rotate";
        else prompt.text=game.ContextPrompt;
        if(promptPlate) promptPlate.gameObject.SetActive(!string.IsNullOrEmpty(prompt.text));
        if(toastPlate) toastPlate.gameObject.SetActive(!string.IsNullOrEmpty(message));
    }
}

