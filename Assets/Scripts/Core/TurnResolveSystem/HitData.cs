
public readonly struct HitData
{
    public readonly int PieceId;
    public readonly int X;
    public readonly int Y;
    public readonly float TimeMs;
    public readonly int? UnlockedPieceId;

    public HitData(int pieceId, int x, int y, float timeMs, int? unlockedPieceId = null)
    {
        PieceId = pieceId;
        X = x;
        Y = y;
        TimeMs = timeMs;
        UnlockedPieceId = unlockedPieceId;
    }
}