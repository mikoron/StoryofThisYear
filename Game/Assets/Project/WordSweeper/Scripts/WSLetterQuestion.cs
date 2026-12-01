using System.Collections.Generic;
using System.Text;
using TMPro;
using DG.Tweening;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 出題文字の表示と入力判定
/// </summary>
public sealed class WSLetterQuestion : MonoBehaviour
{
    [SerializeField] private WSGameController gameController;
    [SerializeField] private TMP_Text letterText;
    [SerializeField] private TMP_InputField answerInput;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private bool autoFocusAnswer = true;
    [Header("解答演出")]
    [SerializeField] private Graphic wrongAnswerFrame;
    [SerializeField] private ParticleSystem correctParticles;
    [SerializeField, Min(1)] private int confettiCount = 22;
    private Sequence wrongSequence, correctSequence;
    private Vector2 inputRestPosition;
    private Vector3 letterRestScale;
    private Color frameRestColor;
    private bool feedbackInitialized;
    private bool showingFlagLimit;
    private void InitializeFeedback()
    {
        if(feedbackInitialized) return;

        feedbackInitialized = true;
        inputRestPosition = answerInput.GetComponent<RectTransform>().anchoredPosition;
        letterRestScale = letterText.transform.localScale;
        if(wrongAnswerFrame != null)
        {
            frameRestColor = wrongAnswerFrame.color;
        }
    }

    private void CancelWrongFeedback()
    {
        wrongSequence?.Kill();
        wrongSequence = null;
        if(!feedbackInitialized) return;

        if(answerInput != null)
        {
            answerInput.GetComponent<RectTransform>().anchoredPosition = inputRestPosition;
        }

        if(wrongAnswerFrame != null)
        {
            wrongAnswerFrame.color = frameRestColor;
        }
    }

    public void CancelAnswerFeedback()
    {
        CancelWrongFeedback();
        correctSequence?.Kill();
        correctSequence = null;
        if(feedbackInitialized && letterText != null)
        {
            letterText.transform.localScale = letterRestScale;
        }

        if(correctParticles != null)
        {
            correctParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    public void PlayWrongFeedback(System.Action complete = null)
    {
        InitializeFeedback();
        CancelWrongFeedback();
        var rect = answerInput.GetComponent<RectTransform>();
        wrongSequence = DOTween.Sequence().SetUpdate(true);
        wrongSequence.Append(rect.DOShakeAnchorPos(0.3f, new Vector2(9, 0), 12, 0, false, true));
        if(wrongAnswerFrame != null)
        {
            wrongAnswerFrame.color = new Color(0.95f, 0.25f, 0.25f, 1);
            wrongSequence.Join(wrongAnswerFrame.DOColor(frameRestColor, 0.3f));
        }

        wrongSequence.OnComplete(() =>
        {
            wrongSequence = null;
            CancelWrongFeedback();
            complete?.Invoke();
        });
    }

    // 正解確定後は操作・時計が停止した状態で再生し、既存の結果帯へ渡す。
    public void PlayCorrectFeedback(System.Action complete)
    {
        InitializeFeedback();
        CancelAnswerFeedback();
        if(correctParticles != null)
        {
            correctParticles.transform.position = letterText.transform.position;
            correctParticles.Play(false);
            correctParticles.Emit(confettiCount);
        }

        correctSequence = DOTween.Sequence().SetUpdate(true);
        correctSequence.Append(letterText.transform.DOScale(letterRestScale * 1.15f, 0.13f).SetEase(Ease.OutQuad));
        correctSequence.Append(letterText.transform.DOScale(letterRestScale, 0.22f).SetEase(Ease.OutBack));
        correctSequence.AppendInterval(0.1f);
        correctSequence.OnComplete(() =>
        {
            correctSequence = null;
            complete?.Invoke();
        });
    }

    [SerializeField] private TMP_Text attemptsText;
    [SerializeField] private WSTileGrid tileGrid;
    private Vector3 originalLetterScale;
    private bool layoutInitialized;
    [SerializeField, Min(0.01f)] private float submitInterval = 0.3f;
    private double nextSubmitTime;
    private int displayedAttemptLimit = int.MinValue;
    private int displayedAttemptsRemaining = int.MinValue;
    public WSTileGrid TileGrid => tileGrid;
    public int AnswerLimit => gameController.Session.AnswerLimit;
    public WSPlaySettings PlaySettings => gameController.PlaySettings;

    public WSQuestionData GetQuestionData(int index)
    {
        if(index < 0 || index >= questions.Count) return null;

        return questions[index];
    }

    public int GetQuestionLevel(int index) => index >= 0 && index < questions.Count ? questions[index].Difficulty : 1;
    private void UpdateAttempts(bool reset = false)
    {
        if(attemptsText == null) return;

        int limit = AnswerLimit;
        int remaining = limit;
        if(!reset)
        {
            remaining = gameController.Session.RemainingAttempts;
        }

        // 値が変わらないフレームでは、文字列生成とTMPへの再設定を行わない。
        if(!reset && displayedAttemptLimit == limit && displayedAttemptsRemaining == remaining) return;

        displayedAttemptLimit = limit;
        displayedAttemptsRemaining = remaining;
        if(limit < 0)
        {
            attemptsText.SetText("∞");
            return;
        }

        var text = new StringBuilder();
        for(int i = 0; i < limit; i++)
        {
            if(i > 0)
            {
                text.Append(" ");
            }

            text.Append(i < remaining ? "●" : "○");
        }

        attemptsText.SetText(text.ToString());
    }

    // TMPの実際の字形の大きさで収める。倍率は毎問独立し、前問に掛け合わせない。
    public void ApplyLetterLayout()
    {
        if(letterText == null || tileGrid == null || currentAnswer == null) return;

        InitializeFeedback();
        if(!layoutInitialized)
        {
            originalLetterScale = letterText.transform.localScale;
            layoutInitialized = true;
        }

        letterText.transform.localScale = originalLetterScale;
        letterText.ForceMeshUpdate(true);
        Bounds glyph = letterText.textBounds;
        Bounds board = tileGrid.WorldBounds;
        Vector3 worldSize = Vector3.Scale(glyph.size, letterText.transform.lossyScale);
        float maximumMultiplier = PlaySettings != null ? PlaySettings.MaximumLetterScale : 1.3f;
        float minimumMultiplier = PlaySettings != null ? PlaySettings.MinimumLetterScale : 0.8f;
        // 中央・左上・右上・左下・右下を同じ確率で選ぶ。
        int placement = Random.Range(0, 5);
        bool isCorner = placement != 0;

        // 四隅でも盤面の80%まで使い、読みやすい大きさと位置の変化を両立する。
        float maximumFill = isCorner ? 0.8f : 0.94f;
        float fitX = board.size.x * maximumFill / Mathf.Max(0.001f, Mathf.Abs(worldSize.x) * maximumMultiplier);
        float fitY = board.size.y * maximumFill / Mathf.Max(0.001f, Mathf.Abs(worldSize.y) * maximumMultiplier);
        float fit = Mathf.Min(1, Mathf.Min(fitX, fitY));
        letterRestScale = originalLetterScale * fit * Random.Range(minimumMultiplier, maximumMultiplier);
        letterText.transform.localScale = letterRestScale;
        Vector3 half = Vector3.Scale(glyph.extents, letterText.transform.lossyScale);
        float roomX = Mathf.Max(0, board.extents.x * 0.97f - Mathf.Abs(half.x));
        float roomY = Mathf.Max(0, board.extents.y * 0.97f - Mathf.Abs(half.y));
        Vector2 displacement;
        if(isCorner)
        {
            float signX = placement == 1 || placement == 3 ? -1 : 1;
            float signY = placement == 1 || placement == 2 ? 1 : -1;
            displacement = new Vector2(
                signX * roomX * Random.Range(0.9f, 1f),
                signY * roomY * Random.Range(0.9f, 1f));
        }
        else
        {
            displacement = new Vector2(
                Random.Range(-roomX, roomX) * 0.15f,
                Random.Range(-roomY, roomY) * 0.15f);
        }

        if(gameController.IsTutorial)
        {
            float fixedFit = Mathf.Min(board.size.x * 0.82f / Mathf.Max(0.001f, Mathf.Abs(worldSize.x)), board.size.y * 0.82f / Mathf.Max(0.001f, Mathf.Abs(worldSize.y)));
            letterRestScale = originalLetterScale * fixedFit;
            letterText.transform.localScale = letterRestScale;
            displacement = Vector2.zero;
        }

        Vector3 target = board.center + new Vector3(displacement.x, displacement.y, 0);
        Vector3 offset = letterText.transform.TransformVector(glyph.center);
        float z = letterText.transform.position.z;
        letterText.transform.position = target - offset;
        var position = letterText.transform.position;
        position.z = z;
        letterText.transform.position = position;
        // 配置・倍率を反映した実際の字形サイズを、方向案内の距離判定に渡す。
        Vector3 horizontal = letterText.transform.TransformVector(Vector3.right * glyph.size.x);
        Vector3 vertical = letterText.transform.TransformVector(Vector3.up * glyph.size.y);
        Vector3 letterSize = new Vector3(
            Mathf.Abs(horizontal.x) + Mathf.Abs(vertical.x),
            Mathf.Abs(horizontal.y) + Mathf.Abs(vertical.y), 0f);
        tileGrid.SetLetterBounds(new Bounds(letterText.transform.TransformPoint(glyph.center), letterSize));
    }

    public event System.Action<string> WrongAnswerSubmitted;
    public event System.Action<string> HintChanged;
    public string CurrentHint { get; private set; } = "";

    // 出題文字の候補
    // TODO：データアセットに変更予定
    [SerializeField] private WSQuestionDatabase database;
    private List<WSQuestionData> questions = new List<WSQuestionData>();
    public WSQuestionData CurrentQuestion { get; private set; }
    private int WrongAnswersForHint
    {
        get
        {
            int configured = PlaySettings != null ? PlaySettings.WrongAnswersForHint : 2;
            int limit = gameController.Session.AnswerLimit;
            return limit < 0 ? configured : Mathf.Min(Mathf.Max(1, limit - 1), configured);
        }
    }
    public string CurrentReadings => CurrentQuestion != null ? CurrentQuestion.ResultReadings : "";

    private string currentAnswer;
    public string CurrentAnswer => currentAnswer;

    // 盤面がそろうまでは答えを見せない。
    public void SetLetterVisible(bool visible)
    {
        if(letterText != null)
        {
            letterText.enabled = visible;
        }
    }

    public bool TryPrepareQuestions(WSPlaySettings settings, WSPlayOptions options)
    {
        currentAnswer = null;
        CurrentQuestion = null;
        questions.Clear();
        string error;
        if(gameController.IsTutorial)
        {
            if(gameController.Tutorial.Data.TryCreateQuestions(database, settings, out questions, out error))
            {
                return true;
            }
        }
        else if(database == null || settings == null)
        {
            error = "出題データベースとプレイ設定を設定してください。";
        }
        else if(WSQuestionSelector.TrySelect(database.Questions, settings, options, new System.Random(), out questions, out error))
        {
            return true;
        }

        WSLocalizedText.SetLiteral(feedbackText, error);
        letterText.SetText("");
        Debug.LogError(error, this);
        return false;
    }

    private void OnEnable()
    {
        gameController.QuestionStarted += BeginQuestion;
        if(tileGrid != null)
        {
            tileGrid.ActionPerformed += OnBoardAction;
        }

        answerInput.onSubmit.AddListener(OnSubmit);
        answerInput.onValueChanged.AddListener(OnInputChanged);
    }

    private void OnDisable()
    {
        CancelAnswerFeedback();
        gameController.QuestionStarted -= BeginQuestion;
        if(tileGrid != null)
        {
            tileGrid.ActionPerformed -= OnBoardAction;
        }

        answerInput.onSubmit.RemoveListener(OnSubmit);
        answerInput.onValueChanged.RemoveListener(OnInputChanged);
    }

    private void Start()
    {
        letterText.SetText("");
        WSLocalizedText.Clear(feedbackText);
        WSLocalizedText.Clear(hintText);
    }

    private void LateUpdate()
    {
        if(gameController.Session.State == WSGameState.Playing)
        {
            UpdateAttempts();
        }

        if(!autoFocusAnswer || answerInput == null || gameController == null) return;

        bool canAnswer = Application.isFocused && gameController.Session.State == WSGameState.Playing && !gameController.IsResultAnimating && !gameController.IsInputBlocked;
        if(gameController.IsTutorial)
        {
            canAnswer &= gameController.Tutorial.CanAnswer;
        }
        if(!canAnswer)
        {
            if(answerInput.isFocused)
            {
                answerInput.DeactivateInputField();
            }

            return;
        }

        // モバイルのソフトキーボードは入力欄をタップして開く
        if(Application.isMobilePlatform || answerInput.isFocused || !answerInput.interactable || answerInput.readOnly)
        {
            return;
        }

        // クリック処理が終わってから戻し、ボタン操作やドラッグを妨げない
        if(Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed))
        {
            return;
        }

        // スクリーンを入力したか
        if(Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            return;
        }

        if(EventSystem.current == null)
        {
            return;
        }

        // 入力欄を選択したか
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if(selected != null && selected != answerInput.gameObject)
        {
            return;
        }

        answerInput.Select();
        answerInput.ActivateInputField(); // 選択された場合、アクティブ状態にする
    }

    // 入力切替
    private void OnInputChanged(string value)
    {
        // 最後の誤答演出は入力変更で中断せず、結果の帯へつなぐ。
        if(gameController.IsResultAnimating || gameController.IsInputBlocked) return;

        showingFlagLimit = false;
        // ゲーム開始したか
        if(gameController.AwaitingFirstOperation && !string.IsNullOrEmpty(value))
        {
            gameController.BeginTiming();
        }

        CancelWrongFeedback();
        WSLocalizedText.Clear(feedbackText);
    }

    public void ClearStartPrompt()
    {
        showingFlagLimit = false;
        WSLocalizedText.Clear(feedbackText);
    }

    // 旗の上限は正解判定ではないため、解答回数やヒントに影響させない。
    private void OnBoardAction(WSBoardAction action)
    {
        if(action == WSBoardAction.FlagLimitReached)
        {
            showingFlagLimit = true;
            WSLocalizedText.Set(feedbackText, KeyStringWsName.KEY_WS_FLAG_LIMIT_REACHED);
        }
        else if(showingFlagLimit)
        {
            showingFlagLimit = false;
            WSLocalizedText.Clear(feedbackText);
        }
    }

    // 出題文字の初期化と表示
    private void BeginQuestion(WSGameSession session)
    {
        showingFlagLimit = false;
        CancelAnswerFeedback();
        nextSubmitTime = 0;
        UpdateAttempts(true);
        CurrentHint = "";
        if(hintText != null)
        {
            WSLocalizedText.Clear(hintText);
        }

        HintChanged?.Invoke(CurrentHint);
        // 出題文字の表示
        if(questions.Count <= session.CompletedQuestions)
        {
            return;
        }

        CurrentQuestion = questions[session.CompletedQuestions];
        currentAnswer = Normalize(CurrentQuestion.Character);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 撮影・動作確認用。画面内には出さず、問題の切り替え時だけログに残す。
        string readings = CurrentQuestion.ResultReadings;
        if(string.IsNullOrWhiteSpace(readings))
        {
            readings = "なし（かな・読み未登録）";
        }

        Debug.Log($"[モジホリ！出題] 第{session.CurrentQuestion}問 | 答え：{currentAnswer} | 読み（音読み / 訓読み）：{readings}", this);
#endif
        answerInput.SetTextWithoutNotify("");
        letterText.SetText(currentAnswer);
        if(gameController.AwaitingFirstOperation && !gameController.IsTutorial)
        {
            WSLocalizedText.Set(feedbackText, KeyStringWsName.KEY_WS_START_GUIDE);
        }
        else
        {
            WSLocalizedText.Clear(feedbackText);
        }
    }

    // 入力文字列の正規化
    public static string Normalize(string value)
    {
        // nullの場合は空文字列に変換して正規化
        return (value ?? "").Trim().Normalize(NormalizationForm.FormC);
    }

    // 入力文字列の判定
    public void OnSubmit(string value)
    {
        // 開放中は文字入力を維持し、解答確定だけを受け付けない（予約もしない）。
        if(gameController.IsResultAnimating || gameController.IsBoardAnimating || gameController.IsInputBlocked || gameController.Session.RemainingAttempts == 0 || gameController.Session.State != WSGameState.Playing || string.IsNullOrEmpty(currentAnswer))
        {
            return;
        }

        string answer = Normalize(answerInput.text);
        if(answer.Length == 0)
        {
            return;
        }

        if(gameController.IsTutorial && !gameController.Tutorial.AllowsAnswer(answer)) return;

        // キーの通知経路にかかわらず、受付から一定時間は連投を無視する。
        double now = Time.unscaledTimeAsDouble;
        if(now < nextSubmitTime) return;

        nextSubmitTime = now + Mathf.Max(0.01f, submitInterval);
        showingFlagLimit = false;
        gameController.BeginTiming();
        // 入力した文字列と出題文字を比較
        if(answer == currentAnswer)
        {
            WSLocalizedText.Set(feedbackText, KeyStringWsName.KEY_WS_ANSWER_CORRECT);
            gameController.OnCorrectAnswer();
        }
        else
        {
            gameController.Session.RecordWrongAnswer();
            WrongAnswerSubmitted?.Invoke(answer);
            var soundManager = SoundManager.Instance;
            if(soundManager != null && soundManager.HasAudioClip(AudioID.SE_WS_WRONG))
            {
                soundManager.PlaySound(AudioID.SE_WS_WRONG);
            }

            UpdateAttempts();
            if(gameController.Session.RemainingAttempts == 0)
            {
                WSLocalizedText.Set(feedbackText, KeyStringWsName.KEY_WS_ANSWER_LIMIT_REACHED);
                gameController.OnAnswerLimitReached();
                return;
            }

            if(gameController.Session.WrongAnswersThisQuestion >= WrongAnswersForHint && CurrentHint.Length == 0)
            {
                CurrentHint = CurrentQuestion.EffectiveHint;
                if(hintText != null)
                {
                    WSLocalizedText.SetHint(hintText, CurrentHint, CurrentQuestion);
                }

                HintChanged?.Invoke(CurrentHint);
            }

            PlayWrongFeedback();
            WSLocalizedText.Set(feedbackText, KeyStringWsName.KEY_WS_ANSWER_WRONG);
            answerInput.ActivateInputField();
        }
    }
}
