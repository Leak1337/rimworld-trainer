using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed partial class DashboardPanel
{
    private readonly DashboardMapPreview miniMap = new();
    private readonly DashboardSaves saves = new();
    private ColonyIssue[] issues = [];
    private int radarPage;
    private int alertsPage;
    private int savePage;
    private int actionPage;
    private int modPage;
    private string[]? mods;

    partial void AddExtraWidgets()
    {
        Add(new("profiles", "Active cheat profile", DrawProfile, Wide: true));
        Add(new("score", "Colony score", DrawScore, Rows: 2));
        Add(new("threat", "Threat level", card => card.Lines(snapshot is { } current
            ? [$"{DashboardInsights.Threat(current.Hostiles.Length, current.Colonists.Length)}",
                $"{current.Hostiles.Length} visible active hostiles"] : ["Open a colony map."]), Rows: 2));
        Add(new("alerts", "Smart alerts", DrawAlerts, Rows: 5, Wide: true, Configure: ConfigureAlerts));
        Add(new("minimap", "Colony map", card => miniMap.Draw(card, snapshot), Rows: 8));
        Add(new("radar", "Enemy radar", DrawRadar, Rows: 6, Wide: true,
            Shortcuts: [new(ActionIds.KillEnemies, "Kill enemies"), new(ActionIds.CaptureEnemies, "Capture")]));
        Add(new("session", "Session timer", card => card.Lines(
            [$"{DashboardSession.CurrentSession?.Clock ?? "00:00:00"} in this session"]), Rows: 2));
        Add(new("counter", "Cheat counter", card => card.Lines(
            [$"{DashboardSession.CurrentSession?.ActionCount ?? 0:N0} successful trainer actions this session"]), Rows: 2));
        Add(new("undo", "Undo history", DrawHistory, Rows: 6, Wide: true));
        Add(new("connection", "Connection monitor", card => card.Lines(
            [Current.Game is null ? "No loaded game" : "Connected to the running game",
                snapshot is null ? "No active map" : "Map data is available"]), Rows: 2));
        Add(new("dlc", "DLC overview", DrawDlc, Rows: 5));
        Add(new("mods", "Mod monitor", DrawMods, Rows: 6, Wide: true));
        Add(new("favorites", "Favorite actions", drawFavorites, Rows: 5, Wide: true));
        Add(new("saves", "Recent saves", DrawSaves, Rows: 6, Wide: true,
            Shortcuts: [new(ActionIds.SaveCheckpoint, "Save checkpoint")]));
        Add(new("comparison", "Colony comparison", DrawComparison, Rows: 5, Wide: true));
        Add(new("notifications", "Notification center", DrawNotifications, Rows: 7, Wide: true));
        Add(new("automation", "Automation monitor", DrawAutomation, Rows: 5, Wide: true));
        Add(new("analyzer", "Smart Colony Analyzer", DrawAnalyzer, Rows: 8, Wide: true));
    }

    partial void ReadExtraWidgets(double now)
    {
        issues = snapshot is { } current ? DashboardInsights.Analyze(current).ToArray() : [];
        if (snapshot is { } state) DashboardSession.CurrentSession?.ReadAlerts(state.Map);
        saves.Refresh(now);
    }

    private static void DrawProfile(DashboardCard card)
    {
        if (DashboardSession.CurrentSession is not { } session) return;
        DrawAction(card.Row(0), $"Active profile: {ProfileName(session.Profile)}", true, () =>
        {
            var choices = Enum.GetValues<CheatProfile>().Select(profile => new TrainerMenuOption(ProfileName(profile),
                profile == session.Profile ? null : () =>
                {
                    if (profile == CheatProfile.Off)
                    {
                        session.Profile = profile;
                        return;
                    }

                    TrainerUi.ConfirmChange($"Enable {ProfileName(profile)} for this save?\n\n" +
                        $"{ProfileRules(profile)} Runs on every home map every in-game hour.",
                        () =>
                        {
                            if (DashboardSession.CurrentSession == session) session.Profile = profile;
                        });
                })).ToList();
            TrainerUi.OpenMenu(choices);
        });
        if (card.Capacity > 1)
            TrainerUi.TextAt(card.Row(1), ProfileRules(session.Profile), TrainerUi.TextMuted);
    }

    private static string ProfileName(CheatProfile profile) => profile switch
    {
        CheatProfile.ColonistCare => "Colonist care",
        CheatProfile.BatteryReserve => "Battery reserve",
        CheatProfile.ColonySupport => "Colony support",
        _ => "Off"
    };

    private static string ProfileRules(CheatProfile profile) => profile switch
    {
        CheatProfile.ColonistCare => "Refill needs when food or rest drops to 25%.",
        CheatProfile.BatteryReserve => "Recharge batteries at 25% or below.",
        CheatProfile.ColonySupport => "Refill low needs and recharge low batteries.",
        _ => "All automatic rules are off."
    };

    private void DrawScore(DashboardCard card)
    {
        if (snapshot is null)
        {
            card.Lines(["Open a colony map."]);
            return;
        }

        card.Lines([$"{Math.Clamp(100 - issues.Sum(issue => issue.Weight), 0, 100)} / 100",
            $"{issues.Length} issues affecting score"]);
        TrainerUi.RegisterTooltip(card.Row(0), "Trainer estimate based on threats, food, health, energy, animals and damaged buildings.");
    }

    private void DrawAlerts(DashboardCard card)
    {
        if (snapshot is null)
        {
            card.Lines(["Open a colony map."]);
            return;
        }

        DrawAction(card.Row(0), "Configure alert thresholds…", true, () => ConfigureAlerts(card.Tile));
        string[] active = DashboardSession.CurrentSession?.ActiveAlerts(snapshot.Map) ?? [];
        for (int i = 1; i < card.Capacity && i <= Math.Max(1, active.Length); i++)
        {
            string message = active.Length == 0 ? "No alerts currently triggered." : active[i - 1];
            TrainerUi.TextAt(card.Row(i), message, active.Length == 0 ? TrainerUi.TextMuted : TrainerUi.TextWarning);
            TrainerUi.RegisterTooltip(card.Row(i), message);
        }
    }

    private static void ConfigureAlerts(DashboardTile tile) => TrainerUi.OpenMenu(
    [
        new($"Food reserve  ·  {tile.AlertFoodDays} days", () => AlertNumber("Food reserve in days", tile.AlertFoodDays, 60,
            value => tile.AlertFoodDays = value)),
        new($"Average health  ·  {tile.AlertHealth}%", () => AlertNumber("Average health percentage", tile.AlertHealth, 100,
            value => tile.AlertHealth = value)),
        new($"Visible hostiles  ·  {tile.AlertHostiles}", () => AlertNumber("Minimum visible hostiles", tile.AlertHostiles, 1000,
            value => tile.AlertHostiles = value)),
        new(tile.AlertStock ? "Turn off low-stock alerts" : "Turn on low-stock alerts",
            () => Change(() => tile.AlertStock = !tile.AlertStock))
    ]);

    private static void AlertNumber(string name, int current, int max, Action<int> set) =>
        Find.WindowStack.Add(new DashboardNumberDialog($"{name} (0 disables)", current, 0, max, value => Change(() => set(value))));

    private void DrawRadar(DashboardCard card)
    {
        if (snapshot is not { Hostiles.Length: > 0 } current)
        {
            card.Lines(["No visible active enemies on this map."]);
            return;
        }

        int perPage = card.Capacity - 1;
        DrawPageControls(card.Row(card.Capacity - 1), current.Hostiles.Length, perPage, ref radarPage);
        int start = radarPage * perPage;
        for (int i = start; i < Math.Min(current.Hostiles.Length, start + perPage); i++)
        {
            Pawn pawn = current.Hostiles[i];
            DrawAction(card.Row(i - start), $"{pawn.LabelShortCap}  ·  {pawn.Position.x}, {pawn.Position.z}",
                pawn.Spawned && pawn.Map == current.Map, () => CameraJumper.TryJump(pawn));
        }
    }

    private void DrawHistory(DashboardCard card)
    {
        if (DashboardSession.CurrentSession is not { Actions.Count: > 0 } session)
        {
            card.Lines(["No trainer actions in this session."]);
            return;
        }

        int perPage = card.Capacity - 1;
        DrawPageControls(card.Row(card.Capacity - 1), session.Actions.Count, perPage, ref actionPage);
        int start = actionPage * perPage;
        for (int i = start; i < Math.Min(session.Actions.Count, start + perPage); i++)
        {
            DashboardAction entry = session.Actions[i];
            Rect row = card.Row(i - start);
            TrainerUi.TextAt(new Rect(row.x, row.y, row.width - 112f, row.height), entry.Title, TrainerUi.TextMuted);
            TrainerUi.RegisterTooltip(row, entry.Title);
            if (TrainerUi.Button(new Rect(row.xMax - 105f, row.y, 105f, row.height),
                entry.Status ?? (entry.Undo is null ? "No undo" : "Undo"), entry.Undo is not null))
                TrainerUi.ConfirmChange($"Undo this change?\n\n{entry.Title}", entry.TryUndo);
        }
    }

    private static void DrawDlc(DashboardCard card)
    {
        var known = new (string Name, string Id, bool Active)[]
        {
            ("Royalty", ModContentPack.RoyaltyModPackageId, ModsConfig.RoyaltyActive),
            ("Ideology", ModContentPack.IdeologyModPackageId, ModsConfig.IdeologyActive),
            ("Biotech", ModContentPack.BiotechModPackageId, ModsConfig.BiotechActive),
            ("Anomaly", ModContentPack.AnomalyModPackageId, ModsConfig.AnomalyActive),
            ("Odyssey", ModContentPack.OdysseyModPackageId, ModsConfig.OdysseyActive)
        };
        card.Lines(known.Select(dlc => $"{dlc.Name}  ·  {(dlc.Active ? "Active" :
            ModLister.GetModWithIdentifier(dlc.Id) is null ? "Unavailable" : "Installed")}"));
    }

    private void DrawMods(DashboardCard card)
    {
        mods ??= LoadedModManager.RunningModsListForReading.Select(pack =>
        {
            var metadata = pack.ModMetaData;
            List<string> warnings = [];
            if (!metadata.VersionCompatible) warnings.Add("version mismatch");
            if (metadata.Dependencies.Any(dependency => !dependency.IsSatisfied)) warnings.Add("missing dependency");
            if (metadata.IncompatibleWith.Any(id => ModsConfig.IsActive(id))) warnings.Add("declared conflict");
            return warnings.Count == 0 ? pack.Name : $"{pack.Name}  ·  {string.Join(", ", warnings)}";
        }).ToArray();
        int perPage = card.Capacity - 1;
        DrawPageControls(card.Row(card.Capacity - 1), mods.Length, perPage, ref modPage);
        card.Lines(mods.Skip(modPage * perPage).Take(perPage));
    }

    private void DrawSaves(DashboardCard card)
    {
        if (saves.Files.Length == 0)
        {
            card.Lines([saves.Error ?? "No local saves found."]);
            return;
        }

        int perPage = card.Capacity - 1;
        DrawPageControls(card.Row(card.Capacity - 1), saves.Files.Length, perPage, ref savePage);
        int start = savePage * perPage;
        for (int i = start; i < Math.Min(saves.Files.Length, start + perPage); i++)
        {
            FileInfo file = saves.Files[i];
            string name = Path.GetFileNameWithoutExtension(file.Name);
            DrawAction(card.Row(i - start), $"{file.LastWriteTime:g}  ·  {name}", snapshot is not null,
                () => saves.Compare(file, snapshot!.Map.GetComponent<DashboardHistory>().Identity),
                "Compare with this save in Colony comparison.");
        }
    }

    private void DrawComparison(DashboardCard card)
    {
        if (snapshot is not { } current)
        {
            card.Lines(["Open a colony map."]);
            return;
        }

        if (saves.Comparison is { } comparison && comparison.Identity == current.Map.GetComponent<DashboardHistory>().Identity)
        {
            DashboardSaveBaseline? baseline = comparison.Baseline;
            card.Lines(baseline is null
                ? [comparison.Name, comparison.Error ?? "Reading dashboard snapshot…"]
                : [comparison.Name, ..ComparisonRows(current, baseline)]);
            return;
        }

        card.Lines(["Choose a file in Recent saves to compare.", ..previousStock is { } past
            ? ComparisonRows(current, new DashboardSaveBaseline(past.Population, past.Wealth, past.Counts.Values.Sum(value => (long)value)))
            : Array.Empty<string>()]);
    }

    private static string[] ComparisonRows(DashboardSnapshot current, DashboardSaveBaseline baseline) =>
    [
        $"Free colonists  {baseline.Colonists:N0} → {current.Colonists.Length:N0}",
        $"Total wealth  {baseline.Wealth:N0} → {current.Map.wealthWatcher.WealthTotal:N0}",
        $"Counted stock  {baseline.Stock:N0} → {current.Resources.Values.Sum(value => (long)value):N0}"
    ];

    private void DrawNotifications(DashboardCard card)
    {
        if (DashboardSession.CurrentSession is not { Notifications.Count: > 0 } session)
        {
            card.Lines(["No alerts or trainer actions in this session."]);
            return;
        }

        int perPage = card.Capacity - 1;
        DrawPageControls(card.Row(card.Capacity - 1), session.Notifications.Count, perPage, ref alertsPage);
        card.Lines(session.Notifications.Skip(alertsPage * perPage).Take(perPage));
    }

    private static void DrawAutomation(DashboardCard card)
    {
        if (DashboardSession.CurrentSession is not { } session) return;
        card.Lines([$"Colonist needs rule  ·  {(session.CareEnabled ? "Enabled" : "Off")}",
            $"Battery reserve rule  ·  {(session.PowerEnabled ? "Enabled" : "Off")}",
            $"{BasicCheatPanel.EnabledCount(session)} basic rules enabled",
            $"{session.AutomaticRuns:N0} automatic runs with changes this session",
            session.LastRunTick >= 0 ? $"Last check at game tick {session.LastRunTick:N0}" : "Awaiting first scheduled check."]);
    }

    private void DrawAnalyzer(DashboardCard card)
    {
        card.Lines(snapshot is null ? ["Open a colony map."] : issues.Length == 0
            ? ["No issues detected by the current rules."]
            : issues.OrderByDescending(issue => issue.Weight).Select(issue => $"{issue.Summary}. {issue.Advice}"));
    }
}
