
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

public class TurnPlayer : MonoBehaviour
{
    [SerializeField] private float _cellSize = 1f;
    [SerializeField] private GameAssets _assets;
    [SerializeField] private AnimationSettings _anim;
    [SerializeField] private EffectSpawner _effects;
    [SerializeField] private CameraShake _cameraShake;
    [SerializeField] private GoalFlyer _goalFlyer;
    [SerializeField] private SpriteRenderer _targetReticle;
    
    [SerializeField] private Canvas _scoreCanvas;
    [SerializeField] private TextMeshProUGUI _scoreLabelPrefab;

    private const int ExtraScoreLabels = 12;
    private const float ScoreLabelDuration = 1.05f;
    private TextMeshProUGUI[] _scoreLabels;
    private Vector2[] _scoreOrigins;
    private float[] _scoreElapsed;
    private float[] _scoreScales;
    private Camera _boardCamera;
    private int _nextScoreLabel;

    public PropellerAnimationConfig PropellerConfig => _assets.PropellerAnimation;
    public ExplosionActivationView TntExplosionPrefab => _assets.TntExplosion;
    public LightBallActivationView LightBallActivationPrefab => _assets.LightBallActivation;
    public LightBallActivationView LightBallComboChargePrefab => _assets.LightBallComboCharge;
    public SpriteRenderer HammerPrefab => _assets.Hammer;
    public SpriteRenderer HammerImpactPrefab => _assets.HammerImpact;
    public float PopDuration => _anim.PopDuration;
    public float FallSecondsPerCell => _anim.FallSecondsPerCell;
    public float FallDelay => _anim.FallDelay;
    public float MergeDuration => _anim.MergeDuration;
    public float CollectJumpDuration => _anim.CollectJumpDuration;
    public float CollectFlyDuration => _anim.CollectFlyDuration;
    public PieceVisualConfig VisualConfig => _assets.PieceVisuals;
    public GoalFlyer GoalFlyer => _goalFlyer;
    public CameraShake CameraShake => _cameraShake;
    public EffectSpawner Effects => _effects;
    
    private Dictionary<int, PieceView> _pieceById = new Dictionary<int, PieceView>();
    private ObjectPool<PieceView> _pieceViewPool;
    private Board _board;
    
    public int BoardWidth => _board.Width;
    public int BoardHeight => _board.Height;
    public float CellSize => _cellSize;
    
    private readonly HashSet<(int x, int y)> _busyCells = new HashSet<(int x, int y)>();
    public bool IsBusy => _busyCells.Count > 0;
    
    private Vector3 _boardOffset;
    
    public void Init(Board board)
    {
        _board = board;
        _boardCamera = Camera.main;
        if (_scoreCanvas != null && _scoreLabelPrefab != null)
        {
            int capacity = board.Width * board.Height + ExtraScoreLabels;
            if (_scoreLabels == null)
            {
                _scoreLabels = new TextMeshProUGUI[capacity];
                _scoreOrigins = new Vector2[capacity];
                _scoreElapsed = new float[capacity];
                _scoreScales = new float[capacity];
            }

            for (int i = 0; i < _scoreLabels.Length; i++)
            {
                if (_scoreLabels[i] == null)
                    _scoreLabels[i] = Instantiate(_scoreLabelPrefab, _scoreCanvas.transform);

                _scoreLabels[i].gameObject.SetActive(false);
            }
        }
        
        Vector3 defaultScale = _assets.PiecePrefab.transform.localScale;
        _pieceViewPool = new ObjectPool<PieceView>(
            createFunc: () => Instantiate(_assets.PiecePrefab, transform),
            actionOnGet: view => view.gameObject.SetActive(true),
            actionOnRelease: view =>
            {
                view.KillTweens();
                view.gameObject.SetActive(false);
                view.transform.localScale = defaultScale;
                view.transform.rotation = Quaternion.identity;
                view.SetSortingOrder(SortingOrders.Piece);
            },
            actionOnDestroy: view => Destroy(view.gameObject),
            collectionCheck: true,
            defaultCapacity: board.Width * board.Height,
            maxSize: 200);
    }
    
    public void ShowClearScore(Vector3 position, int points, float scale, bool gold = false)
    {
        if (_boardCamera == null || _scoreLabels == null)
            return;

        Vector3 screen = _boardCamera.WorldToScreenPoint(position);
        var canvasRect = (RectTransform)_scoreCanvas.transform;
        Camera uiCamera = _scoreCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _scoreCanvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCamera, out Vector2 origin))
            return;

        int index = _nextScoreLabel;
        _nextScoreLabel = (index + 1) % _scoreLabels.Length;
        TextMeshProUGUI label = _scoreLabels[index];
        _scoreOrigins[index] = origin - canvasRect.rect.center;
        _scoreElapsed[index] = 0f;
        label.rectTransform.anchoredPosition = _scoreOrigins[index];
        _scoreScales[index] = scale;
        label.rectTransform.localScale = Vector3.one * (scale * 1.15f);
        label.color = gold ? new Color32(255, 224, 102, 255) : Color.white;
        label.alpha = 1f;
        label.SetText("+{0:0}", points);
        label.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (_scoreLabels == null)
            return;

        for (int i = 0; i < _scoreLabels.Length; i++)
        {
            TextMeshProUGUI label = _scoreLabels[i];
            if (label == null || !label.gameObject.activeSelf)
                continue;

            _scoreElapsed[i] += Time.deltaTime;
            float progress = Mathf.Clamp01(_scoreElapsed[i] / ScoreLabelDuration);
            label.rectTransform.anchoredPosition = _scoreOrigins[i] + Vector2.up * (175f * progress);
            label.rectTransform.localScale = Vector3.one * (_scoreScales[i] * Mathf.Lerp(1.15f, 1f, Mathf.Clamp01(progress / 0.2f)));
            label.alpha = 1f - Mathf.InverseLerp(0.62f, 1f, progress);
            if (progress >= 1f)
                label.gameObject.SetActive(false);
        }
    }

    private void OnValidate()
    {
        if (_effects == null) _effects = GetComponent<EffectSpawner>();
        if (_goalFlyer == null) _goalFlyer = GetComponent<GoalFlyer>();
        if (_cameraShake == null) _cameraShake = AutoRef.InScene<CameraShake>();
        if (_targetReticle == null) _targetReticle = AutoRef.Child<SpriteRenderer>(this, "fx_target_reticle");
#if UNITY_EDITOR
        if (_assets == null) _assets = AutoRef.Asset<GameAssets>();
        if (_anim == null) _anim = AutoRef.Asset<AnimationSettings>();
#endif
    }
    
    public PieceView GetView(int pieceId)
    {
        return _pieceById.TryGetValue(pieceId, out var v) ? v : null;
    }

    public void RegisterView(int pieceId, PieceView view)
    {
        _pieceById[pieceId] = view;
    }

    public void UnregisterView(int pieceId)
    {
        _pieceById.Remove(pieceId);
    }
    
    public void ReleasePooled(PieceView view)
    {
        _pieceViewPool.Release(view);
    }
    
    public void SetBoardOffset(Vector3 offset)
    {
        _boardOffset = offset;
    }
    
    public Vector3 CellToWorld(float x, float y)
    {
        float offsetX = (_board.Width - 1) / 2f;
        float offsetY = (_board.Height - 1) / 2f;
        return new Vector3((x - offsetX) * _cellSize, -(y - offsetY) * _cellSize, 0f) + _boardOffset;
    }
    
    public (int, int) WorldToCell(Vector3 worldPos)
    {
        Vector3 local = worldPos - _boardOffset;
        float offsetX = (_board.Width - 1) / 2f;
        float offsetY = (_board.Height - 1) / 2f;
        int x = Mathf.RoundToInt(local.x / _cellSize + offsetX);
        int y = Mathf.RoundToInt(offsetY - local.y / _cellSize);
        return (x, y);
    }
    
    public PieceView SpawnPieceView(Piece piece, Vector3 position)
    {
        PieceView instance = _pieceViewPool.Get();
        instance.transform.SetPositionAndRotation(position, Quaternion.identity);
        instance.Setup(piece, _assets.PieceVisuals);
        _pieceById[piece.Id] = instance;
        return instance;
    }
    
    public RocketActivationView SpawnRocketActivation(Vector3 position)
    {
        return _effects.Spawn(_assets.RocketActivation, position);
    }

    public void ReleaseRocketActivation(RocketActivationView view)
    {
        _effects.Release(view);
    }
    
    public LightBeamView SpawnLightBeam(Vector3 position)
    {
        return _effects.Spawn(_assets.LightBeam, position);
    }

    public void ReleaseLightBeam(LightBeamView view)
    {
        _effects.Release(view);
    }
    
    public PropellerActivationView SpawnPropellerActivation(Vector3 position)
    {
        return _effects.Spawn(_assets.PropellerActivation, position);
    }

    public void ReleasePropellerActivation(PropellerActivationView view)
    {
        _effects.Release(view);
    }
    
    public void SpawnBreakEffect(Vector3 position)
    {
        if (_assets.BreakEffects == null)
        {
            return;
        }
        PlayEffect(_assets.BreakEffects.Default, position);
    }

    public void SpawnBreakEffect(Piece piece, Vector3 position)
    {
        if (_assets.BreakEffects == null)
        {
            return;
        }
        PlayEffect(_assets.BreakEffects.GetBreak(piece), position);
    }

    public void SpawnHitEffect(Piece piece, Vector3 position)
    {
        if (_assets.BreakEffects == null)
        {
            return;
        }
        PlayEffect(_assets.BreakEffects.GetHit(piece), position);
    }

    public void SpawnSpecialCreatedEffect(Vector3 position)
    {
        // The prefab emits once and its longest particle lives for 0.23 seconds.
        PlayEffect(_assets.SpecialCreatedEffect, position, _assets.SpecialCreatedEffectScale, releaseAfter: 0.3f);
    }

    public void SpawnPropellerLandingEffect(Vector3 position)
    {
        PlayEffect(_assets.PropellerLandingEffect, position, _assets.PropellerLandingEffectScale, releaseAfter: 1.05f);
    }

    public void SpawnLightBallComboStartEffect(Vector3 position)
    {
        PlayEffect(_assets.LightBallComboStartEffect, position, _assets.LightBallComboStartEffectScale, releaseAfter: 0.75f);
    }

    public void SpawnTntImpactEffect(Vector3 position)
    {
        PlayEffect(_assets.TntImpactEffect, position, _assets.TntImpactEffectScale, releaseAfter: 0.3f);
    }

    public void SpawnWinConfetti()
    {
        Vector3 topCenter = CellToWorld((BoardWidth - 1) * 0.5f, -0.5f);
        PlayEffect(_assets.WinConfettiEffect, topCenter, _assets.WinConfettiEffectScale, releaseAfter: 5.1f);
    }

    private void PlayEffect(ParticleSystem prefab, Vector3 position, float scale = 1f, float? releaseAfter = null)
    {
        if (prefab == null || _effects == null)
        {
            return;
        }
        
        ParticleSystem effect = _effects.Spawn(prefab, position);
        if (releaseAfter.HasValue)
        {
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.transform.localScale = prefab.transform.localScale * scale;
        }
        else
        {
            effect.Clear(true);
        }

        effect.Play(true);
        StartCoroutine(ReleaseEffectAfter(effect, releaseAfter ?? (effect.main.duration + effect.main.startLifetime.constantMax)));
    }

    private IEnumerator ReleaseEffectAfter(ParticleSystem effect, float delay)
    {
        yield return new WaitForSeconds(delay);
        _effects.Release(effect);
    }
    
    public IEnumerator PlaySwapTurn(int? piece1Id, int? piece2Id, int x1, int y1, int x2, int y2, List<TurnStepData> steps, bool isCombo = false)
    {
        AudioManager.Play(SoundId.Swap);
        
        Vector3 targetWorldPos = CellToWorld(x2, y2);
        Vector3 sourceWorldPos = CellToWorld(x1, y1);

        if (piece1Id.HasValue && _pieceById.TryGetValue(piece1Id.Value, out PieceView view1))
        {
            view1.MoveTo(targetWorldPos, _anim.SwapDuration);
        }

        if (piece2Id.HasValue && _pieceById.TryGetValue(piece2Id.Value, out PieceView view2))
        {
            view2.MoveTo(isCombo ? targetWorldPos : sourceWorldPos, _anim.SwapDuration);
        }
        
        if (!isCombo)
        {
            yield return new WaitForSeconds(_anim.SwapDuration);
        }

        List<(float startTime, IViewCommand command)> commands = ViewCommandFactory.Build(steps, this);

        if (steps.Count == 0)
        {
            AudioManager.Play(SoundId.SwapBack);
            if (piece1Id.HasValue && _pieceById.TryGetValue(piece1Id.Value, out PieceView backView1))
            {
                backView1.MoveTo(sourceWorldPos, _anim.SwapDuration);
            }
            if (piece2Id.HasValue && _pieceById.TryGetValue(piece2Id.Value, out PieceView backView2))
            {
                backView2.MoveTo(targetWorldPos, _anim.SwapDuration);
            }
            yield return new WaitForSeconds(_anim.SwapDuration);
            yield break;
        }

        yield return PlayCommands(commands);
    }
    
    public IEnumerator PlayTapTurn(List<TurnStepData> steps, bool awardScore = true)
    {
        yield return PlayCommands(ViewCommandFactory.Build(steps, this, awardScore));
    }
    
    public IEnumerator PlayShuffleTurn(List<TurnStepData> steps, bool awardScore = true)
    {
        yield return PlayCommands(ViewCommandFactory.Build(steps, this, awardScore));
    }
    
    private IEnumerator PlayCommands(List<(float startTime, IViewCommand command)> commands)
    {
        if (commands.Count == 0)
        {
            yield break;
        }

        Sequence sequence = DOTween.Sequence();
        float totalDuration = 0f;
        foreach (var (startTime, command) in commands)
        {
            IViewCommand c = command;
            sequence.InsertCallback(startTime, () => c.Execute());
            totalDuration = Mathf.Max(totalDuration, startTime + c.Duration);
        }
        sequence.InsertCallback(totalDuration, () => { });

        yield return sequence.WaitForCompletion();
    }
    
    public void ShowTargetReticle(int x, int y)
    {
        if (_targetReticle == null) return;
        Transform t = _targetReticle.transform;
        t.DOKill();
        t.position = CellToWorld(x, y);
        t.localScale = Vector3.one * 1.25f;
        _targetReticle.sortingOrder = SortingOrders.Flight;
        _targetReticle.gameObject.SetActive(true);
        t.DOScale(1f, 0.15f).SetEase(Ease.OutBack);
    }

    public void HideTargetReticle()
    {
        if (_targetReticle == null) return;
        _targetReticle.transform.DOKill();
        _targetReticle.gameObject.SetActive(false);
    }
    
    public bool AreCellsFree(params (int x, int y)[] cells)
    {
        foreach (var cell in cells)
        {
            if (_busyCells.Contains(cell)) return false;
        }
        return true;
    }

    public void LockCells(IEnumerable<(int x, int y)> cells)
    {
        foreach (var cell in cells) _busyCells.Add(cell);
    }

    public void UnlockCells(IEnumerable<(int x, int y)> cells)
    {
        foreach (var cell in cells) _busyCells.Remove(cell);
    }
}
