using System;

public enum WSGameState
{
    Title,
    Playing,
    QuestionResult,
    Result
}

public enum WSEndReason
{
    None,
    Cleared,
    TimeExpired,
    LifeDepleted
}

/// <summary>
/// 文字・盤面・Unityから独立したゲーム進行。演出中は時計を止める
/// </summary>
public sealed class WSGameSession
{
    public const int QuestionCount = 10;
    public const int InitialLives = 3;
    public const float DefaultTimeLimit = 300f;
    public float TimeLimit { get; private set; } = DefaultTimeLimit;
    public float ElapsedTime { get; private set; }
    public bool HasTimeLimit => TimeLimit > 0;
    public bool HasAnswerLimit => AnswerLimit >= 0;
    public int TotalQuestions { get; private set; } = QuestionCount;
    public int StartingLives { get; private set; } = InitialLives;
    public WSGameState State { get; private set; }
    public WSEndReason EndReason { get; private set; }
    public int CompletedQuestions { get; private set; }
    public int CurrentQuestion => Math.Min(CompletedQuestions + 1, TotalQuestions);
    public int CorrectAnswers { get; private set; }
    public int AnswerLimit { get; private set; } = 3;
    public int WrongAnswersThisQuestion { get; private set; }
    public int RemainingAttempts => HasAnswerLimit ? Math.Max(0, AnswerLimit - WrongAnswersThisQuestion) : -1;
    public int TotalAnswers { get; private set; }
    public float Accuracy => TotalAnswers == 0 ? 0 : 100f * CorrectAnswers / TotalAnswers;
    public int Lives { get; private set; } = InitialLives;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // リトライ時も保持する、検証専用のライフ切れ無視設定。
    public bool DebugIgnoreLifeDepleted { get; set; }

    public void DebugForceGameOver()
    {
        Lives = 0;
        Finish(WSEndReason.LifeDepleted);
    }
#endif

    public int MinesHit { get; private set; }
    public float RemainingTime { get; private set; } = DefaultTimeLimit;
    public bool LastQuestionCorrect { get; private set; }
    public int ConsecutivePerfectAnswers { get; private set; }
    public int LastQuestionScore { get; private set; }
    public int QuestionScore { get; private set; }

    // 連続ボーナスは整数の100点刻みとし、浮動小数点による端数を避ける。
    public float PerfectAnswerMultiplier => 1f + ConsecutivePerfectAnswers * 0.1f;

    public int TimeBonus
    {
        get
        {
            if(!HasTimeLimit) return 0;

            if(EndReason == WSEndReason.Cleared) return (int)Math.Floor(RemainingTime);

            if(EndReason == WSEndReason.LifeDepleted || EndReason == WSEndReason.TimeExpired)
            {
                return (int)Math.Floor(RemainingTime * 0.5f);
            }

            return 0;
        }
    }

    public int Score => QuestionScore + TimeBonus;

    public void StartGame(float timeLimit = DefaultTimeLimit, int answerLimit = 3, int questionCount = QuestionCount, int lives = InitialLives)
    {
        if(timeLimit < 0 || float.IsNaN(timeLimit) || float.IsInfinity(timeLimit))
        {
            throw new ArgumentOutOfRangeException(nameof(timeLimit));
        }

        if(questionCount < 1) throw new ArgumentOutOfRangeException(nameof(questionCount));

        if(lives < 1) throw new ArgumentOutOfRangeException(nameof(lives));

        TotalQuestions = questionCount;
        StartingLives = lives;
        AnswerLimit = answerLimit < 0 ? -1 : Math.Max(1, answerLimit);
        WrongAnswersThisQuestion = 0;
        TimeLimit = timeLimit;
        CompletedQuestions = CorrectAnswers = MinesHit = 0;
        TotalAnswers = 0;
        ConsecutivePerfectAnswers = 0;
        LastQuestionScore = 0;
        QuestionScore = 0;
        Lives = StartingLives;
        ElapsedTime = 0;
        RemainingTime = TimeLimit;
        LastQuestionCorrect = false;
        EndReason = WSEndReason.None;
        State = WSGameState.Playing;
    }

    // 更新
    public void Tick(float seconds)
    {
        if(State != WSGameState.Playing || seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds))
        {
            return;
        }

        ElapsedTime += HasTimeLimit ? Math.Min(seconds, RemainingTime) : seconds;

        if(!HasTimeLimit) return;

        RemainingTime = Math.Max(0, RemainingTime - seconds);
        if(RemainingTime == 0)
        {
            Finish(WSEndReason.TimeExpired);
        }
    }

    // 誤答は呼ばずに継続
    // 正解判定・地雷判定側から一度だけ通知
    public void ResolveQuestion(bool correct, bool hitMine = true, bool retryFailedQuestion = false)
    {
        if(State != WSGameState.Playing) return;

        LastQuestionCorrect = correct;
        if(correct || !retryFailedQuestion)
        {
            CompletedQuestions++;
        }
        if(correct)
        {
            CorrectAnswers++;
            TotalAnswers++;
            if(WrongAnswersThisQuestion == 0)
            {
                ConsecutivePerfectAnswers++;
            }
            else
            {
                ConsecutivePerfectAnswers = 0;
            }

            LastQuestionScore = 1000 + ConsecutivePerfectAnswers * 100;
            QuestionScore += LastQuestionScore;
        }
        else
        {
            ConsecutivePerfectAnswers = 0;
            LastQuestionScore = 0;
            if(hitMine)
            {
                MinesHit++;
            }

            // 地雷と解答回数切れはどちらもダメージ。地雷数のみ区別する。
            bool consumeLife = true;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            consumeLife = !DebugIgnoreLifeDepleted;
#endif
            // デバッグ設定が有効なら、ライフを消費しない。
            if(consumeLife)
            {
                Lives = Math.Max(0, Lives - 1);
            }
        }

        // 練習の失敗は問題を完了させず、通常の退場演出から同じ問へ戻す。
        if(retryFailedQuestion && !correct)
        {
            State = WSGameState.QuestionResult;
            return;
        }

        if(Lives == 0)
        {
            Finish(WSEndReason.LifeDepleted);
        }
        else if(CompletedQuestions >= TotalQuestions)
        {
            Finish(WSEndReason.Cleared);
        }
        else
        {
            State = WSGameState.QuestionResult;
        }
    }

    // ライフ0の表示・ダメージ演出後、再出題の直前に呼ぶ。
    public void RestoreLivesForRetry()
    {
        if(State != WSGameState.QuestionResult || LastQuestionCorrect || Lives > 0) return;

        Lives = StartingLives;
    }

    public void NextQuestion()
    {
        if(State == WSGameState.QuestionResult)
        {
            WrongAnswersThisQuestion = 0;
            State = WSGameState.Playing;
        }
    }

    public void RecordWrongAnswer()
    {
        if(State == WSGameState.Playing && (!HasAnswerLimit || RemainingAttempts > 0))
        {
            TotalAnswers++;
            WrongAnswersThisQuestion++;
            ConsecutivePerfectAnswers = 0;
        }
    }

    public void ReturnToTitle()
    {
        State = WSGameState.Title;
    }

    private void Finish(WSEndReason reason)
    {
        EndReason = reason;
        State = WSGameState.Result;
    }
}
