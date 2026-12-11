using System.Globalization;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class PawnNumberWindow(string label, float initial, float minimum, float maximum, Action<float> select)
    : Window(TrainerUi.WindowDrawing)
{
    private string input = initial.ToString("0.######", CultureInfo.InvariantCulture);
    public override Vector2 InitialSize => TrainerUi.FormSize;

    public override void PreOpen()
    {
        base.PreOpen();
        forcePause = true;
        doCloseX = true;
        absorbInputAroundWindow = true;
    }

    public override void DoWindowContents(Rect bounds)
    {
        input = TrainerUi.DrawFormField(bounds, label, input, 24, out Rect submit);
        bool valid = PawnFields.TryNumber(input, out float value) && value >= minimum && value <= maximum;
        if (TrainerUi.Button(submit, "Apply", valid, primary: true))
        {
            Close();
            select(value);
        }
        TrainerUi.StatusLine(new Rect(bounds.x, submit.yMax + 3f, bounds.width, 22f),
            $"{minimum:0.######} – {maximum:0.######}", warning: !valid, font: GameFont.Tiny);
    }
}
