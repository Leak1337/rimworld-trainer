using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal static class TrainerUi
{
    public static Map? CurrentMap => WorldRendererUtility.WorldRendered ? null : Find.CurrentMap;

    public static bool ActionButton(Rect rect, string label, string help, bool enabled = true)
    {
        TooltipHandler.TipRegion(rect, help);
        return Widgets.ButtonText(rect, label, active: enabled) && enabled;
    }
}
