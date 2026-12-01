//------------------------------------
// TitleProc.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

//------------------------------------
// タイトル管理
//------------------------------------
public class TitleProc : BaseScene
{
    [SerializeField] private ChangeScene changeScene;

    // モードセレクトを開く
    public void OnOpenModeSelect(WindowProc windowProc)
    {
        proc.Push(windowProc);
    }

    public void OnNextScene()
    {
        changeScene?.OnChangeScene();
    }
}