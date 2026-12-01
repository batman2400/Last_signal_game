using UnityEngine;
using UnityEngine.Events;

public class GeneratorSystem : MonoBehaviour, IInteractable
{
    [SerializeField] private string fuelItemName = "Fuel Can";
    [SerializeField] private Light statusLight;
    [SerializeField] private Renderer indicatorRenderer;
    [SerializeField] private Color runningColor = new Color(1f, 0.62f, 0.12f, 1f);
    [SerializeField] private AudioSource humSource;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] public UnityEvent onGeneratorFueled = new UnityEvent();

    private bool _running;

    public bool IsRunning => _running;

    private void Awake()
    {
        if (humSource == null)
            humSource = GetComponent<AudioSource>();
        if (humSource == null)
            humSource = gameObject.AddComponent<AudioSource>();

        humSource.playOnAwake = false;
        humSource.loop = true;
        humSource.spatialBlend = 1f;
        humSource.volume = 0.55f;
        humSource.minDistance = 1.2f;
        humSource.maxDistance = 16f;
        humSource.dopplerLevel = 0f;
        humSource.rolloffMode = AudioRolloffMode.Linear;
    }

    private void Start()
    {
        if (statusLight != null)
            statusLight.enabled = false;
        ApplyIndicator(new Color(0.22f, 0.05f, 0.04f), 0.15f);
    }

    public string GetPromptText()
    {
        if (_running)
            return "Generator is running";

        var inventory = FindInventory();
        bool hasFuel = inventory != null && inventory.GetCount(fuelItemName) > 0;
        return hasFuel
            ? "Press E to refuel and start the Generator"
            : "Need a Fuel Can — check the Maintenance Shed";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (_running || interactor == null)
            return;

        var inventory = interactor.GetComponent<SimpleInventory>();
        if (inventory == null || !inventory.RemoveItem(fuelItemName, 1))
            return;

        _running = true;
        if (statusLight != null)
        {
            statusLight.enabled = true;
            statusLight.color = runningColor;
        }

        ApplyIndicator(runningColor, 1.6f);

        if (humSource != null && sfx != null)
        {
            humSource.clip = sfx.GetGeneratorHum();
            humSource.Play();
        }

        if (sfx != null)
            sfx.PlayGeneratorIgnition();

        onGeneratorFueled?.Invoke();
    }

    private SimpleInventory _promptInventory;

    private SimpleInventory FindInventory()
    {
        if (_promptInventory != null)
            return _promptInventory;

        var interactor = FindAnyObjectByType<PlayerInteractor>();
        _promptInventory = interactor != null ? interactor.GetComponent<SimpleInventory>() : null;
        return _promptInventory;
    }

    private void ApplyIndicator(Color color, float emission)
    {
        if (indicatorRenderer == null)
            return;

        Material mat = indicatorRenderer.material;
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * emission);
    }
}
