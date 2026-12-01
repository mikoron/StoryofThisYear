using TMPro;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// 体力表示
/// </summary>
public sealed class WSHPPlate : MonoBehaviour
{
    [SerializeField] private WSGameController gameController;
    [SerializeField] private TMP_Text text;
    [Header("ライフ減少時の演出")]
    [SerializeField, Min(1)] private float damageScale = 1.2f;
    [SerializeField, Min(0.01f)] private float damageDuration = 0.42f;
    [SerializeField, Range(0, 1)] private float blinkAlpha = 0.3f;
    private CanvasGroup group;
    private Vector3 restScale;
    private float restAlpha;
    private Tween damageTween;
    private int previousLives = -1;

    private void Awake()
    {
        restScale = transform.localScale;
        group = GetComponent<CanvasGroup>();
        if(group == null)
        {
            group = gameObject.AddComponent<CanvasGroup>();
        }

        restAlpha = group.alpha;
    }

    private void OnEnable()
    {
        if(gameController == null || text == null)
        {
            return;
        }

        previousLives = -1;
        gameController.QuestionStarted += HandleQuestionStarted;
        gameController.QuestionResolved += HandleQuestionResolved;
        gameController.GameFinished += UpdateText;
        UpdateText(gameController.Session);
    }

    private void OnDisable()
    {
        if(gameController != null)
        {
            gameController.QuestionStarted -= HandleQuestionStarted;
            gameController.QuestionResolved -= HandleQuestionResolved;
            gameController.GameFinished -= UpdateText;
        }

        ResetDamageAnimation();
        previousLives = -1;
    }

    private void HandleQuestionStarted(WSGameSession session)
    {
        ResetDamageAnimation();
        previousLives = -1;
        UpdateText(session);
    }

    // ライフが減った直後に更新し、地雷の結果演出中にも反映する。
    private void HandleQuestionResolved(bool correct)
    {
        UpdateText(gameController.Session);
    }

    // テキストの更新
    private void UpdateText(WSGameSession session)
    {
        text.SetText("×{0}", session.Lives);
        bool lostLife = previousLives >= 0 && session.Lives < previousLives;
        bool gainedLife = previousLives >= 0 && session.Lives > previousLives;
        previousLives = session.Lives;
        if(lostLife)
        {
            PlayDamageAnimation();
        }
        else if(gainedLife)
        {
            ResetDamageAnimation();
        }
    }

    // アイコンと数字の共通親を動かし、同じタイミングで2回点滅させる。
    private void PlayDamageAnimation()
    {
        ResetDamageAnimation();
        var sequence = DOTween.Sequence().SetUpdate(true);
        damageTween = sequence;
        sequence.Append(transform.DOScale(restScale * damageScale, damageDuration * 0.2f).SetEase(Ease.OutQuad));
        sequence.Append(transform.DOScale(restScale, damageDuration * 0.8f).SetEase(Ease.OutElastic));
        sequence.Insert(damageDuration * 0.24f, group.DOFade(restAlpha * blinkAlpha, damageDuration * 0.06f));
        sequence.Insert(damageDuration * 0.40f, group.DOFade(restAlpha, damageDuration * 0.06f));
        sequence.Insert(damageDuration * 0.55f, group.DOFade(restAlpha * blinkAlpha, damageDuration * 0.06f));
        sequence.Insert(damageDuration * 0.72f, group.DOFade(restAlpha, damageDuration * 0.06f));
        sequence.OnComplete(() =>
        {
            damageTween = null;
            transform.localScale = restScale;
            group.alpha = restAlpha;
        });
    }

    private void ResetDamageAnimation()
    {
        damageTween?.Kill();
        damageTween = null;
        transform.localScale = restScale;
        if(group != null)
        {
            group.alpha = restAlpha;
        }
    }
}
