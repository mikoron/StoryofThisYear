using UnityEngine;

/// <summary>
/// リザルトの項目と値を別テキストで表示
/// </summary>
public sealed class WSResultController : MonoBehaviour
{
    [SerializeField] private WSGameController gameController;
    [SerializeField] private WSResultUIController viewPrefab;
    [SerializeField] private Transform viewParent;
    private WSResultUIController view;
    private bool leaving;

    private void OnEnable()
    {
        gameController.GameFinished += HandleShow;
        gameController.QuestionStarted += HandleQuestionStarted;
    }

    private void OnDisable()
    {
        gameController.GameFinished -= HandleShow;
        gameController.QuestionStarted -= HandleQuestionStarted;
        ReleaseView();
    }

    private void HandleQuestionStarted(WSGameSession session)
    {
        if(session.CompletedQuestions != 0) return;

        leaving = false;
        ReleaseView();
    }

    public void HandleShow(WSGameSession session)
    {
        if(gameController.IsTutorial || leaving) return;

        if(view == null)
        {
            view = Instantiate(viewPrefab, viewParent, false);
            view.Initialize(OnRetry, OnTitle);
        }

        view.Show(session);
        Play(AudioID.SE_WS_ANSWER_SHOW);
    }

    public void OnRetry()
    {
        if(leaving || view == null) return;

        leaving = true;
        view.SetButtonsInteractable(false);
        Play(AudioID.SE_DECIDE);
        ReleaseView();
        gameController.StartGame();
    }

    public void OnTitle()
    {
        if(leaving || view == null) return;

        leaving = true;
        view.SetButtonsInteractable(false);
        Play(AudioID.SE_DECIDE);
        RootSceneManager.GetInstance.LoadScene(eSceneType.TITLE);
    }

    private void ReleaseView()
    {
        if(view == null) return;

        view.gameObject.SetActive(false);
        Destroy(view.gameObject);
        view = null;
    }

    private static void Play(AudioID id)
    {
        if(SoundManager.Instance == null || !SoundManager.Instance.HasAudioClip(id)) return;

        SoundManager.Instance.PlaySound(id);
    }
}
