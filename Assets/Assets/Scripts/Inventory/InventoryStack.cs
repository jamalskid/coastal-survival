using System;
using UnityEngine;

[Serializable]
public struct InventoryStack
{
    public ResourceType type;
    public int amount;
    public bool IsEmpty => amount <= 0;

    public InventoryStack(ResourceType type, int amount)
    {
        this.type = type;
        this.amount = amount;
    }
}
