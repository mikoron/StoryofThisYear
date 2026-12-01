//------------------------------------
// TimeScaleToolbar.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

/// <summary>
/// Time.timeScaleを調整するためのツールバーを作成します。
/// </summary>
public static class LayerPickingToolbar
{
    private const string TOOLBAR_PATH = "MEE Create/Layer Picking";

    // Layer Picking Toolbarを作成
    [MainToolbarElement(TOOLBAR_PATH, defaultDockPosition = MainToolbarDockPosition.Left)]
    private static MainToolbarElement Create()
    {
        string label = LayerPickingFilter.CurrentLayerName;

        return new MainToolbarDropdown(new MainToolbarContent(label, "SceneViewで選択できるレイヤーを指定します。"), ShowMenu);
    }

    // Layer Picking Toolbarのドロップダウンメニューを表示
    private static void ShowMenu(Rect rect)
    {
        GenericMenu menu = new();

        menu.AddItem(new GUIContent("All Layers"),
            LayerPickingFilter.IsAllLayers,
            () =>
            {
                LayerPickingFilter.SetAllLayers();
                MainToolbar.Refresh(TOOLBAR_PATH);
            });

        menu.AddSeparator("");

        for(int i = 0; i < 32; i++)
        {
            string layerName = LayerMask.LayerToName(i);

            if(string.IsNullOrEmpty(layerName))
            {
                continue;
            }

            int layer = i;

            menu.AddItem(new GUIContent(layerName),
                LayerPickingFilter.CurrentLayer == layer,
                () =>
                {
                    LayerPickingFilter.SetLayer(layer);
                    MainToolbar.Refresh(TOOLBAR_PATH);
                });
        }

        menu.AddSeparator("");

        menu.AddItem(
            new GUIContent("Ignore Occluded"),
            LayerPickingFilter.IgnoreOccluded,
            () =>
            {
                LayerPickingFilter.IgnoreOccluded = !LayerPickingFilter.IgnoreOccluded;
            });

        menu.DropDown(rect);
    }
}

#endif