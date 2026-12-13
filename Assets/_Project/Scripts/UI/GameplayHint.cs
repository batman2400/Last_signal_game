using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameplayHint : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private GameObject panel;
    [SerializeField, Min(1f)] private float displaySeconds = 6f;

    private float _hideAt;

    public void Configure(TMP_Text hintLabel)
    {
        label = hintLabel;
        if (label != null)
        {
            panel = label.transform.parent != null ? label.transform.parent.gameObject : label.gameObject;
            label.gameObject.SetActive(true);
        }
        if (panel != null)
            panel.SetActive(false);
    }

    public void Show(string message)
    {
        if (label == null || string.IsNullOrEmpty(message))
            return;
        label.text = message;
        if (panel != null)
            panel.SetActive(true);
        _hideAt = Time.unscaledTime + displaySeconds;
    }

    private void Update()
    {
        if (panel != null && panel.activeSelf && Time.unscaledTime >= _hideAt)
            panel.SetActive(false);
    }

    public static GameplayHint CreateForCanvas(Transform canvas, TMP_FontAsset font)
    {
        if (canvas == null)
            return null;

        GameplayHint existing = canvas.GetComponent<GameplayHint>();
        if (existing != null)
            return existing;

        var background = new GameObject("GameplayHint", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(canvas, false);
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = new Vector2(0.5f, 1f);
        backgroundRect.anchorMax = new Vector2(0.5f, 1f);
        backgroundRect.pivot = new Vector2(0.5f, 1f);
        backgroundRect.anchoredPosition = new Vector2(0f, -24f);
        backgroundRect.sizeDelta = new Vector2(1000f, 44f);
        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = new Color(0f, 0f, 0f, 0.7f);
        backgroundImage.raycastTarget = false;

        var textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(background.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 2f);
        textRect.offsetMax = new Vector2(-12f, -2f);
        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.fontSize = 22f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;

        GameplayHint hint = canvas.gameObject.AddComponent<GameplayHint>();
        hint.Configure(text);
        background.SetActive(false);
        return hint;
    }
}
