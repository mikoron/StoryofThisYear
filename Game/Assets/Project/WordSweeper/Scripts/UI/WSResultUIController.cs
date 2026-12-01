using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 最終リザルトの表示
/// </summary>
public sealed class WSResultUIController : MonoBehaviour
{
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text timeValue;
    [SerializeField] private TMP_Text gradeLabel;
    [SerializeField] private TMP_Text gradeValue;
    [SerializeField] private TMP_Text scoreValue;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button titleButton;
    private UnityAction retry;
    private UnityAction title;

    // 初期化
    public void Initialize(UnityAction onRetry, UnityAction onTitle)
    {
        retry = onRetry;
        title = onTitle;
        retryButton.onClick.AddListener(retry);
        titleButton.onClick.AddListener(title);
    }

    public void Show(WSGameSession session)
    {
        bool clear = session.EndReason == WSEndReason.Cleared;
        if(clear)
        {
            WSLocalizedText.Set(heading, KeyStringWsName.KEY_WS_RESULT_CLEAR);
            WSLocalizedText.Set(gradeLabel, KeyStringWsName.KEY_WS_RESULT_ACCURACY);
            if(session.TotalAnswers == 0)
            {
                gradeValue.SetText("—");
            }
            else
            {
                gradeValue.SetText($"{session.Accuracy:0.#}%");
            }
        }
        else
        {
            WSLocalizedText.Set(heading, KeyStringWsName.KEY_WS_RESULT_GAMEOVER);
            WSLocalizedText.Set(gradeLabel, KeyStringWsName.KEY_WS_RESULT_CORRECT_COUNT);
            gradeValue.SetText($"{session.CorrectAnswers} / {session.TotalQuestions}");
        }

        int seconds = Mathf.FloorToInt(session.ElapsedTime);
        timeValue.SetText($"{seconds / 60}:{seconds % 60:00}");
        scoreValue.SetText(session.Score.ToString("N0"));
        SetButtonsInteractable(true);
        gameObject.SetActive(true);
    }

    public void SetButtonsInteractable(bool interactable)
    {
        retryButton.interactable = interactable;
        titleButton.interactable = interactable;
    }

    private void OnDestroy()
    {
        if(retryButton != null && retry != null)
        {
            retryButton.onClick.RemoveListener(retry);
        }

        if(titleButton != null && title != null)
        {
            titleButton.onClick.RemoveListener(title);
        }

        retry = null;
        title = null;
    }
}
