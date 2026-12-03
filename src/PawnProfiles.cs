using System.Text.Json;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimWorldTrainer;

public sealed class PawnProfileEntry
{
    public string Original { get; set; } = "";
    public string Value { get; set; } = "";
    public bool Locked { get; set; }
}

public sealed class PawnProfileTemplate
{
    public int Version { get; set; } = 1;
    public Dictionary<string, PawnProfileEntry> Values { get; set; } = new(StringComparer.Ordinal);
}

public sealed class PawnProfiles(Game game) : GameComponent
{
    private Dictionary<int, Dictionary<string, PawnProfileEntry>> profiles = [];
    private readonly Stack<Edit[]> undo = new();
    private readonly Stack<Edit[]> redo = new();
    private readonly PawnAutomation automation = new();

    private sealed record Edit(Pawn Pawn, PawnField Field, string Before, string After,
        PawnProfileEntry? Previous, PawnProfileEntry? Next);

    internal static PawnProfiles? CurrentProfiles => Current.Game?.GetComponent<PawnProfiles>();

    internal PawnProfileEntry? Entry(Pawn pawn, string key) =>
        profiles.GetValueOrDefault(pawn.thingIDNumber)?.GetValueOrDefault(key);

    internal static bool HasProfile(Pawn pawn) => CurrentProfiles?.profiles.ContainsKey(pawn.thingIDNumber) == true;

    internal static string? Value(Pawn pawn, string key)
    {
        PawnProfileEntry? entry = CurrentProfiles?.Entry(pawn, key);
        return entry is not null && BasicCheatRules.IsColonist(pawn) ? entry.Value : null;
    }

    internal static float Number(Pawn pawn, string key, float fallback = 1f) =>
        PawnFields.TryNumber(Value(pawn, key), out float value) ? value : fallback;

    internal static bool Enabled(Pawn pawn, string key) => Value(pawn, key) == "true";

    public override void ExposeData()
    {
        string? json = Scribe.mode == LoadSaveMode.Saving ? JsonSerializer.Serialize(profiles) : null;
        Scribe_Values.Look(ref json, "trainerPawnProfiles");
        if (Scribe.mode != LoadSaveMode.LoadingVars || string.IsNullOrEmpty(json)) return;
        try
        {
            profiles = JsonSerializer.Deserialize<Dictionary<int, Dictionary<string, PawnProfileEntry>>>(json) ?? [];
        }
        catch (JsonException exception)
        {
            Log.Error($"[RimWorld Trainer] Could not read colonist profiles: {exception.Message}");
        }
    }

    internal int Apply(IEnumerable<Pawn> pawns, string key, string input, bool locked)
    {
        return Commit(pawns.Select(pawn => Prepare(pawn, PawnFields.FindField(pawn, key), input, locked)));
    }

    internal int Reset(IEnumerable<Pawn> pawns)
    {
        return Commit(pawns.SelectMany(pawn =>
        {
            var entries = profiles.GetValueOrDefault(pawn.thingIDNumber);
            if (entries is null) return Enumerable.Empty<Edit?>();
            var fields = PawnFields.For(pawn).ToDictionary(field => field.Key, StringComparer.Ordinal);
            return entries.Select(pair =>
            {
                if (fields.GetValueOrDefault(pair.Key) is not { } field)
                    return new Edit(pawn, PawnFields.Unavailable(pair.Key), "", "", pair.Value, null);
                string before = field.Read(pawn);
                string after = field.Normalize(pair.Value.Original) ?? before;
                return new Edit(pawn, field, before, after, pair.Value, null);
            }).ToArray();
        }));
    }

    internal PawnProfileTemplate Capture(Pawn pawn)
    {
        var template = new PawnProfileTemplate();
        foreach (PawnField field in PawnFields.For(pawn).Where(field => field.Portable && field.Writable))
        {
            string? value = field.Normalize(field.Read(pawn));
            if (value is null) continue;
            template.Values[field.Key] = new PawnProfileEntry { Value = value, Locked = Entry(pawn, field.Key)?.Locked == true };
        }

        return template;
    }

    internal int Paste(IEnumerable<Pawn> pawns, PawnProfileTemplate template)
    {
        return Commit(pawns.SelectMany(pawn =>
        {
            var fields = PawnFields.For(pawn).Where(field => field.Portable)
                .ToDictionary(field => field.Key, StringComparer.Ordinal);
            return template.Values.Where(pair => pair.Value is not null && pair.Value.Value is not null)
                .Select(pair => Prepare(pawn, fields.GetValueOrDefault(pair.Key), pair.Value.Value, pair.Value.Locked));
        }));
    }

    internal bool CanUndo => undo.Count > 0;
    internal bool CanRedo => redo.Count > 0;
    internal int Undo() => Replay(undo, redo, reverse: true);
    internal int Redo() => Replay(redo, undo, reverse: false);

    private int Replay(Stack<Edit[]> source, Stack<Edit[]> destination, bool reverse)
    {
        if (!source.TryPop(out Edit[]? edits)) return 0;
        var completed = new List<Edit>();
        foreach (Edit edit in reverse ? edits.Reverse() : edits)
        {
            string expected = reverse ? edit.After : edit.Before;
            PawnProfileEntry? expectedEntry = reverse ? edit.Next : edit.Previous;
            if (Entry(edit.Pawn, edit.Field.Key) != expectedEntry ||
                edit.Field.CheckLive && edit.Field.Read(edit.Pawn) != expected) continue;
            if (Perform(edit, reverse)) completed.Add(edit);
        }

        if (reverse) completed.Reverse();
        if (completed.Count > 0) destination.Push(completed.ToArray());
        return completed.Count;
    }

    private Edit? Prepare(Pawn pawn, PawnField? field, string input, bool locked)
    {
        if (field is null || !field.Writable || field.Normalize(input) is not { } next) return null;
        string before = field.Read(pawn);
        PawnProfileEntry? previous = Entry(pawn, field.Key);
        locked &= field.Lockable;
        if (before == next && locked == (previous?.Locked == true)) return null;
        return new Edit(pawn, field, before, next, previous, new PawnProfileEntry
        {
            Original = previous?.Original ?? before,
            Value = next,
            Locked = locked
        });
    }

    private int Commit(IEnumerable<Edit?> candidates)
    {
        var completed = new List<Edit>();
        foreach (Edit? edit in candidates)
        {
            if (edit is not null && Perform(edit, reverse: false)) completed.Add(edit);
        }

        if (completed.Count > 0)
        {
            undo.Push(completed.ToArray());
            redo.Clear();
        }
        return completed.Count;
    }

    private bool Perform(Edit edit, bool reverse)
    {
        Pawn pawn = edit.Pawn;
        if (TrainerUi.CurrentMap is not { } map || !ColonistActions.IsAvailable(pawn, map)) return false;
        string target = reverse ? edit.Before : edit.After;
        PawnProfileEntry? entry = reverse ? edit.Previous : edit.Next;
        try
        {
            if (edit.Field.Write is { } write && edit.Field.Read(pawn) != target && !write(pawn, target)) return false;
            if (entry is null)
            {
                if (profiles.TryGetValue(pawn.thingIDNumber, out var existing))
                {
                    existing.Remove(edit.Field.Key);
                    if (existing.Count == 0) profiles.Remove(pawn.thingIDNumber);
                }
            }
            else
            {
                if (!profiles.TryGetValue(pawn.thingIDNumber, out var existing))
                    profiles[pawn.thingIDNumber] = existing = new Dictionary<string, PawnProfileEntry>(StringComparer.Ordinal);
                existing[edit.Field.Key] = entry;
            }
            if (edit.Field.Key == PawnAutomation.Key) automation.Forget(pawn);
            if (edit.Field.Key is "work.focus" or "work.bypass" or PawnWorkAssignment.Key)
            {
                pawn.Notify_DisabledWorkTypesChanged();
                pawn.workSettings?.Notify_UseWorkPrioritiesChanged();
            }
            return true;
        }
        catch (Exception exception)
        {
            Log.Warning($"[RimWorld Trainer] Could not change {edit.Field.Key} for {pawn}: {exception.Message}");
            return false;
        }
    }

    public override void GameComponentTick()
    {
        if (profiles.Count == 0 || Find.TickManager.TicksGame % 60 != 0) return;
        foreach (Map map in game.Maps)
        {
            foreach (Pawn pawn in map.mapPawns.FreeColonists)
                Maintain(pawn);
        }

        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled) continue;
            foreach (Pawn pawn in caravan.PawnsListForReading)
                Maintain(pawn);
        }
    }

    private void Maintain(Pawn pawn)
    {
        if (!BasicCheatRules.IsColonist(pawn) || !profiles.TryGetValue(pawn.thingIDNumber, out var entries)) return;
        if (entries.Values.Any(entry => entry.Locked))
        {
            foreach (PawnField field in PawnFields.LockableFor(pawn))
            {
                if (field.Lockable && entries.TryGetValue(field.Key, out PawnProfileEntry? entry) && entry.Locked &&
                    field.Read(pawn) != entry.Value)
                {
                    try { field.Write?.Invoke(pawn, entry.Value); }
                    catch (Exception exception)
                    {
                        entry.Locked = false;
                        Log.Warning($"[RimWorld Trainer] Unlocked unavailable field {field.Key}: {exception.Message}");
                    }
                }
            }
        }

        if (Enabled(pawn, "health.noBloodLoss") || Enabled(pawn, "health.noDependency"))
        {
            foreach (Hediff condition in pawn.health.hediffSet.hediffs.ToArray())
            {
                if (Enabled(pawn, "health.noBloodLoss") && condition.def == HediffDefOf.BloodLoss ||
                    Enabled(pawn, "health.noDependency") && BasicCheatHooks.IsDependency(condition))
                    pawn.health.RemoveHediff(condition);
            }
        }

        bool refill = Enabled(pawn, "care.needs");
        float refillThreshold = Number(pawn, "care.refillThreshold", 100f) / 100f;
        foreach (Need need in pawn.needs?.AllNeeds ?? [])
        {
            bool maintainFull = refill && need.CurLevelPercentage < refillThreshold || need switch
            {
                Need_Rest => Enabled(pawn, "needs.noRest"),
                Need_Joy => Enabled(pawn, "needs.noJoy"),
                Need_Comfort => Enabled(pawn, "needs.fullComfort"),
                Need_Beauty => Enabled(pawn, "needs.fullBeauty"),
                _ => false
            };
            if (maintainFull && Entry(pawn, $"need.{need.def.defName}")?.Locked != true)
                need.CurLevelPercentage = 1f;
        }

        if (Enabled(pawn, "care.heal") || Enabled(pawn, "care.combatHeal") && pawn.Drafted)
        {
            ColonistActions.HealFreshInjuries(pawn);
        }
        if (entries.GetValueOrDefault(PawnAutomation.Key)?.Value is { } rules)
            automation.Tick(pawn, rules, Find.TickManager.TicksGame);

    }
}
