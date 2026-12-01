using TMPro;

/// <summary>
/// モード選択とゲーム内プレートで同じ表示キーを使用
/// </summary>
public static class WSModeLabels
{
    // 出題範囲を設定
    public static void SetScope(TMP_Text text, WSPlayOptions options)
    {
        if(options.Scope == WSPlayDifficulty.Kanken)
        {
            SetGrade(text, options.KankenGrade);
            return;
        }

        WSLocalizedText.Set(text, GetScopeKey(options.Scope));
    }

    public static void SetGrade(TMP_Text text, string grade)
    {
        string normalized = WSQuestionSelector.NormalizeGrade(grade);
        if(normalized.StartsWith("準", System.StringComparison.Ordinal))
        {
            WSLocalizedText.Set(text, "KEY_WS_KANKEN_PRE_GRADE_FORMAT", normalized.Substring(1));
        }
        else
        {
            WSLocalizedText.Set(text, "KEY_WS_KANKEN_GRADE_FORMAT", normalized);
        }
    }

    public static string GetFormatKey(WSPlayFormat format)
    {
        if(format == WSPlayFormat.Endurance) return "KEY_WS_FORMAT_ENDURANCE";

        return "KEY_WS_FORMAT_NORMAL";
    }

    public static KeyStringWsName GetScopeKey(WSPlayDifficulty scope)
    {
        switch(scope)
        {
            case WSPlayDifficulty.Easy:         return KeyStringWsName.KEY_WS_DIFFICULTY_EASY;
            case WSPlayDifficulty.Normal:       return KeyStringWsName.KEY_WS_DIFFICULTY_NORMAL;
            case WSPlayDifficulty.Hard:         return KeyStringWsName.KEY_WS_DIFFICULTY_HARD;
            case WSPlayDifficulty.Expert:       return KeyStringWsName.KEY_WS_DIFFICULTY_EXPERT;
            case WSPlayDifficulty.Kanken:       return KeyStringWsName.KEY_WS_NONE;
            case WSPlayDifficulty.Confusable:   return KeyStringWsName.KEY_WS_NONE;
            default:                            return KeyStringWsName.KEY_WS_DIFFICULTY_RANDOM;
        }
    }

    public static KeyStringWsName GetHelpKey(WSPlayDifficulty scope)
    {
        switch(scope)
        {
            case WSPlayDifficulty.Easy:         return KeyStringWsName.KEY_WS_DIFFICULTY_EASY_HELP;
            case WSPlayDifficulty.Normal:       return KeyStringWsName.KEY_WS_DIFFICULTY_NORMAL_HELP;
            case WSPlayDifficulty.Hard:         return KeyStringWsName.KEY_WS_DIFFICULTY_HARD_HELP;
            case WSPlayDifficulty.Expert:       return KeyStringWsName.KEY_WS_DIFFICULTY_EXPERT_HELP;
            case WSPlayDifficulty.Kanken:       return KeyStringWsName.KEY_WS_NONE;
            case WSPlayDifficulty.Confusable:   return KeyStringWsName.KEY_WS_NONE;
            default:                            return KeyStringWsName.KEY_WS_DIFFICULTY_RANDOM_HELP;
        }
    }
}
