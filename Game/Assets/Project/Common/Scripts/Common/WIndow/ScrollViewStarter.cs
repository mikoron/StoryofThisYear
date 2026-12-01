using UnityEngine;
using UnityEngine.UI; // ScrollRectを使うために必要

// 表示順のタイプ
public enum ScrollViewType
{
    NONE,
    UpTop,          // 一番上（垂直方向）
    Left,           // 左端（水平方向）
    Center          // 中央（垂直方向）
}

public class ScrollViewStarter : MonoBehaviour
{
    public ScrollRect scrollRect; // Scroll Rectコンポーネントをインスペクターから設定
    [SerializeField] private ScrollViewType scrollViewType = ScrollViewType.UpTop;

    void Start()
    {
        OnReset(scrollViewType);
    }

    public void OnReset(ScrollViewType viewType = ScrollViewType.NONE)
    {
        if(viewType == ScrollViewType.NONE)
        {
            viewType = scrollViewType;
        }

        switch(viewType)
        {
            case ScrollViewType.UpTop:
                scrollRect.verticalNormalizedPosition = 1.0f;       // 一番上（垂直方向）から表示する場合
                break;
            case ScrollViewType.Left:
                scrollRect.horizontalNormalizedPosition = 1.0f;     // 左端（水平方向）から表示する場合
                break;
            case ScrollViewType.Center:
                scrollRect.verticalNormalizedPosition = 0.5f;       // 中央（垂直方向）から表示する場合
                break;
        }
    }
}