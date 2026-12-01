using TMPro;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// 地雷数から配置済みの旗を引いた残数を表示する。
/// </summary>
public sealed class WSBombPlate : MonoBehaviour
{
    [SerializeField] private WSTileGrid tileGrid;
    [SerializeField] private TMP_Text text;
    [Header("旗操作時の拡縮")]
    [SerializeField, Min(1)] private float pulseScale = 1.14f;
    [SerializeField, Min(0.01f)] private float pulseDuration = 0.24f;
    private Vector3 restScale;
    private Tween pulseTween;

    private void Awake()
    {
        restScale = transform.localScale;
    }

    private void OnEnable()
    {
        if(tileGrid == null || text == null)
        {
            return;
        }

        tileGrid.FlagCountChanged += UpdateText;
        tileGrid.ActionPerformed += OnBoardAction;
        SetText();
    }

    private void OnDisable()
    {
        if(tileGrid != null)
        {
            tileGrid.FlagCountChanged -= UpdateText;
            tileGrid.ActionPerformed -= OnBoardAction;
        }

        ResetPulse();
    }

    public void SetText()
    {
        if(tileGrid != null && text != null)
        {
            UpdateText(tileGrid.FlagCount, tileGrid.MineCount);
        }
    }

    // テキストの更新
    private void UpdateText(int flags, int mines)
    {
        text.SetText("×{0}", Mathf.Max(0, mines - flags));
    }

    // 問の初期化では動かさず、旗を置けた・外せたときだけ弾ませる。
    private void OnBoardAction(WSBoardAction action)
    {
        if(action != WSBoardAction.FlagPlaced && action != WSBoardAction.FlagRemoved) return;

        ResetPulse();
        var sequence = DOTween.Sequence().SetUpdate(true);
        pulseTween = sequence;
        sequence.Append(transform.DOScale(restScale * pulseScale, pulseDuration * 0.3f).SetEase(Ease.OutQuad));
        sequence.Append(transform.DOScale(restScale, pulseDuration * 0.7f).SetEase(Ease.OutBack));
        sequence.OnComplete(() =>
        {
            pulseTween = null;
            transform.localScale = restScale;
        });
    }

    private void ResetPulse()
    {
        pulseTween?.Kill();
        pulseTween = null;
        transform.localScale = restScale;
    }
}
