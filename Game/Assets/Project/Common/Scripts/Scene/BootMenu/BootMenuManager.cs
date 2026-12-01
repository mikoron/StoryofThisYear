//------------------------------------
// BootMenuManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using TMPro;
using UnityEngine;

//------------------------------------
// 起動メニュー管理機能
//------------------------------------
public class BootMenuManager : MonoBehaviour
{
    // ボタンのテンプレートprefab
    [SerializeField] 
    private GameObject tempButton;

    [SerializeField]
    private Transform buttonParentTrans;

    private void Awake()
    {
        // シーンの種類分ボタンを作成
        for (int i = 1; i < (int)eSceneType.NUM; i++)
        {
            // オブジェクトを生成
            GameObject obj = Instantiate(tempButton, buttonParentTrans);

            // ステージボタンの操作管理データを取得
            BootMenuButtonController data = obj.GetComponent<BootMenuButtonController>();
            data.SetStageButtonGenerator(this);

            // ステージタイプを取得
            eSceneType type = (eSceneType)i;
            obj.name = type.ToString();
            data.SetSceneType(type);

            // prefabの0番目の子オブジェクトのテキストを取得
            TextMeshProUGUI text = obj.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
            text.text = RootSceneManager.ConvertKeyName(type);
        }
    }
}
