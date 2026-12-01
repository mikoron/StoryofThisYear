//------------------------------------
// ChangeScene.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

//----------------------------------
// 簡易シーン切り替え
//----------------------------------
public class ChangeScene : MonoBehaviour
{
    [SerializeField] private eSceneType targetScene;

    private RootSceneManager rootSceneManager;

    [SerializeField]
    private bool bSound = false;

    private void Awake()
    {
        // より安全な取得方法（シーン内に1つだけある前提）
        rootSceneManager = FindFirstObjectByType<RootSceneManager>(); 

        if(rootSceneManager == null)
        {
            Debug.LogError("[ChangeScene] RootSceneManager が見つかりません！");
        }
    }

    // シーンを切り替え
    public void OnChangeScene()
    {
        if(rootSceneManager != null)
        {
            if (bSound) SoundManager.Instance.PlaySound(AudioID.SE_DECIDE);
            rootSceneManager.LoadScene(targetScene);
        }
    }
}
