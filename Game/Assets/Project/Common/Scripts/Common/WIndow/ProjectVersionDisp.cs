//------------------------------------
// ProjectVersionDisp.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using TMPro;

//------------------------------------
// プロジェクトのバージョンをテキストに反映管理
//------------------------------------
public class ProjectVersionDisp : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI versionText;

    void Awake()
    {
        // TextMeshProUGUIがアタッチされていない場合は処理を中断
        if (versionText == null)
        {
            Debug.LogError("TextMeshProUGUI がアタッチされていません。", this);
            return;
        }

        // テキストに設定
        versionText.SetText("Ver. " + Application.version + "<br>©2026 MEE Create");
    }
}
