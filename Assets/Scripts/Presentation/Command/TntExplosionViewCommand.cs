
public class TntExplosionViewCommand : IViewCommand
{
    private readonly int _x, _y;
    private readonly TurnPlayer _player;
    private readonly float _expand;
    private readonly float _radius;
    private readonly bool _replaceBurst;

    public TntExplosionViewCommand(int x, int y, TurnPlayer player, float expand, float radius = 1f, bool replaceBurst = false)
    {
        _x = x; _y = y; _player = player; _expand = expand; _radius = radius;
        _replaceBurst = replaceBurst;
    }

    public float Duration => _expand;
    public void Execute()
    {
        AudioManager.Play(SoundId.Tnt);
        
        var position = _player.CellToWorld(_x, _y);
        ExplosionActivationView fx = _player.Effects.Spawn(_player.TntExplosionPrefab, position);
        fx.Play(_expand, (_radius + 1f) * _player.CellSize, () => _player.Effects.Release(fx),
            _replaceBurst ? () => _player.SpawnTntImpactEffect(position) : null);
    }
}