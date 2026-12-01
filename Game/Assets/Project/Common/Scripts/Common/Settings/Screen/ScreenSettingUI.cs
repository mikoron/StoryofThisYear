//------------------------------------
// ScreenSettingUI.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

//------------------------------------
// 画面モード設定
//------------------------------------
public class ScreenSettingUI : MonoBehaviour, ISettingPanel
{
    private int _index = 0;       // 選択要素
    private List<ScreenDisplayMode> modeTypes = new List<ScreenDisplayMode>();

    [SerializeField] private LocalizeText text;
    private List<KeyStringCommonName> modeText = new List<KeyStringCommonName>();
    private void Awake()
    {
        modeText.Add(KeyStringCommonName.KEY_SETTING_SCREEN_TEXT01);
        modeText.Add(KeyStringCommonName.KEY_SETTING_SCREEN_TEXT02);
        modeText.Add(KeyStringCommonName.KEY_SETTING_SCREEN_TEXT03);

        // 対象言語
        foreach(ScreenDisplayMode c in Enum.GetValues(typeof(ScreenDisplayMode)))
        {
            if(c == ScreenDisplayMode.NUM) break;
            modeTypes.Add(c);
        }

        _index = SaveSystemData.GetInstance.GetScreenMode();

        // 初期表示
        UpdateText();
    }

    public void Setup(UtilityCommonMenu tempSettings)
    {
    }

    public void OnUp()
    {
        _index = (_index + 1) % modeTypes.Count;
        UpdateText();
        SetScreenMode();

        SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);
    }

    public void OnDown()
    {
        _index = (_index - 1 + modeTypes.Count) % modeTypes.Count;
        UpdateText();
        SetScreenMode();

        SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);
    }

    // 画面モードを設定
    private void SetScreenMode()
    {
        SettingsManager.Instance.SetScreenMode(_index);
    }

    // テキストを更新
    private void UpdateText()
    {
        // 選ばれたインデックスをEnumにキャストしてManagerに渡す
        ScreenDisplayMode mode = (ScreenDisplayMode)_index;

        if(text) text.SetKey(modeText[_index].ToString());
    }
}