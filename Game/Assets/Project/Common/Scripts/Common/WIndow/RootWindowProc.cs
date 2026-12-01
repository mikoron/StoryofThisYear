//------------------------------------
// RootWindowProc.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System.Collections.Generic;
using UnityEngine;

//------------------------------------
// ポップアップ表示管理機能
//------------------------------------
public class RootWindowProc : MonoBehaviour
{
    private Stack<WindowProc> uiStack = new Stack<WindowProc>();

    [SerializeField] 
    private bool isParentWindowProc = true;

    [SerializeField] 
    private WindowProc parentWindowProc;

    // ひとつ前の画面を表示にする
    [SerializeField]
    private bool isShow = true;

    private void Start()
    {
        if(parentWindowProc != null)
        {
            Init(parentWindowProc);
            return;
        }

        if(isParentWindowProc == false) return;

        WindowProc selfOwner = GetComponent<WindowProc>();
        if(selfOwner == null) selfOwner = gameObject.AddComponent<WindowProc>();

        // 自身を親として設定
        Init(selfOwner);
    }

    // 親となる管理画面
    private void Init(WindowProc ownerProc)
    {
        ownerProc.OnEnter();
        uiStack.Push(ownerProc);
    }

    // 追加
    public void Push(WindowProc proc)
    {
        if(uiStack.Count > 0 && isShow == false)
        {
            uiStack.Peek().OnExit();
        }

        proc.OnEnter();
        uiStack.Push(proc);

        // 決定
        SoundManager.Instance.PlaySound(AudioID.SE_DECIDE);
    }

    // 解放
    public void Pop()
    {
        Pop(true);
    }

    // 解放
    public void Pop(bool bPlaySound)
    {
        if(uiStack.Count == 0) return;

        var top = uiStack.Pop();
        top.OnExit();

        if(uiStack.Count > 0)
            uiStack.Peek().OnEnter();

        // キャンセル
        if(bPlaySound) SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);
    }

    // スタックに追加した内容をすべて非表示
    public void OnReleaseAll()
    {
        while(uiStack.Count > 1)
        {
            WindowProc proc = uiStack.Pop();
            proc.OnExit();
        }

        // 最後の1枚を再表示
        if(uiStack.Count == 1)
        {
            uiStack.Peek().OnEnter();
        }
    }
}
