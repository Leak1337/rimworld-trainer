using System.Globalization;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class PawnNumberWindow(string label, float initial, float minimum, float maximum, Action<float> select) : Window
{
    private string input = initial.ToString("0.######", CultureInfo.InvariantCulture);
    public override Vector2 InitialSize => new(460f, 145f);

    public override void PreOpen()
    {
        base.PreOpen();
        forcePause = true;
        doCloseX = true;
        absorbInputAroundWindow = true;
    }

    public override void DoWindowContents(Rect bounds)
    {
        Widgets.DrawBoxSolid(bounds, TrainerUi.Canvas);
        TrainerUi.GroupHeading(new Rect(0f, 0f, bounds.width - 30f, 27f), label);
        input = Widgets.TextField(new Rect(0f, 39f, bounds.width - 94f, 32f), input, 24);
        bool valid = PawnFields.TryNumber(input, out float value) && value >= minimum && value <= maximum;
        if (TrainerUi.Button(new Rect(bounds.width - 84f, 39f, 84f, 32f), "Apply", valid, true))
        {
            Close();
            select(value);
        }
        TrainerUi.LabelMuted(new Rect(0f, 74f, bounds.width, 22f), $"{minimum:0.######} – {maximum:0.######}");
    }
}
