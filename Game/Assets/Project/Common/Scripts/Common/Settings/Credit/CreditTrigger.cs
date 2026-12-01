//------------------------------------
// CreditTrigger.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

//------------------------------------
// クレジットの表示切り替え
//------------------------------------
public class CreditTrigger : MonoBehaviour, ISettingPanel
{
    [SerializeField] private CreditUI creditPrefab; // プレハブをアサイン

    private CreditUI _creditInstance; // 生成した実体の保持用

    public void Setup(UtilityCommonMenu tempSettings)
    {
    }

    // 設定項目として「決定」された時
    public void OnDecide()
    {
        if(_creditInstance == null)
        {
            // 初回のみ生成
            // 生成先は、設定画面が乗っているCanvasや、最前面のCanvasを指定
            _creditInstance = Instantiate(creditPrefab, transform.root);
        }

        // 表示開始
        _creditInstance.Open();

        SoundManager.Instance.PlaySound(AudioID.SE_DECIDE);
    }
}