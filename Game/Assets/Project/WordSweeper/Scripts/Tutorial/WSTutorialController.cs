using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

public enum WSTutorialMission
{
    OpenTile,
    PlaceFlag,
    HitMine,
    FreePractice,
    Complete
}

/// <summary>固定の操作練習とランダム文字の自由練習を管理。通常プレイの設定は変更しない。</summary>
public sealed class WSTutorialController : MonoBehaviour
{
    [SerializeField] private WSTutorialData data;
    [SerializeField] private WSGameController gameController;
    [SerializeField] private WSLetterQuestion letterQuestion;
    [SerializeField] private WSTileGrid grid;
    [SerializeField] private WSTutorialUIController viewPrefab;
    [SerializeField] private Transform viewParent;
    [SerializeField] private WSTutorialPopup popupPrefab;
    [SerializeField] private Transform popupParent;
    private WSTutorialUIController view;
    private WSTutorialPopup popup;
    [SerializeField] private Camera boardCamera;
    [SerializeField] private TMP_InputField answerInput;

    // 最初のマス開放・旗配置のあと、次の説明を表示するまでの共通待ち時間（秒）
    private float explanationDelay = 0.5f;
    private bool waiting;
    private bool leaving;
    private Coroutine pendingStep;
    private bool changedInput;
    private bool originalInputInteractable;
    private bool freePracticeExplained;
    public WSTutorialMission Mission { get; private set; }
    public WSTutorialData Data => data;
    public bool IsFreePractice => IsActive && Mission == WSTutorialMission.FreePractice;
    public bool IsActive => WSGameSettingsManager.Instance != null && WSGameSettingsManager.Instance.TutorialRequested;
    public bool BlocksInput => popup != null && popup.IsOpen || IsActive && (waiting || leaving || Mission == WSTutorialMission.Complete);
    public bool CanAnswer => !BlocksInput && (!IsActive || Mission == WSTutorialMission.FreePractice);
    public static bool Completed
    {
        get
        {
            var save = SaveSystemData.GetInstance;
            return save != null && save.GameData != null && save.GameData.OriginalData != null && save.GameData.OriginalData.WSTutorialCompleted;
        }
    }

    private void Awake()
    {
        originalInputInteractable = answerInput.interactable;
    }

    private void OnEnable()
    {
        gameController.QuestionStarted += OnQuestionStarted;
        gameController.GameFinished += OnGameFinished;
        grid.ActionPerformed += OnBoardAction;
    }

    private void Start()
    {
        if(!IsActive) return;

        EnsureView();
        view.ShowQuestion(IsFreePractice);
    }

    private void OnDisable()
    {
        gameController.QuestionStarted -= OnQuestionStarted;
        gameController.GameFinished -= OnGameFinished;
        grid.ActionPerformed -= OnBoardAction;
        if(pendingStep != null)
        {
            StopCoroutine(pendingStep);
            pendingStep = null;
        }

        if(changedInput)
        {
            answerInput.interactable = originalInputInteractable;
        }

        if(view != null)
        {
            view.HideHighlight();
        }
    }

    private void EnsureView()
    {
        if(view != null) return;

        view = Instantiate(viewPrefab, viewParent, false);
        view.Initialize(() => Finish().Forget());
    }

    private WSTutorialPopup GetPopup()
    {
        if(popup == null)
        {
            popup = Instantiate(popupPrefab, popupParent, false);
        }

        return popup;
    }

    private void OnDestroy()
    {
        if(view != null)
        {
            Destroy(view.gameObject);
        }

        if(popup != null)
        {
            Destroy(popup.gameObject);
        }
    }

    public WSPlayOptions CreateOptions(WSPlayOptions selected)
    {
        var options = selected.Copy();
        options.Format = WSPlayFormat.Normal;
        options.MaximumQuestions = WSTutorialData.QuestionCount;
        options.TimeLimit = WSTimeLimitOption.Unlimited;
        options.Lives = 3;
        options.AnswerLimitOption = WSAnswerLimitOption.Unlimited;
        return options;
    }

    // 自由練習は通常の配置で生成し、最初のクリックの周囲を安全にする。
    public WSMineBoard CreateBoard()
    {
        if(gameController.Session.CompletedQuestions == 0)
        {
            return data.CreateBoard();
        }

        int count = Mathf.Clamp(data.mines.Length, 0, WSMineBoard.MaximumMineCount(data.columns, data.rows));
        return new WSMineBoard(data.columns, data.rows, count);
    }

    public bool AllowsBoardAction(int x, int y, bool flag)
    {
        if(BlocksInput) return false;

        if(IsFreePractice) return true;

        Vector2Int point = new Vector2Int(x, y);
        if(Mission == WSTutorialMission.OpenTile) return !flag && point == data.firstCell;

        if(Mission == WSTutorialMission.PlaceFlag) return flag && point == data.mineCell;

        return Mission == WSTutorialMission.HitMine && !flag && point == data.damageCell;
    }

    public bool AllowsAnswer(string answer)
    {
        if(!CanAnswer) return false;

        return WSLetterQuestion.Normalize(answer).Length > 0;
    }

    private void OnQuestionStarted(WSGameSession session)
    {
        if(!IsActive) return;

        leaving = false;
        Mission = WSTutorialMission.OpenTile;
        int page = 0;
        if(session.CompletedQuestions > 0)
        {
            Mission = WSTutorialMission.FreePractice;
            page = 4;
            if(freePracticeExplained)
            {
                page = -1;
            }
        }
        else
        {
            freePracticeExplained = false;
        }

        EnsureView();
        view.ShowQuestion(IsFreePractice);
        RunAfterBoardReady(page);
    }

    private void RunAfterBoardReady(int page)
    {
        waiting = true;
        if(pendingStep != null)
        {
            StopCoroutine(pendingStep);
        }

        pendingStep = StartCoroutine(WaitAndExplain(page));
    }

    private IEnumerator WaitAndExplain(int page)
    {
        yield return null;
        while(gameController.IsBoardAnimating || gameController.IsResultAnimating)
        {
            yield return null;
        }

        if(leaving) yield break;

        // 説明用のマスは無音で先に開き、ポップアップ表示前に描画を確定する。
        if(Mission == WSTutorialMission.PlaceFlag)
        {
            grid.OpenTutorialCellsAround(data.numberCell);
            yield return null;
        }

        // マスの開放・旗の配置演出と余韻を見せてから説明する。
        if((page == 1 || page == 3) && explanationDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(explanationDelay);
        }

        if(leaving) yield break;

        pendingStep = null;
        waiting = false;
        RefreshMissions();
        if(page < 0) yield break;

        if(IsFreePractice)
        {
            freePracticeExplained = true;
        }

        if(page == 1)
        {
            GetPopup().ShowPages(1, 2, RefreshMissions, KeyStringWsName.KEY_WS_TUTORIAL_BUTTON_TRY);
        }
        else
        {
            GetPopup().ShowPage(page, RefreshMissions, KeyStringWsName.KEY_WS_TUTORIAL_BUTTON_TRY, false);
        }
    }

    private void OnBoardAction(WSBoardAction action)
    {
        if(!IsActive) return;

        if(Mission == WSTutorialMission.OpenTile && action == WSBoardAction.Open)
        {
            Mission = WSTutorialMission.PlaceFlag;
            RunAfterBoardReady(1);
        }
        else if(Mission == WSTutorialMission.PlaceFlag && action == WSBoardAction.FlagPlaced)
        {

            Mission = WSTutorialMission.HitMine;
            RunAfterBoardReady(3);
        }
    }

    private void OnGameFinished(WSGameSession session)
    {
        if(!IsActive || session.EndReason != WSEndReason.Cleared || !session.LastQuestionCorrect) return;

        Mission = WSTutorialMission.Complete;
        RefreshMissions();
        GetPopup().ShowPage(data.pages.Length - 1, () => Finish().Forget(), KeyStringWsName.KEY_WS_BUTTON_TITLE, false);
    }

    public void ShowHelp()
    {
        if(gameController.IsResultAnimating || gameController.IsBoardAnimating || BlocksInput) return;

        GetPopup().ShowHelp();
    }

    private void RefreshMissions()
    {
        if(view == null) return;

        view.ShowMission(data, Mission);
    }

    private void LateUpdate()
    {
        if(IsActive && gameController.Session.State != WSGameState.Title)
        {
            changedInput = true;
            answerInput.interactable = CanAnswer && !gameController.IsResultAnimating;
        }

        if(view == null) return;

        bool highlight = IsActive && !BlocksInput && !waiting && !leaving && !gameController.IsBoardAnimating && !gameController.IsResultAnimating && Mission < WSTutorialMission.FreePractice;
        if(!highlight)
        {
            view.HideHighlight();
            return;
        }

        Vector2Int target = data.mineCell;
        if(Mission == WSTutorialMission.OpenTile)
        {
            target = data.firstCell;
        }
        else if(Mission == WSTutorialMission.HitMine)
        {
            target = data.damageCell;
        }

        view.ShowHighlight(grid.WorldBounds, target, data.columns, boardCamera);
    }

    private async UniTaskVoid Finish()
    {
        if(leaving) return;

        leaving = true;
        var save = SaveSystemData.GetInstance;
        if(save == null || save.GameData == null || save.GameData.OriginalData == null)
        {
            leaving = false;
            Debug.LogError("チュートリアルの保存にはRootSceneのセーブ初期化が必要です。", this);
            return;
        }

        save.GameData.OriginalData.WSTutorialCompleted = true;
        try
        {
            await save.SaveAsync();
        }
        catch(Exception exception)
        {
            Debug.LogException(exception, this);
        }

        if(this == null) return;

        SoundManager.Instance.PlaySound(AudioID.SE_DECIDE);
        WSGameSettingsManager.Instance.EndTutorial();
        RootSceneManager.GetInstance.LoadScene(eSceneType.TITLE);
    }
}
