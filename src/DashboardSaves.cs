using System.Globalization;
using System.Xml;
using Verse;

namespace RimWorldTrainer;

internal sealed record DashboardSaveBaseline(int Colonists, float Wealth, long Stock);
internal sealed record DashboardSaveComparison(string Name, string Identity, DashboardSaveBaseline? Baseline = null,
    string? Error = null);

internal sealed class DashboardSaves
{
    private double nextRefresh;
    private Task<DashboardSaveComparison>? pending;
    public FileInfo[] Files { get; private set; } = [];
    public string? Error { get; private set; }
    public DashboardSaveComparison? Comparison { get; private set; }

    public void Refresh(double now)
    {
        if (pending is { IsCompletedSuccessfully: true } ready)
        {
            Comparison = ready.Result;
            pending = null;
        }

        if (now < nextRefresh) return;
        nextRefresh = now + 15d;
        try
        {
            Files = GenFilePaths.AllSavedGameFiles.OrderByDescending(file => file.LastWriteTimeUtc).Take(30).ToArray();
            Error = null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Files = [];
            Error = "Could not read the local save directory.";
        }
    }

    public void Compare(FileInfo file, string identity)
    {
        if (pending is not null) return;
        string path = file.FullName;
        string name = Path.GetFileNameWithoutExtension(file.Name);
        Comparison = new DashboardSaveComparison(name, identity);
        pending = Task.Run(() => Read(path, name, identity));
    }

    private static DashboardSaveComparison Read(string path, string name, string identity)
    {
        try
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            while (reader.ReadToFollowing("trainerComparison"))
            {
                using var node = reader.ReadSubtree();
                node.MoveToContent();
                string[] fields = node.ReadElementContentAsString().Split('|');
                if (fields.Length != 4 || fields[0] != identity) continue;
                var culture = CultureInfo.InvariantCulture;
                if (!int.TryParse(fields[1], culture, out int colonists) ||
                    !float.TryParse(fields[2], culture, out float wealth) ||
                    !long.TryParse(fields[3], culture, out long stock)) continue;
                return new DashboardSaveComparison(name, identity, new DashboardSaveBaseline(colonists, wealth, stock));
            }

            return new DashboardSaveComparison(name, identity, Error: "No recorded dashboard snapshot for this colony.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or XmlException)
        {
            return new DashboardSaveComparison(name, identity, Error: "Could not read this save file.");
        }
    }
}
