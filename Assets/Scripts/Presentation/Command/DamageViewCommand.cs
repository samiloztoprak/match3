using System.Collections.Generic;

public class DamageViewCommand : IViewCommand
{
    private readonly List<(int pieceId, int healthAfter, float timeMs)> _hits;
    private readonly TurnPlayer _player;
    private readonly float _duration;

    public DamageViewCommand(List<(int pieceId, int healthAfter, float timeMs)> hits, TurnPlayer player, float duration)
    {
        _hits = hits;
        _player = player;
        _duration = duration;
    }

    public float Duration => _duration;

    public void Execute()
    {
        AudioManager.Play(SoundId.Hit);
        
        foreach (var (pieceId, healthAfter, _) in _hits)
        {
            PieceView view = _player.GetView(pieceId);
            if (view == null) continue;
            
            CageVisualConfig cage = _player.VisualConfig.Cage;
            if (view.Piece is CagePiece && cage != null && cage.HasFrames)
            {
                view.PlayFramesTo(cage.Frames, cage.StopFrame(healthAfter), cage.Fps, cage.CatchUpSpeed, null);
                continue;
            }
            
            _player.SpawnHitEffect(view.Piece, view.transform.position);
            view.RefreshSprite(_player.VisualConfig, healthAfter);
            if (view.Piece is BoxPiece)
                view.PlayVisualPulse(0.28f);
        }
    }
}
