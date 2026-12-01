//------------------------------------
// YesNoWindow.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

//------------------------------------
// はい、いいえの表示システム
//------------------------------------
public class YesNoWindow : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI titleText;

    [SerializeField]
    private RootWindowProc rootWindowProc;

    [SerializeField]
    private UISlideEffect effect;

    private System.Action onYes;
    private System.Action onNo;

    private UniTaskCompletionSource<bool> _utcs;
    
    // サウンドを再生判定
    private bool bPlaySound = true;

    // ウィンドウを開き、閉じ終わるまでの結果を返す
    public async UniTask<bool> OpenAsync(string message, System.Action yesAction = null, System.Action noAction = null, bool bPlaySound = true)
    {
        this.bPlaySound = bPlaySound;
        SetText(message);
        
        // 渡されたActionを保持
        onYes = yesAction;
        onNo = noAction;

        // ボタン入力を待機するためのソース
        _utcs = new UniTaskCompletionSource<bool>();

        // ボタンが押されるのを待つ
        bool result = await _utcs.Task;
        
        if(result)
        {
            onYes?.Invoke();
        }
        else
        {
            onNo?.Invoke();
        }

        // ボタンが押された後、閉じ終わるのを待つ
        await CloseAsync();
        
        // 終了後 null に戻す
        _utcs = null;

        return result;
    }

    // 閉じる処理を UniTask 化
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
    public void Open(string message, System.Action yesAction, System.Action noAction = null, bool bPlaySound = true)
    {
        // 非同期状態を確実にクリアする
        _utcs = null;

        this.bPlaySound = bPlaySound;
        SetText(message);
        onYes = yesAction;
        onNo = noAction;
    }

    // メッセージテキストを設定
    private void SetText(string message)
    {
        titleText.SetText(message);
        
        // 言語に応じたフォントデータを取得
        // TODO:ローカライズ対応によりフォント関係をオミット
#if false
        titleText.font = FontManager.GetFont(TextManager.CurrentLanguage);
#endif
    }

    // はい処理
    public void OnYes()
    {
        if(_utcs != null)
        {
            _utcs.TrySetResult(true);
        }
        else
        {
            onYes?.Invoke();
            Close(() => _utcs?.TrySetResult(true));
        }
    }

    // いいえ処理
    public void OnNo()
    {
        if(_utcs != null)
        {
            _utcs.TrySetResult(false);
        }
        else
        {
            onNo?.Invoke();
            Close(() => _utcs?.TrySetResult(false));
        }
        bPlaySound = true;
    }

    // 閉じる
    private void Close(System.Action onClosed)
    {
        if(effect)
        {
            effect.OnPlayEffect(() =>
            {
                rootWindowProc?.Pop(bPlaySound);
                onClosed?.Invoke(); // アニメーション終了後に結果を返す
            });
        }
        else
        {
            rootWindowProc?.Pop(bPlaySound);
            onClosed?.Invoke();
        }
    }
}