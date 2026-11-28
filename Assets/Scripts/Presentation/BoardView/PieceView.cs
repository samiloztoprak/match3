using DG.Tweening;
using UnityEngine;

public class PieceView : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _spriteRenderer;

    private static readonly TweenCallback PlayLandingSound = () => AudioManager.Play(SoundId.PieceLand);
    private const float VisualPulseDuration = 0.18f;
    private const float BreakVisualDuration = 0.2f;
    private Color _baseColor;
    private float _breakStartedAt;
    private System.Action<PieceView> _releaseAfterBreak;
    public float MergeVisualDuration { get; private set; }
    private Transform _visual;
    private SpecialPiece _idleSpecial;
    private float _visualPulseUntil;
    private float _visualPulseStrength;
    private Piece _piece;
    public Piece Piece => _piece;
    private Vector3 _baseScale;
    private Tween _hintTween;
    private Vector3 _preHintScale;
    private Tween _moveTween;
    private Tween _scaleTween;
    private Tween _frameTween;
    private int _frameIndex;
    
    
    void Awake()
    {
        _visual = _spriteRenderer.transform;
        _baseColor = _spriteRenderer.color;
        _baseScale = transform.localScale;
    }

    public void Setup(Piece piece, PieceVisualConfig visualConfig)
    {
        _piece = piece;
        _idleSpecial = piece as SpecialPiece;
        _frameIndex = 0;
        RefreshSprite(visualConfig);
    }

    public void PlayVisualPulse(float strength)
    {
        _visualPulseUntil = Time.time + VisualPulseDuration;
        _visualPulseStrength = strength;
    }

    private void LateUpdate()
    {
        if (_releaseAfterBreak != null)
        {
            float progress = Mathf.Clamp01((Time.time - _breakStartedAt) / BreakVisualDuration);
            float expansion = 1f - (1f - progress) * (1f - progress);
            _visual.localScale = Vector3.one * Mathf.Lerp(1f, 1.25f, expansion);
            Color color = _baseColor;
            color.a *= 1f - progress;
            _spriteRenderer.color = color;
            if (progress >= 1f)
            {
                var release = _releaseAfterBreak;
                _releaseAfterBreak = null;
                release(this);
            }
            return;
        }

        if (_idleSpecial == null && _visualPulseUntil == 0f)
            return;

        float now = Time.time;
        Vector3 offset = Vector3.zero;
        Vector3 scale = Vector3.one;
        float angle = 0f;
        if (_idleSpecial != null && (_moveTween == null || !_moveTween.IsActive()))
        {
            float phase = _idleSpecial.Id;
            switch (_idleSpecial.Kind)
            {
                case PieceKind.Rocket when _idleSpecial is RocketPiece rocket:
                    Vector3 axis = rocket.Direction == RocketDirection.Horizontal ? Vector3.right : Vector3.up;
                    offset = axis * (0.004f * Mathf.Sin(now * 9f + phase));
                    break;
                case PieceKind.Tnt:
                    angle = 2.3f * Mathf.Sin(now * 5f + phase);
                    break;
                case PieceKind.Propeller:
                    float flutter = 0.06f * Mathf.Sin(now * 9f + phase);
                    offset.y = 0.005f * Mathf.Sin(now * 4.5f + phase);
                    scale = new Vector3(1f + flutter, 1f - flutter, 1f);
                    break;
                case PieceKind.LightBall:
                    angle = 6f * Mathf.Sin(now * 3f + phase);
                    break;
            }
        }

        if (_visualPulseUntil > now)
        {
            float remaining = (_visualPulseUntil - now) / VisualPulseDuration;
            float stretch = Mathf.Sin(remaining * Mathf.PI) * _visualPulseStrength;
            scale.x *= 1f + stretch * 0.65f;
            scale.y *= 1f + stretch;
        }
        else
        {
            _visualPulseUntil = 0f;
        }

        _visual.localPosition = offset;
        _visual.localRotation = Quaternion.Euler(0f, 0f, angle);
        _visual.localScale = scale;
    }

    public void RefreshSprite(PieceVisualConfig visualConfig)
    {
        _spriteRenderer.sprite = visualConfig.GetSprite(_piece);
    }

    public void SetSortingOrder(int order)
    {
        _spriteRenderer.sortingOrder = order;
    }

    public void SetSizeInCells(int width, int height)
    {
        transform.localScale = new Vector3(_baseScale.x * width, _baseScale.y * height, _baseScale.z);
    }
    
    public void MoveTo(Vector3 targetPos, float duration, Ease ease = Ease.OutQuad, bool bounceOnLand = false, bool playLandingSound = false)
    {
        _moveTween?.Kill();

        if (!bounceOnLand)
        {
            _moveTween = transform.DOMove(targetPos, duration).SetEase(ease);
            return;
        }

        Sequence seq = DOTween.Sequence();
        seq.Append(transform.DOMove(targetPos, duration).SetEase(ease));
        if (playLandingSound)
            seq.AppendCallback(PlayLandingSound);
        seq.Append(transform.DOPunchPosition(Vector3.up * 0.15f, 0.1f, 1, 0.3f));
        seq.SetTarget(transform);
        _moveTween = seq;
    }

    public void ScaleTo(Vector3 scale, float duration, Ease ease = Ease.OutQuad)
    {
        _scaleTween?.Kill();
        _scaleTween = transform.DOScale(scale, duration).SetEase(ease);
    }
    
    public void MoveToMerge(Vector3 targetPos, float duration)
    {
        MergeVisualDuration = duration;
        MoveTo(targetPos, duration);
    }

    public void BurstAndRelease(System.Action<PieceView> onComplete)
    {
        _moveTween?.Kill();
        _scaleTween?.Kill();
        _breakStartedAt = Time.time;
        _releaseAfterBreak = onComplete;
        SetSortingOrder(SortingOrders.Explosion - 1);
    }

    public void ShrinkAndRelease(float duration, System.Action<PieceView> onComplete, float endScaleFactor = 0f)
    {
        _scaleTween?.Kill();
        _scaleTween = transform.DOScale(transform.localScale * endScaleFactor, duration).OnComplete(() => onComplete(this));
    }
    
    public void RefreshSprite(PieceVisualConfig visualConfig, int healthOverride)
    {
        _spriteRenderer.sprite = visualConfig.GetSprite(_piece, healthOverride);
    }
    
    public void PlayHintPulse()
    {
        if (_hintTween != null)
        {
            return;
        }
        _preHintScale = transform.localScale;
        _hintTween = transform.DOScale(_preHintScale * 1.15f, 0.4f)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);
    }

    public void StopHintPulse()
    {
        if (_hintTween == null)
        {
            return;
        }
        _hintTween.Kill();
        _hintTween = null;
        transform.localScale = _preHintScale;
    }
    
    public void KillTweens()
    {
        _moveTween?.Kill();  _moveTween = null;
        _scaleTween?.Kill(); _scaleTween = null;
        _hintTween?.Kill();  _hintTween = null;
        _frameTween?.Kill(); _frameTween = null;
        transform.DOKill();
        _idleSpecial = null;
        MergeVisualDuration = 0f;
        _releaseAfterBreak = null;
        _spriteRenderer.color = _baseColor;
        _visualPulseUntil = 0f;
        _visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        _visual.localScale = Vector3.one;
    }
    
    public void PlayFramesTo(Sprite[] frames, int targetFrame, float fps, float catchUpSpeed, System.Action onComplete)
    {
        bool wasPlaying = _frameTween != null && _frameTween.IsActive();
        _frameTween?.Kill();

        int from = _frameIndex;
        int count = Mathf.Abs(targetFrame - from);
        if (count == 0)
        {
            _frameTween = null;
            onComplete?.Invoke();
            return;
        }

        float speed = wasPlaying ? catchUpSpeed : 1f;
        float duration = count / (fps * speed);
        float f = from;

        _frameTween = DOTween.To(() => f, v => { f = v; SetFrame(frames, (int)v); }, targetFrame, duration)
            .SetEase(Ease.Linear)
            .OnComplete(() =>
            {
                SetFrame(frames, targetFrame);
                _frameTween = null;
                onComplete?.Invoke();
            });
    }

    private void SetFrame(Sprite[] frames, int index)
    {
        _frameIndex = Mathf.Clamp(index, 0, frames.Length - 1);
        _spriteRenderer.sprite = frames[_frameIndex];
    }
}
