//------------------------------------
// SaveAnimationView.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using System;
using UnityEngine;
using UnityEngine.UI;

//------------------------------------
// セーブアニメーション描画
//------------------------------------
public class SaveAnimationView : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform loadingIcon; // 回転させたい丸いアイコン
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private float rotateSpeed = 360f; // 1秒間に何回回るか（度）

    [Header("アイコン")]
    [SerializeField] private GameObject dotPrefab;   // ドットのPrefab
    [SerializeField] private Transform dotParent;     // ドットを配置する親（これを回す）
    [SerializeField] private int dotCount = 8;      // ドットの数
    [SerializeField] private float radius = 50f;     // 円の半径

    private bool _isRotating = false;

    private void Awake() => canvasGroup.alpha = 0;

    private void Start()
    {
        CreateDots();
    }

    // 丸画像を作成
    private void CreateDots()
    {
        for(int i = 0; i < dotCount; i++)
        {
            // 角度を計算
            float angle = i * MathF.PI * 2 / dotCount;
            Vector3 pos = new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0) * radius;

            // 生成して配置
            GameObject dot = Instantiate(dotPrefab, dotParent);
            RectTransform rectTrans = dot.GetComponent<RectTransform>();
            rectTrans.anchoredPosition = pos;

            // 透明度を 1.0 ～ 0.1 の間で段階的に設定
            Image img = dot.GetComponent<Image>();
            if(img != null)
            {
                Color color = img.color;
                float t = (float)i / dotCount;
                color.a = Mathf.Lerp(0.7f, 0.0f, Mathf.Pow(t, 2));
                img.color = color;
            }
        }
    }

    // 回転アニメ開始
    public async UniTask PlayIn()
    {
        _isRotating = true;
        await Fade(1f);
    }

    // 回転アニメ終了
    public async UniTask PlayOut()
    {
        await Fade(0f);
        _isRotating = false; // 回転を止める
    }

    // 保存の成功・失敗にかかわらず、演出を終了する。
    public void Stop()
    {
        _isRotating = false;
        canvasGroup.alpha = 0f;
    }

    private void OnDisable()
    {
        Stop();
    }

    private void Update()
    {
        if(!_isRotating) return;

        loadingIcon.Rotate(0, 0, -rotateSpeed * Time.unscaledDeltaTime);
    }

    // フェード処理
    private async UniTask Fade(float targetAlpha)
    {
        float startAlpha = canvasGroup.alpha;
        float time = 0;
        while(time < fadeDuration)
        {
            time += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, time / fadeDuration);
            await UniTask.Yield();
        }
        canvasGroup.alpha = targetAlpha;
    }
}