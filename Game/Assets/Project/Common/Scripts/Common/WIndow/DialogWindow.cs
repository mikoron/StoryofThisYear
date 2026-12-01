//------------------------------------
// DialogWindow.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using TMPro;
using Cysharp.Threading.Tasks;

//------------------------------------
// ダイアログの表示システム
//------------------------------------
public class DialogWindow : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;

    [SerializeField] private RootWindowProc rootWindowProc;
    [SerializeField] private WindowProc windowProc;

    [SerializeField] private UISlideEffect effect;

    private System.Action onOk;

    // boolを返さず、完了だけを通知する非同期ソース
    private UniTaskCompletionSource _utcs;
    public bool IsOpen => _utcs != null;

    private bool bPlaySound = true;

    private void PushWindow()
    {
        if(rootWindowProc != null)
        {
            rootWindowProc.Push(windowProc);
        }
        else
        {
            this.gameObject.SetActive(true);
        }
    }

    // 戻り値は UniTask（OKが押されて閉じるまで待つだけ）
    public async UniTask OpenAsync(string message, System.Action okAction = null, bool bPlaySound = true)
    {
        PushWindow();

        this.bPlaySound = bPlaySound;
        SetText(message);

        onOk = okAction;

        _utcs = new UniTaskCompletionSource();

        // OKボタンが押されるのを待つ
        await _utcs.Task;

        onOk?.Invoke();

        // 閉じ終わるのを待つ
        await CloseAsync();

        _utcs = null;
    }

    private async UniTask CloseAsync()
    {
        if(effect != null)
        {
            await effect.OnPlayEffect(() =>
            {
                rootWindowProc?.Pop(bPlaySound);
            });
        }
        else
        {
            rootWindowProc?.Pop(bPlaySound);
        }
    }

    // 初期化
    public void Open(string message, System.Action okAction = null, bool bPlaySound = true)
    {
        PushWindow();

        _utcs = null;
        this.bPlaySound = bPlaySound;
        SetText(message);
        onOk = okAction;
    }

    private void SetText(string message)
    {
        titleText.SetText(message);
    }

    // 「OK」や「閉じる」ボタンから呼ばれる処理
    public void OnOk()
    {
        if(_utcs != null)
        {
            // 待機状態を解除して先に進める
            _utcs.TrySetResult();
        }
        else
        {
            onOk?.Invoke();
            Close(() => _utcs?.TrySetResult());
        }
    }

    // 閉じる処理
    private void Close(System.Action onClosed)
    {
        if(effect)
        {
            effect.OnPlayEffect(() =>
            {
                rootWindowProc?.Pop(bPlaySound);
                onClosed?.Invoke();
            });
        }
        else
        {
            rootWindowProc?.Pop(bPlaySound);
            onClosed?.Invoke();
        }
    }
}