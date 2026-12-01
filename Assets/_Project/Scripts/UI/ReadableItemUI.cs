using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ReadableItemUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private PlayerInjuryStatus injury;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private string bookItemName = "Instruction Book";

    public UnityEvent onBookRead;

    private bool _read;
    private bool _autoOpened;

    public bool IsOpen => panel != null && panel.activeSelf;

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged += HandleInventory;
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= HandleInventory;
    }

    private void Update()
    {
        if (Keyboard.current == null || Act1FlowManager.BlocksGameplay)
            return;

        bool hasBook = inventory != null && inventory.GetCount(bookItemName) > 0;
        if (!hasBook)
            return;

        if (Keyboard.current.iKey.wasPressedThisFrame)
        {
            if (IsOpen)
                Close();
            else
                Open();
        }
    }

    private void HandleInventory()
    {
        if (_autoOpened || inventory == null)
            return;
        if (inventory.GetCount(bookItemName) <= 0)
            return;

        _autoOpened = true;
        Open();
    }

    public void Open()
    {
        if (panel != null)
            panel.SetActive(true);

        if (sfx != null)
            sfx.PlayPage();

        Act1FlowManager.Instance?.SetLookEnabled(false);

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

        if (!Act1FlowManager.BlocksGameplay)
            Act1FlowManager.Instance?.SetLookEnabled(true);
    }
}
