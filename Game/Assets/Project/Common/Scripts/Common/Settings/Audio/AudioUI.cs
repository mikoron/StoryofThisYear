//------------------------------------
// AudioUI.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using UnityEngine.Audio;

//------------------------------------
// オーディオの共通変数
//------------------------------------
public static class AudioUtility
{
    public const int DefaultValue = 3;
    public const int MIN_VALUE = 0;          // 最小表示数
    public const int MAX_VALUE = 5;          // 最大表示数

    private const float MIN_DB = -80f;                   // オーディオミキサーの最小の値
    private const float GLOBAL_VOLUME_MULTIPLIER = 0.5f; // 全体の音量(初期割合)

    // 現在のデシベルを返す
    public static float GetCurrentDb(float currentValue)
    {
        // UIのステップ値を 0.0 ～ 1.0 のリニアな振幅スケールに変換
        float sliderVolume = currentValue / MAX_VALUE;

        //  全体の音量調整係数を乗じる
        float linearVolume = sliderVolume * GLOBAL_VOLUME_MULTIPLIER;

        // 振幅値をデシベルに変換
        if (linearVolume <= 0.0001f)
        {
            return MIN_DB; // 振幅が0（無音）の場合、-80dB (またはMIN_DB)を返す
        }

        // 振幅からデシベルを計算する (dB = 20 * log10(振幅))
        float db = 20f * Mathf.Log10(linearVolume);

        return db;
    }
}

//------------------------------------
// 音量のUIに反映
//------------------------------------
public class AudioUI : MonoBehaviour, ISettingPanel
{
    // それぞれの種類を入れる
    [SerializeField] private AudioLevelUI MasterLevel;
    [SerializeField] private AudioLevelUI BGMLevel;
    [SerializeField] private AudioLevelUI SELevel;

    [SerializeField] private AudioMixer audioMixer;

    void Start()
    {
        // イベント登録（重複登録防止のため一度解除してから推奨）
        MasterLevel.OnValueChanged += OnValueChanged;
        BGMLevel.OnValueChanged += OnValueChanged;
        SELevel.OnValueChanged += OnValueChanged;
    }

    // Setupで初期化
    public void Setup(UtilityCommonMenu tempSettings)
    {
        if(tempSettings == null)
        {
            Debug.LogError("設定データが指定されていません。", this);
            return;
        }

        // Managerから渡された「現在の設定値」をUIに反映
        UpdateUI(MasterLevel, tempSettings.MasterVolume);
        UpdateUI(BGMLevel, tempSettings.BgmVolume);
        UpdateUI(SELevel, tempSettings.SeVolume);
    }

    // サウンド設定を初期値に戻す
    public void ResetToDefault()
    {
        UpdateUI(MasterLevel, AudioUtility.DefaultValue);
        UpdateUI(BGMLevel, AudioUtility.DefaultValue);
        UpdateUI(SELevel, AudioUtility.DefaultValue);
    }

    private void UpdateUI(AudioLevelUI levelUI, int value)
    {
        levelUI.SetValue(value);

        // オーディオミキサーに設定
        audioMixer.SetFloat(levelUI.GetAduioName(), AudioUtility.GetCurrentDb(value));

        SettingsManager.Instance.SetAudio(levelUI.GetAudioType(), value);
    }

    // 各項目に応じて音量を変更イベント
    private void OnValueChanged(AudioType type, int value)
    {
        // UIの見た目を更新
        UpdateUI(GetLevelUI(type), value);
    }

    private AudioLevelUI GetLevelUI(AudioType type)
    {
        return type switch
        {
            AudioType.BGM => BGMLevel,
            AudioType.SE => SELevel,
            _ => MasterLevel
        };
    }

    // メモリリーク防止のため、破棄時にイベントを解除
    private void OnDestroy()
    {
        if(MasterLevel) MasterLevel.OnValueChanged -= OnValueChanged;
        if(BGMLevel) BGMLevel.OnValueChanged -= OnValueChanged;
        if(SELevel) SELevel.OnValueChanged -= OnValueChanged;
    }
}
