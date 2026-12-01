//------------------------------------
// BlurController.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// インスペクターで設定用
[System.Serializable]
public struct CanvasData
{
    public CanvasType type;
    public Canvas canvas;
}

// キャンバスの種類
public enum CanvasType 
{
    NONE,           // 指定なし

    MAIN_UI,        // メインに表示するUI
    SUB_UI_01,      // ポップアップ関係
    SUB_UI_02,      // ポップアップ関係

    // キャンバスの呼び
    DUMMY_01,
    DUMMY_02,
    DUMMY_03,
    DUMMY_04,
    DUMMY_05,

    NUM
}

//------------------------------------
// ブラーを行う際のキャンバスをスタックする機能
//------------------------------------
public class BlurController : MonoBehaviour
{
    public static BlurController Instance { get; private set; }

    [SerializeField] private Camera mainCamera;
    private UniversalAdditionalCameraData _cameraData;

    // 現在Cameraモードに切り替わっているCanvasの履歴を保持
    private Stack<Canvas> _blurCanvasStack = new Stack<Canvas>();
    
    // インスペクターから登録
    [SerializeField] private List<CanvasData> canvasList = new List<CanvasData>();
    private Dictionary<CanvasType, Canvas> canvasValuePairs = new Dictionary<CanvasType, Canvas>();

    void Awake()
    {
        if(Instance == null) Instance = this;
        _cameraData = mainCamera.GetUniversalAdditionalCameraData();
        
        // リストを辞書に変換
        foreach(var data in canvasList)
        {
            if(!canvasValuePairs.ContainsKey(data.type))
                canvasValuePairs.Add(data.type, data.canvas);
        }
    }

    private void OnDestroy()
    {
        Destroy(Instance);
    }

    // 生存しているUI関係をプッシュ
    public void PushBlurCanvas(CanvasType type)
    {
        if(canvasValuePairs.TryGetValue(type, out Canvas target))
        {
            PushBlurCanvas(target);
        }
    }

    // 指定したCanvasをブラー対象（Cameraモード）に切り替えてスタックに追加
    public void PushBlurCanvas(Canvas targetCanvas)
    {
        if(targetCanvas == null) return;

        // 既にスタックにある場合は何もしない
        if(_blurCanvasStack.Contains(targetCanvas)) return;

        // もし Dictionary に登録されていない Canvas だった場合、自動で DUMMY キーに割り当てる
        if(!canvasValuePairs.ContainsValue(targetCanvas))
        {
            RegisterToDummySlot(targetCanvas);
        }

        // Camera モードへの切り替え処理
        targetCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        targetCanvas.worldCamera = mainCamera;
        targetCanvas.planeDistance = 5;

        _blurCanvasStack.Push(targetCanvas);;
    }

    private void RegisterToDummySlot(Canvas newCanvas)
    {
        // DUMMY_01 ～ DUMMY_05 の中で、現在 Canvas が割り当てられていない（null）スロットを探す
        for(int i = (int)CanvasType.DUMMY_01; i <= (int)CanvasType.DUMMY_05; i++)
        {
            CanvasType dummyType = (CanvasType)i;
            if(!canvasValuePairs.ContainsKey(dummyType) || canvasValuePairs[dummyType] == null)
            {
                canvasValuePairs[dummyType] = newCanvas;
                Debug.Log($"[BlurController] 未登録のCanvasを {dummyType} に自動割り当てしました。");
                return;
            }
        }
        Debug.LogWarning("[BlurController] ダミースロットに空きがありません！");
    }

    // 最前面のCanvasを元のOverlayモードに戻してスタックから削除
    public void PopBlurCanvas()
    {
        if(_blurCanvasStack.Count == 0) return;

        Canvas lastCanvas = _blurCanvasStack.Pop();
        lastCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
    }

}
