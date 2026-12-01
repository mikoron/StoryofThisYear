//------------------------------------
// Sound3DManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Audio;

//----------------------------------
// 3Dサウンド管理
//----------------------------------
public class Sound3DManager : MonoBehaviour
{
    // シングルトン
    public static Sound3DManager Instance { get; private set; }

    [SerializeField]
    private AudioDatabase audioDatabase;

    [Header("Audio Mixer Groups")]
    [SerializeField]
    private AudioMixerGroup seGroup;

    [Header("3D Sound")]
    [SerializeField]
    private float minDistance = 1f;

    [SerializeField]
    private float maxDistance = 20f;

    [SerializeField, Range(0f, 1.1f)]
    private float reverbZoneMix = 1f;

    [SerializeField]
    private AudioRolloffMode rolloffMode = AudioRolloffMode.Logarithmic;

    [Header("Pool")]
    [SerializeField]
    private int poolSize = 5;

    private Queue<AudioSource> sourcePool;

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

    // 初期化
    private void Initialize()
    {
        // AudioDatabaseの辞書化など初期処理
        audioDatabase.Initialize();

        sourcePool = new Queue<AudioSource>();

        for(int i = 0; i < poolSize; i++)
        {
            CreatePooledSource();
        }
    }

    // AudioSourceを生成
    private AudioSource CreatePooledSource()
    {
        GameObject sourceObject = new GameObject("3D Audio Source");

        sourceObject.transform.SetParent(transform);

        AudioSource source = sourceObject.AddComponent<AudioSource>();

        // 3Dサウンド設定
        source.playOnAwake = false;
        source.loop = false;

        source.spatialBlend = 1f;

        source.minDistance = minDistance;
        source.maxDistance = maxDistance;

        source.rolloffMode = rolloffMode;

        source.dopplerLevel = 0f;
        source.reverbZoneMix = reverbZoneMix;

        if(seGroup != null)
        {
            source.outputAudioMixerGroup = seGroup;
        }

        sourceObject.SetActive(false);

        sourcePool.Enqueue(source);

        return source;
    }

    // 3Dサウンドを再生
    public void PlaySound(AudioID audioID, Vector3 position)
    {
        PlaySoundAsync(audioID, position).Forget();
    }

    // Transform位置から再生
    public void PlaySound(AudioID audioID, Transform soundPoint)
    {
        if(soundPoint == null)
        {
            return;
        }

        PlaySound(audioID, soundPoint.position);
    }

    // 3Dサウンドを再生し、Transformに追従
    public async UniTask PlaySoundAsync(AudioID audioID, Transform followTarget, CancellationToken token = default)
    {
        if(!audioDatabase.Get(audioID, out AudioAsset data))
        {
            Debug.LogWarning($"3D Sound not found: {audioID}");
            return;
        }

        AudioSource source = GetSource();

        source.clip = data.clip;
        source.volume = 1.0f;
        source.gameObject.SetActive(true);

        source.transform.position = followTarget.position;
        source.Play();

        try
        {
            float elapsed = 0.0f;

            while(elapsed < data.clip.length)
            {
                elapsed += Time.deltaTime;

                source.transform.position = followTarget.position;

                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
        }
        finally
        {
            source.Stop();
            ReturnSource(source);
        }
    }

    // 再生終了まで待機できる
    public async UniTask PlaySoundAsync(AudioID audioID, Vector3 position, CancellationToken token = default)
    {
        if(!audioDatabase.Get(audioID, out AudioAsset data))
        {
            Debug.LogWarning($"3D Sound not found: {audioID}");
            return;
        }

        AudioSource source = GetSource();

        source.transform.position = position;
        source.clip = data.clip;
        source.volume = 1.0f;

        source.gameObject.SetActive(true);
        source.Play();

        try
        {
            await UniTask.Delay(
                System.TimeSpan.FromSeconds(data.clip.length),
                ignoreTimeScale: true,
                cancellationToken: token
            );
        }
        finally
        {
            ReturnSource(source);
        }
    }

    // AudioSource取得
    private AudioSource GetSource()
    {
        if(sourcePool.Count > 0)
        {
            return sourcePool.Dequeue();
        }

        // Pool不足時は追加生成
        AudioSource source = CreatePooledSource();
        return sourcePool.Dequeue();
    }

    // AudioSourceをPoolへ戻す
    private void ReturnSource(AudioSource source)
    {
        if(source == null)
        {
            return;
        }

        source.Stop();
        source.clip = null;

        source.gameObject.SetActive(false);

        sourcePool.Enqueue(source);
    }
}