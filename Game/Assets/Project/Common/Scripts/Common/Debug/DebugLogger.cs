//------------------------------------
// DebugLogger.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

//------------------------------------
// デバッグログ表示管理
//------------------------------------
public class DebugLogger : MonoBehaviour
{
    private static DebugLogger _instance;
    public static DebugLogger Instance
    {
        get
        {
            if(_instance == null)
            {
                // シーン内からEffectManagerを探す
                _instance = FindFirstObjectByType<DebugLogger>();

                // 存在しない場合は新しくGameObjectを作成
                if(_instance == null)
                {
                    GameObject obj = new GameObject("DebugLogger");
                    _instance = obj.AddComponent<DebugLogger>();
                }

            }
            return _instance;
        }
    }

    private TextMeshProUGUI text;
    private ScrollRect scrollRect;

    // 画面内に表示する用
    private List<string> logList = new();
    private int maxLines = 10;

    private List<string> fullLogList = new(); // 保存用

    // これまでのログをすべて削除
    public static void Clear()
    {
        Instance.logList.Clear();
    }

    public static void Log(string message, LogType type = LogType.Log)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(message); // Unity標準ログにも出す
        if(Instance != null)
        {
            Instance.AppendLog(message, type); 
        }
#endif
    }

    void Awake()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(text == null || scrollRect == null)
        {
            CreateDebugUI(); // 開発時だけログ表示を生成する。
        }
#endif
    }

    // デバッグ用のUIを生成
    private void CreateDebugUI()
    {
        GameObject canvasObj = new GameObject("InGameLoggerCanvas");
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>();
        // 空のログ欄が盤面入力を遮らないよう、表示専用にする。
        CanvasGroup group = canvasObj.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;

        // スクロールビューオブジェクト作成
        GameObject scrollViewObj = new GameObject("ScrollView");
        scrollViewObj.transform.SetParent(canvasObj.transform, false);
    
        RectTransform scrollRectTransform = scrollViewObj.AddComponent<RectTransform>();
        scrollRectTransform.anchorMin = new Vector2(1f, 0.5f); // 右下
        scrollRectTransform.anchorMax = new Vector2(1f, 0.5f); // 右下
        scrollRectTransform.pivot = new Vector2(1f, 0.5f);     // 右下
        scrollRectTransform.anchoredPosition = new Vector2(-10f, 10f); // 右下から10px左・上
        scrollRectTransform.sizeDelta = new Vector2(400f, 200f);       // 幅400, 高さ200

        ScrollRect sr = scrollViewObj.AddComponent<ScrollRect>();
        scrollRect = sr;

        // テキストオブジェクト作成
        GameObject textObj = new GameObject("LogText");
        textObj.transform.SetParent(scrollViewObj.transform, false);

        RectTransform textRectTransform = textObj.AddComponent<RectTransform>();
        textRectTransform.anchorMin = new Vector2(0f, 0f);
        textRectTransform.anchorMax = new Vector2(1f, 1f);
        textRectTransform.offsetMin = Vector2.zero;
        textRectTransform.offsetMax = Vector2.zero;

        TextMeshProUGUI tmpText = textObj.AddComponent<TextMeshProUGUI>();
        tmpText.raycastTarget = false;
        tmpText.fontSize = 20;
        tmpText.fontStyle = FontStyles.Bold;

        text = tmpText;
        sr.content = textRectTransform;
    }

    // ログをscrollに追加
    private void AppendLog(string message, LogType type)
    {
        if(text == null || scrollRect == null) return;

        string coloredMessage = message;
        switch(type)
        {
            case LogType.Warning:
                coloredMessage = $"<color=yellow>{message}</color>";
                break;
            case LogType.Error:
            case LogType.Exception:
                coloredMessage = $"<color=red>{message}</color>";
                break;
            case LogType.Log:
            default:
                coloredMessage = $"<color=black>{message}</color>";
                break;
        }

        logList.Add(coloredMessage);
        if(logList.Count > maxLines) logList.RemoveAt(0);
        text.text = string.Join("\n", logList);

        // スクロールバーを一番下に
        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0f;

        fullLogList.Add($"[{type}] {message}");
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // ゲームの実行が終えた際に発動するイベント
    void OnApplicationQuit()
    {
        SaveLogsToFile();
    }

    // ログデータをファイルに保存
    private void SaveLogsToFile()
    {
        // ログがなければ保存しない
        if(fullLogList.Count <= 0) return;

        string folder = Application.temporaryCachePath; // 一時フォルダ（Unity Editorでも存在）
        string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string filename = $"debug_log_{timestamp}.txt";
        string filePath = System.IO.Path.Combine(folder, filename);

        try
        {
            System.IO.File.WriteAllLines(filePath, fullLogList);
            Debug.Log($"[InGameLogger] Log saved to: {filePath}");
        }
        catch(System.Exception ex)
        {
            Debug.LogError($"[InGameLogger] Failed to save log: {ex.Message}");
        }
    }
#endif
}