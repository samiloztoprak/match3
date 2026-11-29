using System.Collections.Generic;
using UnityEngine;

public class ClearPiecesViewCommand : IViewCommand
{
    private const float GoalFlyStagger = 0.04f;

    private readonly List<HitData> _hits;
    private readonly bool _scoreEachHit;
    private readonly List<(float x, float y, int points, int cascade)> _matchScores;
    private readonly TurnPlayer _player;
    private readonly float _shrinkDuration;

    public float Duration => _shrinkDuration;

    public ClearPiecesViewCommand(List<HitData> hits, TurnPlayer player, float shrinkDuration,
        bool scoreEachHit, List<(float x, float y, int points, int cascade)> matchScores)
    {
        _hits = hits;
        _scoreEachHit = scoreEachHit;
        _matchScores = matchScores;
        _player = player;
        _shrinkDuration = shrinkDuration;
    }

    public void Execute()
    {
        AudioManager.Play(SoundId.Match);
        if (_matchScores != null)
        {
            foreach (var (x, y, points, cascade) in _matchScores)
                _player.ShowClearScore(_player.CellToWorld(x, y), points, cascade > 1 ? 1.2f : 1f, cascade > 2);
        }
        
        GoalFlyer flyer = _player.GoalFlyer;
        int flyIndex = 0;

        foreach (HitData hit in _hits)
        {
            if (hit.UnlockedPieceId is int unlockedPieceId)
                _player.GetView(unlockedPieceId)?.PlayVisualPulse(0.22f);

            PieceView view = _player.GetView(hit.PieceId);
            if (view == null)
            {
                Debug.LogWarning($"[Clear] View not found: pieceId={hit.PieceId} ({hit.X},{hit.Y})");
                continue;
            }

            Vector3 position = view.transform.position;
            if (_scoreEachHit)
                _player.ShowClearScore(position, ClearPieceData.PointsPerHit, 0.7f);
            Piece piece = view.Piece;
            CageVisualConfig cage = _player.VisualConfig.Cage;
            if (piece is CagePiece && cage != null && cage.HasFrames)
            {
                _player.UnregisterView(hit.PieceId);
                view.PlayFramesTo(cage.Frames, cage.StopFrame(0), cage.Fps, cage.CatchUpSpeed,
                    () => _player.ReleasePooled(view));

                if (flyer != null && flyer.TryFly(piece, position, flyIndex * GoalFlyStagger))
                {
                    flyIndex++;
                }
                continue;
            }
            _player.UnregisterView(hit.PieceId);
            if (piece.VisualType == PieceVisualType.Standard && view.MergeVisualDuration > 0f)
            {
                view.ShrinkAndRelease(view.MergeVisualDuration, _player.ReleasePooled, endScaleFactor: 0.6f);
            }
            else
            {
                if (piece.VisualType == PieceVisualType.Standard)
                    view.BurstAndRelease(_player.ReleasePooled);
                else
                    view.ShrinkAndRelease(_shrinkDuration, _player.ReleasePooled);

                _player.SpawnBreakEffect(piece, position);
            }

            if (flyer != null && flyer.TryFly(piece, position, flyIndex * GoalFlyStagger))
            {
                flyIndex++;
            }
        }
    }
}