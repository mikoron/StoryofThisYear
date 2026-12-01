//------------------------------------
// InputBlockerManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using UnityEngine.UI;

//------------------------------------
// 入力操作の管理システム
//------------------------------------
public class InputBlockerManager : MonoBehaviour
{
    [SerializeField] private Image blockerImage;
    [SerializeField] private bool bBlocked = false;
    public bool IsBlocked => bBlocked;

#if UNITY_EDITOR
    [SerializeField] private Color debugColor = Color.red;
    [SerializeField] private bool debugEnabled = true;
#endif

    private void Awake()
    {
        // 入力可能
        SetBlock(false);
        blockerImage.color = Color.clear;
    }

    /// <param name="bBlock">trueで操作不能、falseで操作可能</param>
    public void SetBlock(bool bBlock)
    {
        if(blockerImage)
        {
            blockerImage.raycastTarget = bBlock;

#if UNITY_EDITOR
            if(debugEnabled)
            {
                Color color = bBlock ? debugColor : new Color(debugColor.r, debugColor.g, debugColor.b, 0f);
                blockerImage.color = color;
            }
#endif
        }
        bBlocked = bBlock;
    }
}
