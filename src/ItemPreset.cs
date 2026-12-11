using System.Diagnostics.CodeAnalysis;
using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal sealed class ItemPreset : IExposable
{
    private string itemDefName = "";
    private string? materialDefName;
    private int quantity;

    public ItemPreset() { }

    public ItemPreset(ThingDef item, ThingDef? material, int quantity)
    {
        itemDefName = item.defName;
        materialDefName = material?.defName;
        this.quantity = quantity;
    }

    internal int Quantity => quantity;

    internal bool Matches(ThingDef item, ThingDef? material, int amount) =>
        itemDefName == item.defName && materialDefName == material?.defName && quantity == amount;

    internal bool TryResolve([NotNullWhen(true)] out ThingDef? item, out ThingDef? material)
    {
        item = string.IsNullOrEmpty(itemDefName) ? null : DefDatabase<ThingDef>.GetNamedSilentFail(itemDefName);
        material = string.IsNullOrEmpty(materialDefName) ? null : DefDatabase<ThingDef>.GetNamedSilentFail(materialDefName);
        return item is not null && ItemSpawn.CanSpawn(item) &&
            quantity >= 1 && quantity <= ItemSpawn.MaxQuantity(item) &&
            (item.MadeFromStuff
                ? material is not null && GenStuff.AllowedStuffsFor(item, checkAllowedInStuffGeneration: false).Contains(material)
                : materialDefName is null);
    }

    internal string Label(ThingDef? item, ThingDef? material)
    {
        if (item is not null && (materialDefName is null || material is not null))
            return $"{quantity} × {ItemSpawn.ItemName(item, material)}";
        string name = materialDefName is null ? itemDefName : $"{materialDefName} {itemDefName}";
        return $"{quantity} × {name}";
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref itemDefName, "item", defaultValue: "");
        Scribe_Values.Look(ref materialDefName, "material");
        Scribe_Values.Look(ref quantity, "quantity");
    }
}
