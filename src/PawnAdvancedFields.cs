using System.Globalization;
using System.Reflection;
using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal static class PawnAdvancedFields
{
    private sealed record FlightField(string Member, string Label, Func<Pawn_FlightTracker, int> Maximum,
        Func<Pawn_FlightTracker, bool> Available);

    private static readonly FlightField[] OdysseyFlightFields =
    [
        new("flightCooldownTicks", "Flight cooldown (ticks)", _ => GenDate.TicksPerDay, tracker => !tracker.Flying),
        new("flyingTicks", "Elapsed flight time (ticks)", tracker => Math.Max(0, tracker.MaxFlightTicks - 1), tracker => tracker.Flying)
    ];

    internal static IEnumerable<PawnField> Lockable(Pawn pawn)
    {
        foreach (ImmunityRecord record in pawn.health.immunity.ImmunityListForReading)
        {
            HediffDef def = record.hediffDef;
            ImmunityRecord? Get(Pawn target) => target.health.immunity.GetImmunityRecord(def);
            yield return new PawnField($"advanced.immunity.{def.defName}", "Advanced", $"{def.LabelCap} · immunity (%)",
                p => ((Get(p)?.immunity ?? 0f) * 100f).ToString("0.######", CultureInfo.InvariantCulture),
                Percent,
                (p, value) =>
                {
                    if (Get(p) is not { } immunity || !PawnFields.TryNumber(value, out float percent)) return false;
                    immunity.immunity = percent / 100f;
                    return true;
                }, Lockable: true);
        }

        foreach (Ability ability in pawn.abilities?.AllAbilitiesForReading ?? [])
        {
            AbilityDef def = ability.def;
            if (ability.CooldownTicksTotal <= 0 && !ability.HasCooldown) continue;
            Ability? Get(Pawn target) => target.abilities?.GetAbility(def, includeTemporary: true);
            yield return new PawnField($"advanced.cooldown.{def.defName}", "Advanced", $"{def.LabelCap} · cooldown (ticks)",
                p => (Get(p)?.CooldownTicksRemaining ?? 0).ToString(CultureInfo.InvariantCulture),
                input => BoundedTicks(input, GenDate.TicksPerDay * 15),
                (p, value) =>
                {
                    if (Get(p) is not { } current || !int.TryParse(value, out int ticks)) return false;
                    if (ticks == 0) current.ResetCooldown();
                    else current.StartCooldown(ticks);
                    return true;
                }, Lockable: true);
        }

    }

    internal static IEnumerable<PawnField> For(Pawn pawn)
    {
        foreach (PawnField field in Lockable(pawn)) yield return field;
        foreach (StatDef def in DefDatabase<StatDef>.AllDefsListForReading.Where(IsPawnStat))
        {
            if (ModsConfig.OdysseyActive && PawnFields.IsOdysseyStat(def)) continue;
            yield return StatOverride(def, "Advanced");
        }

        if (ModsConfig.OdysseyActive && pawn.flight is { CanEverFly: true } flight)
        {
            foreach (FlightField field in OdysseyFlightFields)
            {
                if (!field.Available(flight) || typeof(Pawn_FlightTracker).GetField(field.Member,
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) is not { FieldType: var type } member ||
                    type != typeof(int) || member.IsInitOnly) continue;
                yield return new PawnField($"odyssey.flight.{field.Member}", "Odyssey", field.Label,
                    p => ((int?)member.GetValue(p.flight) ?? 0).ToString(CultureInfo.InvariantCulture),
                    input => BoundedTicks(input, field.Maximum(flight)),
                    (p, value) =>
                    {
                        if (p.flight is not { CanEverFly: true } tracker || !field.Available(tracker) ||
                            BoundedTicks(value, field.Maximum(tracker)) is null) return false;
                        member.SetValue(tracker, int.Parse(value, CultureInfo.InvariantCulture));
                        return true;
                    }, Portable: false);
            }
        }
    }

    internal static bool IsPawnStat(StatDef def) =>
        def.category?.defName.StartsWith("Pawn", StringComparison.OrdinalIgnoreCase) == true;

    internal static PawnField StatOverride(StatDef def, string group)
    {
        string key = $"override.stat.{def.defName}";
        return new PawnField(key, group, $"{def.LabelCap} · fixed stat value",
            pawn => PawnProfiles.Value(pawn, key) ?? "",
            input =>
            {
                if (string.IsNullOrWhiteSpace(input)) return "";
                return PawnFields.TryNumber(input, out float value) && Math.Abs(value) <= 1000000f
                    ? value.ToString("0.######", CultureInfo.InvariantCulture) : null;
            });
    }

    private static string? BoundedTicks(string value, int max) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ticks) && ticks >= 0 && ticks <= max
            ? ticks.ToString(CultureInfo.InvariantCulture) : null;

    private static string? Percent(string value) =>
        PawnFields.TryNumber(value, out float percent) && percent is >= 0f and <= 100f
            ? percent.ToString("0.######", CultureInfo.InvariantCulture) : null;
}
