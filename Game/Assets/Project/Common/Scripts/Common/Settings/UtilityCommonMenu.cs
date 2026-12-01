//------------------------------------
// UtilityCommonMenu.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;

//------------------------------------
// 設定データ
//------------------------------------
[Serializable]
public class UtilityCommonMenu
{
    // サウンド
    public int MasterVolume;
    public int BgmVolume;
    public int SeVolume;

    // 言語
    public string LanguageCode;

    // 解像度
    public int ScreenMode;

    // SaveSystemDataから値をコピー
    public void Copy(GameData source)
    {
        // Sound
        MasterVolume = source.GlobalData.Volume.master;
        BgmVolume = source.GlobalData.Volume.bgm;
        SeVolume = source.GlobalData.Volume.se;

        // Language
        LanguageCode = source.GlobalData.LanguageCode;

        // Screen
        ScreenMode = source.GlobalData.ScreenModeIndex;
    }

    // SaveSystemDataから値を適用
    public void Apply(GameData dest)
    {
        dest.GlobalData.Volume.master = MasterVolume;
        dest.GlobalData.Volume.bgm = BgmVolume;
        dest.GlobalData.Volume.se = SeVolume;
        dest.GlobalData.LanguageCode = LanguageCode;

        // Sound
        dest.GlobalData.Volume.master = MasterVolume;
        dest.GlobalData.Volume.bgm = BgmVolume;
        dest.GlobalData.Volume.se = SeVolume;

        // Language
        dest.GlobalData.LanguageCode = LanguageCode;

        // Screen
        dest.GlobalData.ScreenModeIndex = ScreenMode;
    }

    // 値が変更されたかチェック
    public bool IsModify(GameData current)
    {
        // ひとつでも違えば true (変更あり) を返す
        if(MasterVolume != current.GlobalData.Volume.master) return true;
        if(BgmVolume != current.GlobalData.Volume.bgm) return true;
        if(SeVolume != current.GlobalData.Volume.se) return true;

        if(LanguageCode != current.GlobalData.LanguageCode) return true;

        if(ScreenMode != current.GlobalData.ScreenModeIndex) return true;

        return false; // 全て同じなら変更なし
    }

    // 自分自身のコピーを作成
    public UtilityCommonMenu Clone()
    {
        return (UtilityCommonMenu)this.MemberwiseClone();
    }
}

// 設定共通処理
public interface ISettingPanel
{
    void Setup(UtilityCommonMenu tempSettings);
}