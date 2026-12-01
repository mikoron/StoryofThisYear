using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// オーディオの種類
/// </summary>
public enum AudioType
{
    None = 0,
    Master = 101,
    BGM = 201,
    SE = 301,
}

[CreateAssetMenu(menuName = "Audio/AudioDatabase")]
public class AudioDatabase : ScriptableObject
{
    [SerializeField] private AudioAsset[] bgmAssets;
    [SerializeField] private AudioAsset[] seAssets;
    private Dictionary<AudioID, AudioAsset> audioDict;

    // 初期化
    public void Initialize()
    {
        if(audioDict != null)
        {
            return;
        }

        audioDict = new Dictionary<AudioID, AudioAsset>();
        Register(bgmAssets);
        Register(seAssets);
    }

    // データベースからオーディオ情報を取得
    public bool Get(AudioID id, out AudioAsset asset)
    {
        if(audioDict == null)
        {
            Initialize();
        }
        return audioDict.TryGetValue(id, out asset);
    }

    // オーディオ情報を登録
    private void Register(AudioAsset[] assets)
    {
        foreach(AudioAsset asset in assets)
        {
            if(asset == null)
            {
                continue;
            }

            if(!audioDict.TryAdd(asset.id, asset))
            {
                Debug.LogWarning($"Duplicate AudioID : {asset.id}");
            }
        }
    }
}
