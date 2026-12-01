//------------------------------------
// KanjiSelectView.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using StoryYear.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StoryYear.Game
{
    //------------------------------------
    // 漢字を5つ選んで順位をつける画面
    //------------------------------------
    public sealed class KanjiSelectView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Transform gridParent;
        [SerializeField] private Button kanjiButtonTemplate;   // 子のTMPに字を入れる
        [SerializeField] private Button[] rankSlots = new Button[StoryGenerator.KanjiCount];
        [SerializeField] private TMP_Text[] rankSlotTexts = new TMP_Text[StoryGenerator.KanjiCount];
        [SerializeField] private Button startButton;
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color selectedColor = new Color(0.8f, 0.8f, 0.8f, 0.9f);

        private readonly List<string> selected = new List<string>();
        private readonly Dictionary<string, Button> buttons = new Dictionary<string, Button>();
        private UniTaskCompletionSource<List<string>> pending;

        public void Build(IReadOnlyList<KanjiEntry> kanji)
        {
            kanjiButtonTemplate.gameObject.SetActive(false);
            foreach(var entry in kanji)
            {
                string k = entry.Kanji;
                var button = Instantiate(kanjiButtonTemplate, gridParent);
                button.name = "Kanji_" + k;
                button.gameObject.SetActive(true);
                button.GetComponentInChildren<TMP_Text>().text = k;
                button.onClick.AddListener(() => Toggle(k));
                buttons[k] = button;
            }
            for(int i = 0; i < rankSlots.Length; i++)
            {
                int index = i;
                rankSlots[i].onClick.AddListener(() => RemoveAt(index));
            }
            startButton.onClick.AddListener(() => pending?.TrySetResult(new List<string>(selected)));
            Refresh();
        }

        // 選び終わるまで待つ。initial があれば最初から選んだ状態にする
        public async UniTask<List<string>> SelectAsync(IReadOnlyList<string> initial, CancellationToken token)
        {
            selected.Clear();
            if(initial != null)
            {
                foreach(string k in initial)
                {
                    if(buttons.ContainsKey(k) && !selected.Contains(k) && selected.Count < StoryGenerator.KanjiCount) selected.Add(k);
                }
            }
            Refresh();

            // フェードイン中に押されても受け取れるように、先に待ち受けを作る
            pending = new UniTaskCompletionSource<List<string>>();
            gameObject.SetActive(true);
            group.blocksRaycasts = true;
            await UiTween.Fade(group, 1f, 0.4f, token);

            List<string> result;
            using(token.Register(() => pending.TrySetCanceled()))
            {
                result = await pending.Task;
            }
            pending = null;

            group.blocksRaycasts = false;
            await UiTween.Fade(group, 0f, 0.4f, token);
            gameObject.SetActive(false);
            return result;
        }

        private void Toggle(string kanji)
        {
            if(selected.Remove(kanji)) { Refresh(); return; }
            if(selected.Count >= StoryGenerator.KanjiCount) return;
            selected.Add(kanji);
            Refresh();
        }

        private void RemoveAt(int index)
        {
            if(index < selected.Count) selected.RemoveAt(index);
            Refresh();
        }

        private void Refresh()
        {
            for(int i = 0; i < rankSlotTexts.Length; i++)
            {
                rankSlotTexts[i].text = i < selected.Count ? selected[i] : "";
            }
            foreach(var pair in buttons)
            {
                var image = pair.Value.targetGraphic;
                if(image != null) image.color = selected.Contains(pair.Key) ? selectedColor : normalColor;
            }
            startButton.interactable = selected.Count == StoryGenerator.KanjiCount;
        }
    }
}
