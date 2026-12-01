//------------------------------------
// SettingMain.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

//------------------------------------
// 設定のトップ画面
//------------------------------------
public class SettingMain : MonoBehaviour
{
    [SerializeField] private RectTransform contentParent;   // 親オブジェクト
    [SerializeField] private GameObject linePrefab;         // 区切り線
    [SerializeField] private List<GameObject> panelPrefabs; // パネル情報
    private List<ISettingPanel> panels = new List<ISettingPanel>();

    // システム画面の演出用
    [SerializeField] private UISlideEffect effect;

    RootWindowProc rootWindowProc;

    // パネルを生成
    private void Awake()
    {
        for(int i = 0; i < panelPrefabs.Count; i++)
        {
            // パネルの生成
            GameObject go = Instantiate(panelPrefabs[i], contentParent);
            var panel = go.GetComponent<ISettingPanel>();
            if(panel != null) panels.Add(panel);

            // 最後の項目以外には、下に区切り線を生成する
            if(i < panelPrefabs.Count - 1)
            {
                Instantiate(linePrefab, contentParent);
            }
        }
    }

    // 開く処理
    public void OnClickNext(RootWindowProc proc)
    {
        Time.timeScale = 0.0f;

        rootWindowProc = proc;

        // 生成済みの各パネルにデータを渡してUI表示を最新にする
        foreach(var panel in panels)
        {
            panel.Setup(SettingsManager.Instance.EditingSettings);
        }
    }

    // 閉じるとき
    public async void OnClickBack()
    {
        // 変更があるかチェック
        var manager = SettingsManager.Instance;

        // キャンセル
        SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);

        // 変更があったか
        bool bChanged = manager.EditingSettings.IsModify(SaveSystemData.GetInstance.GameData);
        if(bChanged)
        {
            await OnApply();  // 適用
        }

        if(BlurController.Instance != null)
        {
            BlurController.Instance.PopBlurCanvas();
        }

        // 反転エフェクト
        if(effect) await effect.OnPlayEffect(
            () => {
                // 画面を閉じる
                if(rootWindowProc) rootWindowProc.Pop(bPlaySound:false);

                Time.timeScale = 1.0f;
            });
    }

    // 適用ボタン
    private async UniTask OnApply()
    {
        await SettingsManager.Instance.ApplyChanges();
    }
}

