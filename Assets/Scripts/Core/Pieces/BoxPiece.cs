
public sealed class BoxPiece : Piece
{
    public const int MaxHealth = 3;

    public BoxPiece(int id, PieceColor color, int startingHealth = MaxHealth)
        : base(id, color, PieceFlags.DamageableByNeighbor | PieceFlags.TargetableByPropeller)
    {
        VisualType = PieceVisualType.Box;
        GoalKind = GoalType.ClearBox;
        if (startingHealth < 1 || startingHealth > MaxHealth)
            throw new System.ArgumentOutOfRangeException(nameof(startingHealth));

        Health = startingHealth;
    }
}
