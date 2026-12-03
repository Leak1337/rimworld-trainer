using RimWorld;
using Verse;

namespace RimWorldTrainer;

public sealed class TrainerButton : MainButtonWorker
{
    public override void Activate()
    {
        WindowStack windows = Find.WindowStack;
        if (!windows.IsOpen<TrainerWindow>())
        {
            windows.Add(new TrainerWindow(def.hotKey));
        }
    }
}
