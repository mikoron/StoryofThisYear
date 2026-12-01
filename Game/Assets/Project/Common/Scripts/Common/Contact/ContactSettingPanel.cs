//------------------------------------
// ContactSettingPanel.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

//-----------------------------------
// 問い合わせ画面の表示ボタン機能
//-----------------------------------
public class ContactSettingPanel : MonoBehaviour, ISettingPanel
{
    [SerializeField] private ContactUI contactPrefab;

    private ContactUI contactPanel; // 生成した実体の保持用

    public void Setup(UtilityCommonMenu tempSettings)
    {

    }

    public void OnClickOpen()
    {
        if(contactPanel == null)
        {
            // 初回のみ生成
            // 生成先は、設定画面が乗っているCanvasや、最前面のCanvasを指定
            contactPanel = Instantiate(contactPrefab, transform.root);
        }
        contactPanel.Init();
    }
}