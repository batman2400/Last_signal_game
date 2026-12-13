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
        public bool PauseMenu;
    }

    private struct PauseHandler
    {
        public object Owner;
        public Func<bool> CanOpen;
        public Action Open;
    }

    private static readonly List<Entry> Stack = new List<Entry>();
    private static readonly List<PauseHandler> PauseHandlers = new List<PauseHandler>();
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
        PauseHandlers.Clear();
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
        EnsureEventSystem();
        ApplyState();
    }

    public static void Push(object owner, Action closeAction = null, bool pauseTime = false, bool dismissible = true, bool pauseMenu = false)
    {
        if (owner == null)
            return;

        RemoveOwner(owner);
        Stack.Add(new Entry
        {
            Owner = owner,
            CloseAction = closeAction,
            PauseTime = pauseTime,
            Dismissible = dismissible,
            PauseMenu = pauseMenu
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
        for (int i = Stack.Count - 1; i >= 0; i--)
        {
            Entry top = Stack[i];
            if (top.Dismissible)
            {
                CloseEntry(top);
                return true;
            }
            // A non-dismissible paused ending must not expose overlays below it.
            if (top.PauseTime)
                return false;
        }
        return false;
    }

    public static void RegisterPauseHandler(object owner, Func<bool> canOpen, Action open)
    {
        if (owner == null || canOpen == null || open == null)
            return;
        UnregisterPauseHandler(owner);
        PauseHandlers.Add(new PauseHandler { Owner = owner, CanOpen = canOpen, Open = open });
    }

    public static void UnregisterPauseHandler(object owner)
    {
        if (owner == null)
            return;
        for (int i = PauseHandlers.Count - 1; i >= 0; i--)
            if (ReferenceEquals(PauseHandlers[i].Owner, owner))
                PauseHandlers.RemoveAt(i);
    }

    public static void HandleEscape()
    {
        if (TryCloseTop())
            return;
        if (IsTimePaused)
            return;
        OpenTopmostPause();
    }

    public static void HandleResumeKey()
    {
        for (int i = Stack.Count - 1; i >= 0; i--)
        {
            Entry entry = Stack[i];
            if (entry.PauseMenu)
            {
                CloseEntry(entry);
                return;
            }
            if (entry.Dismissible || entry.PauseTime)
                return;
        }
    }

    private static void CloseEntry(Entry entry)
    {
        if (entry.CloseAction != null)
            entry.CloseAction.Invoke();
        else
            Pop(entry.Owner);
    }

    private static void OpenTopmostPause()
    {
        for (int i = PauseHandlers.Count - 1; i >= 0; i--)
        {
            PauseHandler handler = PauseHandlers[i];
            if (handler.Owner == null || !handler.CanOpen())
                continue;
            handler.Open();
            return;
        }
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

        if (primary.GetComponent<UIInputStateDriver>() == null)
            primary.gameObject.AddComponent<UIInputStateDriver>();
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
