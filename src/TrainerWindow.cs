using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class TrainerWindow : Window
{
    private enum Section { Items, Colonists, Research, Construction, Royalty, Ideology, Biotech, Anomaly, Odyssey, Favorites, Functions, Checkpoints }

    private sealed record ActionLink(string Id, Section Section, string Name, string Help, string Keywords)
    {
        public string SearchText { get; } = $"{Name} {Section} {Keywords}";
    }

    private static readonly Section[] ColonySections =
        [Section.Favorites, Section.Functions, Section.Items, Section.Colonists, Section.Research, Section.Construction, Section.Checkpoints];
    private static readonly Section[] DlcSections = [Section.Royalty, Section.Ideology, Section.Biotech, Section.Anomaly, Section.Odyssey];
    private static readonly ActionLink[] Actions =
    [
        new("spawn-items", Section.Items, "Spawn items", ItemsPanel.SpawnHelp, "give equipment resources material quantity"),
        new("heal-injuries", Section.Colonists, "Heal injuries", ColonistPanel.HealHelp, "health wounds treatment"),
        new("refill-needs", Section.Colonists, "Refill needs", ColonistPanel.NeedsHelp, "hunger food rest recreation comfort"),
        new("set-skill", Section.Colonists, "Set skill level", ColonistPanel.SkillHelp, "xp experience aptitude"),
        new("finish-research", Section.Research, "Finish current project", ColonyProjectsPanel.ResearchHelp, "unlock technology tech"),
        new("finish-construction", Section.Construction, "Finish selected plans", ColonyProjectsPanel.ConstructionHelp, "build blueprint frames"),
        new("save-checkpoint", Section.Checkpoints, Checkpoints.ActionName, Checkpoints.Help, "backup save snapshot colony restore"),
        new("grant-honor", Section.Royalty, "Grant 5 honor", ExpansionPanel.HonorHelp, "empire honour favour favor titles"),
        new("refill-psyfocus", Section.Royalty, "Refill psyfocus", ExpansionPanel.PsyfocusHelp, "psylink psychic psycast meditation"),
        new("restore-certainty", Section.Ideology, "Restore certainty", ExpansionPanel.CertaintyHelp, "faith belief conversion"),
        new("fill-development", Section.Ideology, "Fill development points", ExpansionPanel.DevelopmentHelp, "fluid reform reformation"),
        new("grant-bandwidth", Section.Biotech, BiotechPanel.BandwidthAction, BiotechPanel.BandwidthHelp, "mech mechanitor mechlink robot"),
        new("add-xenogene", Section.Biotech, BiotechPanel.AddAction, BiotechPanel.AddHelp, "gene editor install"),
        new("remove-xenogene", Section.Biotech, BiotechPanel.RemoveAction, BiotechPanel.RemoveHelp, "gene editor delete"),
        new("basic-anomaly-research", Section.Anomaly, AnomalyPanel.BasicAction, AnomalyPanel.ResearchHelp, "entity knowledge study"),
        new("advanced-anomaly-research", Section.Anomaly, AnomalyPanel.AdvancedAction, AnomalyPanel.ResearchHelp, "entity knowledge study"),
        new("refill-gravship", Section.Odyssey, OdysseyPanel.RefillAction, OdysseyPanel.FuelHelp, "ship tank chemfuel"),
        new("gravship-launch-status", Section.Odyssey, OdysseyPanel.StatusAction, OdysseyPanel.StatusHelp, "gravship takeoff prerequisites pilot console cooldown")
    ];

    private readonly ItemsPanel items = new();
    private readonly ColonistPanel colonists = new();
    private readonly ColonyProjectsPanel projects = new();
    private readonly ExpansionPanel expansions = new();
    private readonly AnomalyPanel anomaly = new();
    private readonly OdysseyPanel odyssey = new();
    private readonly Section[] expansionSections = DlcSections.Where(IsAvailable).ToArray();
    private readonly ActionLink[] availableActions = Actions.Where(action => IsAvailable(action.Section)).ToArray();
    private readonly KeyBindingDef? hotkey;
    private BiotechPanel? biotech;
    private Section activeSection;
    private string actionQuery = "";
    private ActionLink[] actionMatches = [];
    private ActionLink[] favorites = [];
    private Vector2 navigationScroll;
    private Vector2 actionScroll;

    public TrainerWindow(KeyBindingDef? hotkey)
    {
        this.hotkey = hotkey;
        UpdateFavorites();
        optionalTitle = "RimWorld Trainer";
        doCloseX = true;
        closeOnAccept = false;
        absorbInputAroundWindow = true;
        forcePause = true;
    }

    public override Vector2 InitialSize => new(Math.Min(900f, UI.screenWidth), Math.Min(620f, UI.screenHeight));

    public override void DoWindowContents(Rect bounds)
    {
        Widgets.LabelEllipses(new Rect(0f, 0f, bounds.width - 126f, 22f), $"RimWorld {VersionControl.CurrentVersionStringWithRev}");
        if (TrainerMod.Instance is { } mod)
        {
            bool showTooltips = mod.ShowTooltips;
            Widgets.CheckboxLabeled(new Rect(bounds.width - 104f, 0f, 104f, 24f), "Tooltips", ref showTooltips);
            mod.ShowTooltips = showTooltips;
        }

        float dlcWidth = bounds.width;
        if (hotkey is not null && hotkey.MainKey != KeyCode.None)
        {
            const float hotkeyWidth = 144f;
            dlcWidth -= hotkeyWidth + 12f;
            Widgets.LabelEllipses(new Rect(bounds.width - hotkeyWidth, 23f, hotkeyWidth, 22f),
                $"Open key: {hotkey.MainKeyLabel}");
        }

        Widgets.LabelEllipses(new Rect(0f, 23f, dlcWidth, 22f), $"Active DLCs: {ActiveExpansions()}");
        Widgets.DrawLineHorizontal(0f, 50f, bounds.width);

        float navigationWidth = Math.Min(190f, bounds.width * 0.24f);
        DrawNavigation(new Rect(0f, 62f, navigationWidth, bounds.height - 62f));
        float contentX = navigationWidth + 18f;
        Rect content = new(contentX, 62f, bounds.width - contentX, bounds.height - 62f);
        if (actionQuery.Trim().Length > 0)
        {
            DrawActionList(content, "Search results", actionMatches, "No matching functions.");
            return;
        }

        if (activeSection == Section.Favorites)
        {
            DrawActionList(content, "Favorites", favorites, "Use Pin in All functions or in search results to add a favorite.");
            return;
        }

        if (activeSection == Section.Functions)
        {
            DrawActionList(content, "All functions", availableActions, "No functions available.");
            return;
        }

        DrawHeading(new Rect(content.x, content.y, content.width, 34f), activeSection.ToString());
        Rect panel = new(content.x, content.y + 43f, content.width, Math.Max(0f, content.height - 43f));
        switch (activeSection)
        {
            case Section.Items:
                // Item-list coordinates are relative to its panel.
                GUI.BeginGroup(panel);
                items.Draw(new Rect(0f, 0f, panel.width, panel.height), () => Close());
                GUI.EndGroup();
                break;
            case Section.Colonists:
                GUI.BeginGroup(panel);
                colonists.Draw(new Rect(0f, 0f, panel.width, panel.height));
                GUI.EndGroup();
                break;
            case Section.Research:
                projects.DrawResearch(panel);
                break;
            case Section.Construction:
                projects.DrawConstruction(panel);
                break;
            case Section.Checkpoints:
                Checkpoints.Draw(panel);
                break;
            case Section.Royalty:
                expansions.DrawRoyalty(panel);
                break;
            case Section.Ideology:
                expansions.DrawIdeology(panel);
                break;
            case Section.Biotech:
                (biotech ??= new BiotechPanel()).Draw(panel);
                break;
            case Section.Anomaly:
                anomaly.Draw(panel);
                break;
            case Section.Odyssey:
                odyssey.Draw(panel);
                break;
        }
    }

    private void DrawNavigation(Rect bounds)
    {
        Widgets.DrawBoxSolid(bounds, new Color(0.13f, 0.15f, 0.17f));
        Rect field = new(bounds.x + 8f, bounds.y + 28f, bounds.width - 16f, 30f);
        Widgets.LabelEllipses(new Rect(field.x, bounds.y + 4f, field.width, 24f), "Find a function");
        string query = Widgets.TextField(field, actionQuery, 64);
        if (query != actionQuery)
        {
            actionQuery = query;
            actionMatches = FindActions(availableActions, query);
            actionScroll = Vector2.zero;
        }

        const float rowHeight = 36f;
        const float dlcHeadingHeight = 30f;
        float navigationTop = field.yMax + 14f;
        Rect viewport = new(bounds.x + 6f, navigationTop, bounds.width - 12f, Math.Max(0f, bounds.yMax - navigationTop - 6f));
        float rowsHeight = ColonySections.Length * rowHeight;
        if (expansionSections.Length > 0) rowsHeight += dlcHeadingHeight + expansionSections.Length * rowHeight;
        float rowWidth = viewport.width - (rowsHeight > viewport.height ? 18f : 0f);
        Widgets.BeginScrollView(viewport, ref navigationScroll, new Rect(0f, 0f, rowWidth, rowsHeight));
        float y = 0f;
        foreach (Section section in ColonySections)
        {
            DrawSectionRow(section, new Rect(0f, y, rowWidth, rowHeight - 2f));
            y += rowHeight;
        }

        if (expansionSections.Length > 0)
        {
            Widgets.DrawLineHorizontal(0f, y + 3f, rowWidth);
            Widgets.Label(new Rect(11f, y + 7f, rowWidth - 11f, 24f), "DLC tools");
            y += dlcHeadingHeight;
            foreach (Section section in expansionSections)
            {
                DrawSectionRow(section, new Rect(0f, y, rowWidth, rowHeight - 2f));
                y += rowHeight;
            }
        }

        Widgets.EndScrollView();
    }

    private static ActionLink[] FindActions(ActionLink[] available, string query)
    {
        string[] terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (terms.Length == 0) return [];

        string phrase = string.Join(' ', terms);
        return available
            .Where(action => terms.All(term => action.SearchText.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(action => SearchRank(action, phrase))
            .ToArray();
    }

    private static int SearchRank(ActionLink action, string phrase)
    {
        if (action.Name.StartsWith(phrase, StringComparison.OrdinalIgnoreCase)) return 0;
        if (action.Section.ToString().Equals(phrase, StringComparison.OrdinalIgnoreCase)) return 1;
        if (action.Name.Contains(phrase, StringComparison.OrdinalIgnoreCase)) return 2;
        return 3;
    }

    private void DrawSectionRow(Section section, Rect row)
    {
        bool selected = section == activeSection && string.IsNullOrWhiteSpace(actionQuery);
        string title = section == Section.Functions ? "All functions" : section.ToString();
        if (DrawRow(row, title, selected: selected)) Navigate(section);
    }

    private void DrawActionList(Rect content, string heading, ActionLink[] links, string emptyMessage)
    {
        DrawHeading(new Rect(content.x, content.y, content.width, 34f), heading);
        if (links.Length == 0)
        {
            Widgets.Label(new Rect(content.x, content.y + 43f, content.width, 44f), emptyMessage);
            return;
        }

        const float rowHeight = 42f;
        const float pinWidth = 76f;
        Rect viewport = new(content.x, content.y + 43f, content.width, Math.Max(0f, content.height - 43f));
        float listHeight = rowHeight * links.Length;
        float width = viewport.width - (listHeight > viewport.height ? 18f : 0f);
        Widgets.BeginScrollView(viewport, ref actionScroll, new Rect(0f, 0f, width, listHeight));
        TrainerMod? mod = TrainerMod.Instance;
        int first = Math.Max(0, (int)(actionScroll.y / rowHeight));
        int end = Math.Min(links.Length, first + (int)Math.Ceiling(viewport.height / rowHeight) + 1);
        for (int i = first; i < end; i++)
        {
            ActionLink action = links[i];
            float y = i * rowHeight;
            float textWidth = mod is null ? width : width - pinWidth - 8f;
            if (DrawRow(new Rect(0f, y, textWidth, rowHeight - 3f),
                $"{action.Name}  ·  {action.Section}", action.Help))
            {
                Navigate(action.Section);
                break;
            }

            if (mod is not null && Widgets.ButtonText(new Rect(width - pinWidth, y + 3f, pinWidth, 31f),
                    mod.IsFavorite(action.Id) ? "Unpin" : "Pin"))
            {
                mod.ToggleFavorite(action.Id);
                UpdateFavorites();
                break;
            }
        }

        Widgets.EndScrollView();
    }

    private void UpdateFavorites()
    {
        favorites = TrainerMod.Instance is { } mod
            ? availableActions.Where(action => mod.IsFavorite(action.Id)).ToArray() : [];
    }

    private void Navigate(Section section)
    {
        activeSection = section;
        actionQuery = "";
        actionScroll = Vector2.zero;
        GUI.FocusControl(null);
    }

    private static bool DrawRow(Rect row, string label, string? help = null, bool selected = false)
    {
        if (selected)
        {
            Widgets.DrawBoxSolid(row, new Color(0.25f, 0.31f, 0.27f));
            Widgets.DrawBoxSolid(new Rect(row.x, row.y, 3f, row.height), new Color(0.60f, 0.73f, 0.49f));
        }

        Widgets.DrawHighlightIfMouseover(row);
        Widgets.LabelEllipses(new Rect(row.x + 11f, row.y + (row.height - 24f) / 2f, row.width - 18f, 24f), label);
        TrainerUi.RegisterTooltip(row, help);
        return Widgets.ButtonInvisible(row);
    }

    private static bool IsAvailable(Section section) => section switch
    {
        Section.Royalty => ModsConfig.RoyaltyActive,
        Section.Ideology => ModsConfig.IdeologyActive,
        Section.Biotech => ModsConfig.BiotechActive,
        Section.Anomaly => ModsConfig.AnomalyActive,
        Section.Odyssey => ModsConfig.OdysseyActive,
        _ => true
    };

    private static void DrawHeading(Rect rect, string title)
    {
        GameFont previous = Text.Font;
        Text.Font = GameFont.Medium;
        Widgets.Label(rect, title);
        Text.Font = previous;
    }

    private static string ActiveExpansions()
    {
        List<string> active = [];
        if (ModsConfig.RoyaltyActive) active.Add("Royalty");
        if (ModsConfig.IdeologyActive) active.Add("Ideology");
        if (ModsConfig.BiotechActive) active.Add("Biotech");
        if (ModsConfig.AnomalyActive) active.Add("Anomaly");
        if (ModsConfig.OdysseyActive) active.Add("Odyssey");
        return active.Count == 0 ? "None (base game)" : string.Join(", ", active);
    }
}
