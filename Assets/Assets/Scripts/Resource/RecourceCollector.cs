using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerInventory))]
public class ResourceCollector : MonoBehaviour
{
    private PlayerInventory inventory;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
    }

    public int AddResource(ResourceType type, int amount)
    {
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        return inventory != null ? inventory.Add(type, amount) : 0;
    }

    public int GetAmount(ResourceType type)
    {
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        return inventory != null ? inventory.Count(type) : 0;
    }
}
