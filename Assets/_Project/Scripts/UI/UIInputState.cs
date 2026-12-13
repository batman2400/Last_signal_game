using System;
using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Central stack-based controller for cursor lock/visibility, look input, and pause timeScale
/// across all UI overlays (inventory, map, readable book, pause, death/completion).
/// </summary>
public static class UIInputState
{
    private struct Entry
    {
        public object Owner;
        public Action CloseAction;
        public bool PauseTime;
        public bool Dismissible;
    }

    private static readonly List<Entry> Stack = new List<Entry>();
    private static StarterAssetsInputs _inputs;
    private static bool _sceneHooked;

    public static bool HasOverlay => Stack.Count > 0;

    public static bool IsTimePaused
    {
        get
        {
            for (int i = 0; i < Stack.Count; i++)
            {
                if (Stack[i].PauseTime)
                    return true;
            }
            return false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Stack.Clear();
        _inputs = null;
        if (!_sceneHooked)
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            _sceneHooked = true;
        }
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
        {
            Stack.Clear();
            _inputs = null;
            ApplyState();
        }
    }

    public static void RegisterInputs(StarterAssetsInputs inputs)
    {
        if (inputs != null)
            _inputs = inputs;
        ApplyState();
    }

    public static void ResetForScene(StarterAssetsInputs inputs = null)
    {
        Stack.Clear();
        _inputs = inputs;
        ApplyState();
    }

    public static void Push(object owner, Action closeAction = null, bool pauseTime = false, bool dismissible = true)
    {
        if (owner == null)
            return;

        RemoveOwner(owner);
        Stack.Add(new Entry
        {
            Owner = owner,
            CloseAction = closeAction,
            PauseTime = pauseTime,
            Dismissible = dismissible
        });
        ApplyState();
    }

    public static void Pop(object owner)
    {
        if (owner == null)
            return;

        if (RemoveOwner(owner))
            ApplyState();
    }

    public static bool TryCloseTop()
    {
        if (Stack.Count == 0)
            return false;

        Entry top = Stack[Stack.Count - 1];
        if (!top.Dismissible)
            return false;

        if (top.CloseAction != null)
            top.CloseAction.Invoke();
        else
            Pop(top.Owner);

        return true;
    }

    public static void Clear()
    {
        Stack.Clear();
        ApplyState();
    }

    public static void EnsureEventSystem()
    {
        EventSystem[] systems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
        EventSystem primary = null;

        for (int i = 0; i < systems.Length; i++)
        {
            EventSystem candidate = systems[i];
            if (candidate == null)
                continue;

            if (primary == null)
            {
                primary = candidate;
            }
            else
            {
                Object.Destroy(candidate.gameObject);
            }
        }

        if (primary == null)
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            primary = esGo.GetComponent<EventSystem>();
        }

        if (!primary.gameObject.activeSelf)
            primary.gameObject.SetActive(true);
        if (!primary.enabled)
            primary.enabled = true;

        var legacy = primary.GetComponent<StandaloneInputModule>();
        if (legacy != null)
            Object.Destroy(legacy);

        if (primary.GetComponent<InputSystemUIInputModule>() == null)
            primary.gameObject.AddComponent<InputSystemUIInputModule>();
    }

    public static void EnsureGraphicRaycaster(Component uiComponent)
    {
        if (uiComponent == null)
            return;

        Canvas canvas = uiComponent.GetComponentInParent<Canvas>(true);
        if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();
    }

    private static bool RemoveOwner(object owner)
    {
        bool removed = false;
        for (int i = Stack.Count - 1; i >= 0; i--)
        {
            if (ReferenceEquals(Stack[i].Owner, owner))
            {
                Stack.RemoveAt(i);
                removed = true;
            }
        }
        return removed;
    }

    private static void ApplyState()
    {
        bool anyOverlay = Stack.Count > 0;
        bool pauseTime = IsTimePaused;

        Time.timeScale = pauseTime ? 0f : 1f;

        if (_inputs == null)
            _inputs = Object.FindAnyObjectByType<StarterAssetsInputs>();

        if (_inputs != null)
        {
            _inputs.cursorLocked = !anyOverlay;
            _inputs.cursorInputForLook = !anyOverlay;
            if (anyOverlay)
            {
                _inputs.look = Vector2.zero;
                _inputs.move = Vector2.zero;
                _inputs.jump = false;
                _inputs.sprint = false;
            }
        }

        Cursor.lockState = anyOverlay ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = anyOverlay;
    }
}
