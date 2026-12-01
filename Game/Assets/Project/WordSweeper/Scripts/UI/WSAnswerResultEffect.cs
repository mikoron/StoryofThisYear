using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 結果帯の入場、文字表示、保持、退場を制御
/// </summary>
public sealed class WSAnswerResultEffect : MonoBehaviour
{
    [SerializeField] private RectTransform band;
    [SerializeField] private RectTransform content;
    [SerializeField] private CanvasGroup contentGroup;
    [SerializeField] private TMP_Text judgementText;
    [SerializeField] private TMP_Text answerText;
    [SerializeField] private TMP_Text readingText;

    private float slideStartDuration = 0.25f;
    private float slideEndDuration = 0.3f;
    private float textDuration = 0.2f;
    private float holdDuration = 1f;

    private Sequence sequence;
    private float judgementFontSize;

    /// <summary>
    /// 演出を再生
    /// </summary>
    public void Play(bool correct, string answer, Action prepareNext, Action complete, string readings = "", int consecutivePerfectAnswers = 0)
    {
        Cancel();
        gameObject.SetActive(true);

        KeyStringWsName judgementKey = KeyStringWsName.KEY_WS_ANSWER_FAILURE;
        AudioID audioID = AudioID.SE_WS_RESULT_CLEAR;       // クリアSE
        if(correct)
        {
            judgementKey = consecutivePerfectAnswers >= 2
                ? KeyStringWsName.KEY_WS_ANSWER_COMBO
                : KeyStringWsName.KEY_WS_ANSWER_CORRECT;

        }
        else
        {
            audioID = AudioID.SE_WS_RESULT_GAMEOVER;        // ゲームオーバー
        }
        SoundManager.Instance.PlaySound(audioID);

        if(judgementFontSize <= 0)
        {
            judgementFontSize = judgementText.fontSize;
        }

        judgementText.enableAutoSizing = true;
        judgementText.fontSizeMin = Mathf.Min(18, judgementFontSize);
        judgementText.fontSizeMax = judgementFontSize;
        WSLocalizedText.Set(judgementText, judgementKey, consecutivePerfectAnswers);
        judgementText.color = correct ? new Color(1, 0.25f, 0.25f) : new Color(0.3f, 0.6f, 1);
        
        answerText.SetText(answer);
        if(readingText != null)
        {
            readingText.gameObject.SetActive(!string.IsNullOrWhiteSpace(readings));
            readingText.SetText(readings);
            readingText.enableAutoSizing = true;
            readingText.fontSizeMin = 18;
            readingText.fontSizeMax = 34;
        }

        // 画面外を取得
        float outside = ((RectTransform)band.parent).rect.width + band.rect.width;
        band.anchoredPosition = new Vector2(outside, 0);
        content.anchoredPosition = new Vector2(0, -70);
        contentGroup.alpha = 0;

        // 演出を追加
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.Append(band.DOAnchorPosX(0, slideStartDuration).SetEase(Ease.OutCubic));
        sequence.Append(content.DOAnchorPosY(0, textDuration).SetEase(Ease.OutQuad));
        sequence.Join(contentGroup.DOFade(1, textDuration));
        sequence.AppendInterval(holdDuration);
        sequence.AppendCallback(() => prepareNext?.Invoke());
        sequence.Append(band.DOAnchorPosX(-outside, slideEndDuration).SetEase(Ease.InCubic));

        // 再生完了
        sequence.OnComplete(() =>
        {
            sequence = null;
            gameObject.SetActive(false);
            complete?.Invoke();
        });
    }

    // キャンセル
    public void Cancel()
    {
        sequence?.Kill(); 
        sequence = null;
        gameObject.SetActive(false);
    }

    private void OnDestroy() 
    {
        sequence?.Kill();
        sequence = null;
    }
}

