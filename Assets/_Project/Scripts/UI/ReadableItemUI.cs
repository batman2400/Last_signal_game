using UnityEngine;
using UnityEngine.Events;

public class ReadableItemUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private PlayerInjuryStatus injury;
    [SerializeField] private SimpleSfxPlayer sfx;
    public UnityEvent onBookRead;

    private bool _read;

    public bool IsOpen => panel != null && panel.activeSelf;

    public void Open()
    {
        if (panel != null)
            panel.SetActive(true);

        if (sfx != null)
            sfx.PlayPage();

        UIInputState.Push(this, Close);

        if (_read)
            return;

        _read = true;
        if (injury != null)
            injury.UnlockSplintRecipe();
        onBookRead?.Invoke();
    }

    public void Close()
    {
        if (panel != null)
            panel.SetActive(false);

        UIInputState.Pop(this);
    }

    private void OnDisable()
    {
        UIInputState.Pop(this);
    }
}
