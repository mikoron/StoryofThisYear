using TMPro;
using UnityEngine;

/// <summary>ゲーム専用のカメラ調整と、演出・入力中のレイアウト変更制御。</summary>
public sealed class WSGameLayoutAdapter : MonoBehaviour
{
    [SerializeField] private WSLayoutController layout;
    [SerializeField] private Camera boardCamera;
    [SerializeField] private WSGameController gameController;
    [SerializeField] private TMP_InputField answerInput;
    [SerializeField, Min(1)] private float portraitWorldWidth = 8.8f;
    private bool captured, oldOrthographic;
    private float oldSize, oldFov;
    private void OnEnable()
    {
        Capture();
        layout.LayoutChangeAllowed += CanChange;
        layout.LayoutApplied += ApplyCamera;
    }

    private void OnDisable()
    {
        if(layout == null) return;

        layout.LayoutChangeAllowed -= CanChange;
        layout.LayoutApplied -= ApplyCamera;
    }

    private void Capture()
    {
        if(captured || boardCamera == null) return;

        captured = true;
        oldOrthographic = boardCamera.orthographic;
        oldSize = boardCamera.orthographicSize;
        oldFov = boardCamera.fieldOfView;
    }

    private bool CanChange()
    {
        if(gameController != null && gameController.IsResultAnimating) return false;

        return !(layout.Mode == WSLayoutMode.Auto && layout.IsPortrait && Application.isMobilePlatform && answerInput != null && answerInput.isFocused && Screen.width == layout.LastAppliedSize.x && Screen.height < layout.LastAppliedSize.y);
    }

    private void ApplyCamera(bool portrait)
    {
        Capture();
        boardCamera.orthographic = portrait || oldOrthographic;
        boardCamera.orthographicSize = portrait ? portraitWorldWidth / (2 * Mathf.Max(0.1f, boardCamera.aspect)) : oldSize;
        boardCamera.fieldOfView = oldFov;
    }
}
