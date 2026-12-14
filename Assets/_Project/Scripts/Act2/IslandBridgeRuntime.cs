using UnityEngine;

public sealed class IslandBridgeRuntime : MonoBehaviour
{
    [SerializeField] private bool realBridge;
    [SerializeField] private Transform deck;
    [SerializeField] private MapUI map;
    private float _nextRevealCheck;
    private bool _revealed;

    public bool IsRealBridge => realBridge;
    public Transform Deck => deck;

    public void Configure(bool isReal, Transform bridgeDeck, MapUI mapUi)
    {
        realBridge = isReal;
        deck = bridgeDeck;
        map = mapUi;
    }

    private void Start()
    {
        if (GameStateManager.Instance != null && GameStateManager.Instance.Act2Done)
            Reveal();
    }

    private void Update()
    {
        if (_revealed || Time.unscaledTime < _nextRevealCheck)
            return;
        _nextRevealCheck = Time.unscaledTime + 0.1f;
        GameStateManager state = GameStateManager.Instance;
        if (state != null && state.Act2Done)
            Reveal();
    }

    private void Reveal()
    {
        if (map != null)
            map.RevealMarker("Bridge");
        _revealed = true;
    }
}
