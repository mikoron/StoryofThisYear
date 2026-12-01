//------------------------------------
// SimpleDialogWindow.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

//-----------------------------------
// ダイアログのシンプル表示機能
//-----------------------------------
public class SimpleDialogWindow : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private GameObject okButtonRoot;

    [SerializeField] private UISlideEffect effect;

    private UniTaskCompletionSource _currentTcs;

    public void ShowLoading(string message)
    {
        Show(message, showOkButton: false);
    }

    public void Show(string message, bool showOkButton)
    {
        gameObject.SetActive(true);
        
        messageText.SetText(message);

        // 言語に応じたフォントデータを取得
        // TODO:ローカライズ対応によりフォント関係をオミット
#if false
        messageText.font = FontManager.GetFont(TextManager.CurrentLanguage);
#endif

        okButtonRoot.SetActive(showOkButton);
    }

    public async UniTask ShowMessageAsync(string message)
    {
        Show(message, showOkButton: true);

        _currentTcs = new UniTaskCompletionSource();

        await _currentTcs.Task;

        await HideAsync();
    }

    public async UniTask HideAsync()
    {
        if(effect != null)
        {
            await effect.OnPlayEffect(() =>
            {
                SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);
                gameObject.SetActive(false);
            });
        }
        else
        {
            SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);
            gameObject.SetActive(false);
        }
    }

    public void OnClickOk()
    {
        _currentTcs?.TrySetResult();
        _currentTcs = null;
    }
}