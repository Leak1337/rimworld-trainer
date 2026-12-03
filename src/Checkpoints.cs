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
        Game? game = Current.Game;
        string? blocked = BlockingReason(game);
        if (blocked is null && LongEventHandler.AnyEventNowOrWaiting)
        {
            blocked = "Wait for RimWorld to finish its current operation.";
        }

        Rect status = new(panel.x, panel.y, panel.width, 56f);
        Widgets.Label(status,
            blocked ?? "Save a separate copy of your colony. Open it later from RimWorld's Load game menu.");
        Rect button = new(panel.x, panel.y + 66f, Math.Min(224f, panel.width), 34f);
        bool clicked = controls.Button(ActionIds.SaveCheckpoint, button, ActionName, Help, blocked is null);
        if (blocked is not null) controls.Highlight(ActionIds.SaveCheckpoint, status);
        if (!clicked || game is null)
        {
            return;
        }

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
