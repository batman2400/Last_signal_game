using UnityEngine;
using UnityEngine.Events;

/// <summary>One-shot trigger for the captain's short cannibal ambush death beat.</summary>
public sealed class CaptainDeathScene : MonoBehaviour
{
    [SerializeField] private Transform captain;
    [SerializeField] private GameObject captainObject;
    [SerializeField] private BatteryCarry powerBattery;
    [SerializeField] private CutsceneSequenceController cutscene;
    [SerializeField] private UnityEvent onAnimationHook = new UnityEvent();
    [SerializeField] private UnityEvent onSceneFinished = new UnityEvent();

    private bool _played;

    private void Awake()
    {
        GameStateManager state = GameStateManager.Instance;
        if (state != null && !state.CaptainAlive)
        {
            _played = true;
            HideCaptain();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_played || other == null || other.GetComponentInParent<SimpleInventory>() == null)
            return;
        PlayScene();
    }

    public void PlayScene()
    {
        if (_played)
            return;

        _played = true;
        if (powerBattery != null)
            powerBattery.DropAtCourt();

        if (cutscene != null)
        {
            var beats = new[]
            {
                new CutsceneSequenceController.Beat
                {
                    Subtitle = "Cannibals close in. The captain turns to hold them back.",
                    Duration = 1.2f,
                    FadeToBlack = false,
                    FadeFromBlack = false
                },
                new CutsceneSequenceController.Beat
                {
                    Subtitle = "The captain is killed. Drop the battery and run!",
                    Duration = 2f,
                    FadeToBlack = false,
                    FadeFromBlack = false,
                    OnEnter = KillCaptain
                }
            };
            cutscene.Play(beats, () => onSceneFinished?.Invoke());
            return;
        }

        KillCaptain();
        onSceneFinished?.Invoke();
    }

    private void KillCaptain()
    {
        GameStateManager state = GameStateManager.Instance;
        if (state != null)
            state.MarkCaptainKilled();

        onAnimationHook?.Invoke();
        HideCaptain();
    }

    private void HideCaptain()
    {
        if (captainObject != null)
            captainObject.SetActive(false);
        else if (captain != null)
            captain.gameObject.SetActive(false);
    }
}
