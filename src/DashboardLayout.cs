using Verse;

namespace RimWorldTrainer;

internal sealed class DashboardLayout : IExposable
{
    public DashboardLayout() { }

    public List<DashboardTile> Tiles = [];
    public bool Compact;
    public bool Pinned;
    public int DefaultOrderVersion;
    public Dictionary<string, int> MinimumStock = new(StringComparer.Ordinal);
    public List<DashboardCustomWidget> CustomWidgets = [];

    public void ExposeData()
    {
        Scribe_Collections.Look(ref Tiles, "tiles", LookMode.Deep);
        Scribe_Values.Look(ref Compact, "compact");
        Scribe_Values.Look(ref Pinned, "pinned");
        Scribe_Values.Look(ref DefaultOrderVersion, "defaultOrderVersion");
        Scribe_Collections.Look(ref MinimumStock, "minimumStock", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref CustomWidgets, "customWidgets", LookMode.Deep);
        Tiles ??= [];
        MinimumStock ??= new(StringComparer.Ordinal);
        CustomWidgets ??= [];
    }

    public void UseDefaultOrder(IReadOnlyList<string> registrationOrder, IReadOnlyList<string> frontOrder)
    {
        if (DefaultOrderVersion >= 1) return;
        DefaultOrderVersion = 1;
        var known = registrationOrder.ToHashSet(StringComparer.Ordinal);
        string[] oldOrder = Tiles.Select(tile => tile.Id).Where(id => id != "basic-cheats" && known.Contains(id)).ToArray();
        var existing = oldOrder.ToHashSet(StringComparer.Ordinal);
        if (!oldOrder.SequenceEqual(registrationOrder.Where(existing.Contains))) return;

        var ranks = frontOrder.Select((id, rank) => (id, rank)).ToDictionary(pair => pair.id, pair => pair.rank);
        Tiles = Tiles.OrderBy(tile => ranks.GetValueOrDefault(tile.Id, int.MaxValue)).ToList();
        foreach (DashboardTile tile in Tiles)
        {
            if (tile.Id == "minimap" && tile.Rows == 9) (tile.Wide, tile.Rows) = (false, 8);
            if (tile.Id == "roster" && !tile.Wide && tile.Rows == 5) tile.Rows = 8;
        }
    }

    public void Include(IEnumerable<DashboardWidget> widgets)
    {
        var known = Tiles.Select(tile => tile.Id).ToHashSet(StringComparer.Ordinal);
        Tiles.AddRange(widgets.Where(widget => known.Add(widget.Id)).Select(widget => new DashboardTile
        {
            Id = widget.Id, Wide = widget.Wide, Rows = widget.Rows, Hidden = widget.Hidden
        }));
    }

    public void Move(DashboardTile source, DashboardTile target)
    {
        int destination = Tiles.IndexOf(target);
        if (source == target || destination < 0 || !Tiles.Remove(source)) return;
        Tiles.Insert(destination, source);
    }
}

internal sealed class DashboardTile : IExposable
{
    public DashboardTile() { }

    public string Id = "";
    public bool Wide;
    public bool Hidden;
    public int Rows = 3;
    public int AlertFoodDays = 2;
    public int AlertHealth = 75;
    public int AlertHostiles = 1;
    public bool AlertStock = true;
    public int ReserveDays;

    public void ExposeData()
    {
        Scribe_Values.Look(ref Id, "id", "");
        Scribe_Values.Look(ref Wide, "wide");
        Scribe_Values.Look(ref Hidden, "hidden");
        Scribe_Values.Look(ref Rows, "rows", 3);
        Scribe_Values.Look(ref AlertFoodDays, "alertFoodDays", 2);
        Scribe_Values.Look(ref AlertHealth, "alertHealth", 75);
        Scribe_Values.Look(ref AlertHostiles, "alertHostiles", 1);
        Scribe_Values.Look(ref AlertStock, "alertStock", true);
        Scribe_Values.Look(ref ReserveDays, "reserveDays");
        Rows = Math.Clamp(Rows, 2, 20);
    }
}

internal sealed class DashboardCustomWidget : IExposable
{
    public DashboardCustomWidget() { }

    public string Id = "";
    public string Title = "";
    public List<string> Metrics = [];

    public void ExposeData()
    {
        Scribe_Values.Look(ref Id, "id", "");
        Scribe_Values.Look(ref Title, "title", "");
        Scribe_Collections.Look(ref Metrics, "metrics", LookMode.Value);
        Metrics ??= [];
    }
}
