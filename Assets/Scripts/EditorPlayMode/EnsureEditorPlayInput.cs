using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Editor Play Mode input routing for Pipeline CLI (and unfocused Game view).
///
/// Canonical CLI: simulate_playmode_pointer (stock simulate_pointer is deprecated here).
/// Stock simulate_pointer queues a mouse StateEvent then calls InputSystem.Update().
/// In the Editor that Update is an Editor update unless AllDeviceInputAlwaysGoesToGameView,
/// so UI Point/Click never see it. Even after forcing a player update, native OS mouse
/// events in the same buffer overwrite the injected position (often (0,0) released).
///
/// Fix: player-update routing + a virtual mouse that is Mouse.current whenever the OS
/// cursor is not over the Game view; native mouse StateEvents are marked handled so they
/// cannot clobber CLI injection. Cursor over the Game view re-enables the native mouse.
/// Android/player builds: empty (#if UNITY_EDITOR).
/// </summary>
public static class EnsureEditorPlayInput
{
#if UNITY_EDITOR
    private const string VirtualMouseName = "PlayModePipelinePointer";

    private static bool s_PumpingUi;
    private static bool s_Hooked;
    private static bool s_AllowNativeMouse;
    private static bool s_HasPlayerMouseSnapshot;
    private static Mouse s_VirtualMouse;
    private static MouseState s_PlayerMouseSnapshot;
    private static System.Type s_GameViewType;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        Application.runInBackground = true;
        ApplyPlayModeInputRouting();
        EnsureVirtualMouse();
        RouteMiceForGameViewHover();
        HookCallbacks();
        KeepEventSystemFocused();
    }

    /// <summary>
    /// Makes InputSystem.Update() from CLI a player (Dynamic) update and keeps
    /// InputSystemUIInputModule processing while the editor is unfocused.
    /// </summary>
    public static void ApplyPlayModeInputRouting()
    {
        var settings = InputSystem.settings;
        if (settings == null)
        {
            return;
        }

        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
    }

    /// <summary>
    /// Drive uGUI from the current Input System UI module. Safe after simulate_playmode_pointer.
    /// </summary>
    public static void PumpPlayModeUi()
    {
        if (s_PumpingUi || !Application.isPlaying)
        {
            return;
        }

        var es = EventSystem.current;
        if (es == null || !es.isActiveAndEnabled)
        {
            return;
        }

        KeepEventSystemFocused();

        var module = es.currentInputModule;
        if (module == null || !module.isActiveAndEnabled)
        {
            return;
        }

        s_PumpingUi = true;
        try
        {
            module.Process();
        }
        finally
        {
            s_PumpingUi = false;
        }
    }

    private static void HookCallbacks()
    {
        if (s_Hooked)
        {
            return;
        }

        s_Hooked = true;
        Application.focusChanged -= OnFocusChanged;
        Application.focusChanged += OnFocusChanged;
        InputSystem.onBeforeUpdate -= OnBeforeInputUpdate;
        InputSystem.onBeforeUpdate += OnBeforeInputUpdate;
        InputSystem.onAfterUpdate -= OnAfterInputUpdate;
        InputSystem.onAfterUpdate += OnAfterInputUpdate;
        InputSystem.onEvent -= OnInputEvent;
        InputSystem.onEvent += OnInputEvent;
        EditorApplication.update -= OnEditorUpdate;
        EditorApplication.update += OnEditorUpdate;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode)
        {
            return;
        }

        InputSystem.onEvent -= OnInputEvent;
        InputSystem.onBeforeUpdate -= OnBeforeInputUpdate;
        InputSystem.onAfterUpdate -= OnAfterInputUpdate;
        EditorApplication.update -= OnEditorUpdate;
        Application.focusChanged -= OnFocusChanged;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

        if (s_VirtualMouse != null && s_VirtualMouse.added)
        {
            InputSystem.RemoveDevice(s_VirtualMouse);
        }

        s_VirtualMouse = null;
        s_Hooked = false;
        s_AllowNativeMouse = false;
    }

    private static void OnEditorUpdate()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        RouteMiceForGameViewHover();
    }

    private static void OnFocusChanged(bool _)
    {
        RouteMiceForGameViewHover();
        KeepEventSystemFocused();
    }

    private static void OnInputEvent(InputEventPtr eventPtr, InputDevice device)
    {
        if (s_AllowNativeMouse || !Application.isPlaying)
        {
            return;
        }

        if (device is Mouse mouse && mouse.native)
        {
            eventPtr.handled = true;
        }
    }

    private static void OnBeforeInputUpdate()
    {
        if (!Application.isPlaying || !s_HasPlayerMouseSnapshot)
        {
            return;
        }

        // simulate_playmode_pointer / StateEvent.From(Mouse.current) reads the *current*
        // buffer. Between CLI calls that is the Editor buffer. Replay the last player
        // mouse state so From() keeps the held button across move events.
        if (InputState.currentUpdateType == InputUpdateType.Editor &&
            s_VirtualMouse != null && s_VirtualMouse.added)
        {
            InputSystem.QueueStateEvent(s_VirtualMouse, s_PlayerMouseSnapshot);
        }
    }

    private static void OnAfterInputUpdate()
    {
        if (!Application.isPlaying || s_PumpingUi)
        {
            return;
        }

        var updateType = InputState.currentUpdateType;
        if (updateType == InputUpdateType.None || updateType == InputUpdateType.Editor)
        {
            return;
        }

        SnapshotPlayerMouse();
        PumpPlayModeUi();
    }

    private static void SnapshotPlayerMouse()
    {
        if (s_VirtualMouse == null || !s_VirtualMouse.added)
        {
            return;
        }

        var mouse = s_VirtualMouse;
        var snapshot = new MouseState
        {
            position = mouse.position.ReadValue(),
            delta = Vector2.zero,
            scroll = mouse.scroll.ReadValue()
        };
        snapshot = snapshot
            .WithButton(MouseButton.Left, mouse.leftButton.isPressed)
            .WithButton(MouseButton.Right, mouse.rightButton.isPressed)
            .WithButton(MouseButton.Middle, mouse.middleButton.isPressed);
        s_PlayerMouseSnapshot = snapshot;
        s_HasPlayerMouseSnapshot = true;
    }

    private static void EnsureVirtualMouse()
    {
        if (s_VirtualMouse != null && s_VirtualMouse.added)
        {
            return;
        }

        s_VirtualMouse = null;
        foreach (var device in InputSystem.devices)
        {
            if (device is Mouse mouse && !mouse.native && mouse.name == VirtualMouseName)
            {
                s_VirtualMouse = mouse;
                break;
            }
        }

        if (s_VirtualMouse == null)
        {
            s_VirtualMouse = InputSystem.AddDevice<Mouse>(VirtualMouseName);
        }
    }

    private static void RouteMiceForGameViewHover()
    {
        EnsureVirtualMouse();

        s_AllowNativeMouse = IsPointerOverGameView();
        if (!s_AllowNativeMouse && s_VirtualMouse != null && s_VirtualMouse.added)
        {
            s_VirtualMouse.MakeCurrent();
        }
    }

    private static bool IsPointerOverGameView()
    {
        if (s_GameViewType == null)
        {
            s_GameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        }

        var over = EditorWindow.mouseOverWindow;
        return over != null && s_GameViewType != null && s_GameViewType.IsInstanceOfType(over);
    }

    private static void KeepEventSystemFocused()
    {
        var es = EventSystem.current;
        if (es != null)
        {
            es.SendMessage("OnApplicationFocus", true, SendMessageOptions.DontRequireReceiver);
        }
    }
#endif
}
