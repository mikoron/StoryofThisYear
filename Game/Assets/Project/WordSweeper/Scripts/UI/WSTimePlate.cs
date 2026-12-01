using TMPro;
using UnityEngine;
using DG.Tweening;

/// <summary>残り時間を表示し、終盤は色と秒ごとの拡縮で知らせる。</summary>
public sealed class WSTimePlate : MonoBehaviour
{
    [SerializeField] private WSGameController gameController;
    [SerializeField] private TMP_Text remainingTimeText;
    [Header("残り時間の警告")]
    [SerializeField, Min(1)] private int warningSeconds = 30;
    [SerializeField] private Color warningColor = new Color(0.85f, 0.22f, 0.18f, 1);
    [SerializeField, Min(1)] private int countdownSeconds = 5;
    [SerializeField, Min(1)] private float pulseScale = 1.18f;
    [SerializeField, Min(0.01f)] private float pulseDuration = 0.28f;
    [SerializeField] private AudioID countdownSound = AudioID.SE_WS_TIME_TICK;
    private int displayedSeconds = -1;
    private bool displayedUnlimited;
    private Vector3 restScale;
    private Color restColor;
    private Tween pulseTween;

    private void Awake()
    {
        if(remainingTimeText == null) return;

        restScale = remainingTimeText.transform.localScale;
        restColor = remainingTimeText.color;
    }

    private void OnEnable()
    {
        displayedSeconds = -1;
        displayedUnlimited = false;
        if(gameController == null) return;

        gameController.QuestionStarted += OnQuestionStarted;
        gameController.GameFinished += OnGameFinished;
    }

    private void OnDisable()
    {
        if(gameController != null)
        {
            gameController.QuestionStarted -= OnQuestionStarted;
            gameController.GameFinished -= OnGameFinished;
        }

        ResetPulse();
        if(remainingTimeText != null)
        {
            remainingTimeText.color = restColor;
        }
    }

    private void OnQuestionStarted(WSGameSession session)
    {
        // 問ごとにはリセットしない。開始・リトライ時だけ表示を初期化する。
        if(session.CompletedQuestions != 0) return;

        ResetPulse();
        displayedSeconds = -1;
        displayedUnlimited = false;
    }

    private void OnGameFinished(WSGameSession session)
    {
        ResetPulse();
    }

    private void LateUpdate()
    {
        if(gameController == null || remainingTimeText == null) return;

        var session = gameController.Session;
        if(!session.HasTimeLimit)
        {
            if(!displayedUnlimited)
            {
                ResetPulse();
                remainingTimeText.SetText("∞");
                remainingTimeText.color = restColor;
                displayedUnlimited = true;
                displayedSeconds = -1;
            }

            return;
        }

        bool timing = session.State == WSGameState.Playing && !gameController.AwaitingFirstOperation &&
            !gameController.IsResultAnimating && !gameController.IsBoardAnimating;
        if(!timing && pulseTween != null)
        {
            ResetPulse();
        }

        displayedUnlimited = false;
        int seconds = Mathf.Max(0, Mathf.CeilToInt(session.RemainingTime));
        if(seconds == displayedSeconds) return;

        bool advanced = displayedSeconds >= 0 && seconds < displayedSeconds;
        displayedSeconds = seconds;
        remainingTimeText.SetText("{0}:{1:00}", (float)(seconds / 60), (float)(seconds % 60));
        Color color = restColor;
        if(seconds <= warningSeconds)
        {
            color = warningColor;
        }

        remainingTimeText.color = color;
        if(!advanced || !timing || seconds <= 0 || seconds > countdownSeconds) return;

        // 秒を飛ばした場合も現在の秒だけ通知し、SEをまとめて連続再生しない。
        PlayCountdown();
    }

    private void PlayCountdown()
    {
        ResetPulse();
        var sequence = DOTween.Sequence().SetUpdate(true);
        pulseTween = sequence;
        Transform target = remainingTimeText.transform;
        sequence.Append(target.DOScale(restScale * pulseScale, pulseDuration * 0.3f).SetEase(Ease.OutQuad));
        sequence.Append(target.DOScale(restScale, pulseDuration * 0.7f).SetEase(Ease.OutBack));
        sequence.OnComplete(() =>
        {
            pulseTween = null;
            target.localScale = restScale;
        });

        var soundManager = SoundManager.Instance;
        if(soundManager != null && soundManager.HasAudioClip(countdownSound))
        {
            soundManager.PlaySound(countdownSound);
        }
    }

    private void ResetPulse()
    {
        pulseTween?.Kill();
        pulseTween = null;
        if(remainingTimeText != null)
        {
            remainingTimeText.transform.localScale = restScale;
        }
    }
}
