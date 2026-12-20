using System.Collections;
using UnityEngine;

public class ResourceNode : Interactable
{
    [SerializeField] private ResourceType resourceType;
    [SerializeField, Min(1)] private int amount = 5;
    [SerializeField, Min(0f)] private float respawnTime = 30f;

    private Renderer[] renderers;
    private Collider[] colliders;
    [SerializeField] private string persistentId;
    private bool available = true;
    private float respawnAt;
    private Coroutine respawnRoutine;
    public ResourceType Type => resourceType;
    public string PersistentId => persistentId;
    public bool Available => available;
    public int QuantityRemaining => remaining;
    public float RespawnRemaining => available ? 0f : Mathf.Max(0f, respawnAt - Time.time);
    private int remaining;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        remaining = amount;
    }

    public override void Interact(PlayerInteraction interactor)
    {
        if (!available) return;

        ResourceCollector collector = interactor.GetComponent<ResourceCollector>();
        if (collector == null) return;

        int accepted = collector.AddResource(resourceType, remaining);
        remaining -= accepted;
        if (accepted > 0 && SurvivalGame.Instance != null)
            SurvivalGame.Instance.Notify("Gathered " + accepted + " " + ResourceIconLibrary.DisplayName(resourceType) + ".");
        else if (accepted == 0 && SurvivalGame.Instance != null)
            SurvivalGame.Instance.Notify("Inventory full.");

        // Leave the rest in the world if the inventory is full.
        if (remaining > 0) return;

        available = false;
        SetVisible(false);
        respawnAt = Time.time + respawnTime;
        respawnRoutine = StartCoroutine(Respawn(respawnTime));
    }

    private void SetVisible(bool visible)
    {
        foreach (Renderer r in renderers) r.enabled = visible;
        foreach (Collider c in colliders) c.enabled = visible;
    }

    public void RestoreState(bool isAvailable, float seconds, int quantity = -1)
    {
        if (respawnRoutine != null) StopCoroutine(respawnRoutine);
        remaining = quantity > 0 ? Mathf.Min(quantity, amount) : amount;
        available = isAvailable || seconds <= 0f;
        SetVisible(available);
        if (!available)
        {
            respawnAt = Time.time + seconds;
            respawnRoutine = StartCoroutine(Respawn(seconds));
        }
    }

    private IEnumerator Respawn(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        remaining = amount;
        available = true;
        SetVisible(true);
        respawnRoutine = null;
    }
}
