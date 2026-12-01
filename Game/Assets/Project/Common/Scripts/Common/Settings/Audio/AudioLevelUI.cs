//------------------------------------
// AudioLevelUI.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

// 各種項目に現在の音量を表示させる
public class AudioLevelUI : MonoBehaviour
{
    [SerializeField] 
    private GameObject blockObj;

    [SerializeField] 
    private Color activeColor = Color.black;

    [SerializeField]
    private Color clearColor = Color.white;

    List<GameObject> blockLists = new List<GameObject>();

    private int currentValue = 0;       // 現在の値

    [SerializeField] 
    private AudioType audioType = AudioType.None;

    // 音量変更時に呼び出すイベント（intは現在の値）
    public Action<AudioType, int> OnValueChanged;

    private RectTransform selfTrans;

    // ブロックの間隔
    private float fSpacing = 10.0f;

    public void SetValue(int value)
    {
        currentValue = Mathf.Clamp(value, AudioUtility.MIN_VALUE, AudioUtility.MAX_VALUE);
        RefreshView();
    }

    public int GetValue() { return currentValue; } 

    private void Awake()
    {
        selfTrans = GetComponent<RectTransform>();

        // 初期音量を設定
        currentValue = AudioUtility.MAX_VALUE;

        int blockCount = AudioUtility.MAX_VALUE;

        // 親のRectTransformの幅を取得
        float totalWidth = selfTrans.rect.width;

        // 各ブロックの幅（間隔を含めて調整）
        float blockWidth = (totalWidth - fSpacing * (blockCount - 1)) / blockCount;

        float blockHeight = selfTrans.rect.height;

        for (int i = 0; i < blockCount; i++)
        {
            GameObject obj = Instantiate(blockObj, transform);
            RectTransform blockRect = obj.GetComponent<RectTransform>();

            // ブロックを初期化
            AudioBlock block = blockRect.GetComponent<AudioBlock>();
            block.Initialize(this, i + 1);

            // サイズ設定
            blockRect.sizeDelta = new Vector2(blockWidth, blockHeight);

            // ブロック中心位置Xを計算（間隔を考慮）
            float blockCenterX = (blockWidth / 2f) + i * (blockWidth + fSpacing);

            blockRect.anchoredPosition = new Vector2(blockCenterX, 0);
            blockRect.anchorMin = new Vector2(0, 0.5f);
            blockRect.anchorMax = new Vector2(0, 0.5f);
            blockRect.pivot = new Vector2(0.5f, 0.5f);

            blockLists.Add(obj);
        }

        RefreshView(); // 初期状態を反映
    }

    // 現在の値までを画像を黒にそれ以上は画像を白に
    private void RefreshView()
    {
        for(int index = 0; index < AudioUtility.MAX_VALUE; index++)
        {
            GameObject block = blockLists[index];
            Image img = block.GetComponent<Image>();

            if(img == null) continue;

             img.color = (index < currentValue) ?
                 activeColor :  // アクティブ
                 clearColor;    // 非アクティブ
        }
    }

    // 値を上げる
    public void OnUp()
    {
        if(currentValue < AudioUtility.MAX_VALUE)
        {
            currentValue++;
            RefreshView();
            OnValueChanged?.Invoke(audioType, currentValue);
            SoundManager.Instance.PlaySound(AudioID.SE_DECIDE);
        }
        else
        {
            SoundManager.Instance.PlaySound(AudioID.SE_DISABLED);
        }
    }

    // 現在の音量に修正
    public void OnCurrentVolume(int nValue)
    {
        if(currentValue != nValue)
        {
            currentValue = nValue;
            RefreshView();
            OnValueChanged?.Invoke(audioType, nValue);
        }
    }

    // 値を下げる
    public void OnDown()
    {
        if(currentValue > 0)
        {
            currentValue--;
            RefreshView();
            OnValueChanged?.Invoke(audioType, currentValue);
            SoundManager.Instance.PlaySound(AudioID.SE_CANCEL);
        }
        else
        {
            SoundManager.Instance.PlaySound(AudioID.SE_DISABLED);
        }
    }

    public AudioType GetAudioType()
    {
        return audioType;
    }

    // オーディオミキサーの名前を返す
    public string GetAduioName()
    {
        return audioType switch
        {
            AudioType.Master => "Master",
            AudioType.BGM => "BGM",
            AudioType.SE => "SE",
            _ => string.Empty,
        };
    }
}
