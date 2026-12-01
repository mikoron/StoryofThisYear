//------------------------------------
// LineClearEffect.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using DG.Tweening;
using System;
using UnityEngine;

//------------------------------------
// ラインの削除演出
//------------------------------------
public class LineClearEffect : MonoBehaviour
{
    [SerializeField] private SpriteRenderer visualRenderer;
    [SerializeField] private SpriteRenderer visualRendererBack;

    private float waitDuration = 0.25f;     // 待機
    private float fadeDuration = 0.2f;      // フェード時間

    private bool bPlay = false;

    // 再生
    public async UniTask PlayAsync(Vector3 centerPos, Vector2 finalSize)
    {
        if(bPlay) return; // 演出中なら何もしない
        bPlay = true;
        try
        {
            // セットアップ
            transform.position = centerPos;
            visualRendererBack.size = visualRenderer.size = Vector2.zero;

            // 色を不透明に戻しておく
            Color startColor = visualRenderer.color;
            visualRenderer.color = new Color(startColor.r, startColor.g, startColor.b, 1f);

            // 拡大アニメーション
            var task1 = DOTween.To(() => visualRenderer.size, x => visualRenderer.size = x, finalSize, 0.2f)
                .SetEase(Ease.OutBack)
                .ToUniTask();
            var task2 = DOTween.To(() => visualRendererBack.size, x => visualRendererBack.size = x, finalSize, 0.2f)
                .SetEase(Ease.OutBack)
                .ToUniTask();

            await UniTask.WhenAll(task1, task2);

            // 待機
            await UniTask.Delay(TimeSpan.FromSeconds(waitDuration), ignoreTimeScale: true);

            // フェードアウト
            await visualRenderer.DOFade(0f, fadeDuration)
                .ToUniTask();

            Destroy(gameObject);
        }
        finally
        {
            bPlay = false; // 最後に必ずfalseに戻す
        }
    }
}