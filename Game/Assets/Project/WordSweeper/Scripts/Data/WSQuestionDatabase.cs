using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "WordSweeper/Question Database", fileName = "WSQuestionDatabase")]
public sealed class WSQuestionDatabase : ScriptableObject
{
    [SerializeField] private List<WSQuestionData> questions = new List<WSQuestionData>();
    public IReadOnlyList<WSQuestionData> Questions => questions.AsReadOnly();

#if UNITY_EDITOR
    // 全行を検証した後に一括置換。アセット自体は維持して参照を保つ。
    public void ReplaceQuestions(List<WSQuestionData> imported)
    {
        questions = new List<WSQuestionData>(imported);
    }
#endif
}
