using System;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerInventory : MonoBehaviour
{
    public const int Capacity = 24;
    public const int MaxStack = 99;

    [SerializeField] private InventoryStack[] slots = new InventoryStack[Capacity];

    public event Action Changed;
    public int SlotCount => slots.Length;

    private void Awake()
    {
        if (slots == null) slots = new InventoryStack[Capacity];
        if (slots.Length != Capacity) Array.Resize(ref slots, Capacity);
    }

    public InventoryStack GetSlot(int index) => slots[index];

    // Returns the number of items that actually fit.
    public int Add(ResourceType type, int amount)
    {
        if (amount <= 0) return 0;
        int remaining = amount;

        for (int i = 0; i < slots.Length && remaining > 0; i++)
        {
            if (slots[i].IsEmpty || slots[i].type != type) continue;
            int moved = Mathf.Min(MaxStack - slots[i].amount, remaining);
            if (moved <= 0) continue;
            slots[i].amount += moved;
            remaining -= moved;
        }

        for (int i = 0; i < slots.Length && remaining > 0; i++)
        {
            if (!slots[i].IsEmpty) continue;
            int moved = Mathf.Min(MaxStack, remaining);
            slots[i] = new InventoryStack(type, moved);
            remaining -= moved;
        }

        int accepted = amount - remaining;
        if (accepted > 0) Changed?.Invoke();
        return accepted;
    }

    public int Count(ResourceType type)
    {
        int total = 0;
        foreach (InventoryStack stack in slots)
            if (!stack.IsEmpty && stack.type == type) total += stack.amount;
        return total;
    }

    public void Transfer(int from, int to, bool split)
    {
        if (from == to || from < 0 || to < 0 ||
            from >= slots.Length || to >= slots.Length || slots[from].IsEmpty)
            return;

        InventoryStack source = slots[from];
        InventoryStack destination = slots[to];

        if (split && source.amount < 2) return;
        int requested = split ? (source.amount + 1) / 2 : source.amount;

        if (destination.IsEmpty)
        {
            slots[to] = new InventoryStack(source.type, requested);
            source.amount -= requested;
            slots[from] = source.amount > 0 ? source : default;
        }
        else if (destination.type == source.type)
        {
            int moved = Mathf.Min(requested, MaxStack - destination.amount);
            if (moved <= 0) return;
            destination.amount += moved;
            source.amount -= moved;
            slots[to] = destination;
            slots[from] = source.amount > 0 ? source : default;
        }
        else
        {
            if (split) return;
            slots[from] = destination;
            slots[to] = source;
        }

        Changed?.Invoke();
    }

    public InventoryStack[] CaptureSlots()
    {
        return (InventoryStack[])slots.Clone();
    }

    public void RestoreSlots(InventoryStack[] saved)
    {
        slots = new InventoryStack[Capacity];
        if (saved != null)
            for (int i = 0; i < Mathf.Min(saved.Length, Capacity); i++)
                if (saved[i].amount > 0 && System.Enum.IsDefined(typeof(ResourceType), saved[i].type))
                    slots[i] = new InventoryStack(saved[i].type, Mathf.Min(MaxStack, saved[i].amount));
        Changed?.Invoke();
    }

    private bool Simulate(ResourceCost[] costs, ResourceType? output, int amount,
        out InventoryStack[] result)
    {
        result = CaptureSlots();
        if (costs != null)
            foreach (ResourceCost cost in costs)
            {
                int remaining = Mathf.Max(0, cost.amount);
                for (int i = 0; i < result.Length && remaining > 0; i++)
                {
                    if (result[i].IsEmpty || result[i].type != cost.type) continue;
                    int take = Mathf.Min(remaining, result[i].amount);
                    result[i].amount -= take;
                    remaining -= take;
                    if (result[i].IsEmpty) result[i] = default;
                }
                if (remaining > 0) return false;
            }
        if (!output.HasValue || amount <= 0) return true;
        int left = amount;
        for (int i = 0; i < result.Length && left > 0; i++)
        {
            if (result[i].IsEmpty || result[i].type != output.Value) continue;
            int add = Mathf.Min(MaxStack - result[i].amount, left);
            result[i].amount += add; left -= add;
        }
        for (int i = 0; i < result.Length && left > 0; i++)
        {
            if (!result[i].IsEmpty) continue;
            int add = Mathf.Min(MaxStack, left);
            result[i] = new InventoryStack(output.Value, add); left -= add;
        }
        return left == 0;
    }

    public bool CanExchange(ResourceCost[] costs, ResourceType? output = null, int amount = 0)
    {
        return Simulate(costs, output, amount, out _);
    }

    public bool TryExchange(ResourceCost[] costs, ResourceType? output = null, int amount = 0)
    {
        if (!Simulate(costs, output, amount, out InventoryStack[] result)) return false;
        slots = result;
        Changed?.Invoke();
        return true;
    }
}
