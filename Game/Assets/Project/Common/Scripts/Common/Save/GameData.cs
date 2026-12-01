//------------------------------------
// GameData.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

//------------------------------------
// ゲームの共通データ
//------------------------------------
[System.Serializable]
public class GlobalSaveData
{
    public AudioVolume Volume;  // 音量

    // 言語
    public string LanguageCode;

    // 解像度
    public int ScreenModeIndex;

    // ユーザー情報
    public string UserName; // ユーザー名

    // 初期値
    public void Init()
    {
        // マスター、BGM、SE
        Volume = new AudioVolume();
        Volume.Init();

        LanguageCode = LocalizeLanguageUtility.GetLocaleCode(GetSteamLanguageCode());

        ScreenModeIndex = (int)ScreenDisplayMode.FullScreen;        // 解像度
    }

    // Steamの設定から適切な言語コードを返す
    private LocalizeLanguage GetSteamLanguageCode()
    {
#if USE_STEAM
        // Steamworks.NETが初期化されているか確認
        if(SteamManager.Initialized)
        {
#if false
            // ゲームの設定している言語(SteamWorks > 言語から変更)
            string steamLang = Steamworks.SteamApps.GetCurrentGameLanguage();
#else
            // UI言語（ユーザーの母国語設定）を取得(Steam > 設定 > インターフェースから変更)
            string steamLang = Steamworks.SteamUtils.GetSteamUILanguage();
#endif
            Debug.Log(steamLang);

            // Steamの文字列をEnum（int）に変換
            switch(steamLang)
            {
                case "japanese" : return LocalizeLanguage.Japanese;
                case "english"  : return LocalizeLanguage.English;
                case "schinese" : return LocalizeLanguage.ChineseSimplified; // 簡体字
                case "tchinese" : return LocalizeLanguage.ChineseSimplified; // 繁体字(強制的に簡体字へ)
                case "koreana"  : return LocalizeLanguage.Korean;

                default:          return LocalizeLanguage.English;   // リストにない言語の場合
            }
        }
#endif
        return LocalizeLanguage.Japanese; //開発中や非Steam環境場合
    }
}

//------------------------------------
// ゲームの共通：音量
//------------------------------------
[System.Serializable]
public class AudioVolume
{
    public int master;
    public int bgm;
    public int se;

    public void Init()
    {
        int volumeNum = 3;

        master = Mathf.Min(volumeNum, AudioUtility.MAX_VALUE);
        bgm = Mathf.Min(volumeNum, AudioUtility.MAX_VALUE);
        se = Mathf.Min(volumeNum, AudioUtility.MAX_VALUE);
    }

    // 変更データを保存
    public void Save(int master, int bgm, int se)
    {
        this.master = master;
        this.bgm = bgm;
        this.se = se;
    }
}

//------------------------------------
// 今作用のセーブ情報
//------------------------------------
[System.Serializable]
public class OriginalSaveData
{
    public bool WSTutorialCompleted;

    // 初期値
    public void Init()
    {
        WSTutorialCompleted = false;
    }

    // 1.1.0追加データ
    public void InitVersion_1_1_0()
    {
    }

    // ロード後の安全確認
    public void Validate()
    {
    }
}
