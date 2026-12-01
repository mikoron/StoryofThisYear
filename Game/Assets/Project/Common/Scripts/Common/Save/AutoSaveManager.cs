//------------------------------------
// AutoSaveManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using System;
using Cysharp.Threading.Tasks;
using NaughtyAttributes;

//------------------------------------
// オートセーブ管理システム
//------------------------------------
public class AutoSaveManager : MonoBehaviour
{
    private static AutoSaveManager _instance;
    public static AutoSaveManager Instance => _instance;

    [SerializeField] private SaveAnimationView saveAnimation; // セーブ中アイコンなどのView
    [SerializeField] private InputBlockerManager inputBlocker;
    private bool isSaving = false;

    private void Awake()
    {
        if(_instance == null)
        {
            _instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    [Button]
    public void Play()
    {
        SaveAsync().Forget();
    }

    // オートセーブを実行
    public async UniTask SaveAsync(bool bSkip = false)
    {
        if(isSaving) return; // 二重セーブ防止

        isSaving = true;
        float previousTimeScale = Time.timeScale;

        try
        {
            Time.timeScale = 0.0f;

            // 入力をブロック（InputBlockerクラスと連携）
            if(inputBlocker) inputBlocker.SetBlock(true);

            if(bSkip)
            {
                await SaveSystemData.GetInstance.SaveAsync();
            }
            else
            {
                // セーブアニメーション開始
                if(saveAnimation != null) await saveAnimation.PlayIn();

                // 実際の保存処理
                await UniTask.WhenAll(SaveSystemData.GetInstance.SaveAsync(), UniTask.Delay(TimeSpan.FromMilliseconds(300), ignoreTimeScale: true));

                // セーブアニメーション終了
                if(saveAnimation != null) await saveAnimation.PlayOut();
            }
        }
        catch(Exception e)
        {
            Debug.LogError($"セーブ中にエラーが発生しました: {e}");
        }
        finally
        {
            // 保存に失敗した場合も、演出を残さない。
            if(saveAnimation != null)
            {
                saveAnimation.Stop();
            }

            // 何があっても最後は入力を解放
            if(inputBlocker) inputBlocker.SetBlock(false);
            isSaving = false;

            Time.timeScale = previousTimeScale;
        }
    }
}