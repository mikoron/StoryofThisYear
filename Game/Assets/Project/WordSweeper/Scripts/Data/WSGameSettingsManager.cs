using System;
using UnityEngine;

/// <summary>選択内容をシーン間で保持する。RootSceneやセーブ処理には依存しない。</summary>
[AddComponentMenu("")]
[DisallowMultipleComponent]
public sealed class WSGameSettingsManager : MonoBehaviour
{
    public static WSGameSettingsManager Instance { get; private set; }
    public WSPlaySettings Defaults { get; private set; }
    public WSPlayOptions SelectedOptions { get; private set; }
    public bool TutorialRequested { get; private set; }

    public void RequestTutorial()
    {
        TutorialRequested = true;
    }

    public void EndTutorial()
    {
        TutorialRequested = false;
    }


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Instance = null;
    }

    public static WSGameSettingsManager GetOrCreate(WSPlaySettings defaults)
    {
        if(Instance != null) return Instance;

        if(defaults == null) throw new ArgumentNullException(nameof(defaults));

        var options = new WSPlayOptions(defaults);
        var owner = new GameObject(nameof(WSGameSettingsManager));
        var manager = owner.AddComponent<WSGameSettingsManager>();
        manager.Defaults = defaults;
        manager.SelectedOptions = options;
        return manager;
    }

    private void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if(Instance == this)
        {
            Instance = null;
        }
    }

    public void ApplySelection(WSPlayOptions options)
    {
        if(options == null) throw new ArgumentNullException(nameof(options));

        TutorialRequested = false;
        SelectedOptions = options.Copy();
    }

    public void ResetSelection()
    {
        SelectedOptions = new WSPlayOptions(Defaults);
    }

    // ゲーム側へ可変の選択オブジェクトをそのまま渡さない。
    public WSPlayOptions CreateGameOptions()
    {
        return SelectedOptions.Copy();
    }
}
