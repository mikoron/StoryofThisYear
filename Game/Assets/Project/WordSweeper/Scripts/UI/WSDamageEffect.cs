using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 画面の赤い縁と盤面カメラの揺れで被ダメージを表現する。
/// </summary>
public sealed class WSDamageEffect : MonoBehaviour
{
    [SerializeField] private CanvasGroup flashGroup;
    [SerializeField] private Transform shakeTarget;
    [SerializeField, Min(0.01f)] private float duration = 0.32f;
    [SerializeField, Range(0, 1)] private float flashAlpha = 0.85f;
    [SerializeField, Min(0)] private float shakeStrength = 0.08f;
    [SerializeField, Min(1)] private int shakeVibrato = 12;

    private Sequence sequence;
    private Vector3 restPosition;
    public bool IsPlaying { get; private set; }

    public void Play(Action complete)
    {
        Cancel();
        if(!isActiveAndEnabled)
        {
            complete?.Invoke();
            return;
        }

        IsPlaying = true;
        float effectDuration = Mathf.Max(0.01f, duration);
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.AppendInterval(effectDuration);

        if(flashGroup != null)
        {
            flashGroup.alpha = flashAlpha;
            sequence.Join(flashGroup.DOFade(0, effectDuration).SetEase(Ease.OutQuad));
        }

        if(shakeTarget != null)
        {
            restPosition = shakeTarget.localPosition;
            sequence.Join(shakeTarget.DOShakePosition(
                effectDuration,
                new Vector3(shakeStrength, shakeStrength * 0.4f, 0),
                shakeVibrato,
                90,
                false,
                true));
        }

        sequence.OnComplete(() =>
        {
            sequence = null;
            Restore();
            complete?.Invoke();
        });
    }

    public void Cancel()
    {
        sequence?.Kill();
        sequence = null;
        Restore();
    }

    private void Restore()
    {
        if(IsPlaying && shakeTarget != null)
        {
            shakeTarget.localPosition = restPosition;
        }

        if(flashGroup != null)
        {
            flashGroup.alpha = 0;
        }

        IsPlaying = false;
    }

    private void OnDisable()
    {
        Cancel();
    }

    private void OnDestroy()
    {
        Cancel();
    }
}
