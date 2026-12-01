using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// タイトルのモード選択
/// </summary>
public sealed class WSModeSelectWindow : MonoBehaviour
{
    [Serializable]
    public sealed class Row
    {
        public TMP_Text value;
        public Button previous;
        public Button next;
    }

    [SerializeField] private WSTutorialPopup tutorialPopupPrefab;
    [SerializeField] private Transform tutorialPopupParent;
    private WSTutorialPopup tutorialPopup;
    [SerializeField] private WSTitleSettings settings;
    [SerializeField] private WSQuestionDatabase database;
    [SerializeField] private ChangeScene changeScene;
    [SerializeField] private GameObject popup;
    [SerializeField] private Button startButton;
    [SerializeField] private Button titleStartButton;
    [SerializeField] private Row[] rows;
    [SerializeField] private Row formatRow;
    [SerializeField] private Row gradeRow;
    [SerializeField] private GameObject formatRoot;
    [SerializeField] private GameObject gradeRoot;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text helpText;
    [SerializeField] private int[] questionOptions = { 5, 10, 15, 20 };
    [SerializeField] private int[] lifeOptions = { 1, 3, 5, 10 };
    private WSPlayOptions selection;
    private bool starting;

    private readonly List<WSPlayDifficulty> availableScopes = new List<WSPlayDifficulty>();
    private static readonly WSTimeLimitOption[] Times =
    {
        //WSTimeLimitOption.TwoMinutes, 
        WSTimeLimitOption.ThreeMinutes,
        WSTimeLimitOption.FiveMinutes, 
        WSTimeLimitOption.TenMinutes,
        WSTimeLimitOption.Unlimited
    };
    private static readonly WSAnswerLimitOption[] Answers =
    {
        WSAnswerLimitOption.FirstMistake, WSAnswerLimitOption.ThreeAttempts,
        WSAnswerLimitOption.FiveAttempts, WSAnswerLimitOption.Unlimited
    };

    public void ShowHelp()
    {
        if(tutorialPopup == null)
        {
            tutorialPopup = Instantiate(tutorialPopupPrefab, tutorialPopupParent, false);
        }

        tutorialPopup.ShowHelp(StartTutorial);
    }

    private void OnDestroy()
    {
        if(tutorialPopup != null)
        {
            Destroy(tutorialPopup.gameObject);
        }
    }

    public void StartTutorial()
    {
        if(starting) return;

        starting = true;
        startButton.interactable = false;
        settings.Manager.RequestTutorial();
        Focus(null);
        changeScene.OnChangeScene();
    }

    public void Open()
    {
        if(popup.activeSelf || starting) return;

        if(!WSTutorialController.Completed)
        {
            StartTutorial();
            return;
        }

        selection = settings.SelectedOptions.Copy();
        ConfigureAvailableModes();
        popup.SetActive(true);
        Refresh();
        Focus(null);
        PlaySound(AudioID.SE_DECIDE);
    }

    public void Close()
    {
        if(starting) return;

        popup.SetActive(false);
        selection = null;
        Focus(null);
        PlaySound(AudioID.SE_CANCEL);
    }

    public void PreviousDifficulty() => Change(0, -1);
    public void NextDifficulty() => Change(0, 1);
    public void PreviousQuestions() => Change(1, -1);
    public void NextQuestions() => Change(1, 1);
    public void PreviousTime() => Change(2, -1);
    public void NextTime() => Change(2, 1);
    public void PreviousLives() => Change(3, -1);
    public void NextLives() => Change(3, 1);
    public void PreviousAnswers() => Change(4, -1);
    public void NextAnswers() => Change(4, 1);
    public void PreviousFormat() => Change(5, -1);
    public void NextFormat() => Change(5, 1);
    public void PreviousGrade() => Change(6, -1);
    public void NextGrade() => Change(6, 1);


    // 選択内容を切り替え
    private void Change(int row, int direction)
    {
        if(selection == null || starting) return;

        switch(row)
        {
            case 0:
                selection.Scope = Cycle(availableScopes.ToArray(), selection.Scope, direction);
                break;
            case 1:
                selection.MaximumQuestions = CycleCandidate(GetQuestionOptions(), selection.MaximumQuestions, direction);
                break;
            case 2:
                selection.TimeLimit = Cycle(Times, selection.TimeLimit, direction);
                break;
            case 3:
                selection.Lives = CycleCandidate(lifeOptions, selection.Lives, direction);
                break;
            case 4:
                selection.AnswerLimitOption = Cycle(Answers, selection.AnswerLimitOption, direction);
                break;
            case 5:
                if(!settings.Manager.Defaults.ShowEnduranceMode) return;

                if(selection.Format == WSPlayFormat.Normal)
                {
                    selection.Format = WSPlayFormat.Endurance;
                    selection.MaximumQuestions = settings.Manager.Defaults.EnduranceQuestionLimit;
                }
                else
                {
                    selection.Format = WSPlayFormat.Normal;
                    selection.MaximumQuestions = settings.Manager.Defaults.MaximumQuestions;
                }

                break;
            case 6:
                selection.KankenGrade = Cycle(WSQuestionSelector.KankenGrades, WSQuestionSelector.NormalizeGrade(selection.KankenGrade), direction);
                break;
        }

        Refresh();
        PlaySound(AudioID.SE_SELECT);
    }

    /// <summary>編集中の5項目をSOの初期値へ戻す。開始済みの設定は変更しない。</summary>
    public void ResetToDefaults()
    {
        if(selection == null || starting) return;

        selection = new WSPlayOptions(settings.Manager.Defaults);
        ConfigureAvailableModes();
        Refresh();
        Focus(null);
        PlaySound(AudioID.SE_SELECT);
    }

    // 候補を昇順に巡回する。空欄・0以下・重複があっても安全に扱う。
    // 初期値が候補外でも、次の操作でその方向に最も近い候補へ移る。
    private static int CycleCandidate(int[] values, int current, int direction)
    {
        if(values == null || values.Length == 0) return current;

        int nearest = current;
        int wrap = current;
        bool foundNearest = false;
        bool foundValid = false;

        foreach(int value in values)
        {
            if(value <= 0)
            {
                continue;
            }

            if(!foundValid || direction > 0 && value < wrap || direction < 0 && value > wrap)
            {
                wrap = value;
                foundValid = true;
            }

            bool inDirection = direction > 0 && value > current || direction < 0 && value < current;
            bool closer = direction > 0 && value < nearest || direction < 0 && value > nearest;

            if(inDirection && (!foundNearest || closer))
            {
                nearest = value;
                foundNearest = true;
            }
        }

        if(foundNearest) return nearest;

        return wrap;
    }

    private static bool HasAlternative(int[] values, int current)
    {
        if(values == null) return false;

        foreach(int value in values)
        {
            if(value > 0 && value != current) return true;
        }

        return false;
    }

    private static T Cycle<T>(T[] values, T current, int direction)
    {
        int index = Array.IndexOf(values, current);
        return values[(index + direction + values.Length) % values.Length];
    }

    /// <summary>
    /// UIの更新
    /// </summary>
    private void Refresh()
    {
        int available = WSQuestionSelector.GetAvailableCount(database.Questions, selection);
        var questionCandidates = GetQuestionOptions();
        if(selection.Format == WSPlayFormat.Normal && available > 0)
        {
            selection.MaximumQuestions = Math.Min(selection.MaximumQuestions, available);
        }

        WSLocalizedText.Set(rows[0].value, WSModeLabels.GetScopeKey(selection.Scope));
        WSLocalizedText.Set(helpText, WSModeLabels.GetHelpKey(selection.Scope));
        WSLocalizedText.Set(rows[1].value, KeyStringWsName.KEY_WS_QUESTION_COUNT_FORMAT, selection.MaximumQuestions);

        if(selection.TimeLimit == WSTimeLimitOption.Unlimited)
        {
            WSLocalizedText.Set(rows[2].value, KeyStringWsName.KEY_WS_UNLIMITED);
        }
        else
        {
            WSLocalizedText.Set(rows[2].value, KeyStringWsName.KEY_WS_TIME_MINUTES_FORMAT, (int)selection.TimeLimit / 60);
        }

        rows[3].value.SetText(selection.Lives.ToString());

        if(selection.AnswerLimitOption == WSAnswerLimitOption.Unlimited)
        {
            WSLocalizedText.Set(rows[4].value, KeyStringWsName.KEY_WS_UNLIMITED);
        }
        else
        {
            WSLocalizedText.Set(rows[4].value, KeyStringWsName.KEY_WS_ANSWER_COUNT_FORMAT, selection.AnswerLimit);
        }

        rows[1].previous.interactable = rows[1].next.interactable = available > 0 && HasAlternative(questionCandidates, selection.MaximumQuestions);
        rows[3].previous.interactable = rows[3].next.interactable = HasAlternative(lifeOptions, selection.Lives);
        bool timed = selection.Format == WSPlayFormat.Normal;
        rows[2].previous.interactable = rows[2].next.interactable = timed;
        startButton.interactable = available > 0;
        if(statusText != null)
        {
            if(available == 0)
            {
                WSLocalizedText.Set(statusText, KeyStringWsName.KEY_WS_MODE_NO_QUESTIONS);
            }
            else
            {
                WSLocalizedText.Clear(statusText);
            }
        }

        if(formatRoot != null)
        {
            formatRoot.SetActive(settings.Manager.Defaults.ShowEnduranceMode);
            WSLocalizedText.Set(formatRow.value, WSModeLabels.GetFormatKey(selection.Format));
        }

        if(gradeRoot != null)
        {
            gradeRoot.SetActive(selection.Scope == WSPlayDifficulty.Kanken);
            WSModeLabels.SetGrade(gradeRow.value, selection.KankenGrade);
        }
    }

    private void ConfigureAvailableModes()
    {
        availableScopes.Clear();
        availableScopes.AddRange(new[]
        {
            WSPlayDifficulty.Random, WSPlayDifficulty.Easy, WSPlayDifficulty.Normal,
            WSPlayDifficulty.Hard, WSPlayDifficulty.Expert
        });
        var defaults = settings.Manager.Defaults;
        if(defaults.ShowKankenMode)
        {
            availableScopes.Add(WSPlayDifficulty.Kanken);
        }

        if(defaults.ShowConfusableMode)
        {
            availableScopes.Add(WSPlayDifficulty.Confusable);
        }

        if(!availableScopes.Contains(selection.Scope))
        {
            selection.Scope = WSPlayDifficulty.Random;
        }

        if(!defaults.ShowEnduranceMode)
        {
            selection.Format = WSPlayFormat.Normal;
        }
    }

    private int[] GetQuestionOptions()
    {
        int maximum = WSQuestionSelector.GetAvailableCount(database.Questions, selection);
        if(selection.Format == WSPlayFormat.Endurance)
        {
            maximum = settings.Manager.Defaults.EnduranceQuestionLimit;
        }

        var candidates = new List<int>();
        int largestConfigured = 0;
        if(questionOptions != null)
        {
            foreach(int count in questionOptions)
            {
                largestConfigured = Math.Max(largestConfigured, count);
                if(count > 0 && count <= maximum)
                {
                    candidates.Add(count);
                }
            }
        }

        bool includeMaximum = selection.Format == WSPlayFormat.Endurance || candidates.Count == 0 || maximum < largestConfigured;
        if(maximum > 0 && includeMaximum && !candidates.Contains(maximum))
        {
            candidates.Add(maximum);
        }

        return candidates.ToArray();
    }

    public void StartGame()
    {
        if(selection == null || starting) return;

        // 重複なしで出題できない設定のままGameSceneへ進めない。
        if(!WSQuestionSelector.TrySelect(database.Questions, settings.Manager.Defaults, selection, new System.Random(), out _, out string error))
        {
            Debug.LogError(error);
            PlaySound(AudioID.SE_DISABLED);
            return;
        }

        starting = true;
        startButton.interactable = false;
        settings.Manager.ApplySelection(selection);
        changeScene.OnChangeScene();
    }

    // ボタンのフォーカス機能
    private static void Focus(Button button)
    {
        if(EventSystem.current == null) return;

        // 画面切り替え時は、押したボタンの選択状態を残さない。
        if(button == null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            return;
        }

        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    // サウンドを再生
    private static void PlaySound(AudioID id)
    {
        if(SoundManager.Instance == null) return;

        SoundManager.Instance.PlaySound(id);
    }
}
