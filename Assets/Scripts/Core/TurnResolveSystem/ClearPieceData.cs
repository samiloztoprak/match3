using System.Collections.Generic;

public sealed class ClearPieceData : TurnStepData
{
    public ClearPieceData()
    {
        Hits = new List<HitData>();
    }
    
    public const int PointsPerHit = 10;

    public int GetPoints()
    {
        int points = ScoreEachHit ? Hits.Count * PointsPerHit : 0;
        if (MatchScores != null)
        {
            foreach (var match in MatchScores)
                points += match.points;
        }
        return points;
    }

    public List<HitData> Hits;
    public bool ScoreEachHit;
    public float MatchTimeMs;
    public List<(float x, float y, int points, int cascade)> MatchScores;
}
