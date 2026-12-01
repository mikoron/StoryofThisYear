using TMPro;
using UnityEngine;

/// <summary>
/// 問題の問表示の管理
/// </summary>
public sealed class WSProgressPlate : MonoBehaviour
{
    [SerializeField] private WSGameController gameController;
    [SerializeField] private TMP_Text text;

    private void OnEnable()
    {
        if(gameController == null || text == null)
        {
            return;
        }

        gameController.QuestionStarted += UpdateText;
        UpdateText(gameController.Session);
    }

    private void OnDisable()
    {
        if(gameController != null)
        {
            gameController.QuestionStarted -= UpdateText;
        }
    }

    // テキストの更新
    private void UpdateText(WSGameSession session)
    {
        if(gameController.IsTutorial)
        {
            WSLocalizedText.SetLiteral(text, $"{session.CurrentQuestion} / {session.TotalQuestions}");
            return;
        }

        WSLocalizedText.Set(
            text,
            KeyStringWsName.KEY_WS_PROGRESS_FORMAT,
            session.CurrentQuestion,
            session.TotalQuestions);
    }
}
