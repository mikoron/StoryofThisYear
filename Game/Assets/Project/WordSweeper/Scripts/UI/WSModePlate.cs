using TMPro;
using UnityEngine;

/// <summary>
/// モード名表示プレート
/// </summary>
public sealed class WSModePlate : MonoBehaviour
{
    [SerializeField] private WSLetterQuestion letterQuestion;
    [SerializeField] private WSGameController gameController;
    [SerializeField] private TMP_Text text;
    private void OnEnable()
    {
        gameController.QuestionStarted += Refresh;
        Refresh(gameController.Session);
    }

    private void OnDisable()
    {
        gameController.QuestionStarted -= Refresh;
    }

    // 再更新
    private void Refresh(WSGameSession session)
    {
        if(gameController.IsTutorial)
        {
            WSLocalizedText.Set(text, KeyStringWsName.KEY_WS_TUTORIAL_TITLE);
            return;
        }

        var options = gameController.GetPlayOptions();
        if(options.Format == WSPlayFormat.Endurance)
        {
            WSLocalizedText.Set(text, WSModeLabels.GetFormatKey(options.Format));
        }
        else
        {
            WSModeLabels.SetScope(text, options);
        }
    }
}
