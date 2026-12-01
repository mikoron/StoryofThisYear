//------------------------------------
// AboutYouView.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StoryYear.Game
{
    //------------------------------------
    // あなたについて（年代・暮らしをタップで答える）
    //------------------------------------
    public sealed class AboutYouView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text questionText;
        [SerializeField] private Transform optionParent;
        [SerializeField] private Button optionTemplate;   // 子のTMPに選択肢を入れる

        private readonly List<GameObject> options = new List<GameObject>();

        public async UniTask<(string age, string living)> AskAsync(IReadOnlyList<string> ages, IReadOnlyList<string> livings, CancellationToken token)
        {
            optionTemplate.gameObject.SetActive(false);
            gameObject.SetActive(true);
            string age = await AskOneAsync("あなたの年代は？", ages, token);
            string living = await AskOneAsync("だれと暮らしていますか？", livings, token);
            gameObject.SetActive(false);
            return (age, living);
        }

        private async UniTask<string> AskOneAsync(string question, IReadOnlyList<string> choices, CancellationToken token)
        {
            foreach(var o in options) Destroy(o);
            options.Clear();

            var answer = new UniTaskCompletionSource<string>();
            questionText.text = question;
            foreach(string choice in choices)
            {
                string value = choice;
                var button = Instantiate(optionTemplate, optionParent);
                button.name = "Option_" + value;
                button.gameObject.SetActive(true);
                button.GetComponentInChildren<TMP_Text>().text = value;
                button.onClick.AddListener(() => answer.TrySetResult(value));
                options.Add(button.gameObject);
            }

            group.blocksRaycasts = true;
            await UiTween.Fade(group, 1f, 0.4f, token);
            string result;
            using(token.Register(() => answer.TrySetCanceled()))
            {
                result = await answer.Task;
            }
            group.blocksRaycasts = false;
            await UiTween.Fade(group, 0f, 0.3f, token);
            return result;
        }
    }
}
