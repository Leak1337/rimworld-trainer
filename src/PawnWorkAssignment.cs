using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal static class PawnWorkAssignment
{
    internal const string Key = "work.assignedActivity";

    internal static WorkGiverDef? Assigned(Pawn pawn) =>
        PawnProfiles.Value(pawn, Key) is { Length: > 0 } id
            ? DefDatabase<WorkGiverDef>.GetNamedSilentFail(id)
            : null;
}
