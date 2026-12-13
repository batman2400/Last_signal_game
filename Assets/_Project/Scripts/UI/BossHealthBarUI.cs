using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossHealthBarUI : MonoBehaviour
{
    [SerializeField] private GameObject rootPanel;
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text statusText;

    private void Start()
    {
        Hide();
    }

    public void Show(string bossName, float currentHp, float maxHp)
    {
        if (rootPanel != null)
            rootPanel.SetActive(true);
        if (nameText != null)
            nameText.text = string.IsNullOrEmpty(bossName) ? "MUTILATED BEAR" : bossName;
        UpdateState(currentHp, maxHp, string.Empty);
    }

    public void UpdateState(float currentHp, float maxHp, string status = "")
    {
        if (healthFill != null)
            healthFill.fillAmount = maxHp > 0f ? Mathf.Clamp01(currentHp / maxHp) : 0f;
        if (statusText != null)
            statusText.text = status ?? string.Empty;
    }

    public void Hide()
    {
        if (rootPanel != null)
            rootPanel.SetActive(false);
    }
}
