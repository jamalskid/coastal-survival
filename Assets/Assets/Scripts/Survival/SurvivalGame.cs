using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable] public class SavedNode { public string id; public bool available; public float remaining; public int quantity; }
[Serializable] public class SavedStructure { public StructureKind kind; public Vector3 position; public Quaternion rotation; public float cooldown; }
[Serializable] public class ExpeditionSave
{
    public int version=1, stage;
    public Vector3 position, respawn;
    public Quaternion rotation;
    public float health, food, water, timeOfDay;
    public bool completed, shelterSet;
    public InventoryStack[] inventory;
    public List<SavedNode> nodes=new List<SavedNode>();
    public List<SavedStructure> structures=new List<SavedStructure>();
}

public enum ExpeditionMode { Title, Playing, Crafting, Paused, Complete }

public class SurvivalGame : MonoBehaviour
{
    public static SurvivalGame Instance { get; private set; }
    public ExpeditionMode Mode { get; private set; } = ExpeditionMode.Title;
    public bool BlocksInventory => Mode != ExpeditionMode.Playing || placing.HasValue;
    public float Health { get; private set; } = 100;
    public float Food { get; private set; } = 100;
    public float Water { get; private set; } = 100;
    public float Stamina => movement ? movement.StaminaNormalized*100 : 100;
    public float TimeOfDay { get; private set; } = .42f;
    public int Stage { get; private set; }
    public StructureKind? Placing => placing;
    public bool PlacementValid => placementValid;
    public PlayerInventory Inventory => inventory;
    public Sprite ResourceIcon(ResourceType type) => inventoryUI ? inventoryUI.GetResourceIcon(type) : null;
    public string ContextPrompt {
        get {
            if(!interaction || !interaction.CurrentTarget) return "";
            var target=interaction.CurrentTarget;
            if(target is ResourceNode node) return "E  Gather "+ResourceIconLibrary.DisplayName(node.Type);
            if(target is FreshwaterSpring) return "E  Drink freshwater";
            if(target is ForageBush bush) return bush.Available ? "E  Eat berries" : "Berries regrowing";
            if(target is PlacedStructure s) return "E  "+(s.Kind switch {
                StructureKind.Campfire => "Rest by fire  /  X  Dismantle",
                StructureKind.Workbench => "Use workbench  /  X  Dismantle",
                StructureKind.Shelter => "Set respawn  /  X  Dismantle",
                StructureKind.RainCollector => "Collect water  /  X  Dismantle",
                _ => "Activate beacon  /  X  Dismantle"
            });
            return "E  Interact";
        }
    }
    public bool HasSave => File.Exists(SavePath);
    public bool HasWorkbenchNearby => NearWorkbench();
    public string ClockText {
        get {
            int minutes=Mathf.FloorToInt(TimeOfDay*1440)%1440;
            return (minutes/60).ToString("00")+":"+(minutes%60).ToString("00");
        }
    }
    public string Objective => Stage switch {
        0 => "Gather 5 wood from coastal pines.",
        1 => "Gather 3 stone from rock outcrops.",
        2 => "Build a campfire from the crafting menu.",
        3 => "Craft rope and build a workbench.",
        4 => "Build a shelter and interact to set your respawn point.",
        5 => "Refine iron and build a signal beacon.",
        6 => "Interact with your signal beacon.",
        _ => "Expedition complete."
    };
    PlayerInventory inventory;
    PlayerMovement movement;
    PlayerInteraction interaction;
    ThirdPersonCamera cameraController;
    InventoryUI inventoryUI;
    CharacterController controller;
    Camera view;
    SurvivalHud hud;
    Light sun;
    GameObject ground, structuresRoot, ghost;
    ResourceNode[] nodes;
    ForageBush[] forage;
    readonly List<PlacedStructure> structures=new List<PlacedStructure>();
    Vector3 startPosition, respawn, placementPosition;
    Quaternion placementRotation;
    StructureKind? placing;
    bool placementValid, sessionActive, shelterSet;
    float placementYaw, saveTimer, hudTimer, messageUntil;
    string message="";
    float initialSun, initialAmbient, baseSensitivity;
    Quaternion initialSunRotation;
    Color initialSunColor;
    AudioSource audioSource, ambience;
    AudioClip[] cues;
    public float Volume { get; private set; } = .65f;
    public float MouseScale { get; private set; } = 1f;
    public static string SavePath => Path.Combine(Application.persistentDataPath,"coastal-expedition.json");

    void Awake()
    {
        if(Instance && Instance!=this) { Destroy(gameObject); return; }
        Instance=this;
        inventory=FindAnyObjectByType<PlayerInventory>();
        if(!inventory) { enabled=false; return; }
        movement=inventory.GetComponent<PlayerMovement>();
        interaction=inventory.GetComponent<PlayerInteraction>();
        controller=inventory.GetComponent<CharacterController>();
        cameraController=FindAnyObjectByType<ThirdPersonCamera>();
        inventoryUI=FindAnyObjectByType<InventoryUI>();
        view=Camera.main;
        ground=GameObject.Find("Walkable terrain");
        nodes=FindObjectsByType<ResourceNode>();
        forage=FindObjectsByType<ForageBush>();
        startPosition=inventory.transform.position;
        respawn=startPosition;
        sun=RenderSettings.sun;
        if(!sun) { var light=GameObject.Find("Directional Light"); if(light) sun=light.GetComponent<Light>(); }
        if(sun) { initialSun=sun.intensity; initialSunRotation=sun.transform.rotation; initialSunColor=sun.color; }
        initialAmbient=RenderSettings.ambientIntensity;
        if(cameraController) baseSensitivity=cameraController.sensitivity;
        Volume=PlayerPrefs.GetFloat("expedition-volume",.65f);
        MouseScale=PlayerPrefs.GetFloat("expedition-mouse",1f);
        audioSource=gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake=false; audioSource.spatialBlend=0;
        cues=ExpeditionAudio.CreateCues();
        ambience=gameObject.AddComponent<AudioSource>();
        ambience.playOnAwake=false; ambience.loop=true; ambience.spatialBlend=0;
        ambience.clip=ExpeditionAudio.CreateCoast();
        ApplySettings();
        MakeStructureRoot();
        hud=gameObject.AddComponent<SurvivalHud>();
        hud.Initialize(this);
        SetMode(ExpeditionMode.Title);
    }
    void MakeStructureRoot()
    {
        structuresRoot=new GameObject("Placed structures");
        structuresRoot.transform.SetParent(transform,false);
    }
    void SetMode(ExpeditionMode mode)
    {
        Mode=mode;
        bool playing=mode==ExpeditionMode.Playing;
        if(movement) movement.enabled=playing;
        if(interaction) interaction.enabled=playing;
        if(cameraController) cameraController.enabled=playing && !placing.HasValue;
        if(ambience) {
            ambience.volume=Volume*.14f;
            if(playing && !ambience.isPlaying) ambience.Play();
            else if(!playing) ambience.Pause();
        }
        Time.timeScale=playing?1f:0f;
        Cursor.lockState=playing?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!playing;
        if(hud) hud.SetMode(mode);
    }
    public void NewGame()
    {
        ClearPlacement();
        foreach(var s in structures) if(s) { s.gameObject.SetActive(false); Destroy(s.gameObject); }
        structures.Clear();
        foreach(var n in nodes) if(n) n.RestoreState(true,0);
        foreach(var b in forage) if(b) b.Restore(0);
        inventory.RestoreSlots(null);
        Health=Food=Water=100; TimeOfDay=.42f; Stage=0; respawn=startPosition; shelterSet=false;
        MovePlayer(startPosition,Quaternion.identity);
        sessionActive=true; saveTimer=0;
        SetMode(ExpeditionMode.Playing);
        Notify("Gather wood and stone to establish camp.");
        PlayCue(0);
    }
    public bool ContinueGame()
    {
        if(!LoadFrom(SavePath)) { Notify("No readable save was found."); return false; }
        SetMode(ExpeditionMode.Playing);
        if(Stage>=7) SetMode(ExpeditionMode.Complete);
        return true;
    }
    void MovePlayer(Vector3 pos, Quaternion rotation)
    {
        if(controller) controller.enabled=false;
        inventory.transform.SetPositionAndRotation(pos,rotation);
        if(controller) controller.enabled=true;
    }
    public void OpenCraft()
    {
        if(Mode!=ExpeditionMode.Playing || (inventoryUI && inventoryUI.IsOpen)) return;
        ClearPlacement(); SetMode(ExpeditionMode.Crafting); PlayCue(0);
    }
    public void CloseMenu()
    {
        if(Mode==ExpeditionMode.Crafting || Mode==ExpeditionMode.Paused) {
            SetMode(ExpeditionMode.Playing); PlayCue(0);
        }
    }
    public void Pause()
    {
        if(Mode==ExpeditionMode.Playing) { ClearPlacement(); SetMode(ExpeditionMode.Paused); PlayCue(0); }
    }
    public void ReturnToTitle()
    {
        if(sessionActive) SaveTo(SavePath);
        sessionActive=false; ClearPlacement(); SetMode(ExpeditionMode.Title);
    }
    public void Craft(int index, int quantity=1)
    {
        if(Mode!=ExpeditionMode.Crafting || index<0 || index>=SurvivalRecipes.Crafts.Length) return;
        var r=SurvivalRecipes.Crafts[index];
        if(r.needsWorkbench && !NearWorkbench()) { Notify("Place a workbench and stand within 5 m."); return; }
        quantity=Mathf.Clamp(quantity,1,10);
        var costs=new ResourceCost[r.costs.Length];
        for(int i=0;i<costs.Length;i++) costs[i]=new ResourceCost(r.costs[i].type,r.costs[i].amount*quantity);
        if(!inventory.TryExchange(costs,r.output,r.amount*quantity)) { Notify("Missing resources or inventory space."); return; }
        Notify("Crafted "+quantity+" "+r.name+"."); PlayCue(1);
        if(hud) hud.RefreshCraft();
    }
    bool NearWorkbench()
    {
        if(!inventory) return false;
        foreach(var s in structures)
            if(s && s.Kind==StructureKind.Workbench &&
                Vector3.Distance(s.transform.position,inventory.transform.position)<=5f) return true;
        return false;
    }
    public void BeginPlacement(StructureKind kind)
    {
        if(Mode!=ExpeditionMode.Crafting && Mode!=ExpeditionMode.Playing) return;
        if(!inventory.CanExchange(SurvivalRecipes.Get(kind).costs)) { Notify("Missing resources."); return; }
        ClearPlacement(); placing=kind; placementYaw=0;
        ghost=BuildVisuals.Create(kind,true); ghost.name="Placement preview";
        SetMode(ExpeditionMode.Playing);
        if(cameraController) cameraController.enabled=true;
        if(interaction) interaction.enabled=false;
        Notify("Place with left click. R rotates. Right click cancels.");
    }
    void ClearPlacement()
    {
        placing=null; placementValid=false;
        if(ghost) { ghost.SetActive(false); Destroy(ghost); ghost=null; }
        if(cameraController && Mode==ExpeditionMode.Playing) cameraController.enabled=true;
        if(interaction && Mode==ExpeditionMode.Playing) interaction.enabled=true;
    }
    void UpdatePlacement()
    {
        if(!placing.HasValue || !ghost || !view) return;
        var kb=Keyboard.current; var mouse=Mouse.current;
        if(kb!=null && kb.rKey.wasPressedThisFrame) placementYaw=(placementYaw+90)%360;
        if((kb!=null && (kb.bKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) ||
            (mouse!=null && mouse.rightButton.wasPressedThisFrame)) { ClearPlacement(); Notify("Placement cancelled."); return; }
        var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
        var hits=Physics.RaycastAll(ray,20f,~0,QueryTriggerInteraction.Ignore);
        Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        bool found=false; Vector3 point=inventory.transform.position+inventory.transform.forward*3;
        foreach(var hit in hits) {
            if(hit.collider.transform.IsChildOf(inventory.transform)) continue;
            if(hit.collider.gameObject==ground && Vector3.Distance(hit.point,inventory.transform.position)<5.5f && hit.normal.y>.90f) {
                point=hit.point; found=true;
            }
            break;
        }
        point.x=Mathf.Round(point.x*2)/2; point.z=Mathf.Round(point.z*2)/2;
        if(ground && Physics.Raycast(point+Vector3.up*5,Vector3.down,out RaycastHit down,10f) && down.collider.gameObject==ground)
            point.y=down.point.y+.025f;
        else found=false;
        var size=SurvivalRecipes.Get(placing.Value).size;
        var rot=Quaternion.Euler(0,placementYaw,0);
        bool clear=found && point.y>-.85f && Vector3.Distance(point,inventory.transform.position)>1.6f;
        if(clear) {
            var overlaps=Physics.OverlapBox(point+Vector3.up*(size.y*.5f+.04f),
                new Vector3(size.x*.46f,size.y*.46f,size.z*.46f),rot,~0,QueryTriggerInteraction.Ignore);
            foreach(var c in overlaps)
                if(c.gameObject!=ground && !c.transform.IsChildOf(inventory.transform)) { clear=false; break; }
        }
        placementValid=clear; placementPosition=point; placementRotation=rot;
        ghost.transform.SetPositionAndRotation(point,rot); BuildVisuals.SetPreviewValid(clear);
        if(clear && mouse!=null && mouse.leftButton.wasPressedThisFrame) {
            var kind=placing.Value;
            if(inventory.TryExchange(SurvivalRecipes.Get(kind).costs)) {
                SpawnStructure(kind,point,rot,0); ClearPlacement();
                Notify(SurvivalRecipes.Get(kind).name+" placed."); PlayCue(2); Advance();
            } else { ClearPlacement(); Notify("Missing resources."); }
        }
    }
    public PlacedStructure SpawnStructure(StructureKind kind,Vector3 pos,Quaternion rot,float cooldown)
    {
        var obj=BuildVisuals.Create(kind,false);
        obj.transform.SetParent(structuresRoot.transform,false);
        obj.transform.SetPositionAndRotation(pos,rot);
        var s=obj.AddComponent<PlacedStructure>(); s.Initialize(kind); s.SetCooldown(cooldown);
        structures.Add(s); return s;
    }
    bool HasStructure(StructureKind kind)
    {
        foreach(var s in structures) if(s && s.Kind==kind) return true;
        return false;
    }
    void Advance()
    {
        int old=Stage;
        if(Stage==0 && inventory.Count(ResourceType.Wood)>=5) Stage=1;
        if(Stage==1 && inventory.Count(ResourceType.Stone)>=3) Stage=2;
        if(Stage==2 && HasStructure(StructureKind.Campfire)) Stage=3;
        if(Stage==3 && HasStructure(StructureKind.Workbench)) Stage=4;
        if(Stage==4 && HasStructure(StructureKind.Shelter) && shelterSet) Stage=5;
        if(Stage==5 && HasStructure(StructureKind.SignalBeacon)) Stage=6;
        if(Stage!=old) { Notify("Objective updated: "+Objective); PlayCue(0); }
    }
    public void UseStructure(PlacedStructure s)
    {
        if(Mode!=ExpeditionMode.Playing || !s) return;
        switch(s.Kind) {
            case StructureKind.Campfire:
                if(s.Cooldown>0) { Notify("Fire is cooling down."); return; }
                Health=Mathf.Min(100,Health+25); s.SetCooldown(20);
                Notify("Rested by the fire. Health restored."); break;
            case StructureKind.Workbench: OpenCraft(); return;
            case StructureKind.Shelter:
                Vector3 candidate=s.transform.position+s.transform.right*2.3f;
                var land=ground ? ground.GetComponent<Collider>() : null;
                if(!land || !land.Raycast(new Ray(candidate+Vector3.up*5,Vector3.down),out RaycastHit floor,12) || floor.point.y<=-.85f) {
                    Notify("Place the shelter farther inland."); return;
                }
                candidate.y=floor.point.y+.1f;
                foreach(var obstruction in Physics.OverlapCapsule(candidate+Vector3.up*.35f,
                    candidate+Vector3.up*1.5f,.25f,~0,QueryTriggerInteraction.Ignore))
                    if(obstruction.gameObject!=ground && !obstruction.transform.IsChildOf(inventory.transform)) {
                        Notify("Clear the space beside the shelter first."); return;
                    }
                respawn=candidate;
                shelterSet=true; Advance(); Notify("Respawn point set at shelter."); break;
            case StructureKind.RainCollector:
                if(s.Cooldown>0) { Notify("Collector is refilling."); return; }
                Water=100; s.SetCooldown(45); Notify("Water replenished."); break;
            case StructureKind.SignalBeacon:
                if(Stage<6) { Notify("Complete the earlier objectives first."); return; }
                Stage=7; ClearPlacement(); SetMode(ExpeditionMode.Complete);
                PlayCue(2); SaveTo(SavePath); return;
        }
        PlayCue(1);
    }
    public void Drink() { if(Mode!=ExpeditionMode.Playing) return; Water=100; Notify("Water replenished."); PlayCue(1); }
    public bool Feed(float amount)
    {
        if(Mode!=ExpeditionMode.Playing) return false;
        if(Food>=99) { Notify("You are already full."); return false; }
        Food=Mathf.Min(100,Food+amount); Health=Mathf.Min(100,Health+2);
        Notify("Ate berries. Food restored."); PlayCue(1); return true;
    }
    public void Dismantle(PlacedStructure s)
    {
        if(Mode!=ExpeditionMode.Playing || !s || !structures.Contains(s)) return;
        var before=inventory.CaptureSlots();
        foreach(var cost in SurvivalRecipes.Get(s.Kind).costs) {
            int refund=Mathf.Max(1,(cost.amount+1)/2);
            if(inventory.Add(cost.type,refund)!=refund) {
                inventory.RestoreSlots(before); Notify("Make inventory space for the refund."); return;
            }
        }
        var kind=s.Kind;
        structures.Remove(s); s.gameObject.SetActive(false); Destroy(s.gameObject);
        if(kind==StructureKind.Shelter && !HasStructure(kind)) { shelterSet=false; respawn=startPosition; if(Stage>=5) Stage=4; }
        if(kind==StructureKind.Workbench && !HasStructure(kind) && Stage>=4) Stage=3;
        if(kind==StructureKind.Campfire && !HasStructure(kind) && Stage>=3) Stage=2;
        if(kind==StructureKind.SignalBeacon && !HasStructure(kind) && Stage>=6) Stage=5;
        Notify("Structure dismantled. Half the materials were recovered."); PlayCue(0);
    }
    public void Eat()
    {
        if(Food>=99) { Notify("You are already full."); return; }
        if(inventory.TryExchange(new[]{new ResourceCost(ResourceType.Leaf,1)})) {
            Food=Mathf.Min(100,Food+20); Health=Mathf.Min(100,Health+3);
            Notify("Ate a leaf. Food restored."); PlayCue(1);
        } else Notify("Gather leaves to eat.");
    }
    public void Notify(string text)
    {
        message=text; messageUntil=Time.unscaledTime+4;
        if(hud) hud.SetMessage(text);
    }
    void PlayCue(int index)
    {
        if(audioSource && cues!=null) audioSource.PlayOneShot(cues[index],Volume*.5f);
    }
    public void SetVolume(float value) { Volume=Mathf.Clamp01(value); ApplySettings(); }
    public void SetMouseScale(float value) { MouseScale=Mathf.Clamp(value,.5f,2f); ApplySettings(); }
    void ApplySettings()
    {
        if(cameraController) cameraController.sensitivity=baseSensitivity*MouseScale;
        if(audioSource) audioSource.volume=Volume;
        if(ambience) ambience.volume=Volume*.14f;
        PlayerPrefs.SetFloat("expedition-volume",Volume); PlayerPrefs.SetFloat("expedition-mouse",MouseScale);
    }
    void Update()
    {
        if(!inventory) return;
        var kb=Keyboard.current;
        bool invOpen=inventoryUI && inventoryUI.IsOpen;
        if(hud) hud.SetInventoryOpen(invOpen);
        if(inventoryUI) inventoryUI.SetGameplayVisible(Mode==ExpeditionMode.Playing);
        if(!invOpen && kb!=null) {
            if(Mode==ExpeditionMode.Playing) {
                if(placing.HasValue) UpdatePlacement();
                else if(kb.escapeKey.wasPressedThisFrame) Pause();
                else if(kb.cKey.wasPressedThisFrame) OpenCraft();
                else if(kb.bKey.wasPressedThisFrame) { OpenCraft(); if(hud) hud.ShowBuildTab(); }
                else if(kb.hKey.wasPressedThisFrame) Eat();
                else if(kb.xKey.wasPressedThisFrame && interaction && interaction.CurrentTarget is PlacedStructure structure)
                    Dismantle(structure);
                else if(kb.f5Key.wasPressedThisFrame) { if(SaveTo(SavePath)) Notify("Game saved."); }
                else if(kb.f9Key.wasPressedThisFrame) { if(ContinueGame()) Notify("Save loaded."); }
            } else if(kb.escapeKey.wasPressedThisFrame &&
                (Mode==ExpeditionMode.Paused || Mode==ExpeditionMode.Crafting)) CloseMenu();
        }
        if(Mode==ExpeditionMode.Playing && !invOpen) {
            float dt=Time.deltaTime;
            if(inventory.transform.position.y < -1.2f) {
                MovePlayer(respawn,Quaternion.identity);
                Notify("Returned to shore.");
            }
            Food=Mathf.Max(0,Food-dt*.10f); Water=Mathf.Max(0,Water-dt*.16f);
            if(Food<=0 || Water<=0) Health=Mathf.Max(0,Health-dt*1.8f);
            else if(Food>65 && Water>65) Health=Mathf.Min(100,Health+dt*.035f);
            if(Health<=0) {
                MovePlayer(respawn,Quaternion.identity); Health=Food=Water=100;
                Notify("Returned to your respawn point.");
            }
            TimeOfDay=(TimeOfDay+dt/720f)%1f;
            UpdateSun(); Advance();
            saveTimer+=dt;
            if(saveTimer>=60) { saveTimer=0; SaveTo(SavePath); }
        }
        hudTimer-=Time.unscaledDeltaTime;
        if(hudTimer<=0 && hud) {
            hudTimer=.15f; hud.RefreshHud(messageUntil>Time.unscaledTime?message:"");
        }
    }
    void LateUpdate()
    {
        if(Mode!=ExpeditionMode.Playing) { Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
    }
    void UpdateSun()
    {
        float solar=Mathf.Sin((TimeOfDay-.25f)*Mathf.PI*2);
        float daylight=Mathf.Clamp01(solar*1.5f);
        if(sun) {
            float elevation=solar>=0 ? solar*65f : -solar*35f;
            sun.transform.rotation=Quaternion.Euler(90f-elevation,-30+(TimeOfDay-.5f)*120,0);
            sun.intensity=initialSun*Mathf.Lerp(.24f,1,daylight);
            sun.color=Color.Lerp(new Color(.67f,.77f,1),initialSunColor,daylight);
        }
        RenderSettings.ambientIntensity=initialAmbient*Mathf.Lerp(.65f,1,daylight);
    }
    public bool SaveTo(string path)
    {
        if(!sessionActive || !inventory) return false;
        var d=new ExpeditionSave {
            stage=Stage, position=inventory.transform.position, rotation=inventory.transform.rotation,
            respawn=respawn, health=Health, food=Food, water=Water, timeOfDay=TimeOfDay,
            completed=Stage>=7, shelterSet=shelterSet, inventory=inventory.CaptureSlots()
        };
        foreach(var n in nodes) if(n && !string.IsNullOrEmpty(n.PersistentId))
            d.nodes.Add(new SavedNode{id=n.PersistentId,available=n.Available,remaining=n.RespawnRemaining,quantity=n.QuantityRemaining});
        foreach(var b in forage) if(b && !string.IsNullOrEmpty(b.PersistentId))
            d.nodes.Add(new SavedNode{id=b.PersistentId,available=b.Available,remaining=b.Remaining});
        foreach(var s in structures) if(s)
            d.structures.Add(new SavedStructure{kind=s.Kind,position=s.transform.position,
                rotation=s.transform.rotation,cooldown=s.Cooldown});
        try {
            string temp=path+".tmp"; File.WriteAllText(temp,JsonUtility.ToJson(d,true));
            if(File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path);
            return true;
        } catch(Exception) { Notify("Could not save the game."); return false; }
    }
    public bool LoadFrom(string path)
    {
        if(!File.Exists(path)) return false;
        ExpeditionSave d;
        try { d=JsonUtility.FromJson<ExpeditionSave>(File.ReadAllText(path)); }
        catch(Exception) { return false; }
        if(d==null || d.version!=1 || d.inventory==null) return false;
        ClearPlacement();
        foreach(var s in structures) if(s) { s.gameObject.SetActive(false); Destroy(s.gameObject); }
        structures.Clear();
        var savedNodes=new Dictionary<string,SavedNode>();
        if(d.nodes!=null) foreach(var n in d.nodes) if(n!=null && !string.IsNullOrEmpty(n.id)) savedNodes[n.id]=n;
        foreach(var n in nodes) if(n) {
            if(savedNodes.TryGetValue(n.PersistentId??"",out var state)) n.RestoreState(state.available,state.remaining,state.quantity);
            else n.RestoreState(true,0);
        }
        foreach(var b in forage) if(b) {
            if(savedNodes.TryGetValue(b.PersistentId??"",out var state)) b.Restore(state.available?0:state.remaining);
            else b.Restore(0);
        }
        if(d.structures!=null) foreach(var s in d.structures)
            if(s!=null && Enum.IsDefined(typeof(StructureKind),s.kind))
                SpawnStructure(s.kind,s.position,s.rotation,s.cooldown);
        inventory.RestoreSlots(d.inventory); MovePlayer(d.position,d.rotation);
        respawn=d.respawn; shelterSet=d.shelterSet; Health=Mathf.Clamp(d.health,1,100); Food=Mathf.Clamp(d.food,0,100);
        Water=Mathf.Clamp(d.water,0,100); TimeOfDay=Mathf.Repeat(d.timeOfDay,1);
        Stage=Mathf.Clamp(d.stage,0,7); sessionActive=true; saveTimer=0;
        return true;
    }
    void OnApplicationPause(bool paused) { if(paused && sessionActive) SaveTo(SavePath); }
    void OnApplicationQuit() { if(sessionActive) SaveTo(SavePath); sessionActive=false; }
    void OnDestroy()
    {
        if(Instance!=this) return;
        Instance=null; Time.timeScale=1;
        if(sun) { sun.intensity=initialSun; sun.color=initialSunColor; sun.transform.rotation=initialSunRotation; }
        RenderSettings.ambientIntensity=initialAmbient;
    }
}

