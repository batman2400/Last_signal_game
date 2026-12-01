using System.Text;
using TMPro;
using UnityEngine;

public class ObjectiveManager : MonoBehaviour
{
    [SerializeField] private TMP_Text objectiveText;

    private string _objective = "Objective: Collect 1 Stick and 1 Vine to craft an Arm Splint";
    private string _status = "Status: Broken Arm (Sprint Disabled)";
    private string _hint = string.Empty;

    private void Start()
    {
        RefreshUI();
    }

    public void SetObjective(string objective)
    {
        _objective = objective ?? string.Empty;
        RefreshUI();
    }

    public void SetStatus(string status)
    {
        _status = status ?? string.Empty;
        RefreshUI();
    }

    public void SetHint(string hint)
    {
        _hint = hint ?? string.Empty;
        RefreshUI();
    }

    public void SetAll(string objective, string status, string hint = "")
    {
        _objective = objective ?? string.Empty;
        _status = status ?? string.Empty;
        _hint = hint ?? string.Empty;
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (objectiveText == null)
            return;

        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(_objective))
            sb.AppendLine(_objective);

        if (!string.IsNullOrEmpty(_hint))
            sb.AppendLine(_hint);

        if (!string.IsNullOrEmpty(_status))
            sb.Append(_status);

        objectiveText.text = sb.ToString().TrimEnd();
    }
}
