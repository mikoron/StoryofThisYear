using System;
using UnityEngine;

// 文字タイプ
public enum WSCharacterType
{
    None = -1,
    Hiragana = 0,
    Katakana,
    Kanji
}

public enum WSLearningStage
{
    [InspectorName("未分類")] Unspecified,
    [InspectorName("小学校")] Elementary,
    [InspectorName("中学校")] JuniorHigh,
    [InspectorName("高校程度")] HighSchool
}

/// <summary>
/// CSVの1行に対応する問題
/// 難易度は今作での判別難易度
/// </summary>
[Serializable]
public sealed class WSQuestionData
{
    [SerializeField] private string id;
    [SerializeField] private string character;
    [SerializeField] private WSCharacterType characterType;
    [SerializeField, Min(1)] private int difficulty;
    [SerializeField] private string hint;
    [SerializeField] private string kankenGrade;
    [SerializeField] private bool enabled;
    [SerializeField] private string onReading;
    [SerializeField] private string kunReading;
    [SerializeField] private WSLearningStage learningStage;
    [SerializeField] private bool confusable;
    public WSLearningStage LearningStage => learningStage;
    public bool Confusable => confusable;
    public string Character => character;
    public WSCharacterType CharacterType => characterType;
    public int Difficulty => difficulty;
    public string KankenGrade => kankenGrade;
    public bool Enabled => enabled;
    // かな・未登録の読み方は表示しない。
    public string ResultReadings => characterType != WSCharacterType.Kanji ? "" : string.Join(" / ", Array.FindAll(new[] { string.IsNullOrWhiteSpace(onReading) ? "" : onReading.Trim(), string.IsNullOrWhiteSpace(kunReading) ? "" : kunReading.Trim() }, value => value.Length > 0));

    public bool HasCustomHint => !string.IsNullOrWhiteSpace(hint);

    public string EffectiveHint
    {
        get
        {
            // 個別ヒントがあれば優先し、未登録の場合は字種を表示する。
            if(!string.IsNullOrWhiteSpace(hint)) return hint.Trim();

            return characterType switch
            {
                WSCharacterType.Hiragana => "ひらがな",
                WSCharacterType.Katakana => "カタカナ",
                WSCharacterType.Kanji => "漢字",
                _ => ""
            };
        }
    }

    public WSQuestionData(string id, string character, WSCharacterType type, int difficulty, string hint, string kankenGrade, bool enabled, string onReading = "", string kunReading = "", WSLearningStage learningStage = WSLearningStage.Unspecified, bool confusable = false)
    {
        this.id = id;
        this.character = character;
        characterType = type;
        this.difficulty = difficulty;
        this.hint = hint;
        this.kankenGrade = kankenGrade;
        this.enabled = enabled;
        this.onReading = onReading;
        this.kunReading = kunReading;
        this.learningStage = learningStage;
        this.confusable = confusable;
    }
}
