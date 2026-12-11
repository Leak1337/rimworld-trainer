using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal static class CombatActions
{
    internal static Pawn[] Enemies(Map map)
    {
        var hostiles = map.attackTargetsCache.TargetsHostileToColony.Select(target => target.Thing).OfType<Pawn>().ToHashSet();
        return map.mapPawns.AllPawnsSpawned.Where(pawn => !pawn.Dead && !pawn.IsPrisonerOfColony &&
            pawn.Faction?.IsPlayer != true && !pawn.Position.Fogged(map) &&
            (pawn.HostileTo(Faction.OfPlayer) || hostiles.Contains(pawn))).ToArray();
    }

    internal static Pawn[] CaptureTargets(Pawn[] enemies, Pawn? selected)
    {
        // A selected hostile scopes the action even if that pawn cannot be captured.
        if (selected is not null && enemies.Contains(selected))
            return CanCapture(selected) ? [selected] : [];
        return enemies.Where(CanCapture).ToArray();
    }

    internal static bool HasCaptureBed(Map map, Pawn[] targets)
    {
        Building_Bed[] beds = FreePrisonerBeds(map).ToArray();
        return targets.Any(pawn => beds.Any(bed => CanUsePrisonerBed(bed, pawn)));
    }

    private static bool CanCapture(Pawn pawn) => pawn.RaceProps.Humanlike && pawn.guest is not null;

    internal static void Confirm(Map map, Pawn[] targets, bool capture)
    {
        Game? game = Current.Game;
        string title = capture
            ? (targets.Length == 1 ? $"Capture {targets[0].LabelShortCap}?" : $"Capture {targets.Length} visible enemies on this map?") +
                " An available prisoner bed is required for each captive."
            : $"Kill {targets.Length} visible enemies on this map?";
        TrainerUi.ConfirmChange(title, () =>
        {
            if (Current.Game != game || TrainerUi.CurrentMap != map)
            {
                Messages.Message("The original map is no longer active.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            var available = Enemies(map).ToHashSet();
            Pawn[] eligible = targets.Where(available.Contains).ToArray();
            if (capture && eligible.Length > 0 && !HasCaptureBed(map, eligible))
            {
                Messages.Message("No suitable prisoner bed is free.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            int affected = capture ? Capture(map, eligible) : Kill(eligible);
            string result = capture ? $"Captured {affected} of {targets.Length} enemies." :
                $"Defeated {affected} of {targets.Length} enemies.";
            if (affected > 0) DashboardSession.Record(result);
            Messages.Message(result, affected > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
        }, destructive: !capture);
    }

    private static int Kill(IEnumerable<Pawn> targets)
    {
        int killed = 0;
        foreach (Pawn pawn in targets)
        {
            if (!pawn.Spawned || pawn.Dead || pawn.IsPrisonerOfColony) continue;
            pawn.Kill(null);
            if (pawn.Dead) killed++;
        }
        return killed;
    }

    private static IEnumerable<Building_Bed> FreePrisonerBeds(Map map) =>
        map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>()
            .Where(bed => bed.ForPrisoners && bed.AnyUnoccupiedSleepingSlot && !bed.CurOccupants.Any());

    private static bool CanUsePrisonerBed(Building_Bed bed, Pawn pawn) =>
        RestUtility.CanUseBedNow(bed, pawn, checkSocialProperness: false,
            allowMedBedEvenIfSetToNoCare: true, guestStatusOverride: GuestStatus.Prisoner);

    private static int Capture(Map map, Pawn[] targets)
    {
        Building_Bed[] beds = FreePrisonerBeds(map).ToArray();
        var used = new HashSet<Building_Bed>();
        int captured = 0;
        foreach (Pawn pawn in targets)
        {
            if (!pawn.Spawned || pawn.Dead || pawn.IsPrisonerOfColony || !CanCapture(pawn)) continue;
            Building_Bed? bed = beds.FirstOrDefault(bed => !used.Contains(bed) && !bed.CurOccupants.Any() &&
                CanUsePrisonerBed(bed, pawn));
            if (bed is null) continue;

            pawn.guest.CapturedBy(Faction.OfPlayer);
            if (!pawn.IsPrisonerOfColony) continue;
            used.Add(bed);
            pawn.Position = bed.Position;
            pawn.Notify_Teleported(endCurrentJob: true);
            RestUtility.TuckIntoBed(bed, pawn, pawn, rescued: false);
            captured++;
        }
        return captured;
    }
}
