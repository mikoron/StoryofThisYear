//------------------------------------
// UIScaleEffect.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

//-----------------------------------
// UIの拡縮演出
//-----------------------------------
public class UIScaleEffect : MonoBehaviour
{
    // 拡縮の対象UI
    [SerializeField]
    private RectTransform cTargetRectTrans;

    [SerializeField, Tooltip("拡縮の初期スケール")]
    private float startScale = 0.0f;

    [SerializeField, Tooltip("拡縮の最終スケール")]
    private float endScale = 1.0f;

    [SerializeField, Tooltip("アニメーション時間")]
    private float duration = 0.2f;

    private CancellationTokenSource cts;

    private void OnEnable()
    {
        cTargetRectTrans.localScale = Vector3.one * startScale;
        OnPlayEffect().Forget();
    }

    private void OnDisable()
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = null;
    }

     // エフェクト再生 (非反転)
    public UniTask OnPlayEffect(bool bInvert = false, Action onComplete = null)
        => OnEffect(bInvert, onComplete);

    // エフェクト再生 (反転)
    public UniTask OnPlayEffect(Action onComplete)
        => OnEffect(true, onComplete);

    // エフェクト
    private async UniTask OnEffect(bool bInvert, Action onComplete)
    {
        // 既存再生中ならキャンセル
        cts?.Cancel();
        cts?.Dispose();
        cts = new CancellationTokenSource();

        Vector3 startSize = Vector3.one * (bInvert ? endScale : startScale);
        Vector3 endSize = Vector3.one * (bInvert ? startScale : endScale);

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            float t = timer / duration;

            // EaseOutBack
            t = 1f - Mathf.Pow(1f - t, 3f);

            cTargetRectTrans.localScale = Vector3.Lerp(startSize, endSize, t);

            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: cts.Token);
        }

        cTargetRectTrans.localScale = endSize;
        onComplete?.Invoke();
    }
}
