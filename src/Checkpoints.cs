using System.Globalization;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal static class Checkpoints
{
    public const string ActionName = "Save checkpoint";
    public const string Help =
        "Creates a separate, timestamped colony save. Open it later from RimWorld's Load game menu.";

    public static void Draw(Rect panel, ActionControls controls)
    {
        string? blocked = Availability();

        Rect card = new(panel.x, panel.y, panel.width, 139f);
        TrainerUi.DrawCard(card);
        Rect area = card.ContractedBy(14f);
        TrainerUi.TextAt(new Rect(area.x, area.y, area.width, 30f), "Colony backup", TrainerUi.Ink, GameFont.Medium);
        Rect status = new(area.x, area.y + 35f, area.width, 26f);
        string message = blocked ?? "Restore this copy from RimWorld’s Load game menu.";
        TrainerUi.TextAt(status, message, blocked is null ? TrainerUi.TextMuted : TrainerUi.TextWarning);
        TrainerUi.RegisterTooltip(status, message);
        float width = Math.Min(224f, area.width);
        Rect button = new(area.xMax - width, area.yMax - 34f, width, 34f);
        bool clicked = controls.Button(ActionIds.SaveCheckpoint, button, ActionName, Help, blocked is null, primary: true);
        if (blocked is not null) controls.Highlight(ActionIds.SaveCheckpoint, status);
        if (clicked) ConfirmSave();
    }

    internal static string? Availability() => BlockingReason(Current.Game) ?? (LongEventHandler.AnyEventNowOrWaiting
        ? "Wait for RimWorld to finish its current operation." : null);

    internal static void ConfirmSave()
    {
        if (Current.Game is not { } game || Availability() is not null) return;
        string name = NextName(DateTimeOffset.Now, NameIsTaken);
        TrainerUi.ConfirmChange($"Create this checkpoint?\n\n{name}", () => QueueSave(game, name));
    }

    private static void QueueSave(Game game, string name)
    {
        string? blocked = BlockingReason(game);
        if (blocked is not null || LongEventHandler.AnyEventNowOrWaiting)
        {
            Reject(blocked ?? "Wait for RimWorld to finish its current operation.");
            return;
        }

        LongEventHandler.QueueLongEvent(() => Save(game, name), "SavingLongEvent",
            doAsynchronously: false, exceptionHandler: exception =>
            {
                Log.Error($"[RimWorld Trainer] Could not save checkpoint: {exception}");
                Reject("Could not save the trainer checkpoint.");
            });
    }

    private static void Save(Game game, string name)
    {
        if (BlockingReason(game) is { } blocked)
        {
            Reject(blocked);
            return;
        }

        if (NameIsTaken(name))
        {
            Reject("That checkpoint name is already in use. Create a new checkpoint to get another name.");
            return;
        }

        GameDataSaveLoader.SaveGame(name);
        var savedFile = new FileInfo(GenFilePaths.FilePathForSavedGame(name));
        if (savedFile is { Exists: true, Length: > 0 })
        {
            DashboardSession.Record($"Saved as {name}.");
            Messages.Message($"Saved as {name}.", MessageTypeDefOf.PositiveEvent, false);
        }
        else
        {
            Reject("RimWorld did not create the checkpoint file.");
        }
    }

    private static string? BlockingReason(Game? game)
    {
        if (game is null || game != Current.Game || Current.ProgramState != ProgramState.Playing)
        {
            return "Load a colony to create a checkpoint.";
        }

        if (game.Info.permadeathMode) return "Checkpoints are unavailable in Commitment mode.";
        if (Find.WindowStack.WindowsPreventSave) return "Close the RimWorld window that is blocking saves.";
        return null;
    }

    private static string NextName(DateTimeOffset time, Func<string, bool> nameIsTaken)
    {
        string timestamp = time.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture);
        string prefix = $"Trainer checkpoint {timestamp}";
        string candidate = prefix;
        for (int suffix = 2; nameIsTaken(candidate); suffix++)
        {
            candidate = $"{prefix} ({suffix.ToString(CultureInfo.InvariantCulture)})";
        }

        return candidate;
    }

    private static bool NameIsTaken(string name)
    {
        string path = GenFilePaths.FilePathForSavedGame(name);
        return File.Exists(path) || Directory.Exists(path);
    }

    private static void Reject(string text) => Messages.Message(text, MessageTypeDefOf.RejectInput, false);
}
