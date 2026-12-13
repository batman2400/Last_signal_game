using System;
using UnityEngine;

public class ZoneActivator : MonoBehaviour
{
    public enum ZoneMode
    {
        Distance,
        AlwaysOn,
        StoryLocked
    }

    [Serializable]
    public class Zone
    {
        public string name;
        public Transform center;
        public GameObject target;
        public ZoneMode mode = ZoneMode.Distance;
        public bool storyUnlocked;
        [Min(0f)] public float activateRadius = 500f;
        [Min(0f)] public float deactivateRadius = 550f;
        [NonSerialized] public bool isActive = true;
    }

    [SerializeField] private Transform player;
    [SerializeField] private float checkInterval = 0.5f;
    [SerializeField] private Zone[] zones = Array.Empty<Zone>();

    private float _nextCheckTime;

    private void Awake()
    {
        CachePlayer();
    }

    private void Start()
    {
        CachePlayer();
        Evaluate(true);
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextCheckTime)
            return;

        _nextCheckTime = Time.unscaledTime + checkInterval;
        Evaluate(false);
    }

    public void SetStoryUnlocked(string zoneName, bool unlocked)
    {
        if (zones == null || string.IsNullOrEmpty(zoneName))
            return;

        for (int i = 0; i < zones.Length; i++)
        {
            Zone zone = zones[i];
            if (zone != null && zone.name == zoneName)
            {
                zone.storyUnlocked = unlocked;
                Evaluate(true);
            }
        }
    }

    public void ForceEvaluate()
    {
        CachePlayer();
        Evaluate(true);
    }

    private void CachePlayer()
    {
        if (player != null)
            return;

        var go = GameObject.FindGameObjectWithTag("Player");
        if (go != null)
        {
            player = go.transform;
            return;
        }

        var controller = FindAnyObjectByType<CharacterController>();
        if (controller != null)
            player = controller.transform;
    }

    private void Evaluate(bool force)
    {
        if (zones == null)
            return;

        Vector3 playerPos = player != null ? player.position : Vector3.zero;
        bool hasPlayer = player != null;

        for (int i = 0; i < zones.Length; i++)
        {
            Zone zone = zones[i];
            if (zone == null || zone.target == null)
                continue;

            bool shouldBeActive;
            if (zone.mode == ZoneMode.AlwaysOn)
            {
                shouldBeActive = true;
            }
            else if (zone.mode == ZoneMode.StoryLocked)
            {
                if (!zone.storyUnlocked || !hasPlayer)
                {
                    shouldBeActive = false;
                }
                else
                {
                    Vector3 center = zone.center != null ? zone.center.position : zone.target.transform.position;
                    float dx = playerPos.x - center.x;
                    float dz = playerPos.z - center.z;
                    float sqr = dx * dx + dz * dz;
                    float activate = zone.activateRadius * zone.activateRadius;
                    float deactivate = zone.deactivateRadius * zone.deactivateRadius;
                    shouldBeActive = sqr <= activate || (sqr < deactivate && zone.isActive);
                }
                if (shouldBeActive && zone.name.StartsWith("Act", StringComparison.Ordinal)
                    && int.TryParse(zone.name.Substring(3), out int act))
                    GameStateManager.Instance?.EnterAct(act);
            }
            else if (!hasPlayer)
            {
                shouldBeActive = true;
            }
            else
            {
                Vector3 center = zone.center != null ? zone.center.position : zone.target.transform.position;
                float dx = playerPos.x - center.x;
                float dz = playerPos.z - center.z;
                float sqr = dx * dx + dz * dz;
                float activate = zone.activateRadius * zone.activateRadius;
                float deactivate = zone.deactivateRadius * zone.deactivateRadius;
                if (sqr <= activate)
                    shouldBeActive = true;
                else if (sqr >= deactivate)
                    shouldBeActive = false;
                else
                    shouldBeActive = zone.isActive;
            }

            ApplyZone(zone, shouldBeActive, force);
        }
    }

    private static void ApplyZone(Zone zone, bool shouldBeActive, bool force)
    {
        if (!force && zone.isActive == shouldBeActive)
            return;

        zone.isActive = shouldBeActive;
        if (zone.target.activeSelf != shouldBeActive)
            zone.target.SetActive(shouldBeActive);
    }

}
