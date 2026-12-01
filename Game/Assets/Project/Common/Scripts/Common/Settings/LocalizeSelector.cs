//------------------------------------
// LocalizeSelector.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

//------------------------------------
// 言語選択
//------------------------------------
public class LocalizeSelector : MonoBehaviour, ISettingPanel
{
    private UtilityCommonMenu editingData;

    private int presetIndex = 0;       // 選択要素
    private List<LocalizeLanguage> presetModes = new List<LocalizeLanguage>();
    
    [SerializeField] private TextMeshProUGUI text;

    private void Awake()
    {
        // 対象言語
        foreach(LocalizeLanguage c in Enum.GetValues(typeof(LocalizeLanguage)))
        {
            if(c == LocalizeLanguage.Num) break;
            presetModes.Add(c);
        }

        // セーブデータからIDを取得
        presetIndex = presetModes.IndexOf(LocalizeLanguageUtility.GetLocaleType(SaveSystemData.GetInstance.GetLanguage()));

        // 初期表示
        UpdateLanguage();
    }

    public void Setup(UtilityCommonMenu tempSettings)
    {
        editingData = tempSettings;

        // 現在のモードがプリセット内にあれば、インデックスを合わせる
        if(presetModes.Contains(LocalizeLanguageUtility.GetLocaleType(editingData.LanguageCode)))
        {
            presetIndex = presetModes.IndexOf(LocalizeLanguageUtility.GetLocaleType(editingData.LanguageCode));
        }
        else
        {
            presetIndex = 0; // Customからボタンを押したときの開始位置
        }

        // テキスト反映
        UpdateLanguage();
    }

    public void OnUp()
    {
        presetIndex = (presetIndex + 1) % presetModes.Count;

        UpdateLanguage();
        SetLanguageCode();

        SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);
    }

    public void OnDown()
    {
        presetIndex = (presetIndex - 1 + presetModes.Count) % presetModes.Count;
        
        UpdateLanguage();
        SetLanguageCode();

        SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);
    }

    // 編集データを設定
    private void SetLanguageCode()
    {
        SettingsManager.Instance.SetLanguageCode((LocalizeLanguage)presetIndex);
    }

    // 言語の更新
    private void UpdateLanguage()
    {
        LocalizeLanguage current = presetModes[presetIndex];

        // 言語切り替え
        TextManager.ChangeLanguage(LocalizeLanguageUtility.GetLocaleCode(current));

        // テキスト更新
        text.SetText(LocalizeLanguageUtility.GetLanguageName(current));

        // 言語に応じたフォントデータを取得
        // TODO:ローカライズ対応によりフォント関係をオミット
#if false
        text.font = FontManager.GetFont(TextManager.CurrentLanguage);
#endif
    }
}
