//------------------------------------
// StoryGameController.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using CustomEventScript;
using StoryYear.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StoryYear.Game
{
    //------------------------------------
    // ゲーム画面の流れ
    // あなたについて → 字を選ぶ → 春夏秋冬 → 結果カード
    // 春夏秋冬は、イベントのプラグインのRunnerで再生する（季節・墨の字は独自コマンド）
    //------------------------------------
    public sealed class StoryGameController : MonoBehaviour, IStoryStage
    {
        private enum CardChoice { Again, Reselect, Title }

        [Header("データ")]
        [SerializeField] private StoryDatabase database;

        [Header("共通")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Image paper;              // 紙（季節の色）
        [SerializeField] private CanvasGroup veil;         // 章の切り替えで画面を覆う
        [SerializeField] private Button advanceArea;       // 画面のどこでもクリックで進む

        [Header("あなたについて")]
        [SerializeField] private AboutYouView aboutView;

        [Header("選ぶ")]
        [SerializeField] private KanjiSelectView selectView;

        [Header("物語")]
        [SerializeField] private CanvasGroup seasonGroup;
        [SerializeField] private TMP_Text seasonText;
        [SerializeField] private TMP_Text seasonSubText;
        [SerializeField] private EventTextWindow textWindow;
        [SerializeField] private CanvasGroup revealGroup;
        [SerializeField] private TMP_Text revealText;

        [Header("結果カード")]
        [SerializeField] private CanvasGroup cardGroup;
        [SerializeField] private TMP_Text cardHeadline;
        [SerializeField] private TMP_Text cardTitle;
        [SerializeField] private Transform cardLineParent;
        [SerializeField] private TMP_Text cardLineTemplate;
        [SerializeField] private Button againButton;
        [SerializeField] private Button reselectButton;
        [SerializeField] private Button titleButton;

        [Header("季節の色")]
        [SerializeField] private Color paperColor = new Color(0.97f, 0.96f, 0.93f);
        [SerializeField] private Color springColor = new Color(0.98f, 0.91f, 0.92f);
        [SerializeField] private Color summerColor = new Color(0.89f, 0.94f, 0.97f);
        [SerializeField] private Color autumnColor = new Color(0.97f, 0.89f, 0.83f);
        [SerializeField] private Color winterColor = new Color(0.92f, 0.93f, 0.95f);

        // 12/12の発表後は、ここに発表された上位5字を入れる
        [Header("最初から選んでおく字")]
        [SerializeField] private string[] initialKanji = new string[0];

        private UniTaskCompletionSource clickWaiter;
        private UniTaskCompletionSource<CardChoice> cardWaiter;
        private readonly List<GameObject> cardLines = new List<GameObject>();
        private EventCommandRegistry commands;
        private EventScriptRunner runner;
        private StoryTextPresentation presentation;

        private void Start()
        {
            RunAsync(this.GetCancellationTokenOnDestroy()).Forget(e =>
            {
                if(!(e is System.OperationCanceledException)) Debug.LogException(e);
            });
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if(keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
            {
                OnAdvance();
            }
        }

        private async UniTask RunAsync(CancellationToken token)
        {
            var data = database.Data;
            commands = StoryEventScripts.CreateCommands(this);
            runner = new EventScriptRunner(commands);
            presentation = new StoryTextPresentation(textWindow);
            selectView.Build(data.GetPlayableKanji());
            advanceArea.onClick.AddListener(OnAdvance);
            againButton.onClick.AddListener(() => cardWaiter?.TrySetResult(CardChoice.Again));
            reselectButton.onClick.AddListener(() => cardWaiter?.TrySetResult(CardChoice.Reselect));
            titleButton.onClick.AddListener(() => cardWaiter?.TrySetResult(CardChoice.Title));

            ResetView();
            var (age, living) = await aboutView.AskAsync(
                data.GetValues(StoryTerms.ElementAge), data.GetValues(StoryTerms.ElementLiving), token);

            IReadOnlyList<string> lastChoice = initialKanji;
            while(true)
            {
                var ranked = await selectView.SelectAsync(lastChoice, token);
                lastChoice = ranked;

                CardChoice choice;
                do
                {
                    var story = new StoryGenerator(data, new SeededStoryRandom()).Generate(ranked, age, living);
                    await PlayStoryAsync(story, token);
                    choice = await ShowCardsAsync(story, token);
                    await UiTween.Fade(cardGroup, 0f, 0.5f, token);
                    cardGroup.gameObject.SetActive(false);
                    await UiTween.Color(paper, paperColor, 0.6f, token);
                }
                while(choice == CardChoice.Again);

                if(choice == CardChoice.Title)
                {
                    GoToTitle();
                    return;
                }
            }
        }

        private void ResetView()
        {
            paper.color = paperColor;
            if(mainCamera != null) mainCamera.backgroundColor = paperColor;
            veil.alpha = 0f;
            veil.blocksRaycasts = false;
            foreach(var g in new[] { seasonGroup, revealGroup, cardGroup })
            {
                g.alpha = 0f;
                g.gameObject.SetActive(false);
            }
            advanceArea.gameObject.SetActive(false);
            cardLineTemplate.gameObject.SetActive(false);
        }

        //------------------------------------
        // 物語
        //------------------------------------
        private async UniTask PlayStoryAsync(GeneratedStory story, CancellationToken token)
        {
            advanceArea.gameObject.SetActive(true);
            foreach(var chapter in story.Chapters)
            {
                await PlayChapterAsync(chapter, token);
            }
            advanceArea.gameObject.SetActive(false);
        }

        // 章をイベントスクリプトにして、プラグインのRunnerで再生する
        private async UniTask PlayChapterAsync(StoryChapter chapter, CancellationToken token)
        {
            var script = StoryEventScripts.ToScript(chapter, commands);
            var result = await runner.PlayAsync(script, presentation, token);
            if(result == EventPlaybackResult.Cancelled) throw new System.OperationCanceledException(token);
        }

        // 独自コマンド：季節の切り替え。紙の色を変えて、季節の名前を出す
        public async Task ChangeSeasonAsync(Season season, string monthRange, CancellationToken token)
        {
            await UiTween.Fade(veil, 1f, 0.5f, token);
            paper.color = ColorOf(season);
            seasonText.text = StoryTerms.NameOf(season);
            seasonSubText.text = monthRange;
            seasonGroup.gameObject.SetActive(true);
            await UiTween.Fade(veil, 0f, 0.8f, token);
            await UiTween.Fade(seasonGroup, 1f, 0.8f, token);
            await WaitClickOrTimeAsync(1.6f, token);
            await UiTween.Fade(seasonGroup, 0f, 0.6f, token);
            seasonGroup.gameObject.SetActive(false);
        }

        // 独自コマンド：白い紙に墨がにじむように字を出す（試作：拡大しながら濃くなる）
        public async Task RevealKanjiAsync(string kanji, CancellationToken token)
        {
            revealText.text = kanji;
            revealGroup.gameObject.SetActive(true);
            var rect = revealText.rectTransform;
            await UiTween.Run(1.2f, t =>
            {
                revealGroup.alpha = t;
                float s = Mathf.Lerp(1.25f, 1f, t);
                rect.localScale = new Vector3(s, s, 1f);
            }, token);
            await WaitClickOrTimeAsync(1.4f, token);
            await UiTween.Fade(revealGroup, 0f, 0.6f, token);
            revealGroup.gameObject.SetActive(false);
        }

        //------------------------------------
        // 思い出カード
        //------------------------------------
        private async UniTask<CardChoice> ShowCardsAsync(GeneratedStory story, CancellationToken token)
        {
            foreach(var line in cardLines) Destroy(line);
            cardLines.Clear();
            foreach(var card in story.Cards)
            {
                var line = Instantiate(cardLineTemplate, cardLineParent);
                line.gameObject.SetActive(true);
                line.text = $"<b>「{card.Kanji}」</b>　{card.Text}";
                cardLines.Add(line.gameObject);
            }
            cardHeadline.text = $"── {story.Headline} ──";
            cardTitle.text = $"今年のあなたは「{story.Title}」";

            await UiTween.Color(paper, paperColor, 0.8f, token);
            cardGroup.gameObject.SetActive(true);
            cardGroup.blocksRaycasts = true;
            await UiTween.Fade(cardGroup, 1f, 1.0f, token);

            cardWaiter = new UniTaskCompletionSource<CardChoice>();
            CardChoice choice;
            using(token.Register(() => cardWaiter.TrySetCanceled()))
            {
                choice = await cardWaiter.Task;
            }
            cardWaiter = null;
            cardGroup.blocksRaycasts = false;
            return choice;
        }

        //------------------------------------
        // 入力
        //------------------------------------
        private void OnAdvance()
        {
            if(clickWaiter != null)
            {
                var waiter = clickWaiter;
                clickWaiter = null;
                waiter.TrySetResult();
                return;
            }
            if(textWindow.IsOpen) textWindow.Advance();
        }

        private async UniTask WaitClickAsync(CancellationToken token)
        {
            clickWaiter = new UniTaskCompletionSource();
            var waiter = clickWaiter;
            using(token.Register(() => waiter.TrySetCanceled()))
            {
                await waiter.Task;
            }
        }

        private async UniTask WaitClickOrTimeAsync(float seconds, CancellationToken token)
        {
            clickWaiter = new UniTaskCompletionSource();
            var waiter = clickWaiter;
            using(token.Register(() => waiter.TrySetCanceled()))
            {
                await UniTask.WhenAny(waiter.Task, UniTask.Delay(System.TimeSpan.FromSeconds(seconds), true, PlayerLoopTiming.Update, token));
            }
            if(clickWaiter == waiter) clickWaiter = null;
        }

        private Color ColorOf(Season season)
        {
            switch(season)
            {
                case Season.Spring: return springColor;
                case Season.Summer: return summerColor;
                case Season.Autumn: return autumnColor;
                default: return winterColor;
            }
        }

        private static void GoToTitle()
        {
            var root = FindFirstObjectByType<RootSceneManager>();
            if(root != null) root.LoadScene(eSceneType.TITLE);
            else UnityEngine.SceneManagement.SceneManager.LoadScene("TitleScene");
        }
    }
}
