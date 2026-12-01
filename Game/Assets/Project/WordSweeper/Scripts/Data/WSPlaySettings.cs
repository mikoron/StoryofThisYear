using System;
using UnityEngine;

public enum WSQuestionContent
{
    [InspectorName("1文字")]
    SingleCharacter,
    [InspectorName("単語（今後対応）")]
    Word
}

// 学習範囲と盤面の判別難易度は別々に管理
public enum WSPlayDifficulty
{
    [InspectorName("ランダム")]
    Random,
    [InspectorName("かんたん")]
    Easy,
    [InspectorName("ふつう")]
    Normal,
    [InspectorName("むずかしい")]
    Hard,
    [InspectorName("おに")]
    Expert,
    [InspectorName("漢検級別（追加公開用）")]
    Kanken,
    [InspectorName("まぎらわしい文字（追加公開用）")]
    Confusable
}

public enum WSPlayFormat
{
    [InspectorName("通常")] Normal,
    [InspectorName("とことん（最大100問）")] Endurance
}

public enum WSTimeLimitOption
{
//    [InspectorName("2分")]
//    TwoMinutes = 120,
    [InspectorName("3分")]
    ThreeMinutes = 180,
    [InspectorName("5分")]
    FiveMinutes = 300,
    [InspectorName("10分")]
    TenMinutes = 600,
    [InspectorName("無限")]
    Unlimited = 0
}

public enum WSAnswerLimitOption
{
    [InspectorName("0（最初の誤答でダメージ）")]
    FirstMistake = 0,
    [InspectorName("3回")]
    ThreeAttempts = 3,
    [InspectorName("5回")]
    FiveAttempts = 5,
    [InspectorName("無限")]
    Unlimited = -1
}

/// <summary>プレイ初期値・出題配分・盤面・文字表示・ヒントをまとめた設定。実行中に書き換えない。</summary>
[CreateAssetMenu(menuName = "WordSweeper/Play Settings", fileName = "WSPlaySettings")]
public sealed class WSPlaySettings : ScriptableObject
{
    [Serializable]
    public sealed class Level
    {
        [SerializeField, Min(1)] private int columns = 10;
        [SerializeField, Min(1)] private int rows = 10;
        [SerializeField, Range(0, 100)] private float minePercent = 20;
        public int Columns => Mathf.Clamp(columns, 1, 100);
        public int Rows => Mathf.Clamp(rows, 1, 100);
        public float MinePercent => float.IsNaN(minePercent) ? 20 : Mathf.Clamp(minePercent, 0, 100);
        // 四捨五入し、初手の周囲8マスを保証できる上限で制限する。
        public int MineCount => GetMineCount(MinePercent);

        public int GetMineCount(float percent)
        {
            return Mathf.Clamp(Mathf.RoundToInt(Columns * Rows * percent / 100f), 0, WSMineBoard.MaximumMineCount(Columns, Rows));
        }

        public Level(int size)
        {
            columns = rows = size;
        }
    }

    /// <summary>文字レベル別の盤面候補。数値はLevelsの1始まりの番号。</summary>
    [Serializable]
    public sealed class BoardSizeRule
    {
        [SerializeField] private WSPlayDifficulty scope;
        [SerializeField] private int[] level1;
        [SerializeField] private int[] level2;
        [SerializeField] private int[] level3;
        public WSPlayDifficulty Scope => scope;

        public BoardSizeRule(WSPlayDifficulty scope, int[] level1, int[] level2, int[] level3)
        {
            this.scope = scope;
            this.level1 = level1;
            this.level2 = level2;
            this.level3 = level3;
        }

        public int SelectLevel(int characterLevel, System.Random random)
        {
            int[] candidates = level1;
            if(characterLevel == 2)
            {
                candidates = level2;
            }
            else if(characterLevel >= 3)
            {
                candidates = level3;
            }

            if(candidates == null || candidates.Length == 0) return characterLevel;

            return candidates[random.Next(candidates.Length)];
        }
    }

    /// <summary>開始問番号以降に適用する地雷率。問番号は1から数える。</summary>
    [Serializable]
    public sealed class QuestionMineRate
    {
        [SerializeField, Min(1)] private int startQuestion = 1;
        [SerializeField, Range(0, 100)] private float minePercent = 20;
        public int StartQuestion => Mathf.Max(1, startQuestion);
        public float MinePercent => float.IsNaN(minePercent) ? 20 : Mathf.Clamp(minePercent, 0, 100);

        public QuestionMineRate(int startQuestion, float minePercent)
        {
            this.startQuestion = startQuestion;
            this.minePercent = minePercent;
        }
    }


    [Header("出題")]
    [Tooltip("単語は将来用。現在の出題処理は1文字のみ対応。")]
    [SerializeField] private WSQuestionContent content;

    [SerializeField, Min(1)] private int maximumQuestions = 10;
    [SerializeField] private WSPlayDifficulty scope;
    [SerializeField] private WSPlayFormat format;
    [SerializeField] private string kankenGrade = "10";

    [Header("追加モードの公開設定")]
    [SerializeField] private bool showKankenMode;
    [SerializeField] private bool showConfusableMode;
    [SerializeField] private bool showEnduranceMode;
    [SerializeField, Range(1, 100)] private int enduranceQuestionLimit = 100;

    public WSPlayDifficulty Scope => scope;
    public WSPlayFormat Format => format;
    public string KankenGrade => kankenGrade;
    public bool ShowKankenMode => showKankenMode;
    public bool ShowConfusableMode => showConfusableMode;
    public bool ShowEnduranceMode => showEnduranceMode;
    public int EnduranceQuestionLimit => Mathf.Clamp(enduranceQuestionLimit, 1, 100);

    [Header("ゲーム進行")]
    [SerializeField] private WSTimeLimitOption timeLimit = WSTimeLimitOption.FiveMinutes;
    [SerializeField, Min(1)] private int lives = 3;
    [Tooltip("First Mistakeは最初の誤答でダメージ。Three/Fiveは解答可能な総回数。")]
    [SerializeField] private WSAnswerLimitOption answerLimit = WSAnswerLimitOption.ThreeAttempts;

    public WSTimeLimitOption TimeLimitOption => timeLimit;
    public WSAnswerLimitOption AnswerLimitOption => answerLimit;
    [Header("ヒント")]
    [SerializeField, Min(1)] private int wrongAnswersForHint = 2;
    public int WrongAnswersForHint => Mathf.Max(1, wrongAnswersForHint);

    public WSQuestionContent Content => content;

    public int MaximumQuestions => Math.Max(1, maximumQuestions);
    // 0秒は時間無限、解答回数-1は回数無限という進行側の値へ変換する。
    public float TimeLimitSeconds => (int)timeLimit;
    public int Lives => Math.Max(1, lives);
    public int AnswerLimit => answerLimit == WSAnswerLimitOption.Unlimited ? -1 : Math.Max(1, (int)answerLimit);

    [Header("盤面・文字表示")]
    [SerializeField] private Level[] levels =
    {
        new Level(10),
        new Level(15),
        new Level(20)
    };
    [Header("モード・文字レベル別の盤面候補")]
    [Tooltip("候補はLevelsの番号（1始まり）。例：1,2なら10×10と15×15を同じ確率で抽選。")]
    [SerializeField] private BoardSizeRule[] boardSizeRules =
    {
        new BoardSizeRule(WSPlayDifficulty.Easy, new[] { 1 }, new[] { 1 }, new[] { 1 }),
        new BoardSizeRule(WSPlayDifficulty.Normal, new[] { 1 }, new[] { 1, 2 }, new[] { 2 }),
        new BoardSizeRule(WSPlayDifficulty.Hard, new[] { 2 }, new[] { 2 }, new[] { 2 }),
        new BoardSizeRule(WSPlayDifficulty.Expert, new[] { 2 }, new[] { 2, 3 }, new[] { 3 })
    };

    [Header("問数ごとの地雷率")]
    [Tooltip("開始問番号以降はこの割合を優先。空の場合は各レベルの地雷率を使用。")]
    [SerializeField] private QuestionMineRate[] questionMineRates =
    {
        new QuestionMineRate(1, 15),
        new QuestionMineRate(4, 18),
        new QuestionMineRate(8, 20)
    };

    [SerializeField, Range(0.1f, 2)] private float minimumLetterScale = 0.8f;
    [SerializeField, Range(0.1f, 2)] private float maximumLetterScale = 1.3f;
    public float MinimumLetterScale => Mathf.Clamp(minimumLetterScale, 0.1f, MaximumLetterScale);
    public float MaximumLetterScale => Mathf.Clamp(maximumLetterScale, 0.1f, 2);

    public float GetMinePercent(int difficulty, int questionNumber)
    {
        float percent = GetLevel(difficulty)?.MinePercent ?? 20;
        int latestStart = 0;
        questionNumber = Mathf.Max(1, questionNumber);
        if(questionMineRates == null) return percent;

        // Inspectorで並べ替えられても、該当する直近の開始問を選ぶ。
        foreach(var rate in questionMineRates)
        {
            if(rate == null || rate.StartQuestion > questionNumber || rate.StartQuestion < latestStart) continue;

            latestStart = rate.StartQuestion;
            percent = rate.MinePercent;
        }

        return percent;
    }

    public int GetMineCount(int difficulty, int questionNumber)
    {
        var level = GetLevel(difficulty);
        if(level == null) return 0;

        return level.GetMineCount(GetMinePercent(difficulty, questionNumber));
    }

    // 問題の生成時に一度だけ呼ぶ。表示更新では再抽選しない。
    public Level SelectBoardLevel(WSPlayDifficulty scope, WSQuestionData question, System.Random random)
    {
        if(question == null) return GetLevel(1);

        if(random == null) throw new ArgumentNullException(nameof(random));

        WSPlayDifficulty boardScope = scope;
        if(scope == WSPlayDifficulty.Random || scope == WSPlayDifficulty.Kanken || scope == WSPlayDifficulty.Confusable)
        {
            if(question.CharacterType == WSCharacterType.Hiragana || question.CharacterType == WSCharacterType.Katakana)
            {
                boardScope = WSPlayDifficulty.Easy;
            }
            else
            {
                switch(question.LearningStage)
                {
                    case WSLearningStage.Elementary:
                        boardScope = WSPlayDifficulty.Normal;
                        break;
                    case WSLearningStage.JuniorHigh:
                        boardScope = WSPlayDifficulty.Hard;
                        break;
                    case WSLearningStage.HighSchool:
                        boardScope = WSPlayDifficulty.Expert;
                        break;
                }
            }
        }

        if(boardSizeRules != null)
        {
            foreach(var rule in boardSizeRules)
            {
                if(rule == null || rule.Scope != boardScope) continue;

                return GetLevel(rule.SelectLevel(question.Difficulty, random));
            }
        }

        return GetLevel(question.Difficulty);
    }

    public int GetMineCount(Level boardLevel, int characterLevel, int questionNumber)
    {
        if(boardLevel == null) return 0;

        return boardLevel.GetMineCount(GetMinePercent(characterLevel, questionNumber));
    }

    public Level GetLevel(int difficulty) => levels == null || levels.Length == 0 ? null : levels[Mathf.Clamp(difficulty - 1, 0, levels.Length - 1)];
}
