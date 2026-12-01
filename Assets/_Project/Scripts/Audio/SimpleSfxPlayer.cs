using UnityEngine;

public class SimpleSfxPlayer : MonoBehaviour
{
    [SerializeField] private AudioClip treeFallClip;
    [SerializeField] private AudioClip painClip;
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private AudioClip pageClip;
    [SerializeField] private AudioClip splintClip;
    [SerializeField] private AudioClip consumeClip;
    [SerializeField] private AudioClip huntClip;
    [SerializeField] private AudioClip trapClip;
    [SerializeField] private AudioClip campfireClip;
    [SerializeField] private AudioClip generatorIgnitionClip;
    [SerializeField] private AudioClip powerUpClip;
    [SerializeField] private AudioClip horrorStingClip;
    [SerializeField] private AudioClip radioStaticClip;

    private AudioSource _source;
    private AudioClip _treeFall;
    private AudioClip _pain;
    private AudioClip _pickup;
    private AudioClip _page;
    private AudioClip _splint;
    private AudioClip _consume;
    private AudioClip _hunt;
    private AudioClip _trap;
    private AudioClip _campfire;
    private AudioClip _generatorIgnition;
    private AudioClip _powerUp;
    private AudioClip _horrorSting;
    private AudioClip _radioStatic;
    private AudioClip _humLoop;

    private void Awake()
    {
        _source = GetComponent<AudioSource>();
        if (_source == null)
            _source = gameObject.AddComponent<AudioSource>();

        _source.playOnAwake = false;
        _source.spatialBlend = 0f;
        _source.dopplerLevel = 0f;
    }

    public void PlayTreeFall() => Play(ref _treeFall, treeFallClip, 90f, 0.48f, 0.55f, true);
    public void PlayPain() => Play(ref _pain, painClip, 170f, 0.42f, 0.4f, false);
    public void PlayPickup() => Play(ref _pickup, pickupClip, 920f, 0.09f, 0.32f, false);
    public void PlayPage() => Play(ref _page, pageClip, 1400f, 0.16f, 0.22f, true);
    public void PlaySplint() => Play(ref _splint, splintClip, 520f, 0.18f, 0.35f, false);
    public void PlayConsume() => Play(ref _consume, consumeClip, 680f, 0.12f, 0.3f, false);
    public void PlayHunt() => Play(ref _hunt, huntClip, 120f, 0.32f, 0.45f, false);
    public void PlayTrap() => Play(ref _trap, trapClip, 70f, 0.28f, 0.6f, true);
    public void PlayCampfire() => Play(ref _campfire, campfireClip, 240f, 0.4f, 0.28f, true);
    public void PlayGeneratorIgnition() => Play(ref _generatorIgnition, generatorIgnitionClip, 90f, 0.42f, 0.5f, true);
    public void PlayPowerUp() => Play(ref _powerUp, powerUpClip, 260f, 0.38f, 0.4f, false);
    public void PlayHorrorSting() => Play(ref _horrorSting, horrorStingClip, 62f, 0.48f, 0.46f, true);
    public void PlayRadioStatic() => Play(ref _radioStatic, radioStaticClip, 1600f, 0.32f, 0.28f, true);

    public AudioClip GetGeneratorHum()
    {
        if (_humLoop != null)
            return _humLoop;

        const int sampleRate = 44100;
        const float duration = 1.5f;
        int count = Mathf.RoundToInt(sampleRate * duration);
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float hum = Mathf.Sin(t * 58f * Mathf.PI * 2f) * 0.6f;
            hum += Mathf.Sin(t * 116f * Mathf.PI * 2f) * 0.22f;
            data[i] = hum * 0.2f;
        }

        _humLoop = AudioClip.Create("generator_hum", count, 1, sampleRate, false);
        _humLoop.SetData(data, 0);
        return _humLoop;
    }

    private void Play(ref AudioClip generated, AudioClip assigned, float frequency, float duration, float volume, bool noise)
    {
        if (_source == null)
            Awake();

        AudioClip clip = assigned != null ? assigned : generated;
        if (clip == null)
        {
            generated = CreateCue(frequency, duration, volume, noise);
            clip = generated;
        }

        _source.PlayOneShot(clip);
    }

    private static AudioClip CreateCue(float frequency, float duration, float volume, bool noise)
    {
        const int sampleRate = 44100;
        int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        var data = new float[count];
        float phase = Random.Range(0f, 10f);

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float env = 1f - (i / (float)count);
            env *= env;
            float sample = noise
                ? (Mathf.PerlinNoise(phase, t * 23f) * 2f - 1f)
                : Mathf.Sin((t * frequency + phase) * Mathf.PI * 2f);
            if (noise)
                sample = sample * 0.65f + Mathf.Sin(t * frequency * Mathf.PI * 2f) * 0.35f;
            data[i] = sample * env * volume;
        }

        var clip = AudioClip.Create($"cue_{frequency:0}", count, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
