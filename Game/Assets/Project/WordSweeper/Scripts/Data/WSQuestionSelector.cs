using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// 範囲で絞り、通常は重複なし、とことんは一巡ごとに並べ直す
/// </summary>
public static class WSQuestionSelector
{
    public static readonly string[] KankenGrades =
    {
        "10", "9", "8", "7", "6", "5", "4", "3", "準2", "2", "準1", "1"
    };

    public static bool TrySelect(IReadOnlyList<WSQuestionData> data, WSPlaySettings settings, Random random, out List<WSQuestionData> result, out string error)
    {
        WSPlayOptions options = null;
        if(settings != null)
        {
            options = new WSPlayOptions(settings);
        }

        return TrySelect(data, settings, options, random, out result, out error);
    }

    public static bool TrySelect(IReadOnlyList<WSQuestionData> data, WSPlaySettings settings, WSPlayOptions options, Random random, out List<WSQuestionData> result, out string error)
    {
        result = new List<WSQuestionData>();
        error = "";
        if(data == null || settings == null || options == null || random == null)
        {
            error = "出題データとプレイ設定を確認してください。";
            return false;
        }

        if(options.Content != WSQuestionContent.SingleCharacter)
        {
            error = "現在の出題処理は1文字のみ対応しています。";
            return false;
        }

        var candidates = GetCandidates(data, options);
        if(candidates.Count == 0)
        {
            error = "選択した範囲の出題データが未登録です。";
            return false;
        }

        int count = options.MaximumQuestions;
        if(options.Format == WSPlayFormat.Normal && count > candidates.Count)
        {
            error = $"重複なしの候補が{candidates.Count}文字です。問題数を減らしてください。";
            return false;
        }

        string previous = "";
        while(result.Count < count)
        {
            Shuffle(candidates, random);
            if(candidates.Count > 1 && Key(candidates[0]) == previous)
            {
                int swap = random.Next(1, candidates.Count);
                (candidates[0], candidates[swap]) = (candidates[swap], candidates[0]);
            }

            foreach(var question in candidates)
            {
                result.Add(question);
                previous = Key(question);
                if(result.Count == count)
                {
                    break;
                }
            }
        }

        return true;
    }

    public static int GetAvailableCount(IReadOnlyList<WSQuestionData> data, WSPlayOptions options)
    {
        return GetCandidates(data, options).Count;
    }

    public static bool MatchesScope(WSQuestionData question, WSPlayOptions options)
    {
        switch(options.Scope)
        {
            case WSPlayDifficulty.Random:
                return true;
            case WSPlayDifficulty.Easy:
                return question.CharacterType == WSCharacterType.Hiragana || question.CharacterType == WSCharacterType.Katakana;
            case WSPlayDifficulty.Normal:
                return question.CharacterType == WSCharacterType.Kanji && question.LearningStage == WSLearningStage.Elementary;
            case WSPlayDifficulty.Hard:
                return question.CharacterType == WSCharacterType.Kanji && question.LearningStage == WSLearningStage.JuniorHigh;
            case WSPlayDifficulty.Expert:
                return question.CharacterType == WSCharacterType.Kanji && question.LearningStage == WSLearningStage.HighSchool;
            case WSPlayDifficulty.Kanken:
                string grade = NormalizeGrade(options.KankenGrade);
                return grade.Length > 0 && question.CharacterType == WSCharacterType.Kanji && NormalizeGrade(question.KankenGrade) == grade;
            case WSPlayDifficulty.Confusable:
                return question.Confusable;
            default:
                return false;
        }
    }

    public static string NormalizeGrade(string value)
    {
        if(string.IsNullOrWhiteSpace(value)) return "";

        return value.Normalize(NormalizationForm.FormKC).Replace("級", "").Trim();
    }

    private static List<WSQuestionData> GetCandidates(IReadOnlyList<WSQuestionData> data, WSPlayOptions options)
    {
        var result = new List<WSQuestionData>();
        if(data == null || options == null || options.Content != WSQuestionContent.SingleCharacter) return result;

        var unique = new HashSet<string>(StringComparer.Ordinal);
        foreach(var question in data)
        {
            if(question == null || !question.Enabled || string.IsNullOrWhiteSpace(question.Character))
            {
                continue;
            }

            if(question.Difficulty < 1 || question.Difficulty > 3 || !MatchesScope(question, options))
            {
                continue;
            }

            string key = Key(question);
            if(new StringInfo(key).LengthInTextElements != 1 || !unique.Add(key))
            {
                continue;
            }

            result.Add(question);
        }

        return result;
    }

    private static void Shuffle(List<WSQuestionData> values, Random random)
    {
        for(int i = values.Count - 1; i > 0; i--)
        {
            int swap = random.Next(i + 1);
            (values[i], values[swap]) = (values[swap], values[i]);
        }
    }

    private static string Key(WSQuestionData question)
    {
        return question.Character.Trim().Normalize(NormalizationForm.FormC);
    }
}
