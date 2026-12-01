using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 入力を盤面へ通知
/// 各タイルにUpdateを持たせない
/// </summary>
public sealed class WSMineInput : MonoBehaviour
{
    [SerializeField] private WSTileGrid grid;
    [SerializeField] private Camera boardCamera;
    private float touchStarted;
    private Vector2 touchPosition;
    private bool trackingTouch;
    private WSTile pressedTile;
    private WSTile SelectTile; // 選択中のタイル情報
    private void Update()
    {
        if(grid == null || boardCamera == null)
        {
            return;
        }

        // 演出中に押した操作を持ち越さず、ホバーも解除する。
        if(!grid.CanInteract)
        {
            if(SelectTile != null)
            {
                SelectTile.SetHovered(false);
            }

            SelectTile = null;
            trackingTouch = false;
            CancelPress();
            return;
        }

        // タッチ入力の処理
        if(Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            if(touch.press.wasPressedThisFrame)
            {
                bool isOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.touchId.ReadValue());
                trackingTouch = !isOverUI;
                touchStarted = Time.unscaledTime;
                touchPosition = touch.position.ReadValue();
            }

            // タッチが離された場合の処理
            if(touch.press.wasReleasedThisFrame && trackingTouch)
            {
                trackingTouch = false;
                Vector2 end = touch.position.ReadValue();
                if(Vector2.Distance(touchPosition, end) < 25)
                {
                    ActAt(end, Time.unscaledTime - touchStarted >= 0.5f);
                }

                return;
            }

            if(touch.press.isPressed)
            {
                return;
            }
        }

        if(Mouse.current == null)
        {
            return;
        }

        if(!Application.isFocused)
        {
            CancelPress();
            return;
        }

        // UI上では押し込みをキャンセルする。
        if(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            CancelPress();
            if(SelectTile != null)
            {
                SelectTile.SetHovered(false);
                SelectTile = null;
            }

            return;
        }

        WSTile currentTile = null;
        // 選択中のタイル情報と異なるか
        Ray ray = boardCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        var hit = Physics2D.GetRayIntersection(ray);
        if(hit.collider != null && hit.collider.TryGetComponent<WSTile>(out var tile) && tile.transform.parent == grid.transform)
        {
            currentTile = tile;
        }

        if(pressedTile != null && pressedTile.ContainsPoint(ray))
        {
            currentTile = pressedTile;
        }

        if(SelectTile != currentTile)
        {
            if(SelectTile != null)
            {
                SelectTile.SetHovered(false);
            }

            SelectTile = currentTile;
            if(SelectTile != null)
            {
                SelectTile.SetHovered(true);
            }
        }

        if(Mouse.current.leftButton.wasPressedThisFrame)
        {
            CancelPress();
            if(currentTile != null && currentTile.CanPress)
            {
                pressedTile = currentTile;
                pressedTile.SetPressed(true);
            }
        }

        if(pressedTile != null && currentTile != pressedTile)
        {
            CancelPress();
        }

        bool open = Mouse.current.leftButton.wasReleasedThisFrame && pressedTile != null && currentTile == pressedTile;
        WSTile releasedTile = open ? pressedTile : null;
        if(Mouse.current.leftButton.wasReleasedThisFrame)
        {
            CancelPress();
        }

        // 同じタイルを次問でも再利用した場合のホバー復帰。
        if(SelectTile != null)
        {
            SelectTile.SetHovered(true);
        }

        bool flag = Mouse.current.rightButton.wasPressedThisFrame;
        if(flag)
        {
            CancelPress();
        }

        if(!open && !flag)
        {
            return;
        }

        if(open && !flag)
        {
            grid.Act(releasedTile.Coordinates.x, releasedTile.Coordinates.y, false);
        }
        else
        {
            ActAt(Mouse.current.position.ReadValue(), flag);
        }
    }

    private void CancelPress()
    {
        if(pressedTile != null)
        {
            pressedTile.SetPressed(false);
        }

        pressedTile = null;
    }

    private void OnDisable()
    {
        CancelPress();
        SelectTile?.SetHovered(false);
        SelectTile = null;
        trackingTouch = false;
    }

    private void OnApplicationFocus(bool focused)
    {
        if(!focused)
        {
            CancelPress();
        }
    }

    private void ActAt(Vector2 position, bool flag)
    {
        Ray ray = boardCamera.ScreenPointToRay(position);
        var hit = Physics2D.GetRayIntersection(ray);
        if(hit.collider != null && hit.collider.TryGetComponent<WSTile>(out var tile) && tile.transform.parent == grid.transform)
        {
            grid.Act(tile.Coordinates.x, tile.Coordinates.y, flag);
        }
    }
}
