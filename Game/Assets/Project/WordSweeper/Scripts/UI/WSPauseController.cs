using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// ゲーム中のポーズと再開を管理
/// </summary>
public sealed class WSPauseController : MonoBehaviour
{
    [SerializeField] private WSGameController gameController;
    [SerializeField] private GameObject panelPrefab;
    [SerializeField] private Transform panelParent;
    private GameObject panel;
    private SettingMain settings;
    private RootWindowProc windows;
    private bool closing;
    private bool leaving;
    private float previousTimeScale = 1f;
    public bool IsPaused { get; private set; }

    private void Awake()
    {
        windows = GetComponent<RootWindowProc>();
    }

    private void Update()
    {
        if(IsPaused && panel != null && !panel.activeSelf && !leaving)
        {
            ReleasePause();
        }

        if(gameController.IsTutorial) return;

        if(Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if(IsPaused)
        {
            Resume();
        }
        else
        {
            Open();
        }
    }

    public void Open()
    {
        if(gameController.IsTutorial || IsPaused || gameController.IsInputBlocked) return;

        if(panel == null)
        {
            panel = Instantiate(panelPrefab, panelParent, false);
            settings = panel.GetComponent<SettingMain>();
            Bind("RetryButton", Retry);
            Bind("HomeButton", ReturnToTitle);
            Bind("BackButton", Resume);
        }

        previousTimeScale = Time.timeScale;
        IsPaused = true;
        closing = false;
        SettingsManager.Instance.BeginEdit();
        ClearSelection();
        windows.Push(panel.GetComponent<WindowProc>());
        settings.OnClickNext(windows);
    }

    // パネル側の既存リスナーは専用Prefabの作成時に解除しておく。
    private void Bind(string name, UnityEngine.Events.UnityAction action)
    {
        foreach(Button button in panel.GetComponentsInChildren<Button>(true))
        {
            if(button.name != name) continue;

            button.onClick.AddListener(action);
            return;
        }
    }

    public void Resume()
    {
        if(!IsPaused || closing || leaving) return;

        closing = true;
        SetPanelButtons(false);
        settings.OnClickBack();
    }

    private async void Retry()
    {
        if(!IsPaused || closing || leaving) return;

        closing = true;
        SetPanelButtons(false);
        try
        {
            await SettingsManager.Instance.ApplyChanges();
            panel.SetActive(false);
            windows.Pop(false);
            ReleasePause();
            gameController.StartGame();
        }
        catch(System.Exception exception)
        {
            Debug.LogException(exception);
            closing = false;
            SetPanelButtons(true);
        }
    }

    private async void ReturnToTitle()
    {
        if(!IsPaused || closing || leaving) return;

        closing = true;
        SetPanelButtons(false);
        try
        {
            await SettingsManager.Instance.ApplyChanges();
            leaving = true;
            SoundManager.Instance.PlaySound(AudioID.SE_DECIDE);

            // 入力ロックとパネルを保ったまま、シーン遷移の演出を動かす
            Time.timeScale = previousTimeScale;
            RootSceneManager.GetInstance.LoadScene(eSceneType.TITLE);
        }
        catch(System.Exception exception)
        {
            Debug.LogException(exception);
            closing = false;
            SetPanelButtons(true);
        }
    }

    private void SetPanelButtons(bool enabled)
    {
        foreach(Button button in panel.GetComponentsInChildren<Button>(true))
        {
            button.interactable = enabled;
        }
    }

    private void ReleasePause()
    {
        Time.timeScale = previousTimeScale;
        IsPaused = false;
        closing = false;
        ClearSelection();
        SetPanelButtons(true);
    }

    private static void ClearSelection()
    {
        if(EventSystem.current == null) return;

        EventSystem.current.SetSelectedGameObject(null);
    }

    private void OnDisable()
    {
        if(!IsPaused) return;

        Time.timeScale = previousTimeScale;
        IsPaused = false;
        if(panel != null)
        {
            panel.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if(panel != null)
        {
            Destroy(panel);
        }
    }
}

