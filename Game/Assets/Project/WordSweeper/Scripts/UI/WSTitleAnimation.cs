using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>ロゴの登場後に周辺UIを表示する。設定画面から戻った際は盤面だけ再開する。</summary>
public sealed class WSTitleAnimation : MonoBehaviour
{
    [SerializeField] private RectTransform logo;
    [SerializeField] private CanvasGroup logoGroup;
    [SerializeField] private CanvasGroup[] surroundingGroups;
    [SerializeField] private WSTitleTileAnimation[] boards;
    [Header("ロゴ")]
    [SerializeField, Range(0.1f, 1)] private float initialScale = 0.78f;
    [SerializeField, Min(1)] private float maximumScale = 1.12f;
    [SerializeField, Min(0.01f)] private float growDuration = 0.5f;
    [SerializeField, Min(0.01f)] private float settleDuration = 0.25f;
    [SerializeField, Min(0.01f)] private float logoFadeDuration = 0.38f;
    [SerializeField, Min(0.01f)] private float surroundingFadeDuration = 0.3f;
    private Vector3 originalScale;
    private float[] originalAlphas;
    private bool[] originalInteractable;
    private bool[] originalRaycasts;
    private Sequence sequence;
    private Coroutine restartRoutine;
    private bool initialized;
    private bool introCompleted;
    public bool IntroCompleted => introCompleted;

    private void Initialize()
    {
        if(initialized || logo == null || logoGroup == null) return;

        initialized = true;
        originalScale = logo.localScale;
        originalAlphas = new float[surroundingGroups.Length];
        originalInteractable = new bool[surroundingGroups.Length];
        originalRaycasts = new bool[surroundingGroups.Length];

        for(int i = 0; i < surroundingGroups.Length; i++)
        {
            originalAlphas[i] = surroundingGroups[i].alpha;
            originalInteractable[i] = surroundingGroups[i].interactable;
            originalRaycasts[i] = surroundingGroups[i].blocksRaycasts;
        }
    }

    private void OnEnable()
    {
        Initialize();

        if(!initialized) return;

        if(introCompleted)
        {
            ShowFinalState();
            // 親CanvasのOnEnable時点では、子のBehaviourがまだ有効化途中の場合がある。
            restartRoutine = StartCoroutine(RestartBoards());
            return;
        }

        logo.localScale = originalScale * initialScale;
        logoGroup.alpha = 0;

        foreach(var group in surroundingGroups)
        {
            group.alpha = 0;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        foreach(var board in boards)
        {
            board.Prepare();
        }

        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.Append(logo.DOScale(originalScale * maximumScale, Mathf.Max(0.01f, growDuration)).SetEase(Ease.OutCubic));
        sequence.Insert(0, logoGroup.DOFade(1, Mathf.Max(0.01f, logoFadeDuration)));
        sequence.Append(logo.DOScale(originalScale, Mathf.Max(0.01f, settleDuration)).SetEase(Ease.InOutQuad));
        float uiStart = sequence.Duration();

        for(int i = 0; i < surroundingGroups.Length; i++)
        {
            sequence.Insert(uiStart, surroundingGroups[i].DOFade(originalAlphas[i], Mathf.Max(0.01f, surroundingFadeDuration)));
        }

        sequence.OnComplete(() =>
        {
            sequence = null;
            introCompleted = true;
            ShowFinalState();
            StartBoards();
        });
    }

    private void ShowFinalState()
    {
        logo.localScale = originalScale;
        logoGroup.alpha = 1;

        for(int i = 0; i < surroundingGroups.Length; i++)
        {
            surroundingGroups[i].alpha = originalAlphas[i];
            surroundingGroups[i].interactable = originalInteractable[i];
            surroundingGroups[i].blocksRaycasts = originalRaycasts[i];
        }
    }

    private void StartBoards()
    {
        foreach(var board in boards)
        {
            board.Play();
        }
    }

    private IEnumerator RestartBoards()
    {
        yield return null;
        restartRoutine = null;
        StartBoards();
    }

    private void OnDisable()
    {
        sequence?.Kill();
        sequence = null;

        if(restartRoutine != null)
        {
            StopCoroutine(restartRoutine);
            restartRoutine = null;
        }

        foreach(var board in boards)
        {
            if(board != null)
            {
                board.StopLoop();
            }
        }

        if(initialized)
        {
            ShowFinalState();
        }
    }
}
