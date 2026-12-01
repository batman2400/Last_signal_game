using TMPro;
using UnityEngine;

public class CompassHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text compassText;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private string compassItemName = "Compass";

    private bool _unlocked;

    private static readonly string[] Headings = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

    public void EnableCompass()
    {
        _unlocked = true;
    }

    private void Update()
    {
        bool owned = _unlocked || (inventory != null && inventory.GetCount(compassItemName) > 0);
        if (compassText == null)
            return;

        if (compassText.gameObject.activeSelf != owned)
            compassText.gameObject.SetActive(owned);

        if (!owned)
            return;

        Camera cam = Camera.main;
        if (cam == null)
            return;

        float yaw = Mathf.Repeat(cam.transform.eulerAngles.y, 360f);
        int index = Mathf.RoundToInt(yaw / 45f) % 8;
        compassText.text = $"{Headings[index]}  {Mathf.RoundToInt(yaw)}°";
    }
}
