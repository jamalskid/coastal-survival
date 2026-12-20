using System;
using UnityEngine;

[Serializable]
public struct ResourceCost
{
    public ResourceType type;
    public int amount;
    public ResourceCost(ResourceType type, int amount) { this.type = type; this.amount = amount; }
}

public enum StructureKind { Campfire, Workbench, Shelter, RainCollector, SignalBeacon }

public sealed class CraftRecipe
{
    public string name, description;
    public ResourceType output;
    public int amount;
    public bool needsWorkbench;
    public ResourceCost[] costs;
    public CraftRecipe(string name, string description, ResourceType output, int amount,
        bool needsWorkbench, params ResourceCost[] costs)
    {
        this.name=name; this.description=description; this.output=output;
        this.amount=amount; this.needsWorkbench=needsWorkbench; this.costs=costs;
    }
}

public sealed class StructureRecipe
{
    public StructureKind kind;
    public string name, description;
    public Vector3 size;
    public ResourceCost[] costs;
    public StructureRecipe(StructureKind kind, string name, string description, Vector3 size,
        params ResourceCost[] costs)
    {
        this.kind=kind; this.name=name; this.description=description; this.size=size; this.costs=costs;
    }
}

public static class SurvivalRecipes
{
    static ResourceCost Cost(ResourceType type, int amount) => new ResourceCost(type, amount);
    public static readonly CraftRecipe[] Crafts = {
        new CraftRecipe("Rope","Twisted plant fibers for structures.",ResourceType.Rope,1,false,Cost(ResourceType.Leaf,3)),
        new CraftRecipe("Charcoal","Carbon made from wood.",ResourceType.Charcoal,1,false,Cost(ResourceType.Wood,2)),
        new CraftRecipe("Iron Fragment","Refined pieces of iron ore.",ResourceType.IronFragment,1,true,Cost(ResourceType.Iron,1)),
        new CraftRecipe("Iron Bar","A solid ingot for advanced construction.",ResourceType.IronBar,1,true,Cost(ResourceType.IronFragment,2)),
        new CraftRecipe("Cooked Sulfur","Processed sulfur mineral.",ResourceType.CookedSulfur,1,true,Cost(ResourceType.Sulfur,1))
    };
    public static readonly StructureRecipe[] Structures = {
        new StructureRecipe(StructureKind.Campfire,"Campfire","Rest beside the fire to recover health.",
            new Vector3(1.6f,1.1f,1.6f),Cost(ResourceType.Wood,5),Cost(ResourceType.Stone,3)),
        new StructureRecipe(StructureKind.Workbench,"Workbench","Enables metal processing within 5 meters.",
            new Vector3(2.1f,1.2f,1.1f),Cost(ResourceType.Wood,8),Cost(ResourceType.Stone,4),Cost(ResourceType.Rope,2)),
        new StructureRecipe(StructureKind.Shelter,"Shelter","Set a new respawn point by interacting with it.",
            new Vector3(3.1f,2.7f,2.7f),Cost(ResourceType.Wood,12),Cost(ResourceType.Leaf,6),Cost(ResourceType.Rope,4)),
        new StructureRecipe(StructureKind.RainCollector,"Rain Collector","Refill your water here.",
            new Vector3(1.7f,1.9f,1.7f),Cost(ResourceType.Wood,6),Cost(ResourceType.Leaf,3),Cost(ResourceType.Rope,2)),
        new StructureRecipe(StructureKind.SignalBeacon,"Signal Beacon","Activate this beacon to complete the expedition.",
            new Vector3(1.8f,3.1f,1.8f),Cost(ResourceType.IronBar,4),Cost(ResourceType.Stone,8),Cost(ResourceType.Wood,8),Cost(ResourceType.Rope,3))
    };
    public static StructureRecipe Get(StructureKind kind) => Structures[(int)kind];
}

