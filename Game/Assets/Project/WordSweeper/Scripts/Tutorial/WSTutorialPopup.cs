using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>画像・文章・ページドットを共用する説明ウィンドウ。初回誘導と「？」から使用。</summary>
public sealed class WSTutorialPopup : MonoBehaviour
{
    [SerializeField] private WSTutorialData data;
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text detail;
    [SerializeField] private Image picture;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text continueLabel;
    [SerializeField] private Button practiceButton;
    [SerializeField] private Image[] pageDots;

    private bool initialized;
    private bool startingPractice;
    private int firstPage;
    private int pageCount;
    private int page;
    private bool helpMode;
    private bool showCloseButton;
    private Action closed;
    private Action practice;
    public bool IsOpen => gameObject.activeInHierarchy && root != null && root.activeSelf;

    private void Awake()
    {
        Initialize();
    }

    // 非表示のオブジェクトから開く場合も、初回表示前にボタンを接続する。
    private void Initialize()
    {
        if(initialized) return;

        initialized = true;
        previousButton.onClick.AddListener(Previous);
        nextButton.onClick.AddListener(Next);
        closeButton.onClick.AddListener(Close);
        practiceButton.onClick.AddListener(OnActionButtonClicked);
    }

    public void ShowPage(int index, Action onClose, KeyStringWsName buttonKey = KeyStringWsName.KEY_WS_TUTORIAL_BUTTON_CONTINUE, bool allowClose = true)
    {
        ShowPages(index, 1, onClose, buttonKey, allowClose);
    }

    // 複数の説明を閉じ直さずに表示。操作開始は最後のページから行う。
    public void ShowPages(int index, int count, Action onClose, KeyStringWsName buttonKey, bool allowClose = false)
    {
        if(IsOpen) return;

        if(index < 0 || count < 1 || index + count > data.pages.Length) return;

        firstPage = index;
        pageCount = count;
        page = 0;
        helpMode = false;
        showCloseButton = allowClose;
        closed = onClose;
        practice = null;
        WSLocalizedText.Set(continueLabel, buttonKey);
        Show();
    }

    public void ShowHelp(Action onPractice = null)
    {
        if(IsOpen) return;

        firstPage = 0;
        pageCount = data.pages.Length - 1;
        page = 0;
        helpMode = true;
        showCloseButton = true;
        closed = null;
        practice = onPractice;
        WSLocalizedText.Set(continueLabel, KeyStringWsName.KEY_WS_TUTORIAL_BUTTON_PLAY);
        Show();
    }

    private void Show()
    {
        Initialize();
        startingPractice = false;
        previousButton.interactable = true;
        nextButton.interactable = true;
        closeButton.interactable = true;
        practiceButton.interactable = true;
        Refresh();
        gameObject.SetActive(true);
        root.SetActive(true);
        transform.SetAsLastSibling();
        
        Play(AudioID.SE_DECIDE);

        if(EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void Refresh()
    {
        var content = data.pages[firstPage + page];
        WSTutorialData.SetText(title, content.titleKey, content.title);
        WSTutorialData.SetText(detail, content.bodyKey, content.body);
        picture.sprite = content.image;
        picture.enabled = content.image != null;
        previousButton.gameObject.SetActive(pageCount > 1 && page > 0);
        nextButton.gameObject.SetActive(pageCount > 1 && page + 1 < pageCount);
        closeButton.gameObject.SetActive(showCloseButton);
        bool showAction = page == pageCount - 1;
        if(helpMode)
        {
            showAction = practice != null;
        }

        practiceButton.gameObject.SetActive(showAction);
        for(int i = 0; i < pageDots.Length; i++)
        {
            pageDots[i].gameObject.SetActive(pageCount > 1 && i < pageCount);
            pageDots[i].color = i == page ? new Color32(40, 89, 85, 255) : new Color32(168, 199, 189, 255);
        }
    }

    public void Previous()
    {
        if(!IsOpen || startingPractice || page <= 0) return;

        page--;
        Refresh();
        Play(AudioID.SE_SELECT);
    }

    public void Next()
    {
        if(!IsOpen || startingPractice || page + 1 >= pageCount) return;

        page++;
        Refresh();
        Play(AudioID.SE_SELECT);
    }

    public void Close()
    {
        if(!IsOpen || startingPractice) return;

        Action callback = closed;
        closed = null;
        practice = null;
        root.SetActive(false);
        gameObject.SetActive(false);
        Play(AudioID.SE_CANCEL);
        callback?.Invoke();
    }

    // 同じ下部ボタンを、操作説明では「つづける」、ヘルプでは練習開始に使う。
    private void OnActionButtonClicked()
    {
        if(!IsOpen || startingPractice) return;

        if(helpMode)
        {
            if(practice == null) return;

            // モード選択の開始と同じく、表示を維持したままシーン遷移を待つ。
            startingPractice = true;
            Action callback = practice;
            practice = null;
            previousButton.interactable = false;
            nextButton.interactable = false;
            closeButton.interactable = false;
            practiceButton.interactable = false;
            callback.Invoke();
            return;
        }

        if(page != pageCount - 1) return;

        Close();
    }

    private static void Play(AudioID id)
    {
        if(SoundManager.Instance == null || !SoundManager.Instance.HasAudioClip(id)) return;

        SoundManager.Instance.PlaySound(id);
    }

    private void OnDisable()
    {
        closed = null;
        practice = null;
        if(root != null)
        {
            root.SetActive(false);
        }
    }
}
