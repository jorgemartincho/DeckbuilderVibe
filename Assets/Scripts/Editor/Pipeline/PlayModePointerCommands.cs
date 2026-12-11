using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace Deckbuilder.Pipeline.Editor
{
    /// <summary>
    /// Play Mode pointer injection that InputSystemUIInputModule actually consumes.
    ///
    /// Canonical:
    ///   unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" simulate_playmode_pointer --x 540 --y 240 --action down
    ///   unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" simulate_playmode_pointer --x 540 --y 1600 --action move
    ///   unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" simulate_playmode_pointer --x 540 --y 1600 --action up
    ///
    /// Same args as stock simulate_pointer (screen origin bottom-left): --x --y --action --button.
    /// This wrapper keeps the held button across moves (stock From() reads the Editor buffer and
    /// would release on move) and Process()es EventSystem in the same call.
    ///
    /// simulate_pointer is deprecated in this project: it forwards here (see PromoteProjectSimulatePointer).
    /// </summary>
    public static class PlayModePointerCommands
    {
        internal const string CanonicalCommand = "simulate_playmode_pointer";
        internal const string DeprecatedCommand = "simulate_pointer";
        internal const string ProjectPackage = "Deckbuilder.Pipeline.Editor";

        // StateEvent.From() reads the Editor buffer; keep the intended button ourselves.
        private static bool s_LeftHeld;
        private static bool s_RightHeld;
        private static bool s_MiddleHeld;

        [CliCommand(CanonicalCommand,
            "Inject mouse input into Play Mode UI (Input System player update + EventSystem.Process). Canonical pointer command for CardUI / EventSystem drags.",
            MainThreadRequired = true,
            Tags = new[] { "runtime/input" })]
        public static object SimulatePlayModePointer(
            [CliArg("x", "Screen X in pixels (origin bottom-left)", Required = true)] float x,
            [CliArg("y", "Screen Y in pixels (origin bottom-left)", Required = true)] float y,
            [CliArg("action", "move | down | up | click (down+up). Default: click")] string action = "click",
            [CliArg("button", "left | right | middle. Default: left")] string button = "left")
        {
            return InjectPlayModePointer(x, y, action, button, CanonicalCommand);
        }

        /// <summary>
        /// Deprecated alias of <see cref="SimulatePlayModePointer"/>. Stock package simulate_pointer
        /// injects Editor input and does not drag CardUI; this project handler forwards to Play Mode.
        /// </summary>
        [Obsolete("Use simulate_playmode_pointer. Stock simulate_pointer injects Editor input and does not drag CardUI in Play Mode.")]
        [CliCommand(DeprecatedCommand,
            "DEPRECATED: forwards to simulate_playmode_pointer. Do not use the stock package simulate_pointer for Play Mode UI (Editor input, press dropped on move).",
            MainThreadRequired = true,
            Tags = new[] { "runtime/input" })]
        public static object SimulatePointerDeprecated(
            [CliArg("x", "Screen X in pixels (origin bottom-left)", Required = true)] float x,
            [CliArg("y", "Screen Y in pixels (origin bottom-left)", Required = true)] float y,
            [CliArg("action", "move | down | up | click (down+up). Default: click")] string action = "click",
            [CliArg("button", "left | right | middle. Default: left")] string button = "left")
        {
            Debug.LogWarning(
                "[Deckbuilder.Pipeline] simulate_pointer is deprecated. " +
                "Use simulate_playmode_pointer for Play Mode EventSystem / CardUI. Forwarding.");
            return InjectPlayModePointer(x, y, action, button, DeprecatedCommand);
        }

        private static object InjectPlayModePointer(float x, float y, string action, string button, string commandName)
        {
            if (!EditorApplication.isPlaying)
            {
                return Fail(commandName, "Play Mode is not running. Call editor_play first.");
            }

            ApplyPlayModeInputRouting();

            var mouse = Mouse.current;
            if (mouse == null)
            {
                return Fail(commandName, "No mouse/pointer device is present.");
            }

            var act = Normalize(action);
            ButtonControl btn;
            switch (Normalize(button))
            {
                case "left":
                    btn = mouse.leftButton;
                    break;
                case "right":
                    btn = mouse.rightButton;
                    break;
                case "middle":
                    btn = mouse.middleButton;
                    break;
                default:
                    return Fail(commandName, $"Unknown button '{button}'. Use left | right | middle.");
            }

            var position = new Vector2(x, y);
            switch (act)
            {
                case "move":
                    QueuePointer(mouse, position, btn, Held(btn));
                    break;
                case "down":
                    SetHeld(btn, true);
                    QueuePointer(mouse, position, btn, true);
                    break;
                case "up":
                    SetHeld(btn, false);
                    QueuePointer(mouse, position, btn, false);
                    break;
                case "click":
                    SetHeld(btn, true);
                    QueuePointer(mouse, position, btn, true);
                    InputSystem.Update();
                    PumpPlayModeUi();
                    SetHeld(btn, false);
                    QueuePointer(mouse, position, btn, false);
                    break;
                default:
                    return Fail(commandName, $"Unknown action '{action}'. Use move | down | up | click.");
            }

            InputSystem.Update();
            PumpPlayModeUi();

            var deprecated = commandName == DeprecatedCommand;
            return new
            {
                success = true,
                command = commandName,
                deprecated,
                useInstead = deprecated ? CanonicalCommand : null,
                detail = $"pos=({x},{y}) action={act} button={Normalize(button)} " +
                         $"updateType={InputState.currentUpdateType} " +
                         $"mousePos={mouse.position.ReadValue()} " +
                         $"left={mouse.leftButton.isPressed}"
            };
        }

        private static void ApplyPlayModeInputRouting()
        {
            Application.runInBackground = true;
            var settings = InputSystem.settings;
            if (settings == null)
            {
                return;
            }

            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        private static void PumpPlayModeUi()
        {
            var es = EventSystem.current;
            if (es == null || !es.isActiveAndEnabled)
            {
                return;
            }

            es.SendMessage("OnApplicationFocus", true, SendMessageOptions.DontRequireReceiver);
            var module = es.currentInputModule;
            if (module != null && module.isActiveAndEnabled)
            {
                module.Process();
            }
        }

        private static void QueuePointer(Mouse mouse, Vector2 position, ButtonControl button, bool pressed)
        {
            using (StateEvent.From(mouse, out var eventPtr))
            {
                var previous = mouse.position.ReadValue();
                mouse.position.WriteValueIntoEvent(position, eventPtr);
                mouse.delta.WriteValueIntoEvent(position - previous, eventPtr);
                if (button != null)
                {
                    button.WriteValueIntoEvent(pressed ? 1f : 0f, eventPtr);
                }

                InputSystem.QueueEvent(eventPtr);
            }
        }

        private static bool Held(ButtonControl button)
        {
            if (button == null) return s_LeftHeld;
            if (button.parent is Mouse mouse)
            {
                if (button == mouse.rightButton) return s_RightHeld;
                if (button == mouse.middleButton) return s_MiddleHeld;
            }
            return s_LeftHeld;
        }

        private static void SetHeld(ButtonControl button, bool held)
        {
            if (button != null && button.parent is Mouse mouse)
            {
                if (button == mouse.rightButton) { s_RightHeld = held; return; }
                if (button == mouse.middleButton) { s_MiddleHeld = held; return; }
            }
            s_LeftHeld = held;
        }

        private static object Fail(string commandName, string error) =>
            new { success = false, command = commandName, error };

        private static string Normalize(string s) => (s ?? string.Empty).Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Attribute discovery allows duplicate command names; ResolveCommand uses FirstOrDefault.
    /// RegisterCommand cannot replace an attribute-declared command. Drop the stock package
    /// simulate_pointer from the registry cache so this project's deprecated forwarder wins.
    /// </summary>
    [InitializeOnLoad]
    static class PromoteProjectSimulatePointer
    {
        private static int s_Ticks;

        static PromoteProjectSimulatePointer()
        {
            HookUpdate();
            EditorApplication.playModeStateChanged += _ => HookUpdate();
        }

        static void HookUpdate()
        {
            s_Ticks = 0;
            EditorApplication.update -= Promote;
            EditorApplication.update += Promote;
        }

        static void Promote()
        {
            s_Ticks++;
            if (s_Ticks >= 180)
            {
                EditorApplication.update -= Promote;
            }

            try
            {
                var discovered = CommandRegistry.DiscoverCommands();
                var project = 0;
                var stock = 0;
                foreach (var cmd in discovered)
                {
                    if (cmd == null || cmd.Name != PlayModePointerCommands.DeprecatedCommand)
                    {
                        continue;
                    }

                    if (string.Equals(cmd.Package, PlayModePointerCommands.ProjectPackage, StringComparison.Ordinal))
                    {
                        project++;
                    }
                    else
                    {
                        stock++;
                    }
                }

                if (project > 0 && stock == 0)
                {
                    return;
                }

                var type = typeof(CommandRegistry);
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
                PromoteField(type.GetField("m_CachedCommands", flags));
                PromoteField(type.GetField("m_CachedAllCommands", flags));
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                    "[Deckbuilder.Pipeline] Could not prefer project simulate_pointer over the package command: " +
                    ex.Message);
            }
        }

        static void PromoteField(FieldInfo field)
        {
            if (field == null)
            {
                return;
            }

            if (field.GetValue(null) is not IEnumerable<CommandInfo> source)
            {
                return;
            }

            CommandInfo project = null;
            foreach (var cmd in source)
            {
                if (cmd != null &&
                    cmd.Name == PlayModePointerCommands.DeprecatedCommand &&
                    string.Equals(cmd.Package, PlayModePointerCommands.ProjectPackage, StringComparison.Ordinal))
                {
                    project = cmd;
                    break;
                }
            }

            if (project == null)
            {
                return;
            }

            var rebuilt = new List<CommandInfo>();
            var inserted = false;
            foreach (var cmd in source)
            {
                if (cmd != null && cmd.Name == PlayModePointerCommands.DeprecatedCommand)
                {
                    if (!inserted)
                    {
                        rebuilt.Add(project);
                        inserted = true;
                    }

                    continue;
                }

                rebuilt.Add(cmd);
            }

            if (!inserted)
            {
                rebuilt.Add(project);
            }

            field.SetValue(null, rebuilt);
        }
    }
}
