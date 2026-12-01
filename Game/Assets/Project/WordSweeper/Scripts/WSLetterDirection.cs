using DG.Tweening;
using UnityEngine;

/// <summary>
/// 文字の方向へ向ける矢印
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class WSLetterDirection : MonoBehaviour
{
    [SerializeField] private SpriteRenderer arrowRenderer;
    [SerializeField, Range(0.1f, 1f)] private float sizeRatio = 0.65f;
    [SerializeField, Range(0, 1f)] private float slideDistance = 0.3f;
    [SerializeField, Min(0.01f)] private float slideDuration = 0.45f;
    [SerializeField, Min(0)] private float pauseDuration = 0.15f;
    [SerializeField, Range(0f, 1f)]
    [Tooltip("文字の縦横の大きい方に対する、矢印を表示しない半径の割合。0なら中心と重なる場合だけ非表示。")]
    private float hideDistanceRatio = 0.35f;
    private Sequence slideSequence;
    private Vector3 origin;

    private void Awake()
    {
        if(arrowRenderer == null)
        {
            arrowRenderer = GetComponent<SpriteRenderer>();
        }
    }

    // 矢印を表示、文字の方向へ向ける
    public void Show(WSTile tile, Bounds letterBounds)
    {
        StopSlide();
        Vector3 direction = letterBounds.center - tile.transform.position;
        direction.z = 0f;
        // 小さな位置差で向きが変わりやすい文字の近くでは、方向案内を出さない。
        float letterSize = Mathf.Max(Mathf.Abs(letterBounds.size.x), Mathf.Abs(letterBounds.size.y));
        float hideDistance = letterSize * Mathf.Max(0f, hideDistanceRatio);
        if(direction.sqrMagnitude <= Mathf.Max(0.0001f, hideDistance * hideDistance) || arrowRenderer == null || arrowRenderer.sprite == null)
        {
            Hide();
            return;
        }

        // 初手マスの座標に配置
        transform.SetParent(tile.transform.parent, false);
        transform.position = tile.transform.position;
        origin = transform.localPosition;
        float angle = Vector2.SignedAngle(Vector2.up, direction);
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // セルのサイズに縮小
        Vector3 cellSize = Vector3.Scale(tile.CoverSprite.bounds.size, tile.transform.lossyScale);
        float cellWidth = Mathf.Min(Mathf.Abs(cellSize.x), Mathf.Abs(cellSize.y));
        float spriteSize = Mathf.Max(arrowRenderer.sprite.bounds.size.x, arrowRenderer.sprite.bounds.size.y);
        float worldScale = cellWidth * sizeRatio / Mathf.Max(0.001f, spriteSize);
        Vector3 parentScale = transform.parent.lossyScale;
        transform.localScale = new Vector3(worldScale / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)), worldScale / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)), 1);
        arrowRenderer.sortingLayerName = tile.CoverSortingLayer;
        arrowRenderer.sortingOrder = tile.CoverSortingOrder + 3;
        arrowRenderer.enabled = true;
        gameObject.SetActive(true);

        // スライドアニメ
        Vector3 offset = transform.parent.InverseTransformVector(direction.normalized * cellWidth * slideDistance);
        slideSequence = DOTween.Sequence().SetUpdate(true);
        slideSequence.Append(transform.DOLocalMove(origin + offset, slideDuration).SetEase(Ease.OutSine));
        slideSequence.AppendInterval(pauseDuration);
        slideSequence.Append(transform.DOLocalMove(origin, slideDuration).SetEase(Ease.InOutSine));
        slideSequence.AppendInterval(pauseDuration);
        slideSequence.SetLoops(-1);
    }

    // 説明表示中は位置やループを破棄せず、描画とアニメーションだけ停止する。
    public void SetVisible(bool visible)
    {
        if(arrowRenderer == null || arrowRenderer.enabled == visible) return;

        arrowRenderer.enabled = visible;
        if(visible)
        {
            slideSequence?.Play();
        }
        else
        {
            slideSequence?.Pause();
        }
    }

    // 非表示
    public void Hide()
    {
        StopSlide();
        gameObject.SetActive(false);
    }

    // スライドを停止
    private void StopSlide()
    {
        slideSequence?.Kill();
        slideSequence = null;
        transform.localPosition = origin;
    }

    private void OnDisable()
    {
        StopSlide();
    }

    private void OnDestroy()
    {
        StopSlide();
    }
}
