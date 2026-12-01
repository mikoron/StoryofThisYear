using TMPro;
using UnityEngine;

/// <summary>
/// 旗の表示数
/// </summary>
public sealed class WSFlagPlate : MonoBehaviour
{
    [SerializeField] private WSTileGrid tileGrid;
    [SerializeField] private TMP_Text text;
    private void OnEnable()
    {
        if(tileGrid == null || text == null)
        {
            return;
        }

        tileGrid.FlagCountChanged += UpdateText;
        SetText();
    }

    private void OnDisable()
    {
        if(tileGrid != null)
        {
            tileGrid.FlagCountChanged -= UpdateText;
        }
    }

    public void SetText()
    {
        if(tileGrid != null && text != null)
        {
            UpdateText(tileGrid.FlagCount, tileGrid.MineCount);
        }
    }

    // テキストの更新
    private void UpdateText(int flags, int mines)
    {
        text.SetText("×{0}", mines - flags);
    }
}
