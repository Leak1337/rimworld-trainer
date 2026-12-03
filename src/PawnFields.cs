using System.Globalization;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed record PawnChoice(string Value, string Label);

internal sealed record PawnField(string Key, string Group, string Label, Func<Pawn, string> Read,
    Func<string, string?> Normalize, Func<Pawn, string, bool>? Write = null,
    IReadOnlyList<PawnChoice>? Choices = null, bool Lockable = false, bool Portable = true, bool Writable = true,
    bool CheckLive = true);

internal static partial class PawnFields
{
    internal static PawnField? FindField(Pawn pawn, string key) => For(pawn).FirstOrDefault(field => field.Key == key);

    internal static PawnField Unavailable(string key) =>
        new(key, "", "", _ => "", _ => null, Writable: false, CheckLive: false);

    internal static IEnumerable<PawnField> For(Pawn pawn) =>
        Identity(pawn).Concat(Skills(pawn)).Concat(Needs(pawn)).Concat(Health(pawn)).Concat(Work(pawn))
            .Concat(Combat()).Concat(Equipment()).Concat(Expansions(pawn)).Concat(PawnAdvancedFields.For(pawn)).Append(PawnAutomation.Field);

    internal static IEnumerable<PawnField> LockableFor(Pawn pawn) =>
        Skills(pawn).Concat(Needs(pawn)).Concat(WorkPriorities(pawn)).Concat(Expansions(pawn)).Concat(PawnAdvancedFields.Lockable(pawn)).Where(field => field.Lockable);

    private static IEnumerable<PawnField> Identity(Pawn pawn)
    {
        const string group = "Identity";
        if (pawn.Name is NameTriple)
        {
            yield return TextField("name.first", group, "First name", p => ((NameTriple)p.Name).First,
                (p, value) => { var name = (NameTriple)p.Name; p.Name = new NameTriple(value, name.Last, name.NickSet ? name.Nick : null); });
            yield return TextField("name.last", group, "Last name", p => ((NameTriple)p.Name).Last,
                (p, value) => { var name = (NameTriple)p.Name; p.Name = new NameTriple(name.First, value, name.NickSet ? name.Nick : null); });
            yield return TextField("name.nick", group, "Nickname", p => ((NameTriple)p.Name).NickSet ? ((NameTriple)p.Name).Nick : "",
                (p, value) => { var name = (NameTriple)p.Name; p.Name = new NameTriple(name.First, name.Last, value.Length > 0 ? value : null); }, allowEmpty: true);
        }

        yield return Age("age.biological", "Biological age (years)", p => p.ageTracker.AgeBiologicalTicks,
            (p, ticks) => p.ageTracker.AgeBiologicalTicks = ticks);
        yield return Age("age.chronological", "Chronological age (years)", p => p.ageTracker.AgeChronologicalTicks,
            (p, ticks) => p.ageTracker.BirthAbsTicks = Find.TickManager.TicksAbs - ticks) with { CheckLive = false };
        yield return Choice("identity.gender", group, "Gender", p => p.gender.ToString(),
            (p, value) => { p.gender = Enum.Parse<Gender>(value); Visuals(p); }, EnumChoices<Gender>());

        if (pawn.story is not null)
        {
            yield return TextField("story.title", group, "Personal title", p => p.story.title ?? "",
                (p, value) => p.story.title = value.Length > 0 ? value : null, allowEmpty: true);
            yield return DefField<BodyTypeDef>("look.body", group, "Body type", p => p.story.bodyType,
                (p, def) => { p.story.bodyType = def; Visuals(p); });
            yield return DefField<HeadTypeDef>("look.head", group, "Head type", p => p.story.headType,
                (p, def) => { p.story.headType = def; Visuals(p); }, d => d.gender == Gender.None || d.gender == pawn.gender);
            yield return DefField<HairDef>("look.hair", group, "Hair style", p => p.story.hairDef,
                (p, def) => { p.story.hairDef = def; Visuals(p); });
            yield return ColorField("look.hairColor", "Hair color (hex RGB)", p => p.story.HairColor,
                (p, color) => p.story.HairColor = color);
            yield return new PawnField("look.skinColor", group, "Skin color (hex RGB or default)",
                p => p.story.skinColorOverride is { } color ? ColorText(color) : "default",
                value => value.Equals("default", StringComparison.OrdinalIgnoreCase) ? "default" : NormalizeColor(value),
                (p, value) =>
                {
                    p.story.skinColorOverride = value == "default" ? null : ParseColor(value);
                    Visuals(p);
                    return true;
                });
            yield return NullableDefField<BackstoryDef>("story.childhood", group, "Childhood", p => p.story.Childhood,
                (p, def) => { p.story.Childhood = def; p.Notify_DisabledWorkTypesChanged(); }, d => d.slot == BackstorySlot.Childhood);
            yield return NullableDefField<BackstoryDef>("story.adulthood", group, "Adulthood", p => p.story.Adulthood,
                (p, def) => { p.story.Adulthood = def; p.Notify_DisabledWorkTypesChanged(); }, d => d.slot == BackstorySlot.Adulthood);
            yield return TraitField();
        }

        if (pawn.style is not null)
        {
            yield return DefField<BeardDef>("look.beard", group, "Beard", p => p.style.beardDef,
                (p, def) => { p.style.beardDef = def; Visuals(p); });
            yield return DefField<TattooDef>("look.faceTattoo", group, "Face tattoo", p => p.style.FaceTattoo,
                (p, def) => { p.style.FaceTattoo = def; Visuals(p); }, d => d.tattooType == TattooType.Face);
            yield return DefField<TattooDef>("look.bodyTattoo", group, "Body tattoo", p => p.style.BodyTattoo,
                (p, def) => { p.style.BodyTattoo = def; Visuals(p); }, d => d.tattooType == TattooType.Body);
        }
    }

    private static PawnField TraitField()
    {
        string Read(Pawn pawn) => string.Join(",",
            pawn.story.traits.allTraits.Where(trait => trait.sourceGene is null)
                .Select(trait => $"{trait.def.defName}:{trait.Degree}").Order(StringComparer.Ordinal));

        bool TryTraits(string input, out List<(TraitDef Def, int Degree)> values)
        {
            values = [];
            foreach (string token in input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                string[] parts = token.Split(':');
                if (parts.Length != 2 || DefDatabase<TraitDef>.GetNamedSilentFail(parts[0]) is not { } def ||
                    !int.TryParse(parts[1], out int degree) || def.degreeDatas.All(data => data.degree != degree) ||
                    values.Any(existing => existing.Def == def || existing.Def.ConflictsWith(def))) return false;
                values.Add((def, degree));
            }
            return true;
        }

        return new PawnField("story.traits", "Identity", "Traits (add or remove from list)", Read,
            input => TryTraits(input, out var traits)
                ? string.Join(",", traits.Select(item => $"{item.Def.defName}:{item.Degree}").Order(StringComparer.Ordinal))
                : null,
            (pawn, input) =>
            {
                if (!TryTraits(input, out var desired)) return false;
                TraitSet set = pawn.story.traits;
                foreach (Trait current in set.allTraits.Where(trait => trait.sourceGene is null).ToArray())
                {
                    if (!desired.Contains((current.def, current.Degree))) set.RemoveTrait(current);
                }

                foreach (var (def, degree) in desired)
                {
                    if (!set.HasTrait(def)) set.GainTrait(new Trait(def, degree));
                }
                return true;
            },
            DefDatabase<TraitDef>.AllDefsListForReading.SelectMany(def => def.degreeDatas.Select(degree =>
                new PawnChoice($"{def.defName}:{degree.degree}", degree.label ?? def.defName))).ToArray());
    }

    private static IEnumerable<PawnField> Skills(Pawn pawn)
    {
        const string group = "Skills";
        yield return Rule("skill.noDecay", group, "Prevent skill decay");
        yield return Factor("stat.GlobalLearningFactor", group, "Learning multiplier");
        foreach (SkillRecord skill in pawn.skills?.skills ?? [])
        {
            if (skill.TotallyDisabled && !PawnProfiles.Enabled(pawn, "work.bypass")) continue;
            SkillDef def = skill.def;
            string key = $"skill.{def.defName}";
            SkillRecord Get(Pawn p) => p.skills.GetSkill(def);
            yield return Integer($"{key}.level", group, $"{def.LabelCap} · base level",
                p => Get(p).GetLevel(false), (p, value) => Get(p).Level = value, 0, 20, lockable: true);
            yield return NumberField($"{key}.xp", group, $"{def.LabelCap} · XP toward next level",
                p => Get(p).xpSinceLastLevel, (p, value) => Get(p).xpSinceLastLevel = Math.Min(value, Get(p).XpRequiredForLevelUp),
                0, 100000, lockable: true);
            yield return NumberField($"{key}.today", group, $"{def.LabelCap} · XP today",
                p => Get(p).xpSinceMidnight, (p, value) => Get(p).xpSinceMidnight = value, 0, 100000, lockable: true);
            yield return Choice($"{key}.passion", group, $"{def.LabelCap} · passion",
                p => Get(p).passion.ToString(), (p, value) => Get(p).passion = Enum.Parse<Passion>(value), EnumChoices<Passion>());
            yield return Config($"{key}.min", group, $"{def.LabelCap} · minimum level", "0", IntegerNormalizer(0, 20));
        }
    }

    private static IEnumerable<PawnField> Needs(Pawn pawn)
    {
        const string group = "Needs and mood";
        yield return Rule("care.needs", group, "Automatically refill needs");
        yield return Config("care.refillThreshold", group, "Automatic refill threshold (%)", "100", NumberNormalizer(0f, 100f));
        if (pawn.needs?.rest is not null) yield return Rule("needs.noRest", group, "Keep rest full");
        if (pawn.needs?.joy is not null) yield return Rule("needs.noJoy", group, "Keep recreation full");
        if (pawn.needs?.comfort is not null) yield return Rule("needs.fullComfort", group, "Keep comfort full");
        if (pawn.needs?.beauty is not null) yield return Rule("needs.fullBeauty", group, "Keep beauty full");
        yield return Rule("mood.noBreaks", group, "Prevent mental breaks");
        foreach (Need need in pawn.needs?.AllNeeds ?? [])
        {
            NeedDef def = need.def;
            Need? Get(Pawn p) => p.needs?.TryGetNeed(def);
            yield return new PawnField($"need.{def.defName}", group, $"{def.LabelCap} (%)",
                p => F((Get(p)?.CurLevelPercentage ?? 0f) * 100f), NumberNormalizer(0, 100),
                (p, value) =>
                {
                    if (Get(p) is not { } current) return false;
                    current.CurLevelPercentage = ParseNumber(value) / 100f;
                    return true;
                }, Lockable: true);
        }
    }

    private static IEnumerable<PawnField> Health(Pawn pawn)
    {
        const string group = "Health";
        yield return Rule("health.immortal", group, "Prevent death");
        yield return Rule("health.noAge", group, "Stop biological aging");
        yield return Rule("health.noBloodLoss", group, "Prevent blood loss");
        yield return Rule("health.noDependency", group, "Suppress dependency and withdrawal");
        yield return Rule("care.heal", group, "Automatically heal fresh injuries");
        yield return Factor("health.pain", group, "Pain sensitivity multiplier");
        yield return Factor("stat.ImmunityGainSpeed", group, "Immunity gain multiplier");
        yield return Factor("stat.InjuryHealingFactor", group, "Natural healing multiplier");
        yield return Config("offset.ToxicResistance", group, "Toxic resistance bonus (0–100%)", "0", NumberNormalizer(0f, 100f));
        if (ModsConfig.BiotechActive) yield return Factor("stat.Fertility", group, "Fertility multiplier", 10);
        foreach (PawnCapacityDef capacity in DefDatabase<PawnCapacityDef>.AllDefsListForReading.Where(def => def.CanShowOnPawn(pawn)))
        {
            yield return new PawnField($"baseCapacity.{capacity.defName}", group, $"{capacity.LabelCap} · effective capacity",
                p => F(p.health.capacities.GetLevel(capacity) * 100f) + "%", _ => null, Writable: false);
            yield return Factor($"capacity.{capacity.defName}", group, $"{capacity.LabelCap} · capacity multiplier", 10);
        }
    }

    private static IEnumerable<PawnField> Work(Pawn pawn)
    {
        const string group = "Work and schedule";
        yield return Rule("work.bypass", group, "Override disabled work and skill tags");
        yield return Rule("work.noFlee", group, "Suppress fleeing mental states");
        yield return Factor("stat.WorkSpeedGlobal", group, "Global work speed multiplier");
        foreach (string id in WorkStatNames)
        {
            if (DefDatabase<StatDef>.GetNamedSilentFail(id) is { } def)
                yield return Factor($"stat.{id}", group, $"{def.LabelCap} multiplier");
        }

        yield return Config("work.quality", group, "Produced quality offset", "0", IntegerNormalizer(-6, 6));
        if (pawn.CurJobDef is not null)
            yield return new PawnField("work.current", group, "Current activity", p => p.GetJobReport(), _ => null, Writable: false);
        if (pawn.workSettings is { Initialized: true })
        {
            var choices = DefDatabase<WorkTypeDef>.AllDefsListForReading.Where(def => !pawn.WorkTypeIsDisabled(def))
                .Select(def => new PawnChoice(def.defName, def.LabelCap)).Prepend(new PawnChoice("", "Normal priorities")).ToArray();
            yield return Config("work.focus", group, "Prioritize a single work type", "",
                value => choices.FirstOrDefault(choice => choice.Value == value.Trim())?.Value, choices);
            var activities = DefDatabase<WorkGiverDef>.AllDefsListForReading
                .Where(def => def.workType is { } type && !pawn.WorkTypeIsDisabled(type))
                .Select(def => new PawnChoice(def.defName, $"{def.workType.LabelCap} · {def.LabelCap} ({def.defName})"))
                .Prepend(new PawnChoice("", "Normal work")).ToArray();
            yield return Config(PawnWorkAssignment.Key, group, "Restrict scheduled work to an activity", "",
                value => activities.FirstOrDefault(choice => choice.Value == value.Trim())?.Value, activities);
        }
        foreach (PawnField field in WorkPriorities(pawn)) yield return field;
        if (pawn.timetable is not null)
        {
            for (int hour = 0; hour < 24; hour++)
            {
                int slot = hour;
                yield return DefField<TimeAssignmentDef>($"schedule.{slot}", group, $"{slot:00}:00",
                    p => p.timetable.GetAssignment(slot), (p, value) => p.timetable.SetAssignment(slot, value));
            }
        }
    }

    private static IEnumerable<PawnField> WorkPriorities(Pawn pawn)
    {
        const string group = "Work and schedule";
        if (pawn.workSettings is { Initialized: true })
        {
            foreach (WorkTypeDef work in DefDatabase<WorkTypeDef>.AllDefsListForReading.Where(def => !pawn.WorkTypeIsDisabled(def)))
            {
                yield return Integer($"work.priority.{work.defName}", group, $"{work.LabelCap} · priority (0–4)",
                    p => p.workSettings.GetPriority(work), (p, value) => p.workSettings.SetPriority(work, value), 0, 4, lockable: true);
            }
        }
    }

    private static IEnumerable<PawnField> Combat()
    {
        const string group = "Combat";
        yield return Rule("combat.god", group, "God Mode");
        yield return Rule("combat.oneHit", group, "One-hit kill (hostile pawns)");
        yield return Rule("care.combatHeal", group, "Automatically heal while drafted");
        yield return Factor("combat.melee", group, "Melee damage multiplier");
        yield return Factor("combat.ranged", group, "Ranged damage multiplier");
        yield return Factor("combat.incoming", group, "Incoming damage multiplier");
        yield return Factor("combat.fire", group, "Incoming fire damage multiplier");
        yield return Factor("combat.range", group, "Weapon range multiplier", 10);
        yield return Factor("combat.cooldown", group, "Ranged cooldown multiplier", 10);
        yield return Factor("combat.penetration", group, "Armor penetration multiplier");
        yield return Factor("stat.ShootingAccuracyPawn", group, "Shooting accuracy multiplier");
        yield return Factor("stat.MeleeDodgeChance", group, "Dodge multiplier");
        yield return Factor("stat.AimingDelayFactor", group, "Aiming time multiplier");
        yield return Factor("combat.stun", group, "Stun duration multiplier");
    }

    private static IEnumerable<PawnField> Equipment()
    {
        const string group = "Equipment";
        yield return Rule("gear.noWear", group, "Prevent passive apparel wear");
        yield return Rule("gear.unlimited", group, "Unlimited carrying");
        yield return Factor("stat.CarryingCapacity", group, "Carrying capacity multiplier");
    }

    internal static IEnumerable<PawnField> Expansions(Pawn pawn)
    {
        if (ModsConfig.IdeologyActive && pawn.ideo?.Ideo is not null)
        {
            var ideos = Find.IdeoManager.IdeosListForReading;
            yield return Choice("ideo.current", "Ideology", "Ideology", p => p.Ideo?.GetUniqueLoadID() ?? "",
                (p, id) => p.ideo.SetIdeo(ideos.First(ideo => ideo.GetUniqueLoadID() == id)),
                ideos.Select(ideo => new PawnChoice(ideo.GetUniqueLoadID(), ideo.name)).ToArray(), portable: false);
            yield return NumberField("ideo.certainty", "Ideology", "Certainty (%)", p => p.ideo.Certainty * 100f,
                (p, value) => p.ideo.OffsetCertainty(value / 100f - p.ideo.Certainty), 0, 100, lockable: true);
            yield return Factor("stat.CertaintyLossFactor", "Ideology", "Certainty loss multiplier");
        }
        if (ModsConfig.RoyaltyActive && pawn.HasPsylink && pawn.psychicEntropy is not null)
        {
            yield return NumberField("royalty.focus", "Royalty", "Psyfocus (%)", p => p.psychicEntropy.CurrentPsyfocus * 100f,
                (p, value) => p.psychicEntropy.OffsetPsyfocusDirectly(value / 100f - p.psychicEntropy.CurrentPsyfocus), 0, 100, lockable: true);
            yield return NumberField("royalty.heat", "Royalty", "Neural heat", p => p.psychicEntropy.EntropyValue,
                (p, value) =>
                {
                    p.psychicEntropy.RemoveAllEntropy();
                    if (value > 0f) p.psychicEntropy.TryAddEntropy(value, p, false, false);
                }, 0, pawn.psychicEntropy.MaxEntropy, lockable: true);
        }

        if (ModsConfig.BiotechActive && pawn.genes is not null)
        {
            yield return DefField<XenotypeDef>("biotech.xenotype", "Biotech", "Displayed xenotype",
                p => p.genes.Xenotype, (p, def) => p.genes.SetXenotypeDirect(def));
            if (pawn.mechanitor is not null)
                yield return Config("offset.MechBandwidth", "Biotech", "Mech bandwidth bonus", "0", IntegerNormalizer(0, 1000));
            if (pawn.genes.GetFirstGeneOfType<Gene_Hemogen>() is not null)
                yield return NumberField("biotech.hemogen", "Biotech", "Hemogen (%)",
                    p => (p.genes.GetFirstGeneOfType<Gene_Hemogen>()?.ValuePercent ?? 0f) * 100f,
                    (p, value) =>
                    {
                        if (p.genes.GetFirstGeneOfType<Gene_Hemogen>() is { } gene) gene.Value = value / 100f * gene.Max;
                    }, 0, 100, lockable: true);
        }
        if (ModsConfig.OdysseyActive)
        {
            foreach (StatDef def in OdysseyStats())
            {
                yield return new PawnField($"odyssey.stat.{def.defName}", "Odyssey", $"{def.LabelCap} · effective stat",
                    p => F(p.GetStatValue(def)), _ => null, Writable: false);
                yield return Factor($"stat.{def.defName}", "Odyssey", $"{def.LabelCap} multiplier");
                yield return PawnAdvancedFields.StatOverride(def, "Odyssey");
            }
        }

    }

    internal static IEnumerable<StatDef> OdysseyStats() =>
        DefDatabase<StatDef>.AllDefsListForReading.Where(IsOdysseyStat);

    internal static bool IsOdysseyStat(StatDef def) => PawnAdvancedFields.IsPawnStat(def) &&
        string.Equals(def.modContentPack?.PackageId, "ludeon.rimworld.odyssey", StringComparison.OrdinalIgnoreCase);

    internal static readonly string[] WorkStatNames =
        ["ConstructionSpeed", "MiningSpeed", "PlantWorkSpeed", "PlantHarvestYield", "ResearchSpeed",
         "GeneralLaborSpeed", "CookSpeed", "ButcheryFleshSpeed", "MedicalTendSpeed", "MedicalTendQuality", "DrugCookingSpeed"];

    private static PawnField Age(string key, string label, Func<Pawn, long> read, Action<Pawn, long> write)
    {
        static string Years(long ticks) => (ticks / (decimal)GenDate.TicksPerYear).ToString("0.#########", CultureInfo.InvariantCulture);
        static bool TryTicks(string input, out long ticks)
        {
            ticks = 0;
            if (!decimal.TryParse(input.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal years) ||
                years is < 0 or > 10000) return false;
            ticks = (long)Math.Round(years * GenDate.TicksPerYear);
            return true;
        }

        return new PawnField(key, "Identity", label, p => Years(read(p)),
            input => TryTicks(input, out long ticks) ? Years(ticks) : null,
            (p, value) =>
            {
                if (!TryTicks(value, out long ticks)) return false;
                write(p, ticks);
                return true;
            });
    }

    private static PawnField ColorField(string key, string label, Func<Pawn, Color> read, Action<Pawn, Color> write) =>
        new(key, "Identity", label, p => ColorText(read(p)), NormalizeColor,
            (p, value) => { write(p, ParseColor(value)); Visuals(p); return true; });

    private static Color ParseColor(string color)
    {
        ColorUtility.TryParseHtmlString(color, out Color parsed);
        return parsed;
    }

    private static string ColorText(Color color) => $"#{ColorUtility.ToHtmlStringRGB(color)}";
    private static string? NormalizeColor(string input) =>
        input.Trim() is { Length: 7 } value && value.StartsWith('#') && ColorUtility.TryParseHtmlString(value, out Color color)
            ? ColorText(color) : null;

    internal static void Visuals(Pawn pawn)
    {
        pawn.Drawer.renderer.SetAllGraphicsDirty();
        PortraitsCache.SetDirty(pawn);
    }

    private static PawnField TextField(string key, string group, string label, Func<Pawn, string> read,
        Action<Pawn, string> write, bool allowEmpty = false) =>
        new(key, group, label, read,
            input => input.Trim() is { Length: <= 80 } text && (allowEmpty || text.Length > 0) ? text : null,
            (p, value) => { write(p, value); return true; });

    internal static PawnField DefField<T>(string key, string group, string label, Func<Pawn, T?> read, Action<Pawn, T> write,
        Func<T, bool>? allowed = null) where T : Def
    {
        bool Valid(T def) => allowed?.Invoke(def) != false;
        return new PawnField(key, group, label, p => read(p)?.defName ?? "",
            value => DefDatabase<T>.GetNamedSilentFail(value.Trim()) is { } def && Valid(def) ? def.defName : null,
            (p, value) =>
            {
                if (DefDatabase<T>.GetNamedSilentFail(value) is not { } def) return false;
                write(p, def);
                return true;
            }, DefChoices<T>(Valid));
    }

    private static PawnField NullableDefField<T>(string key, string group, string label, Func<Pawn, T?> read, Action<Pawn, T?> write,
        Func<T, bool> allowed) where T : Def
    {
        return new PawnField(key, group, label, p => read(p)?.defName ?? "",
            value => string.IsNullOrWhiteSpace(value) ? "" :
                DefDatabase<T>.GetNamedSilentFail(value.Trim()) is { } def && allowed(def) ? def.defName : null,
            (p, value) =>
            {
                T? def = value.Length == 0 ? null : DefDatabase<T>.GetNamedSilentFail(value);
                if (value.Length != 0 && def is null) return false;
                write(p, def);
                return true;
            }, [new PawnChoice("", "None"), .. DefChoices(allowed)]);
    }

    private static PawnChoice[] DefChoices<T>(Func<T, bool> allowed) where T : Def =>
        DefDatabase<T>.AllDefsListForReading.Where(allowed).Select(def => new PawnChoice(def.defName, def.LabelCap)).ToArray();

    private static PawnField Choice(string key, string group, string label, Func<Pawn, string> read, Action<Pawn, string> write,
        IReadOnlyList<PawnChoice> choices, bool portable = true) =>
        new(key, group, label, read, value => choices.FirstOrDefault(choice => choice.Value.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase))?.Value,
            (p, value) => { write(p, value); return true; }, choices, Portable: portable);

    private static PawnChoice[] EnumChoices<T>() where T : struct, Enum =>
        Enum.GetNames<T>().Select(name => new PawnChoice(name, name)).ToArray();

    private static PawnField Integer(string key, string group, string label, Func<Pawn, int> read, Action<Pawn, int> write,
        int min, int max, bool lockable = false) =>
        new(key, group, label, p => read(p).ToString(CultureInfo.InvariantCulture), IntegerNormalizer(min, max),
            (p, value) => { write(p, int.Parse(value, CultureInfo.InvariantCulture)); return true; }, Lockable: lockable);

    internal static PawnField NumberField(string key, string group, string label, Func<Pawn, float> read, Action<Pawn, float> write,
        float min, float max, bool lockable = false) =>
        new(key, group, label, p => F(read(p)), NumberNormalizer(min, max),
            (p, value) => { write(p, ParseNumber(value)); return true; }, Lockable: lockable);

    private static PawnField Config(string key, string group, string label, string defaultValue, Func<string, string?> normalize,
        IReadOnlyList<PawnChoice>? choices = null) =>
        new(key, group, label, p => PawnProfiles.Value(p, key) ?? defaultValue, normalize, Choices: choices);

    private static PawnField Rule(string key, string group, string label) =>
        Config(key, group, label, "false", value => bool.TryParse(value, out bool enabled) ? enabled ? "true" : "false" : null,
            [new("true", "On"), new("false", "Off")]);

    private static PawnField Factor(string key, string group, string label, float max = 100) =>
        Config(key, group, label, "1", NumberNormalizer(0, max));

    private static Func<string, string?> IntegerNormalizer(int min, int max) => value =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) && number >= min && number <= max
            ? number.ToString(CultureInfo.InvariantCulture) : null;

    private static Func<string, string?> NumberNormalizer(float min, float max) => value =>
        TryNumber(value, out float number) && number >= min && number <= max ? F(number) : null;

    private static string F(float value) => value.ToString("0.######", CultureInfo.InvariantCulture);
    private static float ParseNumber(string value) => float.Parse(value, CultureInfo.InvariantCulture);
    internal static bool TryNumber(string? value, out float number) =>
        (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number) ||
         float.TryParse(value?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out number)) && float.IsFinite(number);
}
