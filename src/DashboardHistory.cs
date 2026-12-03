using System.Globalization;
using Verse;

namespace RimWorldTrainer;

public sealed class DashboardHistory(Map map) : MapComponent(map)
{
    private const int Interval = 2500;
    private const int Limit = 72;
    private List<StockSample> samples = [];
    private string identity = Guid.NewGuid().ToString("N");
    internal string Identity => identity;

    public override void MapComponentTick()
    {
        int tick = Find.TickManager.TicksGame;
        if (!map.IsPlayerHome || tick % Interval != 0) return;
        if (samples.Count > 0 && samples[^1].Tick >= tick) return;

        samples.Add(new StockSample
        {
            Tick = tick,
            Counts = map.resourceCounter.AllCountedAmounts.Where(pair => pair.Value > 0)
                .ToDictionary(pair => pair.Key.defName, pair => pair.Value, StringComparer.Ordinal),
            Wealth = map.wealthWatcher.WealthTotal,
            Population = map.mapPawns.FreeColonistsCount
        });
        if (samples.Count > Limit) samples.RemoveAt(0);
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref identity, "trainerMapIdentity", "");
        if (string.IsNullOrEmpty(identity)) identity = Guid.NewGuid().ToString("N");
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            long stock = map.resourceCounter.AllCountedAmounts.Values.Sum(count => (long)count);
            string? comparison = string.Create(CultureInfo.InvariantCulture,
                $"{identity}|{map.mapPawns.FreeColonistsCount}|{map.wealthWatcher.WealthTotal:R}|{stock}");
            Scribe_Values.Look(ref comparison, "trainerComparison");
        }

        Scribe_Collections.Look(ref samples, "trainerStockSamples", LookMode.Deep);
        samples ??= [];
    }

    internal StockSample? Previous(int ticks, int minimumAge) =>
        samples.LastOrDefault(sample => sample.Tick <= ticks - minimumAge);

    internal StockSample? TrendBaseline(int tick) =>
        Previous(tick, RimWorld.GenDate.TicksPerDay) ??
        samples.FirstOrDefault(sample => sample.Tick <= tick - Interval);
}

internal sealed class StockSample : IExposable
{
    public StockSample() { }

    public int Tick;
    public Dictionary<string, int> Counts = new(StringComparer.Ordinal);
    public float Wealth;
    public int Population;

    public void ExposeData()
    {
        Scribe_Values.Look(ref Tick, "tick");
        Scribe_Collections.Look(ref Counts, "stock", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref Wealth, "wealth");
        Scribe_Values.Look(ref Population, "population");
        Counts ??= new(StringComparer.Ordinal);
    }
}
