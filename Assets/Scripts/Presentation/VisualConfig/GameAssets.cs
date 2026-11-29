using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "GameAssets", menuName = "Match3/GameAssets")]
public class GameAssets : ScriptableObject
{
    [Header("Mascot")]
    public MascotConfig Mascot;
    
    [Header("Board")]
    public PieceView PiecePrefab;
    public CellTile CellTilePrefab;

    [Header("Configs")]
    public PieceVisualConfig PieceVisuals;
    public BreakEffectConfig BreakEffects;
    public PropellerAnimationConfig PropellerAnimation;
    public GoalIconConfig GoalIcons;

    [Header("Meta")]
    public WheelConfig Wheel;
    
    [Header("Activation views")]
    public ParticleSystem SpecialCreatedEffect;
    [Min(0.01f)] public float SpecialCreatedEffectScale = 0.1f;
    public RocketActivationView RocketActivation;
    public ExplosionActivationView TntExplosion;
    public ParticleSystem TntImpactEffect;
    [Min(0.01f)] public float TntImpactEffectScale = 0.18f;
    public LightBeamView LightBeam;
    public LightBallActivationView LightBallActivation; 
    public PropellerActivationView PropellerActivation;
    public ParticleSystem PropellerLandingEffect;
    [Min(0.01f)] public float PropellerLandingEffectScale = 0.06f;
    public LightBallActivationView LightBallComboCharge;
    public ParticleSystem LightBallComboStartEffect;
    [Min(0.01f)] public float LightBallComboStartEffectScale = 0.2f;
    
    [Header("Victory")]
    public ParticleSystem WinConfettiEffect;
    [Min(0.01f)] public float WinConfettiEffectScale = 0.6f;

    [Header("Boosters")]
    public SpriteRenderer Hammer;
    public SpriteRenderer HammerImpact;

    [Header("Goals")]
    public GoalSlotView GoalSlot;
    public SpriteRenderer GoalFlyIcon;
    public GoalSpark GoalSpark;
    
    [Header("Levels")]
    [SerializeField, FormerlySerializedAs("Levels")] 
    private LevelCatalog _levelCatalog;
    
    private ILevelSource _remoteSource;
    public ILevelSource Levels => _remoteSource ??= new RemoteAwareLevelSource(_levelCatalog);
}