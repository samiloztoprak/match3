using System;
using System.Collections.Generic;
using LogicLibrary;

public class GoalTracker : ITargetPriority
{
    private readonly List<LevelGoal> _goals;
    private readonly int[] _remaining;

    public event Action OnProgressChanged;
    public event Action OnAllGoalsComplete;
    
    public GoalTracker(Board board, List<LevelGoal> goals)
    {
        _goals = new List<LevelGoal>(goals);

        var authoredTypes = new HashSet<GoalType>();
        foreach (var goal in _goals)
        {
            authoredTypes.Add(goal.Type);
        }

        foreach (var kvp in CountGoalKinds(board))
        {
            if (authoredTypes.Contains(kvp.Key))
            {
                continue;
            }
            _goals.Add(new LevelGoal { Type = kvp.Key, TargetCount = kvp.Value });
        }

        _remaining = new int[_goals.Count];
        for (int i = 0; i < _goals.Count; i++)
        {
            _remaining[i] = _goals[i].TargetCount;
        }
    }
    
    private static Dictionary<GoalType, int> CountGoalKinds(Board board)
    {
        var counts = new Dictionary<GoalType, int>();
        for (int x = 0; x < board.Width; x++)
        {
            for (int y = 0; y < board.Height; y++)
            {
                IncrementCount(counts, board.GetCell(x, y)?.GoalKind);
                IncrementCount(counts, board.GetFloor(x, y)?.GoalKind);
            }
        }
        foreach (var overlay in board.OverlayPieces)
        {
            IncrementCount(counts, overlay.GoalKind);
        }
        return counts;
    }
    
    private static void IncrementCount(Dictionary<GoalType, int> counts, GoalType? kind)
    {
        if (kind == null) return;
        counts.TryGetValue(kind.Value, out int count);
        counts[kind.Value] = count + 1;
    }
    
    public IReadOnlyList<LevelGoal> Goals => _goals;
    public int GetRemaining(int index)
    {
        return _remaining[index];
    }

    public bool IsComplete()
    {
        return CountIncomplete() == 0;
    }

    public void ApplyProgress(GoalProgressData progress)
    {
        bool changed = false;

        for (int i = 0; i < _goals.Count; i++)
        {
            if (_remaining[i] <= 0)
            {
                continue;
            }

            int consumed = Consumed(i, progress);

            if (consumed > 0)
            {
                _remaining[i] = Math.Max(0, _remaining[i] - consumed);
                changed = true;
            }
        }

        if (changed)
        {
            OnProgressChanged?.Invoke();
            if (IsComplete())
            {
                OnAllGoalsComplete?.Invoke();
            }
        }
    }
    
    private int CountIncomplete()
    {
        int count = 0;
        for (int i = 0; i < _remaining.Length; i++)
        {
            if (_remaining[i] > 0)
            {
                count++;
            }
        }
        return count;
    }
    
    public int GetPriority(Board board, int x, int y)
    {
        Piece piece = board.GetCell(x, y);
        if (piece != null && BoardLogic.IsVoid(piece))
            return 0;

        OverlayPiece overlay = board.GetOverlayPieceAt(x, y);
        bool isLocked = piece != null && BoardLogic.IsPieceLocked(piece);
        bool damageableOverlay = piece != null && overlay != null
            && overlay.Flags.HasFlag(PieceFlags.DamageableBySpecial);
        bool triggersSpecial = piece != null && piece.VisualType == PieceVisualType.Special && !isLocked;
        bool takesDamage = piece != null && piece.Flags.HasFlag(PieceFlags.DamageableByNeighbor);

        if (damageableOverlay && !triggersSpecial && overlay.GoalKind.HasValue && IsGoalActive(overlay.GoalKind.Value, null))
            return 7;

        if (!isLocked && takesDamage && piece.GoalKind.HasValue && IsGoalActive(piece.GoalKind.Value, null))
            return 7;

        if (IsGoalActive(GoalType.CollectToy, null))
        {
            bool freesToy = piece is ToyPiece && damageableOverlay && isLocked;
            bool blocksToy = y > 0 && board.GetCell(x, y - 1) is ToyPiece toy && !BoardLogic.IsPieceLocked(toy)
                && (damageableOverlay || (piece != null && !isLocked && BoardLogic.IsPieceTargetableByPropeller(piece)));
            if (freesToy || blocksToy)
                return 6;
        }

        if (isLocked)
            return 0;

        FloorPiece floor = board.GetFloor(x, y);
        if (overlay == null && !triggersSpecial && (!takesDamage || piece.Health <= 1)
            && floor != null && !BoardLogic.IsPieceLocked(floor)
            && floor.GoalKind.HasValue && IsGoalActive(floor.GoalKind.Value, null))
            return 5;

        if (piece != null && piece.VisualType == PieceVisualType.Standard && IsGoalActive(GoalType.CollectColor, piece.Color))
            return 4;

        return 0;
    }

    private bool IsGoalActive(GoalType type, PieceColor? color)
    {
        for (int i = 0; i < _goals.Count; i++)
        {
            if (_goals[i].Type != type)
            {
                continue;
            }
            if (type == GoalType.CollectColor && _goals[i].Color != color)
            {
                continue;
            }
            if (_remaining[i] > 0)
            {
                return true;
            }
        }
        return false;
    }
    
    private int Consumed(int index, GoalProgressData progress)
    {
        LevelGoal goal = _goals[index];
        if (goal.Type != GoalType.CollectColor)
        {
            return progress.GetCount(goal.Type);
        }

        int count = 0;
        foreach (PieceColor color in progress.ClearedColors)
        {
            if (color == goal.Color)
            {
                count++;
            }
        }
        return count;
    }

    public int CountUseful(GoalProgressData progress)
    {
        int useful = 0;
        for (int i = 0; i < _goals.Count; i++)
        {
            useful += Math.Min(_remaining[i], Consumed(i, progress));
        }
        return useful;
    }
}
