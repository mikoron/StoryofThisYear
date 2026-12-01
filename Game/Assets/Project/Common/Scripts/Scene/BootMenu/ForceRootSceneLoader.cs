//------------------------------------
// ForceRootSceneLoader.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

//----------------------------------
// ルートシーンから強制開始機能
//----------------------------------
[InitializeOnLoad]
public static class ForceRootSceneLoader
{
    private const string RootScenePath = "Assets/Scenes/RootScene.unity";

    static ForceRootSceneLoader()
    {
        SetPlayModeStartScene();
    }

    private static void SetPlayModeStartScene()
    {
        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(RootScenePath);

        if(sceneAsset == null)
        {
            Debug.LogWarning($"[AutoRootScene] RootScene not found: {RootScenePath}");
            return;
        }

        EditorSceneManager.playModeStartScene = sceneAsset;
        Debug.Log("[AutoRootScene] PlayMode start scene set to RootScene");
    }
}
#endif
