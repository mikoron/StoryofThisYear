using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// この問で入力した誤答を、左下から上へ積み重ねて表示する。
/// </summary>
[DisallowMultipleComponent]
public sealed class WSWrongAnswerHistory : MonoBehaviour
{
    private const int MaximumVisibleEntries = 5;
    private const int EntryPoolSize = MaximumVisibleEntries + 1;

    [SerializeField] private WSGameController gameController;
    [SerializeField] private WSLetterQuestion letterQuestion;
    [SerializeField] private TMP_Text entryTemplate;
    [SerializeField] private TMP_Text heading;
    [Header("追加・入れ替え演出")]
    [SerializeField, Min(1)] private float rowSpacing = 56;
    [SerializeField, Min(0)] private float enterOffset = 10;
    [SerializeField, Min(0.01f)] private float animationDuration = 0.24f;

    private readonly HashSet<string> submittedAnswers = new HashSet<string>();
    private readonly List<TMP_Text> entries = new List<TMP_Text>(EntryPoolSize);
    private readonly Stack<TMP_Text> availableEntries = new Stack<TMP_Text>(EntryPoolSize);
    private Sequence transition;
    private bool initialized;

    private void OnEnable()
    {
        Clear();
        if(gameController == null || letterQuestion == null) return;

        letterQuestion.WrongAnswerSubmitted += AddAnswer;
        gameController.QuestionStarted += OnQuestionStarted;
        gameController.GameFinished += OnGameFinished;
    }

    private void OnDisable()
    {
        if(letterQuestion != null)
        {
            letterQuestion.WrongAnswerSubmitted -= AddAnswer;
        }

        if(gameController != null)
        {
            gameController.QuestionStarted -= OnQuestionStarted;
            gameController.GameFinished -= OnGameFinished;
        }

        Clear();
    }

    private bool Initialize()
    {
        if(initialized) return true;

        if(entryTemplate == null) return false;

        entryTemplate.gameObject.SetActive(false);
        for(int i = 0; i < EntryPoolSize; i++)
        {
            TMP_Text entry = Instantiate(entryTemplate, entryTemplate.transform.parent);
            entry.name = "WSWrongAnswerRow" + i;
            entry.richText = false;
            entry.raycastTarget = false;
            entry.SetText("");
            availableEntries.Push(entry);
        }

        initialized = true;
        return true;
    }

    /// <summary>
    /// 受付済みの誤答のみ通知される。表示から消えた誤答も、この問では再追加しない。
    /// </summary>
    public void AddAnswer(string answer)
    {
        string normalized = WSLetterQuestion.Normalize(answer);
        if(normalized.Length == 0 || !Initialize()) return;

        if(!submittedAnswers.Add(normalized)) return;

        // 連投時も前の入れ替えを完了させ、表示用オブジェクトを6個以内に保つ。
        transition?.Complete();
        transition = null;

        TMP_Text entry = availableEntries.Pop();
        entry.SetText(normalized);
        entry.alpha = 0;
        entry.gameObject.SetActive(true);
        entries.Add(entry);
        if(heading != null)
        {
            heading.gameObject.SetActive(true);
        }

        int index = entries.Count - 1;
        bool replacingOldest = entries.Count > MaximumVisibleEntries;
        Vector2 target = GetPosition(index);
        Vector2 start = target - new Vector2(0, enterOffset);
        if(replacingOldest)
        {
            start = target;
            target = GetPosition(index - 1);
        }

        entry.rectTransform.anchoredPosition = start;
        transition = DOTween.Sequence().SetUpdate(true);
        transition.Append(entry.DOFade(1, animationDuration));
        transition.Join(entry.rectTransform.DOAnchorPos(target, animationDuration).SetEase(Ease.OutCubic));
        if(replacingOldest)
        {
            transition.Join(entries[0].DOFade(0, animationDuration));
            for(int i = 1; i < entries.Count - 1; i++)
            {
                transition.Join(entries[i].rectTransform.DOAnchorPos(GetPosition(i - 1), animationDuration).SetEase(Ease.OutCubic));
            }
        }

        transition.OnComplete(() =>
        {
            transition = null;
            if(replacingOldest)
            {
                TMP_Text oldest = entries[0];
                entries.RemoveAt(0);
                Release(oldest);
            }
        });
    }

    private Vector2 GetPosition(int index)
    {
        return entryTemplate.rectTransform.anchoredPosition + new Vector2(0, index * rowSpacing);
    }

    private void Release(TMP_Text entry)
    {
        entry.gameObject.SetActive(false);
        entry.SetText("");
        entry.alpha = 1;
        availableEntries.Push(entry);
    }

    /// <summary>説明文は表示せず、履歴と再入力判定をまとめて消す。</summary>
    public void Clear()
    {
        transition?.Kill();
        transition = null;
        foreach(TMP_Text entry in entries)
        {
            Release(entry);
        }

        entries.Clear();
        submittedAnswers.Clear();
        if(entryTemplate != null)
        {
            entryTemplate.gameObject.SetActive(false);
        }

        if(heading != null)
        {
            heading.gameObject.SetActive(false);
        }
    }

    private void OnQuestionStarted(WSGameSession session)
    {
        Clear();
    }

    private void OnGameFinished(WSGameSession session)
    {
        Clear();
    }
}
