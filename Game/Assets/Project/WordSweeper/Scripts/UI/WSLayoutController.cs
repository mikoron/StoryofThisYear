using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// レイアウトの切り替え方法
/// </summary>
public enum WSLayoutMode
{
    Auto, // 表示領域の縦横比で自動切り替え
    Landscape, // 横レイアウト
    Portrait // 縦レイアウト
}

/// <summary>
/// 盤面データを変更せず、表示領域の縦横比に応じてUIを切り替える。シーン固有の制御はイベントで接続する
/// </summary>
public sealed class WSLayoutController : MonoBehaviour
{
    /// <summary>
    /// 縦レイアウト時の配置設定と、元の配置へ戻すための初期値
    /// </summary>
    [Serializable]
    public sealed class Placement
    {
        public RectTransform target; // 配置を変更する対象
        public Vector2 position; // 縦配置での中央基準の位置
        public Vector2 size; // 縦配置でのサイズ
        public Vector3 scale = Vector3.one; // 縦配置での拡大率
        // 元の配置へ戻すため、実行時に保存する値
        [NonSerialized] public Vector2 oldPosition, oldSize, oldMin, oldMax, oldPivot;
        [NonSerialized] public Vector3 oldScale;
    }

    [SerializeField] private WSLayoutMode mode;
    [SerializeField] private CanvasScaler[] scalers;
    [SerializeField] private Placement[] portraitPlacements;
    // 縦レイアウトのUI配置に使用する基準解像度
    [SerializeField] private Vector2 portraitResolution = new Vector2(1080, 1920);
    public bool IsPortrait { get; private set; }
    public WSLayoutMode Mode => mode;
    public Vector2Int LastAppliedSize => new Vector2Int(lastWidth, lastHeight);

    public event Func<bool> LayoutChangeAllowed;
    public event Action<bool> LayoutApplied;
    // CanvasScalerの初期設定
    private Vector2[] oldResolutions;
    private float[] oldMatches;
    private bool bInitialized; // 初期設定を保存済みか
    private bool bApplied; // レイアウトを適用済みか
    // 最後に適用した表示領域のサイズとモード
    private int lastWidth, lastHeight;
    private WSLayoutMode lastMode;
    private void Awake()
    {
        Initialize();
    }

    /// <summary>
    /// 元のレイアウトへ復元できるよう、初期設定を一度だけ保存する
    /// </summary>
    private void Initialize()
    {
        if(bInitialized) return;

        bInitialized = true;
        oldResolutions = new Vector2[scalers.Length];
        oldMatches = new float[scalers.Length];
        // CanvasScalerの基準解像度と、幅・高さの合わせ方を保存
        for(int i = 0; i < scalers.Length; i++)
        {
            oldResolutions[i] = scalers[i].referenceResolution;
            oldMatches[i] = scalers[i].matchWidthOrHeight;
        }

        // 各UIの位置・サイズ・アンカー・拡大率を保存
        foreach(var p in portraitPlacements)
        {
            if(p.target == null)
            {
                continue;
            }

            p.oldPosition = p.target.anchoredPosition;
            p.oldSize = p.target.sizeDelta;
            p.oldMin = p.target.anchorMin;
            p.oldMax = p.target.anchorMax;
            p.oldPivot = p.target.pivot;
            p.oldScale = p.target.localScale;
        }
    }

    private void LateUpdate()
    {
        if(LayoutChangeAllowed != null)
        {
            foreach(Func<bool> allow in LayoutChangeAllowed.GetInvocationList())
            {
                if(!allow()) return;
            }
        }

        // 表示領域とモードが変わっていなければ、再適用しない
        if(bApplied && lastWidth == Screen.width && lastHeight == Screen.height && lastMode == mode)
        {
            return;
        }

        // 縦を指定した場合、またはAutoで表示領域が縦長の場合に縦配置を適用
        Apply(mode == WSLayoutMode.Portrait || (mode == WSLayoutMode.Auto && Screen.height > Screen.width));
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        lastMode = mode;
    }

    /// <summary>
    /// 縦レイアウトを適用するか、保存した元の横レイアウトへ戻す
    /// </summary>
    public void Apply(bool portrait)
    {
        Initialize();
        IsPortrait = portrait;
        bApplied = true;
        // 縦配置では基準解像度を変更し、画面幅に合わせてUIを拡縮
        for(int i = 0; i < scalers.Length; i++)
        {
            scalers[i].referenceResolution = portrait ? portraitResolution : oldResolutions[i];
            scalers[i].matchWidthOrHeight = portrait ? 0 : oldMatches[i];
        }

        // 縦配置は中央基準に統一し、横配置では元の設定を復元
        foreach(var p in portraitPlacements)
        {
            if(p.target == null)
            {
                continue;
            }

            p.target.anchorMin = portrait ? new Vector2(0.5f, 0.5f) : p.oldMin;
            p.target.anchorMax = portrait ? new Vector2(0.5f, 0.5f) : p.oldMax;
            p.target.pivot = portrait ? new Vector2(0.5f, 0.5f) : p.oldPivot;
            p.target.anchoredPosition = portrait ? p.position : p.oldPosition;
            p.target.sizeDelta = portrait ? p.size : p.oldSize;
            p.target.localScale = portrait ? p.scale : p.oldScale;
        }

        LayoutApplied?.Invoke(portrait);
        // 配置変更を即座にCanvasへ反映
        Canvas.ForceUpdateCanvases();
    }
}
