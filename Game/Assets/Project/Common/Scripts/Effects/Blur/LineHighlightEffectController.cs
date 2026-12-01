//------------------------------------
// LineHighlightEffectController.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using UnityEngine.Tilemaps;

//------------------------------------
// 削除ラインのハイライト演出操作
//------------------------------------
public class LineHighlightEffectController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private TilemapRenderer targetRenderer;

    [Header("Emission Settings")]
    [SerializeField, ColorUsage(true, true)]
    private Color baseEmissionColor = new Color(0.55f, 0.32f, 0.11f, 0.5f);
    [SerializeField] private float pulseStrength = 0.65f;
    [SerializeField] private float pulseSpeed = 2.5f;

    private Material _material;
    private bool _isPulsing;
    private float _pulseTime;

    // 文字列比較を避けるためのキャッシュ
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private void Awake()
    {
        if(targetRenderer == null)
            targetRenderer = GetComponent<TilemapRenderer>();

        if(targetRenderer != null)
        {
            // material はインスタンス化されるため、他への影響を防げます
            _material = targetRenderer.material;
        }
    }

    private void Update()
    {
        if(!_isPulsing || _material == null) return;

        // ポーズ中も動かしたい場合は unscaledDeltaTime を使用
        _pulseTime += Time.unscaledDeltaTime;

        float t = Mathf.Sin(_pulseTime * pulseSpeed) * 0.5f + 0.5f;

        // 現在のBloom設定（Intensity 0.8 / Threshold 1.3）に合わせて強度を計算
        // アルファ値（透過度）を維持しつつ、色成分をパルスさせる
        Color emission = baseEmissionColor;
        float strength = 1f + (t * pulseStrength);

        // RGB成分のみに乗算し、A（透明度）は保持する
        Color finalColor = new Color(
            emission.r * strength,
            emission.g * strength,
            emission.b * strength,
            emission.a
        );

        _material.SetColor(BaseColorId, finalColor);
    }

    private void OnDestroy()
    {
        if(_material != null)
        {
            // メモリリーク防止のため明示的に破棄
            Destroy(_material);
        }
    }

    // --------------------------------------------------
    // Public API
    // --------------------------------------------------

    public void StartPulse()
    {
        // 多重呼び出し防止
        if(!_isPulsing)
        {
            _pulseTime = 0f;
            _isPulsing = true;
        }
    }

    public void StopPulse()
    {
        _isPulsing = false;
    }

#if false
    /// <summary>
    /// 消去確定時の強発光演出
    /// </summary>
    public async UniTask PlayClearGlow()
    {
        if(_material == null) return;

        var token = this.GetCancellationTokenOnDestroy();
        bool wasPulsing = _isPulsing;
        _isPulsing = false;

        try
        {
            // 瞬間的に輝度を上げる
            Color glowColor = baseEmissionColor * clearGlowMultiplier;
            glowColor.a = 1.0f; // 弾ける瞬間は不透明に近く
            _material.SetColor(BaseColorId, glowColor);

            await UniTask.Delay(System.TimeSpan.FromSeconds(clearGlowDuration),
                               ignoreTimeScale: true,
                               cancellationToken: token);

            _material.SetColor(BaseColorId, Color.black);
        }
        catch(System.OperationCanceledException) { }
        finally
        {
            _isPulsing = wasPulsing;
        }
    }
#endif
}