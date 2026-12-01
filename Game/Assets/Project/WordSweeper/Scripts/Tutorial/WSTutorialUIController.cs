using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// チュートリアル：ミッションと操作ガイド管理
/// </summary>
public sealed class WSTutorialUIController : MonoBehaviour
{
    [SerializeField] private GameObject missionRoot;
    [SerializeField] private TMP_Text missionTitle;
    [SerializeField] private TMP_Text[] missionTexts;
    [SerializeField] private Image[] missionChecks;
    [SerializeField] private TMP_Text instruction;
    [SerializeField] private Button skipButton;
    [SerializeField] private TMP_Text skipLabel;
    [SerializeField] private Image targetHighlight;
    private UnityAction exit;

    public void Initialize(UnityAction onExit)
    {
        exit = onExit;
        WSLocalizedText.Set(missionTitle, KeyStringWsName.KEY_WS_TUTORIAL_MISSION_TITLE);
        WSLocalizedText.Set(skipLabel, KeyStringWsName.KEY_WS_TUTORIAL_BUTTON_FINISH);
        skipButton.onClick.AddListener(exit);
        HideHighlight();
        gameObject.SetActive(true);
    }

    public void ShowQuestion(bool freePractice)
    {
        missionRoot.SetActive(!freePractice);
        skipButton.gameObject.SetActive(true);
    }

    public void ShowMission(WSTutorialData data, WSTutorialMission mission)
    {
        int first = 0;
        int count = 3;
        if(mission >= WSTutorialMission.FreePractice)
        {
            first = 3;
            count = 1;
        }

        for(int i = 0; i < missionTexts.Length; i++)
        {
            missionTexts[i].gameObject.SetActive(i < count);
            missionChecks[i].gameObject.SetActive(i < count);
            if(i >= count) continue;

            int index = first + i;
            missionChecks[i].sprite = data.incompleteIcon;
            if(index < (int)mission)
            {
                missionChecks[i].sprite = data.completeIcon;
            }

            WSTutorialData.SetText(missionTexts[i], data.missions[index].key, data.missions[index].text);
            missionTexts[i].color = new Color32(168, 199, 189, 255);
            if(index == (int)mission)
            {
                missionTexts[i].color = new Color32(255, 227, 151, 255);
            }
        }

        WSLocalizedText.Clear(instruction);
        if(mission != WSTutorialMission.Complete)
        {
            var current = data.missions[(int)mission];
            WSTutorialData.SetText(instruction, current.instructionKey, current.instruction);
        }
    }

    public void HideHighlight()
    {
        targetHighlight.gameObject.SetActive(false);
    }

    public void ShowHighlight(Bounds bounds, Vector2Int target, int columns, Camera boardCamera)
    {
        targetHighlight.gameObject.SetActive(true);
        float cell = bounds.size.x / columns;
        Vector3 world = new Vector3(bounds.min.x + (target.x + 0.5f) * cell, bounds.max.y - (target.y + 0.5f) * cell, bounds.center.z);
        RectTransform parent = (RectTransform)targetHighlight.transform.parent;
        Canvas canvas = targetHighlight.canvas;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, boardCamera.WorldToScreenPoint(world), canvas.worldCamera, out Vector2 local);
        targetHighlight.rectTransform.anchoredPosition = local;
        float pixels = Mathf.Abs(boardCamera.WorldToScreenPoint(world + Vector3.right * cell).x - boardCamera.WorldToScreenPoint(world).x);
        targetHighlight.rectTransform.sizeDelta = Vector2.one * pixels / canvas.scaleFactor;
        targetHighlight.color = new Color(1, 0.89f, 0.59f, 0.24f + Mathf.Sin(Time.unscaledTime * 6) * 0.1f);
    }

    private void OnDestroy()
    {
        if(skipButton != null && exit != null)
        {
            skipButton.onClick.RemoveListener(exit);
        }

        exit = null;
    }
}
