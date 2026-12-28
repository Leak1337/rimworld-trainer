using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal abstract class AdaptiveTrainerWindow() : Window(TrainerUi.WindowDrawing)
{
    protected virtual bool IsPinned => false;
    private Rect lastLayout;

    // RimWorld reports logical dimensions, already adjusted for UI scaling.
    internal static Rect Layout(int width, int height, bool helper, bool pinned)
    {
        float margin = Math.Min(16f, MathF.Floor(Math.Min(width, height) * 0.015f));
        // LearningReadout draws a 200-unit overlay inset 8 units from the right.
        float right = width - (helper ? 208f : 0f) - margin;
        float available = Math.Max(1f, right - margin);
        float w = Math.Min(available, MathF.Floor(width * (pinned ? 0.73f : 0.9f)));
        float h = Math.Min(height - 2 * margin, MathF.Floor(height * (pinned ? 0.8f : 0.96f)));
        w = Math.Min(w, pinned ? 1100f : 1600f);
        h = Math.Min(h, pinned ? 840f : 1200f);
        return new Rect(MathF.Min(MathF.Floor((width - w) / 2), right - w),
            MathF.Floor((height - h) / 2), w, h);
    }

    private Rect CurrentLayout => Layout(UI.screenWidth, UI.screenHeight,
        Current.Game != null && !TutorSystem.TutorialMode && TutorSystem.AdaptiveTrainingEnabled &&
        (Find.PlaySettings.showLearningHelper || Find.Tutor.learningReadout.ActiveConceptsCount > 0), IsPinned);

    public override Vector2 InitialSize => CurrentLayout.size;

    protected override void SetInitialSizeAndPosition() => windowRect = lastLayout = CurrentLayout;

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        // The helper can appear without a resolution change. Preserve manual drags otherwise.
        Rect layout = CurrentLayout;
        if (layout != lastLayout) windowRect = lastLayout = layout;
    }
}
