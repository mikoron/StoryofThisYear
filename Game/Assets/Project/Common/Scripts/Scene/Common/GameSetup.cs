//------------------------------------
// GameSetup.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

//------------------------------------
// ゲームの初期化を行う
//------------------------------------
public class GameSetup : MonoBehaviour
{
    [SerializeField]
    CustomLocalizationSettings settings;

    void Start()
    {
        // テキストの初期化
        TextManager.Initialize(settings);
    }
}
