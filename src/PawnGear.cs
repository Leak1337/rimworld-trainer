using System.Text.Json;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed record PawnGearItem(string Slot, string Def, string? Stuff, int Count, int? Quality, float Condition, bool Tainted);

internal static partial class PawnExtraActions
{
    private static PawnGearItem[]? gearSet;

    private static IEnumerable<(string, Action?)> GearActions(Map map, Pawn pawn, Pawn[] targets, Action<string> report)
    {
        yield return ("Edit inventory, weapon or apparel", () => Choose("Carried items", Gear(pawn),
            item => $"{item.Thing.LabelCap} · {item.Slot}", item => GearItemMenu(map, pawn, item.Thing, item.Slot, report)));
        yield return ("Add an item to inventory", () => ChooseNewItem(map, pawn, "inventory", report));
        yield return ("Equip or replace a weapon", () => ChooseNewItem(map, pawn, "weapon", report));
        yield return ("Wear or replace apparel", () => ChooseNewItem(map, pawn, "apparel", report));
        yield return ("Repair carried items and clean tainted apparel", () => GroupConfirm(map, targets,
            "Repair and clean carried items", target =>
            {
                foreach (var (_, thing) in Gear(target))
                {
                    if (thing.def.useHitPoints) thing.HitPoints = thing.MaxHitPoints;
                    if (thing is Apparel item) item.WornByCorpse = false;
                }
            }, report));
        yield return ("Copy inventory and equipment to selected colonists", targets.Length < 2 ? null : () =>
            GroupConfirm(map, targets.Where(target => target != pawn).ToArray(), $"Copy {pawn.LabelShortCap}'s inventory and equipment",
                target => CopyGear(pawn, target), report));
        yield return ("Save carried items as an equipment set", () =>
        {
            gearSet = CaptureGear(pawn);
            GUIUtility.systemCopyBuffer = JsonSerializer.Serialize(gearSet);
            report($"Saved {gearSet.Length} stack(s) and copied equipment set JSON.");
        });
        yield return ("Equip saved set", gearSet is null ? null : () =>
        {
            PawnGearItem[] current = gearSet;
            GroupConfirm(map, targets, "Give selected colonists copies from the saved set",
                target => InstallGear(target, current), report);
        });
        yield return ("Save equipment set to file", () =>
        {
            var set = CaptureGear(pawn);
            try
            {
                string folder = GearDirectory;
                Directory.CreateDirectory(folder);
                string name = $"Equipment-{DateTime.Now:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}.json";
                File.WriteAllText(Path.Combine(folder, name), JsonSerializer.Serialize(set));
                gearSet = set;
                report($"Saved {set.Length} stack(s) in TrainerEquipmentSets.");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                report($"Could not save equipment: {exception.Message}");
            }
        });
        yield return ("Import equipment set from file", () =>
        {
            try
            {
                if (!Directory.Exists(GearDirectory))
                {
                    report("No equipment set files found.");
                    return;
                }
                Choose("Equipment set", Directory.EnumerateFiles(GearDirectory, "*.json").OrderDescending(),
                    Path.GetFileName, path => ImportGear(map, targets, report,
                        () => new FileInfo(path).Length <= 1_000_000 ? File.ReadAllText(path) : ""));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                report($"Could not open equipment sets: {exception.Message}");
            }
        });
        yield return ("Import equipment set from clipboard", () => ImportGear(map, targets, report, () => GUIUtility.systemCopyBuffer));
    }

    private static IEnumerable<(string Slot, Thing Thing)> Gear(Pawn pawn)
    {
        foreach (Thing thing in pawn.inventory?.innerContainer ?? [])
            yield return ("inventory", thing);
        foreach (Thing thing in pawn.equipment?.AllEquipmentListForReading ?? [])
            yield return ("weapon", thing);
        foreach (Apparel thing in pawn.apparel?.WornApparel ?? [])
            yield return ("apparel", thing);
    }

    private static void GearItemMenu(Map map, Pawn pawn, Thing thing, string slot, Action<string> report)
    {
        PawnEditorWindow.Menu([
            ("Drop on map", () => Confirm(map, pawn, $"Drop {thing.LabelCap}?",
                () => Drop(pawn, thing, slot), report)),
            ("Repair to 100%", !thing.def.useHitPoints ? null : () => Confirm(map, pawn, $"Repair {thing.LabelCap}?",
                () => { if (StillCarried(pawn, thing)) thing.HitPoints = thing.MaxHitPoints; }, report)),
            ("Set stack size", slot != "inventory" || thing.def.stackLimit <= 1 ? null : () =>
                Number("Stack size", thing.stackCount, 1, thing.def.stackLimit, count => Confirm(map, pawn,
                    $"Set {thing.LabelCap} stack size to {(int)count}?",
                    () => { if (StillCarried(pawn, thing)) thing.stackCount = (int)count; }, report))),
            ("Set quality", thing.TryGetComp<CompQuality>() is not { } comp ? null : () =>
                Choose("Quality", Enum.GetValues<QualityCategory>(), quality => quality.ToString(),
                    quality => Confirm(map, pawn, $"Set {thing.LabelCap} quality to {quality}?",
                        () => { if (StillCarried(pawn, thing)) comp.SetQuality(quality, null); }, report))),
            ("Clean taint", thing is not Apparel { WornByCorpse: true } apparel ? null : () => Confirm(map, pawn,
                $"Clean {thing.LabelCap}?", () => { if (StillCarried(pawn, thing)) apparel.WornByCorpse = false; }, report)),
            ("Change material", !thing.def.MadeFromStuff ? null : () => Choose("Material",
                GenStuff.AllowedStuffsFor(thing.def).ToArray(), material => material.LabelCap,
                material => Confirm(map, pawn, $"Change {thing.LabelCap} material to {material.LabelCap}?",
                    () =>
                    {
                        if (!StillCarried(pawn, thing)) return;
                        float health = thing.def.useHitPoints ? thing.HitPoints / (float)thing.MaxHitPoints : 1f;
                        thing.SetStuffDirect(material);
                        if (thing.def.useHitPoints) thing.HitPoints = Math.Max(1, (int)Math.Round(health * thing.MaxHitPoints));
                        PawnFields.Visuals(pawn);
                    }, report)))
        ]);
    }

    private static bool StillCarried(Pawn pawn, Thing thing) => Gear(pawn).Any(item => item.Thing == thing);

    private static void Drop(Pawn pawn, Thing thing, string slot)
    {
        if (!StillCarried(pawn, thing)) return;
        switch (slot)
        {
            case "weapon": pawn.equipment.TryDropEquipment((ThingWithComps)thing, out _, pawn.Position); break;
            case "apparel": pawn.apparel.TryDrop((Apparel)thing); break;
            default: pawn.inventory.innerContainer.TryDrop(thing, pawn.Position, pawn.Map, ThingPlaceMode.Near, out _); break;
        }
    }

    private static void ChooseNewItem(Map map, Pawn pawn, string slot, Action<string> report)
    {
        Choose("Item", DefDatabase<ThingDef>.AllDefsListForReading.Where(def => ItemSpawn.CanSpawn(def) &&
            (slot == "inventory" || slot == "weapon" && def.IsWeapon || slot == "apparel" && def.IsApparel)),
            def => $"{def.LabelCap} ({def.defName})", def =>
            {
                void WithMaterial(ThingDef? material)
                {
                    void Give(float amount) => Confirm(map, pawn, $"Give {pawn.LabelShortCap} {(int)amount} × {def.LabelCap}?",
                        () => InstallGear(pawn, [new PawnGearItem(slot, def.defName, material?.defName, (int)amount, null, 1f, false)]), report);
                    if (slot == "inventory" && def.stackLimit > 1)
                        Number("Quantity", 1, 1, def.stackLimit, Give);
                    else Give(1);
                }

                if (def.MadeFromStuff)
                    Choose("Material", GenStuff.AllowedStuffsFor(def).ToArray(), material => material.LabelCap, WithMaterial);
                else WithMaterial(null);
            });
    }

    private static PawnGearItem[] CaptureGear(Pawn source) => Gear(source).Where(item => ItemSpawn.CanSpawn(item.Thing.def))
        .Select(item => new PawnGearItem(item.Slot, item.Thing.def.defName, item.Thing.Stuff?.defName, item.Thing.stackCount,
            item.Thing.TryGetQuality(out QualityCategory quality) ? (int)quality : null,
            item.Thing.def.useHitPoints ? item.Thing.HitPoints / (float)item.Thing.MaxHitPoints : 1f,
            item.Thing is Apparel { WornByCorpse: true })).ToArray();

    internal static void CopyGear(Pawn source, Pawn target) => InstallGear(target, CaptureGear(source));

    private static string GearDirectory => Path.Combine(GenFilePaths.SaveDataFolderPath, "TrainerEquipmentSets");

    private static void ImportGear(Map map, Pawn[] targets, Action<string> report, Func<string> read)
    {
        try
        {
            string json = read();
            if (json.Length is > 0 and <= 1_000_000 &&
                JsonSerializer.Deserialize<PawnGearItem[]>(json) is { Length: > 0 and <= 500 } set)
            {
                GroupConfirm(map, targets, "Give selected colonists copies from the imported set",
                    target => InstallGear(target, set), report);
                gearSet = set;
                return;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            report($"Could not import equipment: {exception.Message}");
            return;
        }
        report("Choose a valid equipment-set JSON file or clipboard value.");
    }

    private static void InstallGear(Pawn pawn, IEnumerable<PawnGearItem> items)
    {
        foreach (PawnGearItem item in items)
        {
            if (item is null || string.IsNullOrEmpty(item.Def) ||
                DefDatabase<ThingDef>.GetNamedSilentFail(item.Def) is not { } def || !ItemSpawn.CanSpawn(def) ||
                item.Count < 1 || item.Count > def.stackLimit || !float.IsFinite(item.Condition)) continue;
            ThingDef? stuff = item.Stuff is { Length: > 0 } material ? DefDatabase<ThingDef>.GetNamedSilentFail(material) : null;
            if (def.MadeFromStuff && (stuff is null || !GenStuff.AllowedStuffsFor(def).Contains(stuff))) continue;
            if (!def.MadeFromStuff) stuff = null;
            Thing thing = ThingMaker.MakeThing(def, stuff);
            try
            {
                thing.stackCount = item.Count;
                if (def.useHitPoints)
                    thing.HitPoints = Math.Max(1, (int)Math.Round(Math.Clamp(item.Condition, 0f, 1f) * thing.MaxHitPoints));
                if (item.Quality is >= 0 and <= 6 && thing.TryGetComp<CompQuality>() is { } quality)
                    quality.SetQuality((QualityCategory)item.Quality.Value, null);
                if (thing is Apparel apparel) apparel.WornByCorpse = item.Tainted;
                switch (item.Slot)
                {
                    case "weapon" when def.IsWeapon && thing is ThingWithComps weapon && pawn.equipment is not null:
                        if (pawn.equipment.Primary is not { } primary ||
                            pawn.equipment.TryDropEquipment(primary, out _, pawn.Position))
                            pawn.equipment.AddEquipment(weapon);
                        break;
                    case "apparel" when thing is Apparel outfit && pawn.apparel is not null:
                        if (ApparelUtility.HasPartsToWear(pawn, def) && !pawn.apparel.WouldReplaceLockedApparel(outfit))
                            pawn.apparel.Wear(outfit, dropReplacedApparel: true);
                        break;
                    case "inventory" when pawn.inventory is not null:
                        pawn.inventory.innerContainer.TryAdd(thing);
                        break;
                }
            }
            finally
            {
                if (!thing.Destroyed && !thing.Spawned && thing.holdingOwner is null)
                    thing.Destroy(DestroyMode.Vanish);
            }
        }
    }
}
