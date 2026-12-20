using UnityEngine;

public class PlacedStructure : Interactable
{
    public StructureKind Kind { get; private set; }
    public float Cooldown { get; private set; }
    public void Initialize(StructureKind kind)
    {
        Kind=kind;
        var box=gameObject.AddComponent<BoxCollider>();
        Vector3 size=SurvivalRecipes.Get(kind).size;
        box.size=size; box.center=new Vector3(0,size.y*.5f,0);
    }
    void Update() { Cooldown=Mathf.Max(0,Cooldown-Time.deltaTime); }
    public void SetCooldown(float seconds) { Cooldown=Mathf.Max(0,seconds); }
    public override void Interact(PlayerInteraction interactor)
    {
        if(SurvivalGame.Instance) SurvivalGame.Instance.UseStructure(this);
    }
}

