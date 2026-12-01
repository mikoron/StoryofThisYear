//------------------------------------
// UiTween.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace StoryYear.Game
{
    //------------------------------------
    // 画面の小さな動き（UniTaskだけで動かす）
    //------------------------------------
    public static class UiTween
    {
        public static async UniTask Run(float duration, Action<float> step, CancellationToken token)
        {
            if(duration <= 0f) { step(1f); return; }
            float time = 0f;
            while(time < duration)
            {
                step(EaseInOut(time / duration));
                await UniTask.Yield(PlayerLoopTiming.Update, token);
                time += Time.unscaledDeltaTime;
            }
            step(1f);
        }

        public static UniTask Fade(CanvasGroup group, float to, float duration, CancellationToken token)
        {
            float from = group.alpha;
            return Run(duration, t => group.alpha = Mathf.Lerp(from, to, t), token);
        }

        public static UniTask Color(Graphic graphic, Color to, float duration, CancellationToken token)
        {
            var from = graphic.color;
            return Run(duration, t => graphic.color = UnityEngine.Color.Lerp(from, to, t), token);
        }

        private static float EaseInOut(float t) => t * t * (3f - 2f * t);
    }
}
