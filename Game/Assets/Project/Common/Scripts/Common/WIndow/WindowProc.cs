using UnityEngine;

public class WindowProc : MonoBehaviour
{
    public int Priority { get; protected set; } = 0;
    public bool PauseUnderlying { get; protected set; } = true;

    public virtual void OnEnter() { gameObject.SetActive(true); }
    public virtual void OnExit() { gameObject.SetActive(false); }
}
