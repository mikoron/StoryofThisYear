//------------------------------------
// SoundManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Audio;

//------------------------------------
// サウンド管理クラス
//------------------------------------
public class SoundManager : MonoBehaviour
{
    // シングルトン
    public static SoundManager Instance { get; private set; }

    [SerializeField] private AudioDatabase audioDatabase;       // サウンドデータベース

    [Header("Audio Mixer Groups")]
    [SerializeField] private AudioMixerGroup bgmGroup;
    [SerializeField] private AudioMixerGroup seGroup;

    private int poolSize = 5;                                  // 保存できる上限

    // SE用
    private Queue<AudioSource> seSourcePool;                    // SE用プール
    private readonly List<AudioSource> seSources = new();
    private readonly HashSet<AudioSource> pooledSources = new();

    private Dictionary<AudioID, AudioSource> activeLoopSources; // BGM/ループSE用
    private Queue<AudioSource> loopSourcePool;

    private Dictionary<AudioID, CancellationTokenSource> fadeCancelTokens = new();  // フェード管理
    public AudioID? CurrentBGMId { get; private set; }

    private void Awake()
    {
        if(Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        Initialize();
    }

    private void Initialize()
    {
        // AudioDatabase初期化
        audioDatabase.Initialize();

        // SE用プール生成
        seSourcePool = new Queue<AudioSource>();
        for(int i = 0; i < poolSize; i++)
        {
            AudioSource source = CreatePooledSource(i);

            ReturnPooledSource(source);
        }

        activeLoopSources = new Dictionary<AudioID, AudioSource>();

        // サウンドを再生
        PlaySound(AudioID.BGM_TITLE, loop: true);
    }

    // プール情報を生成
    private AudioSource CreatePooledSource(int index = -1)
    {
        string objectName =
            index >= 0
                ? $"2D SE Audio Source {index:00}"
                : $"2D SE Audio Source {seSources.Count:00}";

        GameObject sourceObject = new GameObject(objectName);

        sourceObject.transform.SetParent(transform);

        AudioSource source = sourceObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = seGroup;

        // 待機状態
        sourceObject.SetActive(false);

        seSources.Add(source);

        return source;
    }

    // ループ用AudioSourceを生成
    private AudioSource CreateLoopSource(AudioID audioId)
    {
        GameObject sourceObject = new GameObject($"2D Loop Audio Source [{audioId}]");

        sourceObject.transform.SetParent(transform);

        AudioSource source = sourceObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.spatialBlend = 0f;

        return source;
    }

    // オーディオグループを取得
    public AudioMixerGroup GetMixerGroup(AudioType type)
    {
        switch(type)
        {
            case AudioType.BGM: return bgmGroup;
            case AudioType.SE: return seGroup;
            default: return null;
        }
    }

    // サウンドを再生
    public void PlaySound(AudioID audioId, bool loop = false)
    {
        if(!audioDatabase.Get(audioId, out AudioAsset asset))
        {
            Debug.LogWarning($"AudioID '{audioId}' が見つかりません");
            return;
        }

        if(asset.clip == null)
        {
            Debug.LogWarning($"AudioAsset '{asset.id.ToString()}' に AudioClip が設定されていません。");
            return;
        }

        if(loop)
        {
            PlayLoopSound(audioId, asset);
            return;
        }

        PlaySEAsync(asset).Forget();
    }

    // 素材未設定の段階でも、警告を出さず再生可能か確認する。
    public bool HasAudioClip(AudioID audioId)
    {
        return audioId != AudioID.NONE && audioDatabase != null &&
            audioDatabase.Get(audioId, out AudioAsset asset) && asset != null && asset.clip != null;
    }


    // SEを再生
    private async UniTaskVoid PlaySEAsync(AudioAsset asset)
    {
        AudioSource source = GetPooledSource();

        source.gameObject.name = $"2D SE Audio Source [{asset.id}]";

        source.clip = asset.clip;
        source.outputAudioMixerGroup = GetMixerGroup(asset.type);

        source.loop = false;
        source.volume = 1f;

        // 再生中であることをHierarchy上でも確認できる
        source.gameObject.SetActive(true);

        source.Play();

        // 再生終了まで待機
        await UniTask.WaitUntil(() => source == null || !source.isPlaying, cancellationToken: this.GetCancellationTokenOnDestroy());

        if(source == null)
        {
            return;
        }

        ReturnPooledSource(source);
    }

    // ループサウンド再生
    private void PlayLoopSound(AudioID audioId, AudioAsset asset)
    {
        StopSound(audioId);

        AudioSource source = CreateLoopSource(audioId);

        activeLoopSources[audioId] = source;

        source.clip = asset.clip;
        source.outputAudioMixerGroup = GetMixerGroup(asset.type);

        source.loop = true;
        source.volume = 1f;

        source.Play();

        if(asset.type == AudioType.BGM)
        {
            CurrentBGMId = audioId;
        }
    }

    // SEプールから取得
    private AudioSource GetPooledSource()
    {
        AudioSource source;

        if(seSourcePool.Count > 0)
        {
            source = seSourcePool.Dequeue();
            pooledSources.Remove(source);
            return source;
        }

        // 空きがない場合は追加生成
        source = CreatePooledSource();
        return source;
    }

    // SEをプールへ返却
    private void ReturnPooledSource(AudioSource source)
    {
        if(source == null)
        {
            return;
        }

        // 二重返却防止
        if(pooledSources.Contains(source))
        {
            return;
        }

        source.Stop();

        source.clip = null;
        source.loop = false;
        source.volume = 1f;

        source.gameObject.name = $"2D SE Audio Source {seSources.IndexOf(source):00}";

        // 待機状態
        source.gameObject.SetActive(false);

        seSourcePool.Enqueue(source);
        pooledSources.Add(source);
    }

    // ループサウンドをプールへ返却
    private void ReturnLoopSource(AudioSource source)
    {
        if(source == null)
        {
            return;
        }

        source.Stop();
        source.clip = null;
        source.loop = false;
        source.volume = 1f;

        source.gameObject.SetActive(false);

        loopSourcePool.Enqueue(source);
    }

    // サウンドを停止
    public void StopSound(AudioID id)
    {
        if(!activeLoopSources.TryGetValue(id, out AudioSource source))
        {
            return;
        }

        // フェード中ならキャンセル
        if(fadeCancelTokens.TryGetValue(id, out var cts))
        {
            cts.Cancel();
            cts.Dispose();
            fadeCancelTokens.Remove(id);
        }

        if(source != null)
        {
            source.Stop();
            source.clip = null;
            source.gameObject.SetActive(false);
        }

        activeLoopSources.Remove(id);
        ReturnLoopSource(source);

        if(CurrentBGMId == id)
        {
            CurrentBGMId = null;
        }
    }

    // すべてのサウンドを停止（シーン遷移時などに便利）
    public void StopAll()
    {
        // フェード停止
        foreach(var cts in fadeCancelTokens.Values)
        {
            cts?.Cancel();
            cts?.Dispose();
        }

        fadeCancelTokens.Clear();

        // ループサウンド停止
        foreach(var kvp in activeLoopSources)
        {
            ReturnLoopSource(kvp.Value);
        }

        activeLoopSources.Clear();
        CurrentBGMId = null;

        // SE停止
        foreach(var source in seSources)
        {
            if(source == null)
            {
                continue;
            }

            if(source.isPlaying)
            {
                source.Stop();
            }

            ReturnPooledSource(source);
        }
    }

    // フェードイン
    public void FadeIn(AudioID id, float duration = 1f, bool isLoop = true)
    {
        if(!audioDatabase.Get(id, out AudioAsset asset))
        {
            return;
        }

        if(asset.clip == null)
        {
            return;
        }

        if(isLoop && activeLoopSources.ContainsKey(id))
        {
            return;
        }

        AudioSource source = CreateLoopSource(id);

        source.clip = asset.clip;
        source.outputAudioMixerGroup = GetMixerGroup(asset.type);

        source.loop = isLoop;
        source.volume = 0f;

        source.Play();

        if(isLoop)
        {
            activeLoopSources[id] = source;
        }

        // 既存フェードをキャンセル
        if(fadeCancelTokens.TryGetValue(id, out CancellationTokenSource cts))
        {
            cts.Cancel();
            cts.Dispose();
        }

        cts = new CancellationTokenSource();

        fadeCancelTokens[id] = cts;

        FadeAudio(source, 1f, duration, id).Forget(e => Debug.LogException(e));
    }

    // フェードアウト
    public void FadeOut(AudioID id, float duration = 1f)
    {
        if(!activeLoopSources.TryGetValue(id, out AudioSource source))
        {
            return;
        }

        if(fadeCancelTokens.TryGetValue(id, out CancellationTokenSource cts))
        {
            cts.Cancel();
            cts.Dispose();
        }

        cts = new CancellationTokenSource();

        fadeCancelTokens[id] = cts;

        FadeAudio(source, 0f, duration, id, stopAfterFade: true).Forget(e => Debug.LogException(e));
    }

    // フェード処理
    private async UniTask FadeAudio(AudioSource source, float targetVolume, float duration, AudioID id, bool stopAfterFade = false)
    {
        if(!fadeCancelTokens.TryGetValue(id, out CancellationTokenSource tokenSource))
        {
            return;
        }

        CancellationToken token = tokenSource.Token;

        float startVolume = source.volume;
        float timer = 0f;

        try
        {
            while(timer < duration)
            {
                token.ThrowIfCancellationRequested();

                timer += Time.unscaledDeltaTime;

                source.volume = Mathf.Lerp(startVolume, targetVolume, timer / duration);

                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }

            source.volume = targetVolume;
        }
        catch(OperationCanceledException)
        {
            return;
        }

        if(stopAfterFade)
        {
            source.Stop();

            activeLoopSources.Remove(id);

            if(CurrentBGMId == id)
            {
                CurrentBGMId = null;
            }

            Destroy(
                source.gameObject
            );
        }

        if(fadeCancelTokens.TryGetValue(id, out CancellationTokenSource currentCts) && currentCts == tokenSource)
        {
            currentCts.Dispose();

            fadeCancelTokens.Remove(id);
        }
    }

    // 現在のBGMから新しいBGMへクロスフェード
    public void CrossFadeBGM(AudioID newId, float duration = 1f)
    {
        if(!audioDatabase.Get(newId, out AudioAsset newAsset) || newAsset.type != AudioType.BGM)
        {
            Debug.LogWarning($"AudioID {newId} はBGMとして無効です。");

            return;
        }

        if(CurrentBGMId.HasValue && CurrentBGMId.Value != newId)
        {
            FadeOut(CurrentBGMId.Value, duration);
        }

        FadeIn(newId, duration, isLoop: true);

        CurrentBGMId = newId;
    }
}
