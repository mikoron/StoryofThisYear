using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Cysharp.Threading.Tasks;

/// <summary>WebGLの仮想ファイルをIndexedDBへ同期し、ブラウザから完了通知を受け取る。</summary>
public static class WSWebGLFileSync
{
#if UNITY_WEBGL && !UNITY_EDITOR
    private static readonly Dictionary<int, UniTaskCompletionSource> pending = new Dictionary<int, UniTaskCompletionSource>();
    private static readonly Action<int, int> callback = OnSyncCompleted;
    private static int nextRequest;

    [DllImport("__Internal")]
    private static extern void WS_SaveSync(int requestId, Action<int, int> completed);

    public static async UniTask SyncAsync()
    {
        int id = ++nextRequest;
        var completion = new UniTaskCompletionSource();
        pending.Add(id, completion);
        try
        {
            WS_SaveSync(id, callback);
            await completion.Task.Timeout(TimeSpan.FromSeconds(15), DelayType.UnscaledDeltaTime);
        }
        finally
        {
            pending.Remove(id);
        }
    }

    [AOT.MonoPInvokeCallback(typeof(Action<int, int>))]
    private static void OnSyncCompleted(int requestId, int succeeded)
    {
        if(!pending.TryGetValue(requestId, out var completion)) return;

        if(succeeded == 1)
        {
            completion.TrySetResult();
        }
        else
        {
            completion.TrySetException(new IOException("IndexedDBへの保存に失敗しました。ブラウザの保存許可や空き容量を確認してください。"));
        }
    }
#else
    // Editorでは専用バックエンドのファイル処理だけを検証できるようにする。
    public static UniTask SyncAsync()
    {
        return UniTask.CompletedTask;
    }
#endif
}
