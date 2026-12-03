using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal static class TrainerUi
{
    public static readonly Color Canvas = new(0.076f, 0.091f, 0.088f);
    public static readonly Color Surface = new(0.117f, 0.139f, 0.131f);
    public static readonly Color Raised = new(0.156f, 0.181f, 0.165f);
    public static readonly Color Border = new(0.231f, 0.268f, 0.245f);
    public static readonly Color Ink = new(0.945f, 0.947f, 0.899f);
    public static readonly Color Accent = new(0.714f, 0.836f, 0.634f);
    public static readonly Color AccentSurface = new(0.214f, 0.277f, 0.209f);
    public static readonly Color TextMuted = new(0.692f, 0.745f, 0.695f);
    public static readonly Color TextDisabled = new(0.535f, 0.58f, 0.545f);
    public static readonly Color TextWarning = new(0.925f, 0.776f, 0.523f);
    public static readonly Color Danger = new(1f, 0.665f, 0.568f);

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
        TextAt(rect, label, Ink);
        Rule(rect.x, rect.yMax, rect.width);
    }

    public static void DrawCard(Rect rect) => Widgets.DrawBoxSolidWithOutline(rect, Surface, Border);

    public static void Rule(float x, float y, float width) =>
        Widgets.DrawBoxSolid(new Rect(x, y, width, 1f), Border);

    public static void DrawRow(Rect rect, int index, bool selected = false, bool interactive = false)
    {
        bool hover = interactive && Mouse.IsOver(rect);
        Widgets.DrawBoxSolid(rect, selected || hover ? AccentSurface : index % 2 == 0 ? Raised : Surface);
        if (selected) Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 3f, rect.height), Accent);
    }

    public static void TextAt(Rect rect, string text, Color color, GameFont font = GameFont.Small,
        TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        if (rect.width <= 0f || rect.height <= 0f) return;
        TextAnchor previous = Text.Anchor;
        Text.Anchor = anchor;
        Label(rect, text, color, font);
        Text.Anchor = previous;
    }

    public static void Meter(Rect rect, float value, Color color)
    {
        Widgets.DrawBoxSolid(rect, Canvas);
        if (float.IsFinite(value) && value > 0f)
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width * Math.Clamp(value, 0f, 1f), rect.height), color);
    }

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
        if (rect.width <= 0f || rect.height <= 0f) return false;
        Color background = !active ? Surface : primary ? AccentSurface : Raised;
        Color text = !active ? TextDisabled : primary ? Accent : Ink;
        Color border = active && primary ? Accent : Border;
        return Widgets.CustomButtonText(ref rect, label, background, text, border, active: active) && active;
    }

    public static void ConfirmChange(string preview, Action apply) =>
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(preview, apply));

    public static Rect StatusCard(Rect panel, string message)
    {
        Rect card = new(panel.x, panel.y, panel.width, 48f);
        DrawCard(card);
        Rect label = card.ContractedBy(12f);
        TextAt(label, message, TextWarning);
        RegisterTooltip(label, message);
        return card;
    }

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
