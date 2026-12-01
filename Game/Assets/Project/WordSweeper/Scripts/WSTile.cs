using UnityEngine;
using DG.Tweening;

/// <summary>
/// タイル情報
/// </summary>
public sealed class WSTile : MonoBehaviour
{
    [SerializeField] private SpriteRenderer coverRenderer;
    [SerializeField] private SpriteRenderer backgroundRenderer;
    [SerializeField, Tooltip("不透明で背景と同じ大きさのカバーを使用する場合に有効。")]
    private bool hideBackgroundWhileCovered = true;
    [SerializeField] private SpriteRenderer markerRenderer;
    [SerializeField] private Sprite[] numberSprites;
    [SerializeField] private Sprite mineMarkerSprite;
    [SerializeField] private SpriteRenderer flagRenderer;
    [Header("旗の配置・解除演出")]
    [SerializeField, Min(0)] private float flagLiftRatio = 0.38f;
    [SerializeField, Min(0.01f)] private float flagDropDuration = 0.22f;
    [SerializeField, Min(0.01f)] private float flagRemoveDuration = 0.18f;
    private Tween flagTween;
    private Vector3 flagRestPosition;
    private Vector3 flagRestScale;
    private Color flagRestColor;
    private bool flagPoseCached;
    private bool flagVisible;
    [Header("ホバー演出")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = new Color(1f, 0.94f, 0.76f);
    [SerializeField] private Color mineColor = new Color(1f, 0.4f, 0.4f);
    [SerializeField, Min(0)] private float hoverDuration = 0.12f;
    [SerializeField] private Ease hoverEase = Ease.OutQuad;
    private Tween pressTween;
    private bool isFlagged;
    private Tween colorTween;
    private bool isOpening;
    private bool isAnswerRevealing;
    private Vector3 answerCoverScale;
    public bool IsCoverVisible => coverRenderer != null && coverRenderer.enabled;
    private Vector3 placedScale = Vector3.one;
    private bool isMineHit;
    private bool isOpen; // 開いているか
    private bool isHovered; // 選択中か
    public bool CanPress => !isOpen && !isFlagged && !isOpening && isActiveAndEnabled;

    // 押し込みで見た目が縮んでも、元のマスの範囲でリリースを判定する。
    public bool ContainsPoint(Ray ray)
    {
        var plane = new Plane(transform.forward, transform.position);
        if(!plane.Raycast(ray, out float distance)) return false;

        Vector3 local = transform.parent.InverseTransformPoint(ray.GetPoint(distance)) - transform.localPosition;
        Vector3 extents = coverRenderer.sprite.bounds.extents;
        return Mathf.Abs(local.x) <= extents.x * placedScale.x && Mathf.Abs(local.y) <= extents.y * placedScale.y;
    }

    public Sprite CoverSprite => coverRenderer.sprite;
    public Color CoverColor => normalColor;
    public int CoverSortingOrder => coverRenderer.sortingOrder;
    public string CoverSortingLayer => coverRenderer.sortingLayerName;
    public Vector3 RestScale => placedScale;

    // 押している間だけへこませ、離す・キャンセル時に元へ戻す。
    public void SetPressed(bool pressed)
    {
        pressTween?.Kill();
        pressTween = null;
        if(isOpening) return;

        Vector3 target = placedScale;
        if(pressed && CanPress)
        {
            target.x *= 0.9f;
            target.y *= 0.9f;
        }

        if(!isActiveAndEnabled)
        {
            transform.localScale = target;
            return;
        }

        pressTween = transform.DOScale(target, 0.06f).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    public Vector2Int Coordinates { get; private set; }
    public bool HasValidSprite => coverRenderer != null && coverRenderer.sprite != null;

    private void Reset()
    {
        coverRenderer = GetComponent<SpriteRenderer>();
    }

    private void Awake()
    {
        if(coverRenderer == null)
        {
            coverRenderer = GetComponent<SpriteRenderer>();
        }

        CacheFlagPose();
    }

    private void CacheFlagPose()
    {
        if(flagPoseCached || flagRenderer == null) return;

        flagRestPosition = flagRenderer.transform.localPosition;
        flagRestScale = flagRenderer.transform.localScale;
        flagRestColor = flagRenderer.color;
        flagPoseCached = true;
    }

    private void ResetFlagPose()
    {
        flagTween?.Kill();
        flagTween = null;
        if(flagRenderer == null) return;

        CacheFlagPose();
        flagRenderer.transform.localPosition = flagRestPosition;
        flagRenderer.transform.localScale = flagRestScale;
        flagRenderer.color = flagRestColor;
    }

    private void HideFlagImmediately()
    {
        ResetFlagPose();
        flagVisible = false;
        if(flagRenderer != null)
        {
            flagRenderer.enabled = false;
        }
    }

    // 盤面上の状態は即時に変更し、旗だけを動かす。連打では前の演出を中断する。
    private void ShowFlag(bool visible)
    {
        if(flagRenderer == null || flagVisible == visible) return;

        ResetFlagPose();
        flagVisible = visible;
        if(!Application.isPlaying || !isActiveAndEnabled)
        {
            flagRenderer.enabled = visible;
            return;
        }

        float lift = coverRenderer.sprite.bounds.size.y * flagLiftRatio;
        Transform flag = flagRenderer.transform;
        flagRenderer.enabled = true;
        var sequence = DOTween.Sequence().SetUpdate(true);
        flagTween = sequence;
        if(visible)
        {
            flag.localPosition = flagRestPosition + Vector3.up * lift;
            sequence.Append(flag.DOLocalMoveY(flagRestPosition.y, flagDropDuration).SetEase(Ease.InQuad));
            Vector3 squash = new Vector3(flagRestScale.x * 1.07f, flagRestScale.y * 0.86f, flagRestScale.z);
            float squashY = flagRestPosition.y;
            if(flagRenderer.sprite != null)
            {
                squashY += flagRenderer.sprite.bounds.size.y * (squash.y - flagRestScale.y) * 0.5f;
            }

            sequence.Append(flag.DOScale(squash, 0.07f).SetEase(Ease.OutQuad));
            sequence.Join(flag.DOLocalMoveY(squashY, 0.07f).SetEase(Ease.OutQuad));
            sequence.Append(flag.DOScale(flagRestScale, 0.12f).SetEase(Ease.OutBack));
            sequence.Join(flag.DOLocalMoveY(flagRestPosition.y, 0.12f).SetEase(Ease.OutBack));
        }
        else
        {
            // 縮小・回転せず真上へ抜き、後半だけフェードアウトする。
            sequence.Append(flag.DOLocalMoveY(flagRestPosition.y + lift, flagRemoveDuration).SetEase(Ease.OutQuad));
            sequence.Insert(flagRemoveDuration * 0.45f,
                flagRenderer.DOFade(0, flagRemoveDuration * 0.55f).SetEase(Ease.InQuad));
        }

        sequence.OnComplete(() =>
        {
            flagTween = null;
            ResetFlagPose();
            flagRenderer.enabled = flagVisible;
        });
    }

    public void SetActive(bool active)
    {
        gameObject.SetActive(active);
    }

    public void SetCoverVisible(bool visible)
    {
        coverRenderer.enabled = visible;
        if(backgroundRenderer != null)
        {
            backgroundRenderer.enabled = !visible || !hideBackgroundWhileCovered;
        }
    }

    // 表示
    public void Show(WSMineBoard.Cell cell)
    {
        isFlagged = cell.Flag;
        RestoreAnswerCoverScale();
        bool wasOpening = isOpening;
        if(isOpening)
        {
            transform.localScale = placedScale;
        }

        isOpening = false;
        bool stateChanged = wasOpening || isOpen != cell.Open || isMineHit != (cell.Open && cell.Mine);
        isOpen = cell.Open;
        isMineHit = cell.Open && cell.Mine;
        if(isOpen)
        {
            isHovered = false;
        }

        SetCoverVisible(!cell.Open || cell.Mine);
        ShowFlag(cell.Flag && !cell.Open);

        // 色を設定
        if(stateChanged)
        {
            ApplyColor(false);
        }

        // 0・未開放・旗のマスには数字を表示しない。
        Sprite marker = null;
        if(cell.Open && !cell.Flag)
        {
            if(cell.Mine)
            {
                marker = mineMarkerSprite;
            }
            else if(cell.Number > 0 && numberSprites != null && cell.Number <= numberSprites.Length)
            {
                marker = numberSprites[cell.Number - 1];
            }
        }

        SetMarker(marker);
        // マークの色を設定
        Color markerColor = new Color(0.65f, 0.1f, 0.1f);
        if(cell.Flag)
        {
            markerColor = new Color(0.8f, 0.15f, 0.1f);
        }
        else if(cell.Number == 1)
        {
            markerColor = new Color(0.1f, 0.2f, 0.8f);
        }
        else if(cell.Number == 2)
        {
            markerColor = new Color(0.1f, 0.45f, 0.15f);
        }

        if(markerRenderer != null && markerRenderer.color != markerColor)
        {
            markerRenderer.color = markerColor;
        }
    }

    // 同じ状態の再設定を避け、演出中はRendererだけ非表示にする。
    private void SetMarker(Sprite sprite)
    {
        if(markerRenderer == null) return;

        if(markerRenderer.sprite != sprite)
        {
            markerRenderer.sprite = sprite;
        }

        bool visible = sprite != null;
        if(markerRenderer.enabled != visible)
        {
            markerRenderer.enabled = visible;
        }
    }

    /// <summary>盤面側の演出ループから呼び出す。数字はカバーが消えてから表示する。</summary>
    public void ShowOpening(WSMineBoard.Cell cell, float progress)
    {
        if(progress >= 1)
        {
            Show(cell);
            return;
        }

        if(!isOpening)
        {
            pressTween?.Kill();
            pressTween = null;
            isOpening = true;
            isOpen = true;
            isMineHit = false;
            isHovered = false;
            colorTween?.Kill();
            colorTween = null;
            coverRenderer.enabled = true;
            HideFlagImmediately();

            SetMarker(null);
        }

        progress = Mathf.Clamp01(progress);
        float scale = 1 - progress * progress;
        transform.localScale = new Vector3(placedScale.x * scale, placedScale.y * scale, placedScale.z);
        coverRenderer.color = Color.Lerp(normalColor, new Color(0.6f, 0.87f, 0.94f, normalColor.a), progress);
    }

    // 答えの全体像を見せるための表示専用演出。盤面の地雷判定は変更しない。
    public void PrepareAnswerReveal()
    {
        // カバーだけを縮める演出では、下の背景を先に表示する。
        if(backgroundRenderer != null)
        {
            backgroundRenderer.enabled = true;
        }

        RestoreAnswerCoverScale();
        pressTween?.Kill();
        pressTween = null;
        colorTween?.Kill();
        colorTween = null;
        isOpening = true;
        isHovered = false;
        transform.localScale = placedScale;
        answerCoverScale = coverRenderer.transform.localScale;
        isAnswerRevealing = true;
        SetMarker(null);
        HideFlagImmediately();
    }

    public void ShowAnswerReveal(float progress)
    {
        if(progress >= 1)
        {
            coverRenderer.enabled = false;
            RestoreAnswerCoverScale();
            return;
        }

        float t = Mathf.Clamp01(progress);
        float scale = 1 - t * t;
        coverRenderer.transform.localScale = new Vector3(
            answerCoverScale.x * scale,
            answerCoverScale.y * scale,
            answerCoverScale.z);
    }

    private void RestoreAnswerCoverScale()
    {
        if(!isAnswerRevealing || coverRenderer == null) return;

        coverRenderer.transform.localScale = answerCoverScale;
        isAnswerRevealing = false;
    }

    // 開始演出。未到達のタイルは縮め、到達後は少し弾ませて配置する。
    public void ShowEntering(float progress)
    {
        isOpening = true;
        float t = Mathf.Clamp01(progress);
        float scale = t >= 1 ? 1 : DOVirtual.EasedValue(0, 1, t, Ease.OutBack);
        transform.localScale = new Vector3(placedScale.x * scale, placedScale.y * scale, placedScale.z);
    }

    // 配置
    public void Place(Vector2Int coordinates, Vector2 position, float size)
    {
        HideFlagImmediately();
        RestoreAnswerCoverScale();
        pressTween?.Kill();
        pressTween = null;
        isFlagged = false;
        isOpening = false;
        isOpen = false;
        isMineHit = false;
        isHovered = false;
        ApplyColor(false);
        // 初期情報を設定
        Coordinates = coordinates;
        name = $"WSTile_{coordinates.x}_{coordinates.y}";
        transform.localPosition = new Vector3(position.x, position.y, 0);
        transform.localRotation = Quaternion.identity;
        // サイズを設定
        Vector2 spriteSize = coverRenderer.sprite.bounds.size;
        placedScale = new Vector3(size / spriteSize.x, size / spriteSize.y, 1);
        transform.localScale = placedScale;
        coverRenderer.sortingOrder = Mathf.Max(1, coverRenderer.sortingOrder);
    }

    // ホバー中か
    public void SetHovered(bool bHover)
    {
        bool next = bHover && !isOpen && isActiveAndEnabled;
        if(isHovered == next) return;

        isHovered = next;
        ApplyColor(true);
    }

    private void ApplyColor(bool animate)
    {
        colorTween?.Kill();
        colorTween = null;
        Color target = isMineHit ? mineColor : isHovered ? hoverColor : normalColor;
        if(!animate || hoverDuration <= 0 || !Application.isPlaying)
        {
            coverRenderer.color = target;
            return;
        }

        colorTween = coverRenderer.DOColor(target, hoverDuration).SetEase(hoverEase).SetUpdate(true);
    }

    private void OnDisable()
    {
        HideFlagImmediately();
        RestoreAnswerCoverScale();
        pressTween?.Kill();
        pressTween = null;
        transform.localScale = placedScale;
        isOpening = false;
        isHovered = false;
        if(coverRenderer != null)
        {
            ApplyColor(false);
        }
    }

    private void OnDestroy()
    {
        flagTween?.Kill();
        colorTween?.Kill();
        pressTween?.Kill();
    }
}
