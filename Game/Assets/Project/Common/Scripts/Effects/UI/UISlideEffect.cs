//------------------------------------
// UISlideEffect.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;
using System;

public enum UIEffectType { Scale, SlideAndFade }

//-----------------------------------
// UIのスライド演出
//-----------------------------------
public class UISlideEffect : MonoBehaviour
{
    [SerializeField] private RectTransform targetRect;
    [SerializeField] private CanvasGroup canvasGroup; // 透明度用
    [SerializeField] private UIEffectType effectType = UIEffectType.SlideAndFade;
    [SerializeField] private float duration = 0.2f;

    private Vector2 defaultPos;
    private CancellationTokenSource cts;

    private void Awake()
    {
        if(targetRect == null) targetRect = GetComponent<RectTransform>();
        if(canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        defaultPos = targetRect.anchoredPosition;
    }
    private void OnEnable()
    {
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

    private async UniTask OnEffect(bool bInvert, Action onComplete)
    {
        // 既存再生中ならキャンセル
        cts?.Cancel();
        cts?.Dispose();
        cts = new CancellationTokenSource();

#if false
        if(effectType == UIEffectType.SlideAndFade)
        {
            SoundManager.Instance.PlaySound(AudioID.SE_TUTO_RESCUE_MOVE);
        }
#endif
        try
        {
            float timer = 0f;
            while(timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(timer / duration);

                // EaseOutCubic
                float easedT = 1f - Mathf.Pow(1f - t, 3f);
                float progress = bInvert ? 1f - easedT : easedT;    // 反転（Out）のときは 1 -> 0 へ

                ApplyEffect(progress);

                await UniTask.Yield(PlayerLoopTiming.Update, cts.Token);
            }
            ApplyEffect(bInvert ? 0f : 1f);

            onComplete?.Invoke();
        }
        catch(OperationCanceledException) { }
    }

    private void ApplyEffect(float progress)
    {
        if(effectType == UIEffectType.Scale)
        {
            targetRect.localScale = Vector3.one * progress;
        }
        else
        {
            // スライド ＋ フェード
            targetRect.anchoredPosition = defaultPos + new Vector2(0, (progress - 1f) * 100f);
            if(canvasGroup) canvasGroup.alpha = progress;
        }
    }
}
