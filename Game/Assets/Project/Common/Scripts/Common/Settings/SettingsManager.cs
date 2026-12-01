//------------------------------------
// SettingsManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using UnityEngine;

// 画面モードの定義
public enum ScreenDisplayMode
{
    FullScreen,     // フルスクリーン
    WindowedA,      // ウィンドウモード(1600×900)
    WindowedB,      // ウィンドウモード(1280×720)
    
    NUM
}

//------------------------------------
// 設定情報管理システム
//------------------------------------
public class SettingsManager : MonoBehaviour
{
    // シングルトン化（どこからでもアクセスできるようにする）
    public static SettingsManager Instance { get; private set; }
    
    private UtilityCommonMenu editingSettings;      // 編集中
    public UtilityCommonMenu EditingSettings => editingSettings;

    private void Awake()
    {
        if(Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // ゲームを読み込むときに予めコピー
    public void BeginEdit()
    {
        // 現在のセーブデータから値をコピーして初期化
        editingSettings = new UtilityCommonMenu();
        editingSettings.Copy(SaveSystemData.GetInstance.GameData);
    }

    // 適用ボタンが押下
    public async UniTask ApplyChanges()
    {
        if(editingSettings == null) return;

        // 変更がなければ処理を終える
        if(!editingSettings.IsModify(SaveSystemData.GetInstance.GameData)) return;

        // 編集中のデータを適用
        Apply(editingSettings);

        // 必要ならここでセーブも兼ねる
        await SaveSystemData.GetInstance.SaveSettings(editingSettings);
    }

    // 編集中の音量を設定
    public void SetAudio(AudioType audioType, int volume)
    {
        if(editingSettings == null)
        {
            Debug.LogError("設定の編集が開始されていません。");
            return;
        }

        int clampedVolume = Mathf.Clamp(volume, AudioUtility.MIN_VALUE, AudioUtility.MAX_VALUE);

        switch(audioType)
        {
            case AudioType.Master:
                editingSettings.MasterVolume = clampedVolume;
                break;

            case AudioType.BGM:
                editingSettings.BgmVolume = clampedVolume;
                break;

            case AudioType.SE:
                editingSettings.SeVolume = clampedVolume;
                break;

            default:
                Debug.LogWarning($"未対応のAudioTypeです:{audioType}");
                break;
        }
    }

    // 画面モードを設定
    public void SetScreenMode(int mode)
    {
        editingSettings.ScreenMode = mode;
    }

    // 言語を設定
    public void SetLanguageCode(LocalizeLanguage nLanguage)
    {
        editingSettings.LanguageCode = LocalizeLanguageUtility.GetLocaleCode(nLanguage);
    }

    // 適用
    private void Apply(UtilityCommonMenu data)
    {
        if(data == null)
        {
            Debug.Log("編集データがない");
            return;
        }

        // 画面モードの反映
        ApplyScreenMode((ScreenDisplayMode)data.ScreenMode);

        // 言語の反映
        TextManager.ChangeLanguage(data.LanguageCode);
    }

    [Header("Screen Settings")]
    public ScreenDisplayMode currentScreenMode = ScreenDisplayMode.FullScreen;

    // ウィンドウモードにする時の解像度（16:9）
    private Vector2Int vecWindowModeASize = new Vector2Int(1600, 900);       // ウィンドウサイズ
    private Vector2Int vecWindowModeBSize = new Vector2Int(1280, 720);       // ウィンドウサイズ

    void Start()
    {
        ApplyScreenMode(currentScreenMode);
    }

    //-----------------------------------
    // 画面モード変更処理
    //-----------------------------------

    // モード設定
    public void SetScreenMode(ScreenDisplayMode mode)
    {
        currentScreenMode = mode;
        ApplyScreenMode(mode);
    }

    // 設定の適用
    private void ApplyScreenMode(ScreenDisplayMode mode)
    {
        switch(mode)
        {
            case ScreenDisplayMode.FullScreen:
                // フルスクリーン設定 (解像度はモニタ最大値、フルスクリーンモード)
                Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
                break;

            case ScreenDisplayMode.WindowedA:
                Screen.SetResolution(vecWindowModeASize.x, vecWindowModeASize.y, FullScreenMode.Windowed);
                break;
            case ScreenDisplayMode.WindowedB:
                Screen.SetResolution(vecWindowModeBSize.x, vecWindowModeBSize.y, FullScreenMode.Windowed);
                break;
        }
    }
}