using System.Collections.Generic;
using LogicLibrary;

public static class CellPatterns
{
    public static void AddRowAndColumn(Board board, int x, int y, HashSet<(int x, int y)> cells)
    {
        for (int cx = 0; cx < board.Width; cx++)
        {
            cells.Add((cx, y));
        }
        for (int cy = 0; cy < board.Height; cy++)
        {
            cells.Add((x, cy));
        }
    }

    public static HashSet<(int x, int y)> ToCellSet(List<(int x, int y, float timeMs)> cells)
    {
        var set = new HashSet<(int x, int y)>();
        foreach (var (cx, cy, _) in cells)
        {
            set.Add((cx, cy));
        }
        return set;
    }
    
    public static List<(int x, int y, float timeMs)> PropellerTakeoff(Board board, int x, int y)
    {
        var cells = new List<(int x, int y, float timeMs)> { (x, y, 0f) };
        AddNeighbors(board, x, y, cells);
        return cells;
    }
    
    public static void AddArea(Board board, int x, int y, int radius, HashSet<(int x, int y)> cells)
    {
        for (int cx = x - radius; cx <= x + radius; cx++)
        {
            for (int cy = y - radius; cy <= y + radius; cy++)
            {
                if (cx < 0 || cx >= board.Width || cy < 0 || cy >= board.Height)
                {
                    continue;
                }
                cells.Add((cx, cy));
            }
        }
    }

    public static void AddThickCross(Board board, int x, int y, int thickness, HashSet<(int x, int y)> cells)
    {
        for (int oy = -thickness; oy <= thickness; oy++)
        {
            int ry = y + oy;
            if (ry < 0 || ry >= board.Height)
            {
                continue;
            }
            for (int cx = 0; cx < board.Width; cx++)
            {
                cells.Add((cx, ry));
            }
        }
        for (int ox = -thickness; ox <= thickness; ox++)
        {
            int rx = x + ox;
            if (rx < 0 || rx >= board.Width)
            {
                continue;
            }
            for (int cy = 0; cy < board.Height; cy++)
            {
                cells.Add((rx, cy));
            }
        }
    }
    
    public static List<(int x, int y)> AddNeighbors(Board board, int x, int y, List<(int x, int y, float timeMs)> cells)
    {
        var neighbors = new List<(int x, int y)>();
        (int dx, int dy)[] directions = { (1, 0), (-1, 0), (0, 1), (0, -1) };
        foreach (var (dx, dy) in directions)
        {
            int nx = x + dx;
            int ny = y + dy;
            if (nx < 0 || nx >= board.Width || ny < 0 || ny >= board.Height)
            {
                continue;
            }
            cells.Add((nx, ny, 0f));
            neighbors.Add((nx, ny));
        }
        return neighbors;
    }

    public static void AddDirectional(Board board, int x, int y, RocketDirection direction, HashSet<(int x, int y)> cells)
    {
        if (direction == RocketDirection.Horizontal)
        {
            for (int cx = 0; cx < board.Width; cx++)
            {
                cells.Add((cx, y));
            }
        }
        else
        {
            for (int cy = 0; cy < board.Height; cy++)
            {
                cells.Add((x, cy));
            }
        }
    }
    
    public static List<(int x, int y, float timeMs)> AddRowAndColumnTimed(Board board, int x, int y)
    {
        var map = new Dictionary<(int x, int y), float>();
        for (int cx = 0; cx < board.Width; cx++)
        {
            map[(cx, y)] = ActivationTiming.RocketChargeMs + ActivationTiming.RocketMsPerCell * System.Math.Abs(cx - x);
        }
        for (int cy = 0; cy < board.Height; cy++)
        {
            float t = ActivationTiming.RocketChargeMs + ActivationTiming.RocketMsPerCell * System.Math.Abs(cy - y);
            if (!map.TryGetValue((x, cy), out float existing) || t < existing)
            {
                map[(x, cy)] = t;
            }
        }
        var result = new List<(int x, int y, float timeMs)>();
        foreach (var kvp in map) result.Add((kvp.Key.x, kvp.Key.y, kvp.Value));
        return result;
    }

    public static List<(int x, int y, float timeMs)> AddThickCrossTimed(Board board, int x, int y, int thickness)
    {
        var map = new Dictionary<(int x, int y), float>();
        for (int oy = -thickness; oy <= thickness; oy++)
        {
            int ry = y + oy;
            if (ry < 0 || ry >= board.Height) continue;
            for (int cx = 0; cx < board.Width; cx++)
            {
                float t = ActivationTiming.RocketChargeMs + ActivationTiming.RocketMsPerCell * System.Math.Abs(cx - x);
                if (!map.TryGetValue((cx, ry), out float existing) || t < existing) map[(cx, ry)] = t;
            }
        }
        for (int ox = -thickness; ox <= thickness; ox++)
        {
            int rx = x + ox;
            if (rx < 0 || rx >= board.Width) continue;
            for (int cy = 0; cy < board.Height; cy++)
            {
                float t = ActivationTiming.RocketChargeMs + ActivationTiming.RocketMsPerCell * System.Math.Abs(cy - y);
                if (!map.TryGetValue((rx, cy), out float existing) || t < existing) map[(rx, cy)] = t;
            }
        }
        var result = new List<(int x, int y, float timeMs)>();
        foreach (var kvp in map) result.Add((kvp.Key.x, kvp.Key.y, kvp.Value));
        return result;
    }
    
    public static (int x, int y)? PickTarget(Board board, IRandom random, ITargetPriority targetPriority, HashSet<(int x, int y)> exclude = null)
    {
        var bestCells = new List<(int x, int y)>();
        int bestPriority = 0;
        for (int y = 0; y < board.Height; y++)
        for (int x = 0; x < board.Width; x++)
        {
            if (exclude != null && exclude.Contains((x, y)))
                continue;

            Piece piece = board.GetCell(x, y);
            if (piece != null && BoardLogic.IsVoid(piece))
                continue;

            OverlayPiece overlay = board.GetOverlayPieceAt(x, y);
            bool damageableOverlay = piece != null && overlay != null
                && overlay.Flags.HasFlag(PieceFlags.TargetableByPropeller);
            bool targetablePiece = piece != null && !BoardLogic.IsPieceLocked(piece)
                && BoardLogic.IsPieceTargetableByPropeller(piece);
            int fallback = 0;
            if (damageableOverlay || (targetablePiece && piece is BoxPiece))
                fallback = 3;
            else if (targetablePiece)
                fallback = piece.VisualType == PieceVisualType.Special ? 1 : 2;

            int priority = System.Math.Max(fallback, targetPriority?.GetPriority(board, x, y) ?? 0);
            if (priority <= 0 || priority < bestPriority)
                continue;

            if (priority > bestPriority)
            {
                bestPriority = priority;
                bestCells.Clear();
            }
            bestCells.Add((x, y));
        }

        return bestCells.Count == 0 ? null : bestCells[random.Next(bestCells.Count)];
    }

    public static PieceColor GetMostCommonColor(Board board)
    {
        var counts = new Dictionary<PieceColor, int>();
        for (int cx = 0; cx < board.Width; cx++)
        {
            for (int cy = 0; cy < board.Height; cy++)
            {
                Piece p = board.GetCell(cx, cy);
                if (p == null || p.VisualType != PieceVisualType.Standard)
                {
                    continue;
                }

                counts.TryGetValue(p.Color, out int count);
                counts[p.Color] = count + 1;
            }
        }

        PieceColor best = PieceColor.Empty;
        int bestCount = 0;
        foreach (var kvp in counts)
        {
            if (kvp.Value > bestCount)
            {
                best = kvp.Key;
                bestCount = kvp.Value;
            }
        }
        return best;
    }
}
