using System;
using System.IO;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// WebGL用の暗号化ファイル保存と破損復旧。Windows側の保存処理とは独立して管理する。
/// </summary>
public sealed class WSWebGLSaveStorage
{
    public enum LoadResult
    {
        NewData,
        Loaded,
        RecoveredFromBackup,
        ResetAfterCorruption
    }

    public static WSWebGLSaveStorage Default { get; } = new WSWebGLSaveStorage(Application.persistentDataPath, WSWebGLFileSync.SyncAsync);
    public LoadResult LastLoadResult { get; private set; }
    private readonly string directory;
    private readonly string mainPath;
    private readonly string backupPath;
    private readonly Func<UniTask> sync;
    private bool saving;

    // テスト時は一時フォルダーと同期処理を渡し、実際のセーブには触れない。
    internal WSWebGLSaveStorage(string directory, Func<UniTask> sync)
    {
        this.directory = directory;
        mainPath = Path.Combine(directory, "GAMEDATA");
        backupPath = mainPath + ".bak";
        this.sync = sync;
    }

    // 同期APIの呼び出し口を維持する。ブラウザへの完了待ちが必要な箇所ではSaveAsyncを使う。
    public void Save(GameData data)
    {
        SaveAsync(data).Forget(LogSaveError);
    }

    public async UniTask SaveAsync(GameData data)
    {
        if(data == null) throw new ArgumentNullException(nameof(data));

        data.LastSaveTick = DateTime.UtcNow.Ticks;
        string encrypted = CryptoUtility.Encrypt(JsonUtility.ToJson(data, true));
        // 待機前に文字列へ変換し、保存途中の設定変更が混ざらないようにする。
        await UniTask.WaitUntil(() => !saving);
        saving = true;
        try
        {
            Directory.CreateDirectory(directory);
            if(TryRead(mainPath, out _, out string previous))
            {
                File.WriteAllText(backupPath, previous);
            }
            else if(!TryRead(backupPath, out _, out _))
            {
                // 初回保存にも復旧用のコピーを作る。壊れた本体で正常なバックアップは上書きしない。
                File.WriteAllText(backupPath, encrypted);
            }

            File.WriteAllText(mainPath, encrypted);
            // 仮想ファイルへ書いただけでは保存完了にしない。
            await sync();
        }
        finally
        {
            saving = false;
        }
    }

    public GameData Load()
    {
        if(TryRead(mainPath, out GameData main, out _))
        {
            LastLoadResult = LoadResult.Loaded;
            return main;
        }

        if(TryRead(backupPath, out GameData backup, out _))
        {
            LastLoadResult = LoadResult.RecoveredFromBackup;
            Debug.LogWarning("WebGLのセーブ本体を読み込めないため、バックアップから復旧しました。");
            SaveAsync(backup).Forget(LogSaveError);
            return backup;
        }

        bool existed = File.Exists(mainPath) || File.Exists(backupPath);
        LastLoadResult = existed ? LoadResult.ResetAfterCorruption : LoadResult.NewData;
        if(existed)
        {
            Debug.LogWarning("WebGLのセーブとバックアップを読み込めないため、初期データで起動します。");
        }

        var data = new GameData();
        data.Init();
        return data;
    }

    private static bool TryRead(string path, out GameData data, out string encrypted)
    {
        data = null;
        encrypted = null;
        try
        {
            if(!File.Exists(path)) return false;

            encrypted = File.ReadAllText(path);
            data = JsonUtility.FromJson<GameData>(CryptoUtility.Decrypt(encrypted));
            if(data == null || data.GlobalData == null || data.GlobalData.Volume == null) return false;

            data.Execute();
            // 復号に成功しても、設定の範囲外の値はそのまま使わない。
            var global = data.GlobalData;
            global.Volume.master = Mathf.Clamp(global.Volume.master, AudioUtility.MIN_VALUE, AudioUtility.MAX_VALUE);
            global.Volume.bgm = Mathf.Clamp(global.Volume.bgm, AudioUtility.MIN_VALUE, AudioUtility.MAX_VALUE);
            global.Volume.se = Mathf.Clamp(global.Volume.se, AudioUtility.MIN_VALUE, AudioUtility.MAX_VALUE);
            global.ScreenModeIndex = Mathf.Clamp(global.ScreenModeIndex, 0, (int)ScreenDisplayMode.NUM - 1);
            if(string.IsNullOrWhiteSpace(global.LanguageCode))
            {
                global.LanguageCode = LocalizeLanguageUtility.GetLocaleCode(LocalizeLanguage.Japanese);
            }

            return true;
        }
        catch(Exception e)
        {
            Debug.LogWarning($"WebGLセーブを読み込めませんでした ({Path.GetFileName(path)}): {e.GetType().Name}");
            data = null;
            encrypted = null;
            return false;
        }
    }

    private static void LogSaveError(Exception exception)
    {
        Debug.LogError($"WebGLの保存に失敗しました: {exception}");
    }
}
