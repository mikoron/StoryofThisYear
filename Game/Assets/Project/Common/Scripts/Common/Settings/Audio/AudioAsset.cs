using UnityEngine;

public enum AudioID : int
{
    NONE = 0,   // なし

    //-------------------------------
    // BGM
    //-------------------------------
    BGM_TITLE    = 10001,       // タイトル

    //-------------------------------
    // SE
    //-------------------------------
    // UI操作
    SE_DECIDE = 20001,               // 決定
    SE_CANCEL,                       // キャンセル
    SE_DISABLED,                     // 無効
    SE_SELECT,                       // 選択音

    // ワードスイーパー
    SE_WS_OPEN = 32001,              // マス開く
    SE_WS_FLAG_PLACE,                // 旗配置 
    SE_WS_FLAG_REMOVE,               // 旗削除
    SE_WS_CORRECT,                   // 正解
    SE_WS_MINE,                      // 地雷
    SE_WS_WRONG,                     // 解答の誤答

    SE_WS_ANSWER_SHOW,       // アンサー結果の帯が入る
    SE_WS_RESULT_CLEAR,      // クリアのリザルト表示
    SE_WS_RESULT_GAMEOVER,   // ゲームオーバーのリザルト表示
    SE_WS_TIME_TICK = 32010,  // 残り5秒からのカウント音（素材は後から登録）
}

[System.Serializable]
public class AudioAsset
{
    public AudioID id;                   // 固定ID
    public AudioClip clip;               // 実際の音
    public AudioType type;               // BGM or SE
}
