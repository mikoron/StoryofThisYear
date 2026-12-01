//------------------------------------
// BaseScene.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;

//------------------------------------
// シーンのベースクラス
//------------------------------------
public class BaseScene : MonoBehaviour
{
    [SerializeField] protected RootWindowProc proc;

    [SerializeField] private GameObject settingMain;
    private SettingMain setting;
    private WindowProc settingProc;

    protected virtual void Awake()
    {
        if(!proc) proc = GetComponent<RootWindowProc>();
    }

    // ランキングを表示
    public void OnRankingProc(WindowProc windowProc)
    {
        // ランキングがなくても表示可能に
#if false
            // スコアがない場合はランキングを開けない
            if(!SaveSystemData.GetInstance.IsRanking())
            {
                SoundManager.Instance.PlaySound(AudioID.SE_DISABLED);
                return;
            }
            else
            {
                if(proc) proc.Push(windowProc);
            }
#else
        if(proc) proc.Push(windowProc);
#endif
    }

    // 設定ボタン入力
    public virtual void OnClickSettingButton()
    {
        if(!settingMain) return;

        if(!settingProc) settingProc = settingMain.GetComponent<WindowProc>();
        if(!setting) setting = settingMain.GetComponent<SettingMain>();

        proc.Push(settingProc);
        if(setting) setting.OnClickNext(proc);
    }
}