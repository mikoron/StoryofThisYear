//------------------------------------
// SaveManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
#if USE_STEAM
using Steamworks;
#endif
using System.IO;
using System.Text;
using UnityEngine;

//------------------------------------
// アプリケーションデータ
//------------------------------------
public static class AppVersion
{
    // 1.1.0のケタごとに管理
    private const int Major = 1;
    private const int Minor = 1;
    private const int Patch = 0;

    // 現在のバージョン
    public static int CurrentDataVersion => (Major * 10000) + (Minor * 100) + Patch;

    // セーブデータ側のアプリケーション検知
    public static int GetAppVersion(int major, int minor, int patch)
    {
        return (major * 10000) + (minor * 100) + patch;
    }
}

//------------------------------------
// セーブ情報の管理
//------------------------------------
[System.Serializable]
public class GameData
{
    public int DataVersion;         // ゲームバージョン
    public long LastSaveTick;       // UTCでの保存日時（Ticks）

    public GlobalSaveData GlobalData;
    public OriginalSaveData OriginalData;

    // 初期化
    public void Init()
    {
        DataVersion = AppVersion.CurrentDataVersion; // 最新バージョンを設定

        GlobalData = new GlobalSaveData();
        OriginalData = new OriginalSaveData();

        GlobalData.Init();
        OriginalData.Init();
    }

    // ロード直後に必ず実行
    public bool Execute()
    {
        bool isChanged = false;

        if(GlobalData == null)  
        { 
            GlobalData = new GlobalSaveData(); 
            GlobalData.Init();
            isChanged = true;
        }

        if(OriginalData == null) 
        { 
            OriginalData = new OriginalSaveData(); 
            OriginalData.Init();
            isChanged = true;
        }

        OriginalData.Validate();

        // バージョンに基づいたデータの書き換え
        if(DataVersion < AppVersion.CurrentDataVersion)
        {
            MigrateLogic(DataVersion);
            DataVersion = AppVersion.CurrentDataVersion; // 最新へ更新
            
            isChanged = true; // 変更
        }

        return isChanged;
    }

    // バージョンが古いか対応
    private void MigrateLogic(int oldVersion)
    {
        // 1.1.0の追加データ
        if(oldVersion < AppVersion.GetAppVersion(1, 1, 0))
        {
            OriginalData.InitVersion_1_1_0();
        }

        if(oldVersion < AppVersion.GetAppVersion(1, 2, 0))
        {
            // 1.2.0 未満のデータに対する処理
        }
    }
}

//------------------------------------
// セーブに関する管理を行う、保存や読み込みを一括でJsonに保存できるようにする
//------------------------------------
public static class SaveManager
{
    private const string FileName = "GAMEDATA";
    private static string GetPath() => Path.Combine(Application.persistentDataPath, FileName);

    // セーブ
    public static void Save(GameData data)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WSWebGLSaveStorage.Default.Save(data);
#else
        data.LastSaveTick = System.DateTime.UtcNow.Ticks;

        string json = JsonUtility.ToJson(data, true);
        string encrypted = CryptoUtility.Encrypt(json);

        // ローカルに保存
        File.WriteAllText(GetPath(), encrypted);

#if USE_STEAM
        // Steamクラウドに保存
        if(SteamManager.Initialized)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(encrypted);
            SteamRemoteStorage.FileWrite(FileName, bytes, bytes.Length);
        }
#endif
#endif
    }
    public static async UniTask SaveAsync(GameData data)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        await WSWebGLSaveStorage.Default.SaveAsync(data);
#else
        data.LastSaveTick = System.DateTime.UtcNow.Ticks;

        string json = JsonUtility.ToJson(data, true);
        string encrypted = CryptoUtility.Encrypt(json);

        // ローカル保存
        await File.WriteAllTextAsync(GetPath(), encrypted);

#if USE_STEAM
        // Steamクラウド保存
        if(SteamManager.Initialized)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(encrypted);

            bool success = SteamRemoteStorage.FileWrite(
                FileName,
                bytes,
                bytes.Length
            );

            if(!success)
            {
                Debug.LogWarning("Steam Cloud Save failed.");
            }
        }
#endif
#endif
    }

    // 読み込み
    public static GameData Load()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return WSWebGLSaveStorage.Default.Load();
#elif !USE_STEAM
        // ローカルファイルを確認
        string path = GetPath();

        if (!File.Exists(path))
        {
            var data = new GameData();
            data.Init();
            return data;
        }

        string encrypted = File.ReadAllText(path);
        string json = CryptoUtility.Decrypt(encrypted);
        return JsonUtility.FromJson<GameData>(json);
#else
#if false
        string path = GetPath();
        string encrypted = "";

        // Steamクラウドを確認
        if(SteamManager.Initialized && SteamRemoteStorage.FileExists(FileName))
        {
            int size = SteamRemoteStorage.GetFileSize(FileName);
            byte[] buffer = new byte[size];
            SteamRemoteStorage.FileRead(FileName, buffer, size);
            encrypted = System.Text.Encoding.UTF8.GetString(buffer);

            // クラウドから取れたら、次回の高速化のためにローカルにも保存しておく
            File.WriteAllText(path, encrypted);
        }
        // Steamクラウドがなければ、ローカルファイルを確認
        else if(File.Exists(path))
        {
            encrypted = File.ReadAllText(path);
        }
        // どちらにもなければ新規作成
        else
        {
            return CreateGameData();
        }

        // 共通の復号化・デシリアライズ処理
        try
        {
            string json = CryptoUtility.Decrypt(encrypted);
            GameData data = JsonUtility.FromJson<GameData>(json);
            if(data.Execute())
            {
                Save(data);     // 古いバージョンのためセーブ
            }

            return data;
        }
        catch
        {
            // 復号エラー時などの安全策
            var data = new GameData();
            data.Init();
            Save(data);
            return data;
        }
#else
        GameData localData = GetLocalData();
        GameData cloudData = GetCloudData();

        // 比較して最新を返す
        GameData latest = null;
        if(localData != null && cloudData != null)
        {
            // タイムスタンプが新しい方を採用
            latest = (localData.LastSaveTick >= cloudData.LastSaveTick) ? localData : cloudData;
        }
        else
        {
            latest = localData ?? cloudData ?? CreateGameData();
        }
        
        // もし古いデータから復元した場合
        if(latest.Execute())
        {
            Debug.Log("相違しているため最新版に更新");
            Save(latest);
        }

        // 同期
        return latest;
#endif
#endif
    }

    // ヘルパー：ローカルから読み込み
    private static GameData GetLocalData()
    {
        string path = GetPath();
        if(!File.Exists(path)) return null;
        try
        {
            string encrypted = File.ReadAllText(path);
            return JsonUtility.FromJson<GameData>(CryptoUtility.Decrypt(encrypted));
        }
        catch
        {
            /* エラー処理 */
            Debug.Log("ローカルデータ読み込みエラー");
            return null;
        }
    }

#if USE_STEAM
    // Steamクラウドから読み込み
    private static GameData GetCloudData()
    {
        if(!SteamManager.Initialized || !SteamRemoteStorage.FileExists(FileName)) return null;
        try
        {
            int size = SteamRemoteStorage.GetFileSize(FileName);
            byte[] buffer = new byte[size];
            SteamRemoteStorage.FileRead(FileName, buffer, size);
            string encrypted = System.Text.Encoding.UTF8.GetString(buffer);
            return JsonUtility.FromJson<GameData>(CryptoUtility.Decrypt(encrypted));
        }
        catch
        {
            /* エラー処理 */
            Debug.Log("Steamクラウドデータ読み込みエラー");
            return null; 
        }
    }
#endif

    // 新規作成用の共通メソッド
    private static GameData CreateGameData()
    {
        var data = new GameData();
        data.Init();
        Save(data); // 壊れた/無い時のために一旦保存
        return data;
    }
}
