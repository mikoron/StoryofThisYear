//------------------------------------
// FadeObserver.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System;
using UnityEngine;

//------------------------------------
// フェードを実行するかの監視
//------------------------------------
public class FadeObserver : MonoBehaviour
{
    [SerializeField] 
    private GameObject fadeCanvasPrefab;
    
    // フェード用キャンバス
    private GameObject fadeCanvas;
    
    // フェードの実行管理
    private Fade fade;

    private void Awake()
    {
        // フェードCanvas生成（初回のみ）
        fadeCanvas = Instantiate(fadeCanvasPrefab);
        fadeCanvas.transform.SetParent(transform);
        fade = fadeCanvas.GetComponentInChildren<Fade>();

        if(fade == null)
        {
            Debug.LogError("Fade コンポーネントが見つかりません！");
        }
    }

    // 再生
    public void OnPlay(bool isFadeIn = true, float duration = 1.0f, Action onComplete = null, float waitBefore = 0f, float waitAfter = 0f, Action onEnd = null)
    {
        if(fade == null)
        {
            onComplete?.Invoke();
            return;
        }

        fade.OnPlay(isFadeIn, duration, onComplete, waitBefore, waitAfter, onEnd);
    }
}
