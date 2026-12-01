//------------------------------------
// GameExitManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

//------------------------------------
// ゲーム終了管理機能
//------------------------------------
public class GameExitManager : MonoBehaviour
{
    [SerializeField]
    private RootWindowProc rootWindowProc;

    [SerializeField]
    private YesNoWindow yesNoWindow;

    // ゲームを終了する
    public void Quit(WindowProc window)
    {
        if(rootWindowProc && yesNoWindow)
        {
            yesNoWindow.Open(KeyStringCommon.GetText(KeyStringCommonName.KEY_COMMON_GAME_QUIT_MESSAGE01), OnQuit);
            rootWindowProc.Push(window);
        }
    }

    // 終了処理
    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
