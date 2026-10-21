using UnityEngine;
using UnityEngine.InputSystem;

// 이동/상호작용/대화가 같은 입력 경로를 사용한다. 두 입력 시스템의 키 입력을 모두 지원.
public static class GameplayInput
{
    /// <summary>조작 설정 화면에서 변경할 수 있는 공통 입력 동작입니다.</summary>
    public enum ConfigurableAction { Confirm, FastDialogue, MenuBack }

    // 슬롯 순서는 조작 설정 화면의 왼쪽부터 오른쪽까지 순서와 같습니다.
    private static readonly Key?[][] Bindings =
    {
        new Key?[] { Key.Z, Key.Space, Key.Enter },
        new Key?[] { Key.X, Key.LeftShift, null },
        new Key?[] { Key.Escape, null, null }
    };

    public static Key? GetBinding(ConfigurableAction action, int slot)
    {
        Key?[] slots = Bindings[(int)action];
        return slot < 0 || slot >= slots.Length ? null : slots[slot];
    }

    /// <summary>같은 키가 이미 다른 슬롯에 있으면 현재 슬롯을 비우고 false를 반환합니다.</summary>
    public static bool SetBinding(ConfigurableAction action, int slot, Key? key)
    {
        Key?[] slots = Bindings[(int)action];
        if (slot < 0 || slot >= slots.Length) return false;

        if (key.HasValue && IsBoundElsewhere(action, slot, key.Value))
        {
            slots[slot] = null;
            return false;
        }

        slots[slot] = key;
        return true;
    }

    public static string GetBindingLabel(ConfigurableAction action, int slot)
    {
        Key? key = GetBinding(action, slot);
        if (!key.HasValue) return "없음";
        return key.Value switch
        {
            Key.LeftShift or Key.RightShift => "Shift",
            Key.Escape => "Esc",
            _ => key.Value.ToString()
        };
    }

    /// <summary>다음 프레임에 눌린 키를 찾아 조작 설정의 키 캡처에 전달합니다.</summary>
    public static bool TryGetPressedKey(out Key key)
    {
        key = Key.None;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;

        foreach (var control in keyboard.allKeys)
        {
            if (!control.wasPressedThisFrame || control.keyCode == Key.None) continue;
            key = control.keyCode;
            return true;
        }
        return false;
    }

    public static bool AnyMouseButtonPressedThisFrame => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    public static bool ConfirmPressed => WasPressed(ConfigurableAction.Confirm);
    public static bool ConfirmHeld => IsHeld(ConfigurableAction.Confirm);
    public static bool MenuPressed => WasPressed(ConfigurableAction.MenuBack);

    private static bool IsBoundElsewhere(ConfigurableAction action, int slot, Key key)
    {
        for (int actionIndex = 0; actionIndex < Bindings.Length; actionIndex++)
        {
            for (int slotIndex = 0; slotIndex < Bindings[actionIndex].Length; slotIndex++)
            {
                if (actionIndex == (int)action && slotIndex == slot) continue;
                if (Bindings[actionIndex][slotIndex] == key) return true;
            }
        }
        return false;
    }

    private static bool WasPressed(ConfigurableAction action)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;
        foreach (Key? key in Bindings[(int)action])
            if (key.HasValue && keyboard[key.Value].wasPressedThisFrame) return true;
        return false;
    }

    private static bool IsHeld(ConfigurableAction action)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;
        foreach (Key? key in Bindings[(int)action])
            if (key.HasValue && keyboard[key.Value].isPressed) return true;
        return false;
    }

    // 방향키는 한 번 누를 때 한 항목 이동. 숫자키는 1~9번 즉시 선택.
    public static int ChoiceNavigation
    {
        get
        {
            int direction = 0;
#if ENABLE_INPUT_SYSTEM
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null)
            {
                if (k.upArrowKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) direction--;
                if (k.downArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) direction++;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow)) direction = -1;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow)) direction = 1;
#endif
            return direction;
        }
    }
    public static int ChoiceNumberPressed
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null)
                for (int i = 0; i < 9; i++)
                    if (k[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + i)].wasPressedThisFrame ||
                        k[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Numpad1 + i)].wasPressedThisFrame) return i;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < 9; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)) ||
                    Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1 + i))) return i;
#endif
            return -1;
        }
    }

    public static bool InteractPressed
    {
        get
        {
            return ConfirmPressed;
        }
    }

    /// <summary>
    /// 대화 시작과 진행에 사용하는 확인 입력입니다.
    /// 기존 Z 상호작용을 유지하면서 Enter와 Space도 같은 동작으로 처리합니다.
    /// </summary>
    public static bool DialoguePressed
    {
        get
        {
            return ConfirmPressed;
        }
    }

    public static bool RunHeld
    {
        get
        {
            bool held = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            held = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            held |= Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
            return held;
        }
    }

    public static bool FastDialogueHeld
    {
        get
        {
            return IsHeld(ConfigurableAction.FastDialogue);
        }
    }

    public static bool CameraPeekHeld
    {
        get
        {
            bool held = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            held = keyboard != null && keyboard.vKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            held |= Input.GetKey(KeyCode.V);
#endif
            return held;
        }
    }

    public static bool ClickPressed
    {
        get
        {
            bool pressed = false;
#if ENABLE_INPUT_SYSTEM
            var mouse = UnityEngine.InputSystem.Mouse.current;
            pressed = mouse != null && mouse.leftButton.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetMouseButtonDown(0);
#endif
            return pressed;
        }
    }

    public static Vector2 PointerPosition
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Mouse.current != null)
                return UnityEngine.InputSystem.Mouse.current.position.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return Vector2.zero;
#endif
        }
    }
}
