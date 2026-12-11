using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal static class TrainerUi
{
    public const float Gap = 12f;
    public const float Padding = 12f;
    public const float ControlHeight = 32f;
    public const float ToggleHeight = 68f;
    public const float ScrollbarSpace = 18f;

    public static readonly Color Canvas = new Color32(16, 21, 28, 255);
    public static readonly Color Surface = new Color32(24, 31, 40, 255);
    public static readonly Color Raised = new Color32(33, 43, 54, 255);
    public static readonly Color Border = new Color32(48, 61, 75, 255);
    public static readonly Color Ink = new Color32(239, 244, 249, 255);
    public static readonly Color Accent = new Color32(134, 224, 204, 255);
    public static readonly Color AccentSurface = new Color32(29, 61, 61, 255);
    public static readonly Color TextMuted = new Color32(173, 187, 200, 255);
    public static readonly Color TextDisabled = new Color32(128, 141, 156, 255);
    public static readonly Color TextWarning = new Color32(239, 197, 126, 255);
    public static readonly Color Danger = new Color32(255, 164, 153, 255);

    private static readonly Color DangerSurface = new Color32(68, 40, 45, 255);
    private static readonly Color ButtonHover = new Color32(43, 55, 69, 255);
    private static readonly Color ScrollThumb = new Color32(83, 105, 121, 255);
    private static readonly Dictionary<GameFont, GUIStyle> FieldStyles = [];

    public static IWindowDrawing WindowDrawing { get; } = new TrainerWindowDrawing();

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

    public static void WindowTitle(Rect rect, string label) => TextAt(rect, label, Ink, GameFont.Medium);

    public static void StatusLine(Rect rect, string message, bool warning = false, GameFont font = GameFont.Small)
    {
        TextAt(rect, message, warning ? TextWarning : TextMuted, font);
        RegisterTooltip(rect, message);
    }

    public static void DrawCard(Rect rect, bool hovered = false, bool selected = false) =>
        Widgets.DrawBoxSolidWithOutline(rect, selected ? AccentSurface : hovered ? Raised : Surface,
            selected || hovered ? Accent : Border);

    public static void Rule(float x, float y, float width) =>
        Widgets.DrawBoxSolid(new Rect(x, y, width, 1f), Border);

    public static void DrawRow(Rect rect, int index, bool selected = false, bool interactive = false)
    {
        bool hover = interactive && Mouse.IsOver(rect);
        Widgets.DrawBoxSolid(rect, selected ? AccentSurface : hover ? ButtonHover : index % 2 == 0 ? Raised : Surface);
    }

    internal static void DrawMenuRow(Rect rect, bool disabled, bool hovered, bool destructive, float opacity)
    {
        Color fill = disabled ? Canvas : destructive ? DangerSurface : hovered ? AccentSurface : Surface;
        Color outline = hovered ? destructive ? Danger : Accent : Border;
        fill.a *= opacity;
        outline.a *= opacity;
        Widgets.DrawBoxSolidWithOutline(rect, fill, outline);
    }

    public static bool NavigationItem(Rect rect, string label, bool selected, GameFont font = GameFont.Small,
        TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        if (rect.width <= 0f || rect.height <= 0f) return false;
        if (selected || Mouse.IsOver(rect)) Widgets.DrawBoxSolid(rect, selected ? AccentSurface : Raised);
        if (selected) Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 2f, rect.height), Accent);
        TextAt(rect.ContractedBy(9f, 0f), label, selected ? Accent : TextMuted, font, anchor);
        return Widgets.ButtonInvisible(rect);
    }

    public static void EndScrollView(Rect viewport, Vector2 scroll, float contentHeight)
    {
        Widgets.EndScrollView();
        float overflow = contentHeight - viewport.height;
        if (overflow <= 0f || viewport.height <= 0f || viewport.width < 16f || Event.current?.type != EventType.Repaint)
            return;

        // The game still handles the full-width scrollbar for dragging and clicks.
        Rect track = new(viewport.xMax - 16f, viewport.y, 16f, viewport.height);
        float thumbHeight = Math.Min(track.height, Math.Max(20f, track.height * track.height / contentHeight));
        float thumbY = track.y + Math.Clamp(scroll.y / overflow, 0f, 1f) * (track.height - thumbHeight);
        Widgets.DrawBoxSolid(track, Canvas);
        Widgets.DrawBoxSolid(new Rect(track.center.x - 3f, thumbY, 6f, thumbHeight), ScrollThumb);
    }

    public static float ScrollContentWidth(Rect viewport, float contentHeight) =>
        Math.Max(0f, viewport.width - (contentHeight > viewport.height ? ScrollbarSpace : 0f));

    public static void TextAt(Rect rect, string text, Color color, GameFont font = GameFont.Small,
        TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
    {
        if (rect.width <= 0f || rect.height <= 0f) return;
        TextAnchor previous = Text.Anchor;
        Text.Anchor = anchor;
        Label(rect, text, color, font, wrap);
        Text.Anchor = previous;
    }

    public static void Meter(Rect rect, float value, Color color)
    {
        Widgets.DrawBoxSolid(rect, Canvas);
        if (float.IsFinite(value) && value > 0f)
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width * Math.Clamp(value, 0f, 1f), rect.height), color);
    }

    public static void LabelMuted(Rect rect, string label) => Label(rect, label, TextMuted);

    public static void Label(Rect rect, string label, Color color, GameFont? font = null, bool wrap = false)
    {
        Color previousColor = GUI.color;
        GameFont previousFont = Text.Font;
        GUI.color = color;
        if (font is { } size) Text.Font = size;
        if (wrap)
        {
            bool previousWrap = Text.WordWrap;
            Text.WordWrap = true;
            Widgets.Label(rect, label);
            Text.WordWrap = previousWrap;
        }
        else Widgets.LabelEllipses(rect, label);
        Text.Font = previousFont;
        GUI.color = previousColor;
    }

    public static bool Button(Rect rect, string label, bool active = true, bool primary = false, bool destructive = false)
    {
        if (rect.width <= 0f || rect.height <= 0f) return false;
        bool hovered = active && Mouse.IsOver(rect);
        Color text = !active ? TextDisabled : destructive ? Danger : primary ? Accent : Ink;
        Color fill = !active ? Surface : destructive ? DangerSurface : primary ? AccentSurface : hovered ? ButtonHover : Raised;
        Widgets.DrawBoxSolidWithOutline(rect, fill, hovered ? text : Border);
        TextAt(rect.ContractedBy(6f, 0f), label, text, GameFont.Small, TextAnchor.MiddleCenter);
        return active && Widgets.ButtonInvisible(rect);
    }

    public static bool MenuButton(Rect rect, string label, bool active = true) => Button(rect, $"{label}  ▾", active);

    public static void OpenMenu(List<TrainerMenuOption> options)
    {
        if (options.Count == 0) options.Add(new TrainerMenuOption("No available choices", null));
        Find.WindowStack.Add(new FloatMenu(options.Cast<FloatMenuOption>().ToList()));
    }

    public static string TextField(Rect rect, string value, int maxLength)
    {
        if (rect.width <= 2f || rect.height <= 2f) return value;
        Widgets.DrawBoxSolidWithOutline(rect, Canvas, Mouse.IsOver(rect) ? TextMuted : Border);
        if (!FieldStyles.TryGetValue(Text.Font, out GUIStyle? style))
        {
            style = new GUIStyle(Text.CurTextFieldStyle)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(8, 8, 0, 0)
            };
            foreach (GUIStyleState state in new[]
                     { style.normal, style.hover, style.active, style.focused, style.onNormal, style.onHover, style.onActive, style.onFocused })
            {
                state.background = null;
                state.textColor = Ink;
            }
            style.focused.textColor = Accent;
            FieldStyles.Add(Text.Font, style);
        }

        string entered = GUI.TextField(rect.ContractedBy(1f), value, style);
        return entered.Length <= maxLength ? entered : value;
    }

    public static Vector2 FormSize => new(Math.Min(440f, UI.screenWidth), Math.Min(151f, UI.screenHeight));

    public static string DrawFormField(Rect bounds, string title, string input, int maxLength, out Rect submit)
    {
        GroupHeading(new Rect(bounds.x, bounds.y, bounds.width - 28f, 27f), title);
        float buttonWidth = Math.Min(92f, bounds.width * 0.30f);
        submit = new Rect(bounds.xMax - buttonWidth, bounds.y + 39f, buttonWidth, ControlHeight);
        Rect field = new(bounds.x, submit.y, submit.x - bounds.x - Gap, ControlHeight);
        return TextField(field, input, maxLength);
    }

    public static int GridColumns(float width, float minimumCardWidth) => width >= 2f * minimumCardWidth + Gap ? 2 : 1;

    public static float GridHeight(int count, int columns, float cardHeight) =>
        ((count + columns - 1) / columns) * (cardHeight + Gap) - Gap;

    public static Rect GridCell(Rect area, int index, int columns, float height)
    {
        float width = (area.width - (columns - 1) * Gap) / columns;
        return new Rect(area.x + index % columns * (width + Gap), area.y + index / columns * (height + Gap), width, height);
    }

    public static bool ToggleCard(Rect bounds, string title, string description, bool available, bool enabled, bool selected = false)
    {
        bool hovered = available && Mouse.IsOver(bounds);
        DrawCard(bounds, hovered, selected);
        Rect area = bounds.ContractedBy(Padding, 0f);
        float statusWidth = available ? 44f : 80f;
        Rect status = new(area.xMax - statusWidth, area.y + 10f, statusWidth, 24f);
        bool on = available && enabled;
        Widgets.DrawBoxSolid(status, on ? AccentSurface : Canvas);
        TextAt(status, !available ? "Unavailable" : enabled ? "On" : "Off",
            on ? Accent : available ? TextMuted : TextDisabled, GameFont.Tiny, TextAnchor.MiddleCenter);
        TextAt(new Rect(area.x, area.y + 8f, area.width - statusWidth - 8f, 27f), title,
            available ? Ink : TextDisabled);
        string detail = available ? description : "Unavailable with this RimWorld build.";
        TextAt(new Rect(area.x, area.y + 36f, area.width, 22f), detail, TextMuted, GameFont.Tiny);
        RegisterTooltip(bounds, detail);
        return available && Widgets.ButtonInvisible(bounds);
    }

    private sealed class TrainerWindowDrawing : DefaultWindowDrawing, IWindowDrawing
    {
        void IWindowDrawing.DoWindowBackground(Rect rect) => Widgets.DrawBoxSolidWithOutline(rect, Canvas, Border);

        bool IWindowDrawing.DoCloseButton(Rect rect, string text) => Button(rect, text);

        bool IWindowDrawing.DoClostButtonSmall(Rect window)
        {
            Rect rect = new(window.xMax - 29f, window.y + 5f, 24f, 24f);
            RegisterTooltip(rect, "Close");
            return Button(rect, "×");
        }
    }

    public static void ConfirmChange(string preview, Action apply, bool destructive = false) =>
        Find.WindowStack.Add(new TrainerConfirmation(preview, apply, destructive));

    private sealed class TrainerConfirmation : Dialog_MessageBox
    {
        private const float Inset = 18f;
        private Vector2 scroll;

        public TrainerConfirmation(string preview, Action apply, bool destructive)
            : base(preview, "Confirm".Translate(), apply, "GoBack".Translate(), buttonADestructive: destructive,
                acceptAction: apply, cancelAction: () => { })
        {
            doWindowBackground = false;
        }

        protected override float Margin => 0f;

        public override Vector2 InitialSize
        {
            get
            {
                float width = Math.Min(520f, UI.screenWidth);
                GameFont previous = Text.Font;
                Text.Font = GameFont.Small;
                float height = Text.CalcHeight(text, Math.Max(1f, width - Inset * 2f));
                Text.Font = previous;
                return new Vector2(width, Math.Min(UI.screenHeight, Math.Clamp(height + Inset * 2f + Gap + ControlHeight, 132f, 340f)));
            }
        }

        public override void DoWindowContents(Rect bounds)
        {
            WindowDrawing.DoWindowBackground(bounds);
            Rect area = bounds.ContractedBy(Inset);
            float buttonsY = area.yMax - ControlHeight;
            DrawPreview(new Rect(area.x, area.y, area.width, buttonsY - area.y - Gap));
            float width = Math.Min(112f, (area.width - Gap) / 2f);
            Rect confirm = new(area.xMax - width, buttonsY, width, ControlHeight);
            Rect back = new(confirm.x - Gap - width, buttonsY, width, ControlHeight);
            if (Button(back, buttonBText))
            {
                OnCancelKeyPressed();
            }
            else if (Button(confirm, buttonAText, primary: !buttonADestructive, destructive: buttonADestructive))
            {
                OnAcceptKeyPressed();
            }
        }

        private void DrawPreview(Rect viewport)
        {
            if (viewport.width <= ScrollbarSpace || viewport.height <= 0f) return;
            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Color previousColor = GUI.color;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Ink;

            float height = Text.CalcHeight(text, viewport.width);
            if (height <= viewport.height)
            {
                Widgets.Label(viewport, text);
            }
            else
            {
                float width = viewport.width - ScrollbarSpace;
                Rect content = new(0f, 0f, width, Text.CalcHeight(text, width));
                Widgets.BeginScrollView(viewport, ref scroll, content);
                Widgets.Label(content, text);
                EndScrollView(viewport, scroll, content.height);
            }

            GUI.color = previousColor;
            Text.Anchor = previousAnchor;
            Text.Font = previousFont;
        }
    }

    public static Rect StatusCard(Rect panel, string message)
    {
        Rect card = new(panel.x, panel.y, panel.width, 48f);
        DrawCard(card);
        StatusLine(card.ContractedBy(Padding), message, warning: true);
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

        string label = selected is null ? "Choose colonist" : selected.LabelShortCap.ToString();
        RegisterTooltip(rect, selected?.LabelShortCap.ToString() ?? "Choose a colonist");
        if (!MenuButton(rect, label)) return;

        var choices = map.mapPawns.FreeColonistsSpawned
            .Where(pawn => ColonistActions.IsAvailable(pawn, map))
            .OrderBy(pawn => pawn.LabelShort, StringComparer.CurrentCultureIgnoreCase)
            .Select(pawn => new TrainerMenuOption(pawn.LabelShortCap, () => select(pawn)))
            .ToList();
        if (choices.Count == 0)
        {
            choices.Add(new TrainerMenuOption("No available colonists on this map.", null));
        }

        OpenMenu(choices);
    }
}
