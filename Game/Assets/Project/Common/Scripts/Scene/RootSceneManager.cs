//------------------------------------
// RootSceneManager.cs
// 
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using Cysharp.Threading.Tasks;
using DG.Tweening;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

//-----------------------------------
// 概要：シーン管理クラス
//-----------------------------------
public class RootSceneManager : MonoBehaviour
{
    public static RootSceneManager _instance;
    public static RootSceneManager GetInstance
    {
        get
        {
            if (_instance == null)
            {
                // シーン内からEffectManagerを探す
                _instance = FindFirstObjectByType<RootSceneManager>();

                // 存在しない場合は新しくGameObjectを作成
                if (_instance == null)
                {
                    GameObject obj = new GameObject("RootSceneManager");
                    _instance = obj.AddComponent<RootSceneManager>();
                    if (_instance) _instance.Initialize();
                }
            }
            return _instance;
        }
    }

    private eSceneType? currentSubScene = null;     // 現在のサブシーン
    private eSceneType? previousSubScene = null;    // 前のサブシーン

    [SerializeField] 
    private FadeObserver fadeObserver; // フェード管理
    
    [SerializeField] 
    private AudioListener rootAudioListener;

    // 前のシーンを取得
    public eSceneType GetPreviousScene()
    {
        if (previousSubScene.HasValue)
        {
            return previousSubScene.Value;
        }
        else
        {
            Debug.LogError("前のシーンが存在しません。");
            return eSceneType.TITLE;
        }
    }

    private void Awake()
    {
        if (_instance != null)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        // DOTweenの初期容量を設定（必要に応じて調整）
        DOTween.SetTweensCapacity(500, 200);
    }

    private void Start()
    {
        Initialize();
    }

    // 初期化処理
    private void Initialize()
    {
#if UNITY_EDITOR
        LoadScene(eSceneType.BOOTMENU);
#else
        LoadScene(eSceneType.TITLE);
#endif
    }

    // 読み込むをシーン
    public void LoadScene(eSceneType nNextScene, float fadeDuration = 0.35f)
    {
        ChangeScene(nNextScene, fadeDuration).Forget(e => Debug.LogException(e));
    }

    // シーン切り替えをフェードで挟む処理
    private async UniTask ChangeScene(eSceneType nNextScene, float fadeDuration)
    {
        // フェードアウト（黒を被せる）
        {
            UniTaskCompletionSource tcs = new UniTaskCompletionSource();

            fadeObserver.OnPlay(
                isFadeIn: false,
                duration: fadeDuration,
                onComplete: () => tcs.TrySetResult(),
                waitBefore: 0.1f
            );

            // フェードアウト完了待ち
            await tcs.Task;
        }

        // 実際のシーン切り替え
        await ChangeSceneRoutine(nNextScene);

        // 読み込んだ後に待機
        await UniTask.Delay(TimeSpan.FromSeconds(0.25f), ignoreTimeScale: true);

        // シーン開始時に timeScale を必ずリセット
        Time.timeScale = 1.0f;

        // フェードイン（黒を剥がす）
        {
            UniTaskCompletionSource tcs = new UniTaskCompletionSource();

            fadeObserver.OnPlay(
                isFadeIn: true,
                duration: fadeDuration,
                onComplete: () => tcs.TrySetResult(),
                waitBefore: 0.1f
            );

            // フェードイン完了待ち
            await tcs.Task;
        }
    }

    // 実際のシーン切り替え処理
    private async UniTask ChangeSceneRoutine(eSceneType nNextScene)
    {    
        // シーン切り替え中はRootScene側のListenerを使用
        if(rootAudioListener != null)
        {
            rootAudioListener.enabled = true;
        }

        if(currentSubScene.HasValue)
        {
            string currentSceneName = ConvertScaneName(currentSubScene.Value);
            if(SceneManager.GetSceneByName(currentSceneName).isLoaded)
            {
                // 旧Scene側のListenerを先にOFF
                SetSceneAudioListener(SceneManager.GetSceneByName(currentSceneName), false);

                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(currentSceneName);
                await unloadOp.ToUniTask();
            }
        }

        string nextSceneName = ConvertScaneName(nNextScene);
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(nextSceneName, LoadSceneMode.Additive);

        if(loadOp == null)
        {
            Debug.LogWarning($"Scene load failed: {nextSceneName}");
            return;
        }

        await loadOp.ToUniTask();

        Scene loadedScene = SceneManager.GetSceneByName(nextSceneName);
        if(loadedScene.IsValid() && loadedScene.isLoaded)
        {
            SceneManager.SetActiveScene(loadedScene);

            // 新Scene側のListenerをON
            SetSceneAudioListener(loadedScene, true);
        }

        // 新SceneのListenerが有効になったのでRoot側をOFF
        if(rootAudioListener != null)
        {
            rootAudioListener.enabled = false;
        }

        // シーン切り替え直前
        previousSubScene = currentSubScene;

        currentSubScene = nNextScene;
    }

    private void SetSceneAudioListener(Scene scene, bool isActive)
    {
        foreach(GameObject rootObject in scene.GetRootGameObjects())
        {
            AudioListener listener = rootObject.GetComponentInChildren<AudioListener>(true);

            if(listener == null)
            {
                continue;
            }

            listener.enabled = isActive;
            return;
        }
    }

    // リトライゲーム
    public void RetryGame()
    {
        RetryGameRoutine().Forget(e => Debug.LogException(e));
    }

    private async UniTask RetryGameRoutine()
    {
        eSceneType scene = eSceneType.GAME;

        // リトライのフェード時間
        float fadeTime = 0.65f;

        // フェードアウト
        {
            UniTaskCompletionSource tcs = new UniTaskCompletionSource();
            fadeObserver.OnPlay(false, fadeTime, () => tcs.TrySetResult(), 0.1f);
            await tcs.Task;
        }

        // GameScene をアンロード
        string sceneName = ConvertScaneName(scene);
        if(SceneManager.GetSceneByName(sceneName).isLoaded)
        {
            AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(sceneName);
            await unloadOp.ToUniTask();
        }

        // GameScene を再ロード
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        await loadOp.ToUniTask();

        Scene loadedScene = SceneManager.GetSceneByName(sceneName);
        if(loadedScene.IsValid() && loadedScene.isLoaded)
        {
            SceneManager.SetActiveScene(loadedScene);
        }

        // シーン切り替え直前
        previousSubScene = currentSubScene;
        currentSubScene = scene;

        // timeScale を確実に戻す
        Time.timeScale = 1f;

        // フェードイン
        {
            UniTaskCompletionSource tcs = new UniTaskCompletionSource();
            fadeObserver.OnPlay(true, fadeTime, () => tcs.TrySetResult(), 0.1f);
            await tcs.Task;
        }
    }

    // シーンの名前に変換
    public static string ConvertScaneName(eSceneType type)
    {
        return type switch
        {
#if UNITY_EDITOR
            eSceneType.BOOTMENU => "BootMenuScene",
#else
            eSceneType.BOOTMENU => "TitleScene",
#endif
            eSceneType.TITLE => "TitleScene",
            eSceneType.GAME => "GameScene",
            _ => "TitleScene"
        };
    }

    // シーンのキー名に変換
    public static string ConvertKeyName(eSceneType type)
    {
        return type switch
        {
            eSceneType.TITLE => "タイトル",
            eSceneType.GAME => "ゲーム",
            _ => "タイトル"
        };
    }
}
