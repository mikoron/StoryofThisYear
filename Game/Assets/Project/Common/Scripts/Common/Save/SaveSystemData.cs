//------------------------------------
// SaveSystemData.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;

// 本ゲームのセーブ情報のラッパークラス
public class SaveSystemData : MonoBehaviour
{
    private static SaveSystemData _instance;
    public static SaveSystemData GetInstance => _instance;

    public GameData GameData { get; private set; }

    // Audioミキサーの情報
    [SerializeField] 
    private AudioMixer audioMixer;

    private void Awake()
    {
        Initialize();
    }

    // 初期化
    void Initialize()
    {
        if (_instance != null)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;

        // ゲーム情報を読み込み
        GameData = SaveManager.Load();

        if (GameData == null)
        {
            Debug.Log("エラー");
        }
    }

    private void Start()
    {
        SettingsManager.Instance.BeginEdit();

        // 音量ミキサーに音量を登録
        LoadAudioVolume();

        TextManager.ChangeLanguage(GetLanguage());

        SettingsManager.Instance.SetScreenMode((ScreenDisplayMode)GetScreenMode());
    }

    // セーブ
    public void Save()
    {
        SaveManager.Save(GameData);
    }

    // セーブ
    public async UniTask SaveAsync()
    {
        await SaveManager.SaveAsync(GameData);
    }

    // オーディオミキサーにセーブデータを適応
    private void LoadAudioVolume()
    {
        AudioVolume volume = LoadVolume();

        // オーディオミキサーに設定
        audioMixer.SetFloat("Master", AudioUtility.GetCurrentDb(volume.master));
        audioMixer.SetFloat("BGM", AudioUtility.GetCurrentDb(volume.bgm));
        audioMixer.SetFloat("SE", AudioUtility.GetCurrentDb(volume.se));
    }

    // 設定データを保存
    public async UniTask SaveSettings(UtilityCommonMenu data)
    {
        // サウンド
        GameData.GlobalData.Volume.Save(data.MasterVolume, data.BgmVolume, data.SeVolume);

        // 言語
        GameData.GlobalData.LanguageCode = data.LanguageCode;

        // 解像度
        GameData.GlobalData.ScreenModeIndex = data.ScreenMode;

        await AutoSaveManager.Instance.SaveAsync();
    }

    // オーディオミキサーにセーブデータから取得
    public AudioVolume LoadVolume()
    {
        return GameData.GlobalData.Volume;
    }

    // 言語コード
    public string GetLanguage()
    {
        return GameData.GlobalData.LanguageCode;
    }

    // スクリーンモード
    public int GetScreenMode()
    {
        return GameData.GlobalData.ScreenModeIndex;
    }
}
