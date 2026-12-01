using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>文字を掘り出し、全開放で弾ませ、覆い直して次の文字へ切り替える。</summary>
public sealed class WSTitleTileAnimation : MonoBehaviour
{
    [SerializeField] private TMP_Text letter;
    [SerializeField] private Image[] covers;
    [SerializeField] private WSTitleParticleGraphic particles;
    [SerializeField] private WSQuestionDatabase questionDatabase;
    [SerializeField, Min(1)] private int minimumDifficulty = 1;
    [SerializeField, Min(1)] private int maximumDifficulty = 2;
    [Tooltip("データベースが未設定、または候補がない場合の表示文字")]
    [SerializeField] private string[] letters = { "山", "文", "木", "水", "林" };
    [SerializeField, Min(0)] private float initialDelay = 0.2f;
    [Header("掘るテンポ")]
    [SerializeField, Min(0.01f)] private float revealInterval = 0.65f;
    [SerializeField, Min(0)] private float revealIntervalVariation = 0.2f;
    [SerializeField, Min(0.01f)] private float revealDuration = 0.2f;
    [SerializeField, Range(0.1f, 1)] private float disappearingScale = 0.82f;
    [Header("全開放")]
    [SerializeField, Min(0.01f)] private float letterBounceDuration = 0.45f;
    [SerializeField, Min(1)] private float letterBounceScale = 1.12f;
    [SerializeField, Min(0)] private float answerHoldDuration = 1.1f;
    [Header("埋め直し")]
    [SerializeField, Min(0.01f)] private float coverDuration = 0.24f;
    [SerializeField, Min(0)] private float coverStagger = 0.06f;
    [SerializeField, Min(0)] private float nextLetterDelay = 0.5f;

    private readonly int[] order = { 4, 1, 3, 5, 7, 0, 2, 6, 8 };
    private Vector3[] coverScales;
    private Color[] coverColors;
    private bool[] coverEnabled;
    private Vector3 letterScale;
    private Coroutine routine;
    private Sequence animation;
    private bool initialized;
    private readonly List<string> candidates = new List<string>();
    private bool initialLetterSelected;
    public int CompletedCycles { get; private set; }
    public bool IsLooping => routine != null;

    private void Initialize()
    {
        if(initialized || letter == null || covers == null || covers.Length != 9) return;

        foreach(var cover in covers)
        {
            if(cover != null) continue;

            Debug.LogError("タイトル盤面のカバー画像を9枚すべて設定してください。", this);
            return;
        }

        letterScale = letter.transform.localScale;
        coverScales = new Vector3[covers.Length];
        coverColors = new Color[covers.Length];
        coverEnabled = new bool[covers.Length];

        for(int i = 0; i < covers.Length; i++)
        {
            coverScales[i] = covers[i].transform.localScale;
            coverColors[i] = covers[i].color;
            coverEnabled[i] = covers[i].enabled;
        }

        BuildCandidates();
        initialized = true;
    }

    public void Prepare()
    {
        StopLoop();
        Initialize();

        if(!initialized) return;

        for(int i = 0; i < covers.Length; i++)
        {
            covers[i].enabled = true;
            covers[i].color = coverColors[i];
            covers[i].transform.localScale = coverScales[i];
        }
    }

    public void Play()
    {
        Prepare();

        if(!initialized || !isActiveAndEnabled) return;

        if(!initialLetterSelected)
        {
            SelectNextLetter();
            initialLetterSelected = true;
        }

        routine = StartCoroutine(Loop());
    }

    private IEnumerator Loop()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0, initialDelay));

        while(true)
        {
            ShuffleRevealOrder();
            for(int i = 0; i < order.Length; i++)
            {
                int index = order[i];
                Image cover = covers[index];
                animation = DOTween.Sequence().SetUpdate(true);
                animation.Append(cover.DOFade(0, Mathf.Max(0.01f, revealDuration)));
                animation.Join(cover.transform.DOScale(coverScales[index] * disappearingScale, Mathf.Max(0.01f, revealDuration)));

                if(particles != null)
                {
                    particles.Burst(cover.rectTransform);
                }

                yield return animation.WaitForCompletion();
                animation = null;
                cover.enabled = false;
                float wait = Mathf.Max(0, GetRevealInterval() - revealDuration);

                if(i < order.Length - 1 && wait > 0)
                {
                    yield return new WaitForSecondsRealtime(wait);
                }
            }

            float halfDuration = Mathf.Max(0.01f, letterBounceDuration) * 0.5f;
            animation = DOTween.Sequence().SetUpdate(true);
            animation.Append(letter.transform.DOScale(letterScale * letterBounceScale, halfDuration).SetEase(Ease.OutQuad));
            animation.Append(letter.transform.DOScale(letterScale, halfDuration).SetEase(Ease.InOutQuad));
            yield return animation.WaitForCompletion();
            animation = null;
            yield return new WaitForSecondsRealtime(Mathf.Max(0, answerHoldDuration));

            animation = DOTween.Sequence().SetUpdate(true);

            for(int i = 0; i < covers.Length; i++)
            {
                Image cover = covers[i];
                cover.enabled = true;
                cover.transform.localScale = coverScales[i] * disappearingScale;
                animation.Insert(i * coverStagger, cover.DOFade(coverColors[i].a, Mathf.Max(0.01f, coverDuration)));
                animation.Insert(i * coverStagger, cover.transform.DOScale(coverScales[i], Mathf.Max(0.01f, coverDuration)));
            }

            yield return animation.WaitForCompletion();
            animation = null;

            // 完全に隠れた後だけ、背面の文字を変更する。
            SelectNextLetter();

            CompletedCycles++;
            yield return new WaitForSecondsRealtime(Mathf.Max(0, nextLetterDelay));
        }
    }

    // 有効なかな・教育漢字のうち、指定レベルの候補を重複なく保持する。
    private void BuildCandidates()
    {
        candidates.Clear();

        if(questionDatabase != null)
        {
            foreach(var question in questionDatabase.Questions)
            {
                if(question == null || !question.Enabled) continue;

                // タイトルでは、かなと小学校で習う漢字だけを表示する。
                bool isKana = question.CharacterType == WSCharacterType.Hiragana ||
                    question.CharacterType == WSCharacterType.Katakana;
                bool isEducationalKanji = question.CharacterType == WSCharacterType.Kanji &&
                    question.LearningStage == WSLearningStage.Elementary;
                if(!isKana && !isEducationalKanji) continue;

                if(question.Difficulty < minimumDifficulty || question.Difficulty > maximumDifficulty) continue;

                AddCandidate(question.Character);
            }
        }

        if(candidates.Count > 0 || letters == null) return;

        foreach(string value in letters)
        {
            AddCandidate(value);
        }
    }

    private void AddCandidate(string value)
    {
        if(string.IsNullOrWhiteSpace(value)) return;

        string character = value.Trim().Normalize();

        if(new StringInfo(character).LengthInTextElements != 1 || candidates.Contains(character)) return;

        candidates.Add(character);
    }

    // 現在の文字を抽選対象から外す。候補が1文字でも停止しない。
    private void SelectNextLetter()
    {
        if(candidates.Count == 0) return;

        int currentIndex = candidates.IndexOf(letter.text);
        int count = candidates.Count;

        if(currentIndex >= 0 && count > 1)
        {
            int nextIndex = Random.Range(0, count - 1);

            if(nextIndex >= currentIndex)
            {
                nextIndex++;
            }

            letter.SetText(candidates[nextIndex]);
            return;
        }

        letter.SetText(candidates[Random.Range(0, count)]);
    }

    private void ShuffleRevealOrder()
    {
        for(int i = order.Length - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            int temporary = order[i];
            order[i] = order[other];
            order[other] = temporary;
        }
    }

    private float GetRevealInterval()
    {
        float minimum = Mathf.Max(revealDuration, revealInterval - revealIntervalVariation);
        float maximum = Mathf.Max(minimum, revealInterval + revealIntervalVariation);
        return Random.Range(minimum, maximum);
    }

    public void StopLoop()
    {
        if(routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        animation?.Kill();
        animation = null;

        if(particles != null)
        {
            particles.Clear();
        }

        if(!initialized) return;

        if(letter != null)
        {
            letter.transform.localScale = letterScale;
        }

        for(int i = 0; i < covers.Length; i++)
        {
            if(covers[i] == null) continue;

            covers[i].enabled = coverEnabled[i];
            covers[i].color = coverColors[i];
            covers[i].transform.localScale = coverScales[i];
        }
    }

    private void OnDisable()
    {
        StopLoop();
    }
}
