using UnityEngine;

public class ForageBush : Interactable
{
    [SerializeField] string persistentId;
    [SerializeField] GameObject berries;
    [SerializeField] float regrowSeconds=90;
    float readyAt;
    public string PersistentId => persistentId;
    public float Remaining => Mathf.Max(0,readyAt-Time.time);
    public bool Available => Remaining<=0;
    void Update()
    {
        if(berries && berries.activeSelf!=Available) berries.SetActive(Available);
    }
    public override void Interact(PlayerInteraction interactor)
    {
        var game=SurvivalGame.Instance;
        if(!game) return;
        if(!Available) { game.Notify("Berry patch is regrowing."); return; }
        if(!game.Feed(30)) return;
        Restore(regrowSeconds);
    }
    public void Restore(float seconds)
    {
        readyAt=Time.time+Mathf.Max(0,seconds);
        if(berries) berries.SetActive(seconds<=0);
    }
}

