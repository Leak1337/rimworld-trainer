using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class DashboardMapPreview
{
    private const int Side = 64;
    private readonly Color[] colors = new Color[Side * Side];
    private Texture2D? texture;
    private Map? mapped;
    private double nextPaint;

    public void Draw(DashboardCard card, DashboardSnapshot? snapshot)
    {
        if (snapshot is not { } current)
        {
            card.Lines(["Open a colony map."]);
            return;
        }

        Map map = current.Map;
        double now = Time.realtimeSinceStartupAsDouble;
        if (Event.current.type == EventType.Repaint && (mapped != map || now >= nextPaint))
        {
            for (int z = 0; z < Side; z++)
            for (int x = 0; x < Side; x++)
            {
                IntVec3 cell = ToCell((x + 0.5f) / Side, (z + 0.5f) / Side, map);
                colors[x + z * Side] = CellColor(map, cell);
            }

            texture ??= new Texture2D(Side, Side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            texture.SetPixels(colors);
            texture.Apply();
            mapped = map;
            nextPaint = now + 3d;
        }

        float availableHeight = Math.Max(0f, card.Bounds.height - card.RowHeight);
        Rect well = new(card.Bounds.x, card.Bounds.y, card.Bounds.width, availableHeight);
        Widgets.DrawBoxSolid(well, TrainerUi.Canvas);
        float aspect = (float)map.Size.x / map.Size.z;
        float width = Math.Min(well.width - 8f, (availableHeight - 8f) * aspect);
        float height = width / aspect;
        Rect view = new(well.center.x - width / 2f, well.center.y - height / 2f, width, height);
        if (view.width <= 0f || view.height <= 0f) return;
        if (Event.current.type == EventType.Repaint && texture is not null)
        {
            GUI.DrawTexture(view, texture);
            DrawMarkers(current.Colonists, TrainerUi.Accent);
            DrawMarkers(current.Hostiles, TrainerUi.Danger);
            if (Mouse.IsOver(view))
            {
                Vector2 cursor = Event.current.mousePosition;
                Widgets.DrawBoxSolid(new Rect(cursor.x - 4f, cursor.y, 9f, 1f), TrainerUi.Ink);
                Widgets.DrawBoxSolid(new Rect(cursor.x, cursor.y - 4f, 1f, 9f), TrainerUi.Ink);
            }
        }

        if (Widgets.ButtonInvisible(view))
        {
            Vector2 mouse = Event.current.mousePosition;
            IntVec3 cell = ToCell((mouse.x - view.x) / view.width, (view.yMax - mouse.y) / view.height, map);
            if (!cell.Fogged(map)) CameraJumper.TryJump(new TargetInfo(cell, map));
        }

        Rect legend = card.Row(card.Capacity - 1);
        DrawLegend(legend.x, "Colonists", TrainerUi.Accent);
        DrawLegend(legend.x + 77f, "Hostiles", TrainerUi.Danger);
        TrainerUi.RegisterTooltip(view, "Click the map to center the camera.");
        return;

        void DrawLegend(float x, string label, Color color)
        {
            if (x + 71f > legend.xMax) return;
            Widgets.DrawBoxSolid(new Rect(x + 2f, legend.center.y - 3f, 6f, 6f), color);
            TrainerUi.TextAt(new Rect(x + 13f, legend.y, 58f, legend.height), label, TrainerUi.TextMuted, GameFont.Tiny);
        }

        void DrawMarkers(IEnumerable<Pawn> pawns, Color color)
        {
            foreach (Pawn pawn in pawns)
            {
                if (!pawn.Spawned || pawn.Map != map || pawn.Position.Fogged(map)) continue;
                float x = view.x + (pawn.Position.x + 0.5f) / map.Size.x * view.width;
                float y = view.yMax - (pawn.Position.z + 0.5f) / map.Size.z * view.height;
                Widgets.DrawBoxSolid(new Rect(x - 2f, y - 2f, 4f, 4f), color);
            }
        }
    }

    private static Color CellColor(Map map, IntVec3 cell)
    {
        if (cell.Fogged(map)) return TrainerUi.Canvas;
        if (map.edificeGrid[cell] is { } building)
            return building.Faction == RimWorld.Faction.OfPlayer ? TrainerUi.TextWarning : TrainerUi.Border;
        TerrainDef terrain = map.terrainGrid.TerrainAt(cell);
        if (terrain.IsWater) return new Color(0.24f, 0.42f, 0.45f);
        if (terrain.IsRoad || terrain.IsFloor) return new Color(0.42f, 0.43f, 0.35f);
        return new Color(0.27f, 0.35f, 0.27f);
    }

    public void Dispose()
    {
        if (texture is not null) UnityEngine.Object.Destroy(texture);
    }

    private static IntVec3 ToCell(float x, float z, Map map) => new(
        Math.Clamp((int)(x * map.Size.x), 0, map.Size.x - 1), 0,
        Math.Clamp((int)(z * map.Size.z), 0, map.Size.z - 1));
}
