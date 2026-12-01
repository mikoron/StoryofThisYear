using TMPro;
using UnityEngine;

/// <summary>
/// ヒント表示プレート
/// </summary>
public sealed class WSHintPlate : MonoBehaviour
{
    [SerializeField] private WSLetterQuestion letterQuestion;
    [SerializeField] private TMP_Text text;

    private void OnEnable()
    {
        if(letterQuestion == null || text == null)
        {
            return;
        }
        letterQuestion.HintChanged += HandleShow;
        HandleShow(letterQuestion.CurrentHint);
    }

    private void OnDisable()
    {
        if(letterQuestion != null)
        {
            letterQuestion.HintChanged -= HandleShow;
        }
    }

    // 表示イベント
    private void HandleShow(string hint)
    {
        WSLocalizedText.SetHint(text, hint, letterQuestion.CurrentQuestion);
    }
}
