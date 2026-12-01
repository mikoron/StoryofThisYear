//------------------------------------
// CreditUI.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using UnityEngine;
using DG.Tweening;
using TMPro;

//------------------------------------
// クレジットのUI
//------------------------------------
public class CreditUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup[] pages; // ページのリスト
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private ScrollViewStarter scrollViewStarter;

    [SerializeField] private TextMeshProUGUI uearNameText;

    private int _currentPageIndex = 0;
    private bool _isTransitioning = false; // 連打防止用フラグ

    // 開く
    public void Open()
    {
        if(scrollViewStarter) scrollViewStarter.OnReset();

        this.gameObject.SetActive(true);
        _currentPageIndex = 0;

        // 全ページを初期化して、1ページ目だけ表示
        for(int i = 0; i < pages.Length; i++)
        {
            pages[i].alpha = (i == 0) ? 1f : 0f;
            pages[i].gameObject.SetActive(i == 0);
        }

        string uearName = "Error: Webhook URL not found";
        uearNameText?.SetText(uearName);
    }

    public void OnNextPage() => NextPage().Forget();
    public void OnPrevPage() => PrevPage().Forget();
    public async UniTaskVoid NextPage()
    {
        if(_isTransitioning || _currentPageIndex >= pages.Length - 1) return;

        SoundManager.Instance.PlaySound(AudioID.SE_SELECT);
        await ChangePage(_currentPageIndex + 1);
    }
    public async UniTaskVoid PrevPage()
    {
        if(_isTransitioning || _currentPageIndex <= 0) return;

        SoundManager.Instance.PlaySound(AudioID.SE_SELECT);
        await ChangePage(_currentPageIndex - 1);
    }

    private async UniTask ChangePage(int targetIndex)
    {
        _isTransitioning = true;

        var current = pages[_currentPageIndex];
        var next = pages[targetIndex];
        next.gameObject.SetActive(true);
        next.alpha = 0;

        try
        {
            await UniTask.WhenAll(
                current.DOFade(0f, fadeDuration).SetUpdate(true).ToUniTask(cancellationToken: this.destroyCancellationToken),
                next.DOFade(1f, fadeDuration).SetUpdate(true).ToUniTask(cancellationToken: this.destroyCancellationToken)
            );
        }
        catch(System.OperationCanceledException)
        {
            return; // キャンセル時の処理（必要であれば）
        }

        current.gameObject.SetActive(false);
        _currentPageIndex = targetIndex;

        _isTransitioning = false;
    }

    // XへのURL
    public void OnClickXLink()
    {
        // 指定したURLをブラウザで開く
        string url = "Error: Webhook URL not found";

        if(!IsSafeUrl(url))
        {
            Debug.LogError("不正なURLの可能性があります");
            return;
        }

        Application.OpenURL(url);

        // リンクを叩いた時のSE
        SoundManager.Instance.PlaySound(AudioID.SE_SELECT);
    }
    private bool IsSafeUrl(string url)
    {
        if(string.IsNullOrEmpty(url)) return false;

        return url.StartsWith("https://twitter.com/")
            || url.StartsWith("https://x.com/");
    }

    // 閉じる
    public void Close()
    {
        // 閉じる時の演出（あれば）
        this.gameObject.SetActive(false);

        SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);
    }
}