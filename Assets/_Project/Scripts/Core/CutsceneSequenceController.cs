using System;
using System.Collections;
using StarterAssets;
using TMPro;
using UnityEngine;

public class CutsceneSequenceController : MonoBehaviour
{
    public struct Beat
    {
        public string Subtitle;
        public float Duration;
        public bool FadeToBlack;
        public bool FadeFromBlack;
        public Action OnEnter;
    }

    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private GameObject subtitlePanel;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private FirstPersonController fpc;
    [SerializeField] private StarterAssetsInputs inputs;

    public bool IsPlaying { get; private set; }

    private void Awake()
    {
        if (fpc == null)
            fpc = FindAnyObjectByType<FirstPersonController>();
        if (inputs == null && fpc != null)
            inputs = fpc.GetComponent<StarterAssetsInputs>();
        if (fadeGroup != null)
            fadeGroup.alpha = 0f;
    }

    public void Play(Beat[] beats, Action onComplete = null, bool restoreControlOnEnd = true)
    {
        if (beats == null || beats.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }

        StopAllCoroutines();
        StartCoroutine(RunRoutine(beats, onComplete, restoreControlOnEnd));
    }

    private IEnumerator RunRoutine(Beat[] beats, Action onComplete, bool restoreControlOnEnd)
    {
        IsPlaying = true;
        SetPlayerControl(false);

        for (int i = 0; i < beats.Length; i++)
        {
            Beat beat = beats[i];
            if (beat.FadeToBlack && fadeGroup != null)
                yield return Fade(fadeGroup.alpha, 1f, 0.55f);

            beat.OnEnter?.Invoke();

            if (subtitlePanel != null)
                subtitlePanel.SetActive(!string.IsNullOrEmpty(beat.Subtitle));
            if (subtitleText != null)
                subtitleText.text = beat.Subtitle ?? string.Empty;

            if (beat.FadeFromBlack && fadeGroup != null)
                yield return Fade(fadeGroup.alpha, 0f, 0.55f);

            float wait = Mathf.Max(0.1f, beat.Duration);
            float elapsed = 0f;
            while (elapsed < wait)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        if (fadeGroup != null && fadeGroup.alpha > 0.01f)
            yield return Fade(fadeGroup.alpha, 0f, 0.45f);

        if (subtitlePanel != null)
            subtitlePanel.SetActive(false);

        IsPlaying = false;
        if (restoreControlOnEnd)
            SetPlayerControl(true);

        onComplete?.Invoke();
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            fadeGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }

        fadeGroup.alpha = to;
    }

    private void SetPlayerControl(bool enabled)
    {
        if (fpc != null)
            fpc.enabled = enabled;
        if (inputs != null)
        {
            inputs.cursorInputForLook = enabled;
            if (!enabled)
            {
                inputs.move = Vector2.zero;
                inputs.look = Vector2.zero;
                inputs.jump = false;
                inputs.sprint = false;
            }
        }
    }
}
