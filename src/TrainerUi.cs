using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal static class TrainerUi
{
    public static readonly Color Canvas = new(0.055f, 0.075f, 0.092f);
    public static readonly Color Surface = new(0.086f, 0.118f, 0.145f);
    public static readonly Color Raised = new(0.115f, 0.159f, 0.193f);
    public static readonly Color Border = new(0.19f, 0.25f, 0.30f);
    public static readonly Color Accent = new(0.47f, 0.87f, 0.81f);
    public static readonly Color AccentSurface = new(0.10f, 0.25f, 0.26f);
    public static readonly Color TextMuted = new(0.66f, 0.74f, 0.80f);
    public static readonly Color TextDisabled = new(0.51f, 0.58f, 0.64f);
    public static readonly Color TextWarning = new(1f, 0.77f, 0.49f);

    public static Map? CurrentMap => WorldRendererUtility.WorldRendered ? null : Find.CurrentMap;

    public static void RegisterTooltip(Rect rect, string? help)
    {
        if (help is not null && TrainerMod.Instance?.ShowTooltips == true)
        {
            TooltipHandler.TipRegion(rect, help);
        }
    }

    public static void GroupHeading(Rect rect, string label)
    {
        Label(rect, label, Accent);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax, rect.width, 1f), Border);
    }

    public static void DrawCard(Rect rect) => Widgets.DrawBoxSolidWithOutline(rect, Raised, Border);

    public static void LabelMuted(Rect rect, string label) => Label(rect, label, TextMuted);

    public static void Label(Rect rect, string label, Color color, GameFont? font = null)
    {
        Color previousColor = GUI.color;
        GameFont previousFont = Text.Font;
        GUI.color = color;
        if (font is { } size) Text.Font = size;
        Widgets.LabelEllipses(rect, label);
        Text.Font = previousFont;
        GUI.color = previousColor;
    }

    public static bool Button(Rect rect, string label, bool active = true, bool primary = false)
    {
        Color background = !active ? Surface : primary ? AccentSurface : Raised;
        Color text = !active ? TextDisabled : primary ? Accent : Color.white;
        Color border = active && primary ? Accent : Border;
        return Widgets.CustomButtonText(ref rect, label, background, text, border, active: active) && active;
    }

    public static void ConfirmChange(string preview, Action apply) =>
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(preview, apply));

    public static Pawn? SelectedColonist(Map map) =>
        Find.Selector.SingleSelectedThing is Pawn pawn && ColonistActions.IsAvailable(pawn, map) ? pawn : null;

    public static void DrawColonistPicker(Rect rect, Map map, Pawn? selected, Action<Pawn> select)
    {
        if (selected is null && !map.mapPawns.FreeColonistsSpawned.Any(pawn => ColonistActions.IsAvailable(pawn, map)))
        {
            Button(rect, "No free colonists on this map", active: false);
            return;
        }

        string label = selected is null ? "Choose colonist" : $"Colonist: {selected.LabelShortCap}";
        if (!Button(rect, label)) return;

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
