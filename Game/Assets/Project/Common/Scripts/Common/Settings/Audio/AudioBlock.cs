//------------------------------------
// AudioBlock.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using UnityEngine.EventSystems;

// 音量値をブロック反映
public class AudioBlock : MonoBehaviour, IPointerClickHandler
{
    private AudioLevelUI cOwner;
    // 番号
    private int nIndex;

    // 初期化
    public void Initialize(AudioLevelUI cOwner, int i)
    {
        this.cOwner = cOwner;
        nIndex = i;
    }

    // クリックされたときに呼ばれるインターフェースメソッド
    public void OnPointerClick(PointerEventData eventData)
    {
        if(cOwner == null) return;

        cOwner.OnCurrentVolume(nIndex);
        SoundManager.Instance.PlaySound(AudioID.SE_SELECT);
    }
}
