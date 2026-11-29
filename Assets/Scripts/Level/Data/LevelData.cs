using System;
using System.Collections.Generic;

[Serializable]
public class LevelData
{
    public const char Empty = '.';

    public int version = 1;
    public int width = 7;
    public int height = 7;
    public int moves = 20;
    public string[] colors = { "Red", "Yellow", "Blue", "Green", "Purple" };
    public LevelStars stars = new LevelStars();
    public string[] cells;
    public string[] overlays;
    public string[] floors;
    public List<LevelGoalData> goals = new List<LevelGoalData>();

    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < width && y < height;

    public char At(LevelLayer layer, int x, int y) => CharAt(Rows(layer), x, y);

    public string[] Rows(LevelLayer layer)
    {
        switch (layer)
        {
            case LevelLayer.Cell: return cells;
            case LevelLayer.Overlay: return overlays;
            default: return floors;
        }
    }

    public bool TryGetCage(int x, int y, out int anchorX, out int anchorY)
    {
        for (int dy = 0; dy <= 1; dy++)
        for (int dx = 0; dx <= 1; dx++)
        {
            anchorX = x - dx;
            anchorY = y - dy;
            if (InBounds(anchorX, anchorY) && At(LevelLayer.Overlay, anchorX, anchorY) == CageElement.CageCode)
            {
                return true;
            }
        }
        anchorX = anchorY = -1;
        return false;
    }

    public int Count(LevelLayer layer, char code)
    {
        int count = 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (At(layer, x, y) == code) count++;
        }
        return count;
    }

    private static char CharAt(string[] rows, int x, int y)
    {
        if (rows == null || y < 0 || y >= rows.Length) return Empty;
        string row = rows[y];
        return row != null && x >= 0 && x < row.Length ? row[x] : Empty;
    }
}

[Serializable]
public class LevelStars
{
    public const int PointsPerRemainingMove = 100;
    private const int DefaultPointsPerPlayedMove = 60;

    // Keep the old move-based fields readable for existing level assets and JSON.
    public int two;
    public int three;
    public int twoScore;
    public int threeScore;

    public static int MoveBonus(int movesRemaining) => Math.Max(0, movesRemaining) * PointsPerRemainingMove;

    public static (int two, int three) ScoreThresholds(LevelData level)
    {
        LevelStars stars = level.stars;
        if (stars != null && stars.twoScore > 0 && stars.threeScore >= stars.twoScore)
            return (stars.twoScore, stars.threeScore);

        int moves = Math.Max(1, level.moves);
        bool hasLegacyThresholds = stars != null && stars.three > 0;
        int twoMoves = hasLegacyThresholds ? stars.two : (int)Math.Ceiling(moves * 0.05);
        int threeMoves = hasLegacyThresholds ? stars.three : (int)Math.Ceiling(moves * 0.15);
        twoMoves = Math.Max(0, Math.Min(moves, twoMoves));
        threeMoves = Math.Max(twoMoves, Math.Min(moves, threeMoves));

        int EstimateScore(int remaining) => (moves - remaining) * DefaultPointsPerPlayedMove + MoveBonus(remaining);
        return (EstimateScore(twoMoves), EstimateScore(threeMoves));
    }

    public static int Rate(LevelData level, int boardScore, int movesRemaining, bool usedExtraMoves)
    {
        if (usedExtraMoves)
            return 1;

        var (two, three) = ScoreThresholds(level);
        int finalScore = boardScore + MoveBonus(movesRemaining);
        return finalScore >= three ? 3 : finalScore >= two ? 2 : 1;
    }
}

[Serializable]
public class LevelGoalData
{
    public string type;
    public string color;
    public int count;
}