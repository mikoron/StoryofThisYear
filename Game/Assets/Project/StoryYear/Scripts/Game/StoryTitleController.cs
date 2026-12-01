//------------------------------------
// StoryTitleController.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using UnityEngine;
using UnityEngine.UI;

namespace StoryYear.Game
{
    //------------------------------------
    // タイトル画面
    //------------------------------------
    public sealed class StoryTitleController : MonoBehaviour
    {
        [SerializeField] private Button startButton;

        private bool started;

        private void Awake()
        {
            startButton.onClick.AddListener(OnStart);
        }

        private void OnStart()
        {
            if(started) return;
            started = true;
            var root = FindFirstObjectByType<RootSceneManager>();
            if(root != null) root.LoadScene(eSceneType.GAME);
            else UnityEngine.SceneManagement.SceneManager.LoadScene("GameScene");
        }
    }
}
