//------------------------------------
// BootMenuButtonController.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

//----------------------------------
// 起動メニューのシーン切り替えボタンの操作
//----------------------------------
public class BootMenuButtonController : MonoBehaviour
{
    private RootSceneManager rootSceneManager;
    private eSceneType nSceneType;

    private BootMenuManager bootMenuManager;

    private void Start()
    {
        rootSceneManager = FindFirstObjectByType<RootSceneManager>();

        if (rootSceneManager == null)
        {
            Debug.LogError("[DebugMenuButtonController] RootSceneManager が見つかりません！");
        }
    }

    // ステージタイプを設定
    public void SetSceneType(eSceneType type)
    {
        nSceneType = type;
    }

    // メニュー管理クラスを設定
    public void SetStageButtonGenerator(BootMenuManager owner)
    {
        bootMenuManager = owner;
    }

    // ボタンを押した際のイベント
    public void OnClick()
    {
        if (bootMenuManager != null)
        {
            rootSceneManager.LoadScene(nSceneType);
        }
    }
}
