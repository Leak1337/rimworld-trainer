using Verse;

namespace RimWorldTrainer;

public sealed class TrainerMod : Mod
{
    private readonly TrainerSettings settings;

    public TrainerMod(ModContentPack content) : base(content)
    {
        settings = GetSettings<TrainerSettings>();
        Instance = this;
    }

    internal static TrainerMod? Instance { get; private set; }

    internal bool ShowTooltips
    {
        get => settings.ShowTooltips;
        set
        {
            if (settings.ShowTooltips == value) return;
            settings.ShowTooltips = value;
            WriteSettings();
        }
    }

    internal bool IsFavorite(string actionId) => settings.FavoriteActions.Contains(actionId);

    internal void ToggleFavorite(string actionId)
    {
        if (!settings.FavoriteActions.Remove(actionId))
        {
            settings.FavoriteActions.Add(actionId);
        }

        WriteSettings();
    }
}

public sealed class TrainerSettings : ModSettings
{
    internal bool ShowTooltips = true;
    internal HashSet<string> FavoriteActions = new(StringComparer.Ordinal);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref ShowTooltips, "showTooltips", defaultValue: true);
        Scribe_Collections.Look(ref FavoriteActions, "favoriteActions", LookMode.Value);
        FavoriteActions ??= new HashSet<string>(StringComparer.Ordinal);
    }
}
