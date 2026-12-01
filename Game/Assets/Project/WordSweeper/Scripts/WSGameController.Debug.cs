using System;
using UnityEngine;

/// <summary>
/// ゲームループ確認用デバッグ用処理
/// 盤面と文字判定は後から通知APIへ接続
/// </summary>
public partial class WSGameController
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [SerializeField] private bool showDebugGUI = false;

    // 画面確認用のサンプル結果。通常の終了演出を経由せず表示する。
    public void DebugShowResult(bool clear)
    {
        if(IsBoardAnimating) return;

        if(resultEffect != null)
        {
            resultEffect.Cancel();
        }

        IsResultAnimating = false;
        // 強制リザルトは、ライフ切れ無視設定に関係なく通常ルールで作る。
        bool ignoreLifeDepleted = Session.DebugIgnoreLifeDepleted;
        Session.DebugIgnoreLifeDepleted = false;
        Session.StartGame(ConfiguredTimeLimit, ConfiguredAnswerLimit, ConfiguredQuestionCount, ConfiguredLives);
        Session.Tick(Session.TimeLimit * (205f / WSGameSession.DefaultTimeLimit));
        int correctCount = clear ? Session.TotalQuestions : Math.Min(3, Session.TotalQuestions - 1);
        for(int i = 0; i < correctCount; i++)
        {
            if(clear)
            {
                Session.RecordWrongAnswer();
            }

            Session.ResolveQuestion(true);
            Session.NextQuestion();
        }

        if(!clear)
        {
            for(int i = 0; i < Math.Min(ConfiguredLives, Session.TotalQuestions); i++)
            {
                Session.ResolveQuestion(false);
                Session.NextQuestion();
            }

            // 問数よりライフが多い設定でも、強制ゲームオーバーを表示できる。
            Session.DebugForceGameOver();
        }

        Session.DebugIgnoreLifeDepleted = ignoreLifeDepleted;
        GameFinished?.Invoke(Session);
    }

    private void OnGUI()
    {
        if(!showDebugGUI) return;

        if(Session.State == WSGameState.Result) return;

        if(IsResultAnimating || IsBoardAnimating) return;

        // 表示サイズ
        float scale = Mathf.Min(Screen.width / 640f, Screen.height / 480f);
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 640 * scale) / 2, (Screen.height - 480 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
        // ゲーム中は左上に簡易情報を表示
        if(Session.State == WSGameState.Playing || Session.State == WSGameState.QuestionResult)
        {
            GUILayout.BeginArea(new Rect(10, 130, 170, 330), GUI.skin.box);
            Session.DebugIgnoreLifeDepleted = GUILayout.Toggle(
                Session.DebugIgnoreLifeDepleted,
                "ライフ0でも継続");
            GUILayout.Label("左：開く\n右：フラグ");
            GUILayout.Label($"第{Session.CurrentQuestion}問\nライフ{Session.Lives}");
            if(Session.State == WSGameState.Playing)
            {
                if(GUILayout.Button("正解", GUILayout.Height(40)))
                {
                    OnCorrectAnswer();
                }

                if(GUILayout.Button("不正解", GUILayout.Height(40)))
                {
                    OnMineHit();
                }

                if(GUILayout.Button("ゲームクリア", GUILayout.Height(40)))
                {
                    DebugShowResult(true);
                }

                if(GUILayout.Button("ゲームオーバー", GUILayout.Height(40)))
                {
                    DebugShowResult(false);
                }
            }
            else
            {
                GUILayout.Label(Session.LastQuestionCorrect ? "正解！" : "地雷！");
            }

            GUILayout.EndArea();
            GUI.matrix = oldMatrix;
            return;
        }

        // タイトル画面と結果画面
        GUILayout.BeginArea(new Rect(40, 35, 560, 410), GUI.skin.box);
        GUILayout.Label("文字スイーパー / ゲームループ試作");
        GUILayout.Space(18);
        // ゲーム開始前のタイトル画面
        if(Session.State == WSGameState.Title)
        {
            GUILayout.Label($"全{ConfiguredQuestionCount}問 / {ConfiguredTimeLimit:0.#}秒 / ライフ{ConfiguredLives}");
            GUILayout.Label("現在は仮ボタンで進行を確認します。");
            GUILayout.Space(25);
            if(GUILayout.Button("ゲーム開始", GUILayout.Height(55)))
            {
                StartGame();
                BeginTiming();
            }
        }
        else if(Session.State == WSGameState.Result)
        {
            GUILayout.Label(Session.EndReason == WSEndReason.Cleared ? "クリア！" : "ゲームオーバー");
            if(Session.EndReason != WSEndReason.Cleared)
            {
                GUILayout.Label(Session.EndReason == WSEndReason.TimeExpired ? "時間切れ" : "ライフ0");
            }

            GUILayout.Label($"スコア：{Session.Score:N0}点");
            GUILayout.Label($"正解：{Session.CorrectAnswers} / {Session.TotalQuestions}   終了した問題：{Session.CompletedQuestions}");
            GUILayout.Label($"残り時間：{Mathf.FloorToInt(Session.RemainingTime)}秒   地雷：{Session.MinesHit}回");
            GUILayout.Space(20);
            if(GUILayout.Button("再挑戦", GUILayout.Height(50)))
            {
                StartGame();
                BeginTiming();
            }

            if(GUILayout.Button("タイトルへ", GUILayout.Height(40)))
            {
                Session.ReturnToTitle();
            }
        }
        else
        {
            GUILayout.Label($"第{Session.CurrentQuestion}問 / {Session.TotalQuestions}    残り{Mathf.CeilToInt(Session.RemainingTime)}秒");
            GUILayout.Label($"ライフ：{Session.Lives}    正解：{Session.CorrectAnswers}    獲得点：{Session.Score:N0}");
            GUILayout.Space(30);
            if(Session.State == WSGameState.QuestionResult)
            {
                GUILayout.Label(Session.LastQuestionCorrect ? "正解！ 次の問題へ…" : "地雷！ 次の問題へ…");
            }
            else
            {
                GUILayout.Label("盤面・文字判定は次の工程で接続します。");
                if(GUILayout.Button("正解（仮）", GUILayout.Height(60)))
                {
                    OnCorrectAnswer();
                }

                if(GUILayout.Button("地雷（仮）", GUILayout.Height(60)))
                {
                    OnMineHit();
                }
            }
        }

        GUILayout.EndArea();
        GUI.matrix = oldMatrix;
    }
#endif // DEBUG

}
