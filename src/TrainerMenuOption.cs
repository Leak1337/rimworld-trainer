using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimWorldTrainer;

internal sealed class TrainerMenuOption : FloatMenuOption
{
    private readonly ThingDef? icon;
    private readonly bool destructive;

    internal TrainerMenuOption(string label, Action? choose, bool destructive = false) : base(label, choose)
    {
        this.destructive = destructive;
    }

    internal TrainerMenuOption(string label, Action? choose, ThingDef icon) : base(label, choose, icon)
    {
        this.icon = icon;
    }

    public override bool DoGUI(Rect rect, bool colonistOrdering, FloatMenu floatMenu)
    {
        Rect hit = new(rect.x, rect.y, rect.width, rect.height - 1f);
        bool hovered = !Disabled && Mouse.IsOver(hit);
        float opacity = GUI.color.a;
        TrainerUi.DrawMenuRow(rect, Disabled, hovered, destructive, opacity);

        bool compact = floatMenu.SizeMode == FloatMenuSizeMode.Tiny;
        float inset = compact ? 3f : 6f;
        Rect label = rect.ContractedBy(inset, 0f);
        if (icon is not null)
        {
            float size = Math.Min(compact ? 16f : 23f, hit.height - 2f);
            Widgets.ThingIcon(new Rect(label.x, hit.center.y - size / 2f, size, size), icon, alpha: opacity);
            label.xMin += compact ? 16f : 27f;
        }

        Color ink = Disabled ? TrainerUi.TextDisabled : destructive ? TrainerUi.Danger
            : hovered ? TrainerUi.Accent : TrainerUi.Ink;
        ink.a *= opacity;
        TrainerUi.TextAt(label, Label, ink, compact ? GameFont.Tiny : GameFont.Small, wrap: true);
        if (!Disabled) MouseoverSounds.DoRegion(hit);
        if (!Widgets.ButtonInvisible(hit)) return false;
        Chosen(colonistOrdering, floatMenu);
        return true;
    }
}
