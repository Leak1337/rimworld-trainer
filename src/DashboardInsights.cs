namespace RimWorldTrainer;

internal sealed record ColonyIssue(string Id, string Summary, string Advice, int Weight);

internal static class DashboardInsights
{
    public static IEnumerable<ColonyIssue> Analyze(DashboardSnapshot current)
    {
        int enemies = current.Hostiles.Length;
        if (enemies > 0) yield return new("hostiles", $"{enemies} visible active hostiles",
            "Check the enemy radar for positions.", Math.Min(35, 10 + enemies * 3));
        if (current.FoodDays < 2f) yield return new("food", $"Food reserve covers about {current.FoodDays:N1} days",
            "Check cooking bills and counted edible stock.", current.FoodDays < 1f ? 25 : 15);
        if (current.Health < 0.85f) yield return new("health", $"Average colonist health is {current.Health:P0}",
            "Open the colonist roster and check the injured.", current.Health < 0.60f ? 20 : 10);
        if (current.PowerBalance < 0f) yield return new("power", $"Connected grid deficit of {-current.PowerBalance:N0} W",
            "Check production and remaining battery storage.", 10);
        if (current.HungryAnimals > 0) yield return new("animals", $"{current.HungryAnimals} hungry animals",
            "Check feed availability and access to pens.", 5);
        if (current.Damaged > 0) yield return new("damage", $"{current.Damaged} damaged buildings",
            "Check repair priorities and selected structures.", Math.Min(10, current.Damaged));
    }

    public static string Threat(int hostiles, int colonists)
    {
        if (hostiles == 0) return "Low";
        if (hostiles >= Math.Max(1, colonists)) return "Severe";
        return hostiles >= 4 ? "High" : "Elevated";
    }
}
