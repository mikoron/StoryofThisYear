using System;
using UnityEngine;

/// <summary>プレイヤーが変更する選択内容。SOやシーンオブジェクトへの参照を持たない。</summary>
[Serializable]
public sealed class WSPlayOptions
{
    [SerializeField] private WSQuestionContent content;
    [SerializeField] private int maximumQuestions;
    [SerializeField] private WSTimeLimitOption timeLimit;
    [SerializeField] private int lives;
    [SerializeField] private WSAnswerLimitOption answerLimit;
    [SerializeField] private WSPlayDifficulty scope;
    [SerializeField] private WSPlayFormat format;
    [SerializeField] private string kankenGrade;

    public WSPlayDifficulty Scope
    {
        get => scope;
        set => scope = Validate(value);
    }

    public WSPlayFormat Format
    {
        get => format;
        set => format = Validate(value);
    }

    public string KankenGrade
    {
        get => kankenGrade;
        set => kankenGrade = value ?? "";
    }

    public WSQuestionContent Content
    {
        get => content;
        set => content = Validate(value);
    }

    public int MaximumQuestions
    {
        get
        {
            if(format == WSPlayFormat.Endurance) return Math.Clamp(maximumQuestions, 1, 100);

            return Math.Max(1, maximumQuestions);
        }
        set => maximumQuestions = Math.Max(1, value);
    }

    public WSTimeLimitOption TimeLimit
    {
        get
        {
            if(format == WSPlayFormat.Endurance) return WSTimeLimitOption.Unlimited;

            return timeLimit;
        }
        set => timeLimit = Validate(value);
    }

    public int Lives
    {
        get => lives;
        set => lives = Math.Max(1, value);
    }

    public WSAnswerLimitOption AnswerLimitOption
    {
        get => answerLimit;
        set => answerLimit = Validate(value);
    }

    public float TimeLimitSeconds => (int)TimeLimit;
    public int AnswerLimit => answerLimit == WSAnswerLimitOption.Unlimited ? -1 : Math.Max(1, (int)answerLimit);

    public WSPlayOptions(WSPlaySettings defaults)
    {
        if(defaults == null)
        {
            throw new ArgumentNullException(nameof(defaults));
        }

        Content = defaults.Content;
        MaximumQuestions = defaults.MaximumQuestions;
        TimeLimit = defaults.TimeLimitOption;
        Lives = defaults.Lives;
        AnswerLimitOption = defaults.AnswerLimitOption;
        Scope = defaults.Scope;
        Format = defaults.Format;
        KankenGrade = defaults.KankenGrade;
        if(Format == WSPlayFormat.Endurance)
        {
            MaximumQuestions = defaults.EnduranceQuestionLimit;
        }
    }

    private WSPlayOptions(WSPlayOptions source)
    {
        Content = source.Content;
        MaximumQuestions = source.MaximumQuestions;
        TimeLimit = source.TimeLimit;
        Lives = source.Lives;
        AnswerLimitOption = source.AnswerLimitOption;
        Scope = source.Scope;
        Format = source.Format;
        KankenGrade = source.KankenGrade;
    }

    public WSPlayOptions Copy()
    {
        return new WSPlayOptions(this);
    }

    private static T Validate<T>(T value) where T : struct, Enum
    {
        if(!Enum.IsDefined(typeof(T), value))
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        return value;
    }
}
