using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal static class TrainerUi
{
    public static Map? CurrentMap => WorldRendererUtility.WorldRendered ? null : Find.CurrentMap;

    public static void RegisterTooltip(Rect rect, string? help)
    {
        if (help is not null && TrainerMod.Instance?.ShowTooltips == true)
        {
            TooltipHandler.TipRegion(rect, help);
        }
    }

    public static bool ActionButton(Rect rect, string label, string help, bool enabled = true)
    {
        RegisterTooltip(rect, help);
        return Widgets.ButtonText(rect, label, active: enabled) && enabled;
    }

    public static void ConfirmChange(string preview, Action apply) =>
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(preview, apply));

    public static Pawn? SelectedColonist(Map map) =>
        Find.Selector.SingleSelectedThing is Pawn pawn && ColonistActions.IsAvailable(pawn, map) ? pawn : null;

    public static void DrawColonistPicker(Rect rect, Map map, Pawn? selected, Action<Pawn> select)
    {
        string label = selected is null ? "Choose colonist" : $"Colonist: {selected.LabelShortCap}";
        if (!Widgets.ButtonText(rect, label)) return;

        var choices = map.mapPawns.FreeColonistsSpawned
            .Where(pawn => ColonistActions.IsAvailable(pawn, map))
            .OrderBy(pawn => pawn.LabelShort, StringComparer.CurrentCultureIgnoreCase)
            .Select(pawn => new FloatMenuOption(pawn.LabelShortCap, () => select(pawn)))
            .ToList();
        if (choices.Count == 0)
        {
            choices.Add(new FloatMenuOption("No available colonists on this map.", null));
        }

        Find.WindowStack.Add(new FloatMenu(choices));
    }
}
