using UnityEngine;

// 이동/상호작용/대화가 같은 입력 경로를 사용한다. 두 입력 시스템의 키 입력을 모두 지원.
public static class GameplayInput
{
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
            bool pressed = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            pressed = keyboard != null && keyboard.zKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.Z);
#endif
            return pressed;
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
            bool pressed = InteractPressed;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            pressed |= keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
                                            keyboard.numpadEnterKey.wasPressedThisFrame ||
                                            keyboard.spaceKey.wasPressedThisFrame);
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                       Input.GetKeyDown(KeyCode.Space);
#endif
            return pressed;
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

    public static bool CancelPressed
    {
        get
        {
            bool pressed = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            pressed = keyboard != null && keyboard.xKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.X);
#endif
            return pressed;
        }
    }

    public static bool FastDialogueHeld
    {
        get
        {
            bool held = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            held = keyboard != null && keyboard.xKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            held |= Input.GetKey(KeyCode.X);
#endif
            return held;
        }
    }

    public static bool NotebookPressed
    {
        get
        {
            bool pressed = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            pressed = keyboard != null && keyboard.cKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.C);
#endif
            return pressed;
        }
    }
    public static bool HistoryPressed
    {
        get
        {
            bool pressed = false;
#if ENABLE_INPUT_SYSTEM
            pressed = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.vKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.V);
#endif
            return pressed;
        }
    }

    public static bool HistoryClosePressed
    {
        get
        {
            bool pressed = false;
#if ENABLE_INPUT_SYSTEM
            pressed = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.Escape);
#endif
            return pressed;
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