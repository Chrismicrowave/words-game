// Assets/-Scripts/Core/InputHandler.cs
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.EventSystems;

public class InputHandler : SingletonBehaviour<InputHandler>
{
    public event Action<KeyCode, bool> OnKeyAction; // key, isPressed
    public event Action OnBackspacePressed;
    public event Action OnEnterPressed;

    private Func<bool> debugKeyDownConsumer;

    private Keyboard keyboard;
    private bool _gameplayBlocked;
    private bool _hubGameplayBlocked;
    private readonly GameplayBlockerRegistry gameplayBlockers = new GameplayBlockerRegistry();
    private readonly object legacyGameplayBlockOwner = new object();

    public bool IsHubGameplayBlocked => _hubGameplayBlocked;
    public bool IsGameplayBlocked => _gameplayBlocked;
    public bool CanRunGameplayActions => !_gameplayBlocked && !_hubGameplayBlocked;
    public bool HasSoleOwnedModalConfirmation => !_hubGameplayBlocked && gameplayBlockers.HasSoleConfirmationOwner;

    // Map New Input System Key enum to legacy KeyCode for WordEngine compatibility
    private readonly Dictionary<Key, KeyCode> keyToKeyCode = new Dictionary<Key, KeyCode>();

    protected override void Awake()
    {
        base.Awake();
        BuildKeyMap();
    }

    // Keep the bool overload for existing callers while making modal-owned gates independent.
    public void SetGameplayBlocked(bool blocked) => SetGameplayBlocked(legacyGameplayBlockOwner, blocked);

    public void SetGameplayBlocked(object owner, bool blocked)
    {
        SetGameplayBlocked(owner, blocked, false);
    }

    public void SetGameplayBlocked(object owner, bool blocked, bool allowsOwnedConfirmation)
    {
        gameplayBlockers.SetBlocked(owner, blocked, allowsOwnedConfirmation);
        _gameplayBlocked = gameplayBlockers.IsBlocked;
    }

    public bool CanRunOwnedModalConfirmation(object owner)
    {
        return !_hubGameplayBlocked && gameplayBlockers.CanRunOwnedConfirmation(owner);
    }

    public void SetHubGameplayBlocked(bool blocked) => _hubGameplayBlocked = blocked;

    public void RegisterDebugKeyDownConsumer(Func<bool> consumer) => debugKeyDownConsumer = consumer;

    public void UnregisterDebugKeyDownConsumer(Func<bool> consumer)
    {
        if (debugKeyDownConsumer == consumer)
            debugKeyDownConsumer = null;
    }

    void BuildKeyMap()
    {
        // Letters
        keyToKeyCode[Key.A] = KeyCode.A; keyToKeyCode[Key.B] = KeyCode.B;
        keyToKeyCode[Key.C] = KeyCode.C; keyToKeyCode[Key.D] = KeyCode.D;
        keyToKeyCode[Key.E] = KeyCode.E; keyToKeyCode[Key.F] = KeyCode.F;
        keyToKeyCode[Key.G] = KeyCode.G; keyToKeyCode[Key.H] = KeyCode.H;
        keyToKeyCode[Key.I] = KeyCode.I; keyToKeyCode[Key.J] = KeyCode.J;
        keyToKeyCode[Key.K] = KeyCode.K; keyToKeyCode[Key.L] = KeyCode.L;
        keyToKeyCode[Key.M] = KeyCode.M; keyToKeyCode[Key.N] = KeyCode.N;
        keyToKeyCode[Key.O] = KeyCode.O; keyToKeyCode[Key.P] = KeyCode.P;
        keyToKeyCode[Key.Q] = KeyCode.Q; keyToKeyCode[Key.R] = KeyCode.R;
        keyToKeyCode[Key.S] = KeyCode.S; keyToKeyCode[Key.T] = KeyCode.T;
        keyToKeyCode[Key.U] = KeyCode.U; keyToKeyCode[Key.V] = KeyCode.V;
        keyToKeyCode[Key.W] = KeyCode.W; keyToKeyCode[Key.X] = KeyCode.X;
        keyToKeyCode[Key.Y] = KeyCode.Y; keyToKeyCode[Key.Z] = KeyCode.Z;

        // Digits
        keyToKeyCode[Key.Digit0] = KeyCode.Alpha0;
        keyToKeyCode[Key.Digit1] = KeyCode.Alpha1;
        keyToKeyCode[Key.Digit2] = KeyCode.Alpha2;
        keyToKeyCode[Key.Digit3] = KeyCode.Alpha3;
        keyToKeyCode[Key.Digit4] = KeyCode.Alpha4;
        keyToKeyCode[Key.Digit5] = KeyCode.Alpha5;
        keyToKeyCode[Key.Digit6] = KeyCode.Alpha6;
        keyToKeyCode[Key.Digit7] = KeyCode.Alpha7;
        keyToKeyCode[Key.Digit8] = KeyCode.Alpha8;
        keyToKeyCode[Key.Digit9] = KeyCode.Alpha9;
    }

    private bool IsUIFocused()
    {
        var selected = EventSystem.current?.currentSelectedGameObject;
        if (selected == null) return false;
        // Check for both TMP and legacy input fields
        return selected.GetComponentInParent<TMPro.TMP_InputField>() != null
            || selected.GetComponentInParent<UnityEngine.UI.InputField>() != null;
    }

    private static bool AnyKeyPressedThisFrame(Keyboard source)
    {
        foreach (KeyControl key in source.allKeys)
            if (key.wasPressedThisFrame)
                return true;
        return false;
    }

    private bool TryConsumeDebugKeyDown(bool anyKeyPressedThisFrame)
    {
        if (!anyKeyPressedThisFrame || _gameplayBlocked || _hubGameplayBlocked || IsUIFocused()
            || debugKeyDownConsumer == null)
            return false;

        return debugKeyDownConsumer();
    }

    void Update()
    {
        keyboard = Keyboard.current;
        if (keyboard == null || IsUIFocused()) return;

        if (TryConsumeDebugKeyDown(AnyKeyPressedThisFrame(keyboard)))
        {
            return;
        }

        // Check backspace
        if (!_hubGameplayBlocked && keyboard.backspaceKey.wasPressedThisFrame)
        {
            if (CanRunGameplayActions)
            {
                // Clear UI selection so EventSystem doesn't also fire Submit on a button
                if (EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(null);
                OnBackspacePressed?.Invoke();
            }
            return;
        }

        // Check enter
        if (!_hubGameplayBlocked && keyboard.enterKey.wasPressedThisFrame)
        {
            // Preserve UI Submit while a regular modal owns input, but keep the
            // completion panel's own Enter action exclusive when it owns the gate.
            if ((CanRunGameplayActions || HasSoleOwnedModalConfirmation)
                && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            OnEnterPressed?.Invoke();
            return;
        }

        // Check all mapped keys for press and release
        if (CanRunGameplayActions)
        {
            // Check presses first — alphabetical order meant C-release hid G-press
            // when both happened the same frame (C < G in dictionary).
            foreach (var kvp in keyToKeyCode)
            {
                if (keyboard[kvp.Key].wasPressedThisFrame)
                {
                    OnKeyAction?.Invoke(kvp.Value, true);
                    return;
                }
            }
            // Then check releases
            foreach (var kvp in keyToKeyCode)
            {
                if (keyboard[kvp.Key].wasReleasedThisFrame)
                {
                    OnKeyAction?.Invoke(kvp.Value, false);
                    return;
                }
            }
        }
    }
}
