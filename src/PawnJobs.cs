using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimWorldTrainer;

internal static class PawnJobs
{
    private static readonly AccessTools.FieldRef<JobDriver, List<Toil>> Toils =
        AccessTools.FieldRefAccess<JobDriver, List<Toil>>("toils");
    private static readonly AccessTools.FieldRef<JobDriver, int> TicksLeft =
        AccessTools.FieldRefAccess<JobDriver, int>("ticksLeftThisToil");
    private static readonly AccessTools.FieldRef<JobDriver_PlantWork, float> PlantWork =
        AccessTools.FieldRefAccess<JobDriver_PlantWork, float>("workDone");
    private static readonly AccessTools.FieldRef<JobDriver_PlantSow, float> SowingWork =
        AccessTools.FieldRefAccess<JobDriver_PlantSow, float>("sowWorkDone");
    private static readonly AccessTools.FieldRef<JobDriver_SmoothWall, float> SmoothingWork =
        AccessTools.FieldRefAccess<JobDriver_SmoothWall, float>("workLeft");

    internal static bool TryFinishWork(Pawn pawn, Map map)
    {
        if (!ColonistActions.IsAvailable(pawn, map) || pawn.jobs?.curDriver is not { } driver ||
            pawn.CurJob is not { } job) return false;

        List<Toil> toils = Toils(driver);
        if (driver.CurToilIndex < 0 || driver.CurToilIndex >= toils.Count) return false;
        ToilCompleteMode completion = toils[driver.CurToilIndex].defaultCompleteMode;
        if (completion == ToilCompleteMode.PatherArrival) return false;

        switch (driver)
        {
            case JobDriver_DoBill bill when completion == ToilCompleteMode.Never && bill.workLeft > 0f:
                bill.workLeft = 0f;
                return true;
            case JobDriver_ConstructFinishFrame when completion == ToilCompleteMode.Never &&
                job.GetTarget(TargetIndex.A).Thing is Frame frame && Construction.IsOwnedPlan(frame, map):
                if (Construction.BlockedReason(frame, map, pawn) is not null) return false;
                Construction.CompletePlans([frame], map, pawn);
                return true;
            case JobDriver_PlantWork plantWork when completion == ToilCompleteMode.Never &&
                job.GetTarget(TargetIndex.A).Thing is Plant plant:
                PlantWork(plantWork) = Math.Max(PlantWork(plantWork), plant.def.plant.harvestWork);
                return true;
            case JobDriver_PlantSow plantSow when completion == ToilCompleteMode.Never &&
                job.plantDefToSow?.plant is { } sow:
                SowingWork(plantSow) = Math.Max(SowingWork(plantSow), sow.sowWork);
                return true;
            case JobDriver_SmoothWall smooth when completion == ToilCompleteMode.Never:
                SmoothingWork(smooth) = 0f;
                return true;
            default:
                // The driver runs its normal finish action and follows its normal next-toil sequence.
                if (completion != ToilCompleteMode.Delay || TicksLeft(driver) <= 0) return false;
                TicksLeft(driver) = 1;
                return true;
        }
    }

    internal static bool IsAvailable(Pawn pawn, WorkGiverDef def)
    {
        return def.workType is { } workType && !pawn.WorkTypeIsDisabled(workType) && pawn.jobs is not null &&
            pawn.workSettings is { Initialized: true } && !pawn.Drafted && !pawn.Downed && !pawn.InMentalState;
    }

    internal static bool TryAssign(Pawn pawn, Map map, WorkGiverDef def, IntVec3 cell)
    {
        if (!ColonistActions.IsAvailable(pawn, map) || !IsAvailable(pawn, def) || !cell.InBounds(map)) return false;
        WorkGiver worker = def.Worker;
        if (worker.ShouldSkip(pawn, forced: true)) return false;
        Job? job = worker.NonScanJob(pawn);
        if (job is null && worker is WorkGiver_Scanner scanner)
        {
            if (def.scanThings)
            {
                foreach (Thing thing in cell.GetThingList(map).ToArray())
                {
                    if (!scanner.PotentialWorkThingRequest.Accepts(thing) || !scanner.HasJobOnThing(pawn, thing, forced: true))
                        continue;
                    job = scanner.JobOnThing(pawn, thing, forced: true);
                    if (job is not null) break;
                }
            }

            if (job is null && def.scanCells && scanner.HasJobOnCell(pawn, cell, forced: true))
                job = scanner.JobOnCell(pawn, cell, forced: true);
        }

        if (job is null) return false;
        job.workGiverDef = def;
        return pawn.jobs.TryTakeOrderedJobPrioritizedWork(job, worker, cell);
    }
}
