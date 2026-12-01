//------------------------------------
// Fade.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using UnityEngine.UI;
using System;
using Cysharp.Threading.Tasks;

//----------------------------------
// フェードを実行システム
//----------------------------------
public class Fade : MonoBehaviour
{
    [SerializeField]
    private Image image;

    // フェードを開始する
    public void OnPlay(bool isFadeIn = true, float duration = 1.0f, Action onComplete = null, float waitBefore = 0f, float waitAfter = 0f, Action onEnd = null)
    {
        OnFadeRoutine(isFadeIn, duration, onComplete, waitBefore, waitAfter, onEnd).Forget(e => Debug.LogException(e));
    }

    // フェードを開始する
    private async UniTask OnFadeRoutine(bool isFadeIn, float duration, Action onComplete, float waitBefore, float waitAfter, Action onEnd)
    {
        // このコンポーネントが破棄されたら自動で止まるトークンを取得
        var token = this.GetCancellationTokenOnDestroy();

        try
        {
            if(waitBefore > 0f)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(waitBefore), ignoreTimeScale: true, cancellationToken: token);
            }

            // image が生きているかチェック（念のため）
            if(image == null) return;
            image.raycastTarget = true;

            float time = 0f;
            float startAlpha = isFadeIn ? 1f : 0f;
            float endAlpha = isFadeIn ? 0f : 1f;

            while(time < duration)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration);
                float alpha = Mathf.Lerp(startAlpha, endAlpha, t);

                if(image != null) // ループ内でもチェック
                    image.color = new Color(0, 0, 0, alpha);

                // cancellationToken を渡すことで、中断時にここで止まる
                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: token);
            }

            if(image != null)
            {
                image.color = new Color(0, 0, 0, endAlpha);
                image.raycastTarget = false;
            }

            onEnd?.Invoke();

            if(waitAfter > 0f)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(waitAfter), ignoreTimeScale: true, cancellationToken: token);
            }

            onComplete?.Invoke();
        }
        catch(OperationCanceledException)
        {
            // キャンセル（ゲーム終了）時はここに来る。何もせず静かに終了。
            Debug.Log("Fade was canceled due to Object destruction.");
        }
    }
}
