using UnityEngine;
using UnityEngine.Events;

public class CampfireSpot : MonoBehaviour, IInteractable
{
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private DayNightController dayNight;
    [SerializeField] private GameObject flame;
    [SerializeField] private Light fireLight;
    [SerializeField] private ParticleSystem embers;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private string stickItemName = "Stick";
    [SerializeField] private int sticksRequired = 3;

    public UnityEvent onCampfireLit;

    private bool _animalHunted;
    private bool _lit;

    public bool IsLit => _lit;

    public void NotifyHunted()
    {
        _animalHunted = true;
    }

    public string GetPromptText()
    {
        if (_lit)
            return "Campfire is burning";
        if (!_animalHunted)
            return "Hunt an animal before making camp";

        int sticks = inventory != null ? inventory.GetCount(stickItemName) : 0;
        bool night = dayNight == null || dayNight.IsNight;
        if (!night && sticks < sticksRequired)
            return "Wait for nightfall / Need 3 Sticks to build a campfire";
        if (!night)
            return "Wait for nightfall";
        if (sticks < sticksRequired)
            return "Need 3 Sticks to build a campfire";

        return "Press E to light Campfire (3 Sticks)";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (_lit || !_animalHunted)
            return;
        if (dayNight != null && !dayNight.IsNight)
            return;
        if (inventory == null || !inventory.RemoveItem(stickItemName, sticksRequired))
            return;

        _lit = true;
        if (flame != null)
            flame.SetActive(true);
        if (fireLight != null)
            fireLight.enabled = true;
        if (embers != null)
            embers.Play(true);
        if (sfx != null)
            sfx.PlayCampfire();

        onCampfireLit?.Invoke();
    }

    private void Update()
    {
        if (!_lit || fireLight == null)
            return;

        fireLight.intensity = 2.2f + Mathf.PerlinNoise(Time.time * 5.5f, 0.2f) * 1.3f;
    }
}
