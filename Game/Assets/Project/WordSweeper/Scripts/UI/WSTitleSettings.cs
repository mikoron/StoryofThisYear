using UnityEngine;

/// <summary>タイトルの設定選択用入口。戻ってきた際も前回の選択内容を保持する。</summary>
public sealed class WSTitleSettings : MonoBehaviour
{
    [SerializeField] private WSPlaySettings playSettings;

    public WSGameSettingsManager Manager => WSGameSettingsManager.GetOrCreate(playSettings);
    public WSPlayOptions SelectedOptions => Manager.SelectedOptions;

    private void Awake()
    {
        WSGameSettingsManager.GetOrCreate(playSettings);
    }

    public void ResetSelection()
    {
        Manager.ResetSelection();
    }
}
