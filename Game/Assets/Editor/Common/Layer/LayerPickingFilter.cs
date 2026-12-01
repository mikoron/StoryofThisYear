//------------------------------------
// GameMenuObserver.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//------------------------------------
// メニュー画面の管理機能
//------------------------------------
[InitializeOnLoad]
public static class LayerPickingFilter
{
    private const string PREF_KEY = "MEECreate.LayerPicking";
    private const int ALL_LAYER = -1;

    private const string IGNORE_OCCLUDED_KEY = "MEECreate.LayerPicking.IgnoreOccluded";
    public static bool IgnoreOccluded
    {
        get => EditorPrefs.GetBool(IGNORE_OCCLUDED_KEY, false);
        set => EditorPrefs.SetBool(IGNORE_OCCLUDED_KEY, value);
    }

    public static int CurrentLayer { get; private set; }

    public static bool IsAllLayers => CurrentLayer == ALL_LAYER;

    public static string CurrentLayerName
    {
        get
        {
            if(IsAllLayers)
            {
                return "All";
            }

            return LayerMask.LayerToName(CurrentLayer);
        }
    }

    static LayerPickingFilter()
    {
        CurrentLayer = EditorPrefs.GetInt(PREF_KEY, ALL_LAYER);
        SceneView.duringSceneGui += OnSceneGUI;
    }

    // レイヤーを設定
    public static void SetLayer(int layer)
    {
        CurrentLayer = layer;
        EditorPrefs.SetInt(PREF_KEY, layer);
    }

    // すべてのレイヤーを選択
    public static void SetAllLayers()
    {
        SetLayer(ALL_LAYER);
    }

    // SceneViewのGUIイベントを処理
    private static void OnSceneGUI(SceneView sceneView)
    {
        if(IsAllLayers)
        {
            return;
        }

        Event e = Event.current;

        // デフォルトの選択処理を無効化
        if(e.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        }

        if(e.type != EventType.MouseDown || e.button != 0 || e.alt)
        {
            return;
        }

        GameObject picked = PickGameObject(e.mousePosition);

        if(picked == null)
        {
            return;
        }

        if(picked.layer == CurrentLayer)
        {
            Selection.activeGameObject = picked;
        }

        e.Use();
    }

    // 選択可能なオブジェクトを取得
    private static GameObject PickGameObject(Vector2 mousePos)
    {
        if(!IgnoreOccluded)
        {
            return HandleUtility.PickGameObject(mousePos, false);
        }

        return PickBehindObjects(mousePos);
    }

    // 選択可能なオブジェクトを取得（背後のオブジェクトも含む）
    private static GameObject PickBehindObjects(Vector2 mousePos)
    {
        List<GameObject> ignore = new();

        while(true)
        {
            GameObject picked = HandleUtility.PickGameObject(mousePos, false, ignore.ToArray());

            if(picked == null)
            {
                return null;
            }

            if(picked.layer == CurrentLayer)
            {
                return picked;
            }

            ignore.Add(picked);
        }
    }
}

#endif