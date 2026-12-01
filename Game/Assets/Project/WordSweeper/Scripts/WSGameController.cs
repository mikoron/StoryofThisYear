using System;
using UnityEngine;
using NaughtyAttributes;

/// <summary>
/// ゲームループ全体の管理機能
/// </summary>
public sealed partial class WSGameController : MonoBehaviour
{
    [SerializeField] private WSAnswerResultEffect resultEffect;
    [SerializeField] private WSDamageEffect damageEffect;
    [SerializeField] private WSLetterQuestion letterQuestion;
    public WSGameSession Session { get; } = new WSGameSession();
    [SerializeField] private WSPlaySettings playSettings;
    private WSGameSettingsManager settingsManager;
    private WSPlayOptions activeOptions;
    [SerializeField] private WSTutorialController tutorialController;
    [SerializeField] private WSPauseController pauseController;
    public WSTutorialController Tutorial => tutorialController;
    public bool IsTutorial
    {
        get
        {
            return Tutorial != null && Tutorial.IsActive;
        }
    }
    public bool IsInputBlocked
    {
        get
        {
            if(pauseController != null && pauseController.IsPaused)
            {
                return true;
            }

            return Tutorial != null && Tutorial.BlocksInput;
        }
    }

    public WSPlaySettings PlaySettings => settingsManager != null ? settingsManager.Defaults : playSettings;
    public int QuestionLevel => letterQuestion != null ? letterQuestion.GetQuestionLevel(Session.CompletedQuestions) : 1;
    private WSPlayOptions Options => activeOptions ?? settingsManager.SelectedOptions;
    public WSPlayOptions GetPlayOptions()
    {
        if(settingsManager == null)
        {
            settingsManager = WSGameSettingsManager.GetOrCreate(playSettings);
        }

        return Options.Copy();
    }

    // QuestionStartedの購読順に依存せず、これから表示する問題を参照する。
    public WSQuestionData GetQuestionData()
    {
        if(letterQuestion == null) return null;

        return letterQuestion.GetQuestionData(Session.CompletedQuestions);
    }

    private int ConfiguredAnswerLimit => Options.AnswerLimit;
    private int ConfiguredQuestionCount => Options.MaximumQuestions;
    private int ConfiguredLives => Options.Lives;
    private float ConfiguredTimeLimit => Options.TimeLimitSeconds;

    private void Awake()
    {
        // チュートリアルUI側へ移動しても、設定済みの参照を使用する。
        if(tutorialController == null)
        {
            tutorialController = GetComponent<WSTutorialController>();
        }

        // タイトルを経由しない場合だけ、SOの初期値から新しく管理を始める。
        settingsManager = WSGameSettingsManager.GetOrCreate(playSettings);
    }

    public event Action<WSGameSession> QuestionStarted;
    public event Action<WSGameSession> GameFinished;
    public event Action<bool> QuestionResolved;
    public bool IsResultAnimating { get; private set; }
    public bool IsBoardAnimating { get; private set; }
    public bool CanInteractWithBoard => Session.State == WSGameState.Playing && !IsResultAnimating && !IsBoardAnimating && !IsInputBlocked;

    // 開放演出の開始・完了をWSTileGridから通知する。
    public void SetBoardAnimating(bool animating) => IsBoardAnimating = animating;
    // 開始演出の操作ロックと、背後の文字の表示をまとめて切り替える。
    public void SetBoardEntering(bool entering)
    {
        IsBoardAnimating = entering;
        if(letterQuestion != null)
        {
            letterQuestion.SetLetterVisible(!entering);
        }
    }

    public bool AwaitingFirstOperation { get; private set; }

    private System.Collections.IEnumerator Start()
    {
        // UI・文字表示側のStart初期化後に開始する。
        yield return null;
        if(Session.State == WSGameState.Title)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // GUIを表示する場合だけ、デバッグの開始ボタンを待つ。
            if(showDebugGUI && !IsTutorial) yield break;

#endif
            StartGame();
        }
    }

    private void OnEnable()
    {
        QuestionResolved += OnQuestionResolved;
    }

    private void OnDisable()
    {
        if(damageEffect != null)
        {
            damageEffect.Cancel();
        }

        if(letterQuestion != null)
        {
            if(letterQuestion.TileGrid != null)
            {
                letterQuestion.TileGrid.CancelAnswerReveal();
            }

            letterQuestion.CancelAnswerFeedback();
        }

        QuestionResolved -= OnQuestionResolved;
    }

    private bool answerLimitFailure;
    private void OnQuestionResolved(bool correct)
    {
        if(!answerLimitFailure)
        {
            Play(correct ? AudioID.SE_WS_CORRECT : AudioID.SE_WS_MINE);
        }
    }

    // サウンドを再生
    private void Play(AudioID id)
    {
        var manager = SoundManager.Instance;
        if(!isActiveAndEnabled || manager == null || !manager.HasAudioClip(id)) return;

        manager.PlaySound(id);
    }

    // ゲーム開始
    public void StartGame()
    {
        if(damageEffect != null)
        {
            damageEffect.Cancel();
        }

        if(letterQuestion != null)
        {
            letterQuestion.CancelAnswerFeedback();
        }

        if(resultEffect != null)
        {
            resultEffect.Cancel();
        }

        IsResultAnimating = false;
        IsBoardAnimating = false;

        // 初回開始時に確定。以降のリトライでは同じコピーを使用する。
        if(activeOptions == null)
        {
            activeOptions = settingsManager.CreateGameOptions();
            if(IsTutorial)
            {
                activeOptions = Tutorial.CreateOptions(activeOptions);
            }
        }

        if(letterQuestion != null && !letterQuestion.TryPrepareQuestions(PlaySettings, activeOptions))
        {
            AwaitingFirstOperation = false;
            activeOptions = null;
            Session.ReturnToTitle();
            return;
        }

        Session.StartGame(ConfiguredTimeLimit, ConfiguredAnswerLimit, ConfiguredQuestionCount, ConfiguredLives);
        AwaitingFirstOperation = true;
        StartQuestion();
    }

    private void StartQuestion()
    {
        QuestionStarted?.Invoke(Session);
        if(letterQuestion != null)
        {
            letterQuestion.ApplyLetterLayout();
        }
    }

    public void BeginTiming()
    {
        if(AwaitingFirstOperation && Session.State == WSGameState.Playing && !IsResultAnimating && !IsInputBlocked)
        {
            AwaitingFirstOperation = false;
            if(letterQuestion != null)
            {
                letterQuestion.ClearStartPrompt();
            }
        }
    }

    // 問題の正解・不正解を通知
    [Button("正解")]
    public void OnCorrectAnswer() => Resolve(true);
    // 地雷を踏んだことを通知
    public void OnMineHit() => Resolve(false);
    public void OnAnswerLimitReached() => Resolve(false, false);
    private void Resolve(bool correct, bool hitMine = true)
    {
        // ゲームが進行中でない場合は無視
        if(IsResultAnimating || IsBoardAnimating || IsInputBlocked || Session.State != WSGameState.Playing) return;

        BeginTiming();
        string answer = letterQuestion != null ? letterQuestion.CurrentAnswer : "";
        Session.ResolveQuestion(correct, hitMine, IsTutorial && Tutorial.IsFreePractice);
        IsResultAnimating = true;
        answerLimitFailure = !correct && !hitMine;
        QuestionResolved?.Invoke(correct);
        void PlayResultBand()
        {
            if(resultEffect != null)
            {
                resultEffect.Play(correct, answer, PrepareNextQuestion, FinishResultEffect, letterQuestion != null ? letterQuestion.CurrentReadings : "", Session.ConsecutivePerfectAnswers);
            }
            else
            {
                PrepareNextQuestion();
                FinishResultEffect();
            }
        }

        if(correct)
        {
            void PlayCorrectFeedback()
            {
                if(letterQuestion != null)
                {
                    letterQuestion.PlayCorrectFeedback(PlayResultBand);
                }
                else
                {
                    PlayResultBand();
                }
            }

            if(letterQuestion != null && letterQuestion.TileGrid != null)
            {
                letterQuestion.TileGrid.RevealAnswer(true, PlayCorrectFeedback);
            }
            else
            {
                PlayCorrectFeedback();
            }
        }
        else
        {
            // 失敗時も数字・旗・地雷を残さず、答えを一斉に見せる。
            if(letterQuestion != null && letterQuestion.TileGrid != null)
            {
                letterQuestion.TileGrid.RevealAnswer(false);
            }

            // 解答回数切れでは入力欄の揺れと被ダメージを同時に再生する。
            // 両方が終わってから帯へ進み、Inspectorで長さを変えても重ならない。
            bool playWrongFeedback = answerLimitFailure && letterQuestion != null;
            int pendingEffects = playWrongFeedback ? 2 : 1;

            void OnDamageEffectComplete()
            {
                pendingEffects--;
                if(pendingEffects > 0) return;

                PlayResultBand();
            }

            if(playWrongFeedback)
            {
                letterQuestion.PlayWrongFeedback(OnDamageEffectComplete);
            }

            if(damageEffect != null)
            {
                damageEffect.Play(OnDamageEffectComplete);
            }
            else
            {
                OnDamageEffectComplete();
            }
        }
    }

    // 次の問題へ
    private void PrepareNextQuestion()
    {
        // 時計・入力は停止したまま、退場開始時に次問の表示を準備。
        if(Session.State == WSGameState.QuestionResult)
        {
            if(IsTutorial && Tutorial.IsFreePractice)
            {
                Session.RestoreLivesForRetry();
            }

            StartQuestion();
        }
    }

    // 終了演出
    private void FinishResultEffect()
    {
        IsResultAnimating = false;
        if(Session.State == WSGameState.QuestionResult)
        {
            Session.NextQuestion(); // 次の問題へ
        }
        else if(Session.State == WSGameState.Result)
        {
            GameFinished?.Invoke(Session); // リザルト
        }
    }

    private void Update()
    {
        if(IsResultAnimating || IsBoardAnimating || IsInputBlocked || AwaitingFirstOperation || Session.State != WSGameState.Playing) return;

        Session.Tick(Time.deltaTime);
        // タイムオーバー
        if(Session.State == WSGameState.Result)
        {
            if(letterQuestion != null)
            {
                letterQuestion.CancelAnswerFeedback();
            }

            GameFinished?.Invoke(Session);
        }
    }
}
