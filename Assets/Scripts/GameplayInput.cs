using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

// 이동/상호작용/대화가 같은 입력 경로를 사용한다. 두 입력 시스템의 키 입력을 모두 지원.
public static class GameplayInput
{
    /// <summary>조작 설정 화면에서 변경할 수 있는 공통 입력 동작입니다.</summary>
    public enum ConfigurableAction { Confirm, FastDialogue, MenuBack, History }

    // 슬롯 순서는 조작 설정 화면의 왼쪽부터 오른쪽까지 순서와 같습니다.
    private static readonly Key?[][] Bindings =
    {
        new Key?[] { Key.Z, Key.Space, Key.Enter },
        new Key?[] { Key.X, Key.LeftShift, null },
        new Key?[] { Key.Escape, null, null },
        new Key?[] { Key.V, null, null }
    };
    private static int bindingChangedFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterUiBindings()
    {
        RestoreSavedBindings();
        bindingChangedFrame = -1;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyUiBindings();

    private static void RestoreSavedBindings()
    {
        Key?[][] defaults =
        {
            new Key?[] { Key.Z, Key.Space, Key.Enter },
            new Key?[] { Key.X, Key.LeftShift, null },
            new Key?[] { Key.Escape, null, null },
            new Key?[] { Key.V, null, null }
        };
        var used = new System.Collections.Generic.HashSet<Key>();
        for (int action = 0; action < Bindings.Length; action++)
            for (int slot = 0; slot < Bindings[action].Length; slot++)
            {
                int fallback = defaults[action][slot].HasValue ? (int)defaults[action][slot].Value : 0;
                int saved = GameSettings.GetBinding(action, slot, fallback);
                Key? key = saved != 0 && System.Enum.IsDefined(typeof(Key), saved) ? (Key)saved : null;
                // 잘못된 키 코드나 중복 키는 설정을 손상시키지 않고 '없음'으로 읽습니다.
                Bindings[action][slot] = key.HasValue && used.Add(key.Value) ? key : null;
            }
    }

    private static void ApplyUiBindings()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        foreach (var module in Object.FindObjectsByType<InputSystemUIInputModule>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            ApplyUiAction(module.submit?.action, ConfigurableAction.Confirm, keyboard);
            ApplyUiAction(module.cancel?.action, ConfigurableAction.MenuBack, keyboard);
        }
    }

    private static void ApplyUiAction(InputAction uiAction, ConfigurableAction action, Keyboard keyboard)
    {
        if (uiAction == null) return;
        const string slotName = "Configured keyboard slot";
        for (int i = 0; i < uiAction.bindings.Count; i++)
        {
            var binding = uiAction.bindings[i];
            if (binding.name == slotName) continue;
            if (binding.path == "*/{Submit}" || binding.path == "*/{Cancel}")
                uiAction.ApplyBindingOverride(i, "<Gamepad>" + binding.path.Substring(1));
            else if (binding.path.StartsWith("<Keyboard>/", System.StringComparison.OrdinalIgnoreCase))
                uiAction.ApplyBindingOverride(i, "");
        }

        int slot = 0;
        for (int i = 0; i < uiAction.bindings.Count; i++)
        {
            if (uiAction.bindings[i].name != slotName) continue;
            Key? key = GetBinding(action, slot++);
            uiAction.ApplyBindingOverride(i, key.HasValue ? "<Keyboard>/" + keyboard[key.Value].name : "");
        }
        for (; slot < Bindings[(int)action].Length; slot++)
        {
            Key? key = GetBinding(action, slot);
            uiAction.AddBinding(new InputBinding
            {
                name = slotName,
                path = key.HasValue ? "<Keyboard>/" + keyboard[key.Value].name : "",
                groups = "Keyboard&Mouse"
            });
        }
    }

    /// <summary>지정한 동작의 키 슬롯을 읽습니다. 잘못된 슬롯은 비어 있는 키로 처리합니다.</summary>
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

        bool duplicate = key.HasValue && IsBoundElsewhere(action, slot, key.Value);
        slots[slot] = duplicate ? null : key;
        GameSettings.SaveBinding((int)action, slot, slots[slot].HasValue ? (int)slots[slot].Value : 0);
        // 방금 지정한 키를 같은 프레임에 게임 조작으로 다시 처리하지 않습니다.
        bindingChangedFrame = Time.frameCount;
        ApplyUiBindings();
        return !duplicate;
    }

    /// <summary>설정 메뉴 버튼에 표시할 사람이 읽기 쉬운 키 이름을 반환합니다.</summary>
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

    public static bool GrantAllToolsPressed
    {
        get
        {
            bool pressed = false;
#if ENABLE_INPUT_SYSTEM
            pressed = Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.P);
#endif
            return pressed;
        }
    }
    public static Vector2 MovementAxes => new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

    public static bool ConfirmPressed => WasPressed(ConfigurableAction.Confirm);
    public static bool ConfirmHeld => IsHeld(ConfigurableAction.Confirm);
    public static bool MenuPressed => WasPressed(ConfigurableAction.MenuBack);

    /// <summary>같은 동작의 다른 슬롯을 포함해, 어떤 동작에도 이미 쓰는 키인지 검사합니다.</summary>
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

    /// <summary>여러 키를 하나의 동작으로 묶기 위해 슬롯 중 하나라도 이번 프레임에 눌렸는지 확인합니다.</summary>
    private static bool WasPressed(ConfigurableAction action)
    {
        if (Time.frameCount == bindingChangedFrame) return false;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;
        foreach (Key? key in Bindings[(int)action])
            if (key.HasValue && keyboard[key.Value].wasPressedThisFrame) return true;
        return false;
    }

    /// <summary>빠른 대사처럼 누르고 있는 동안 계속 적용되는 동작용 입력 검사입니다.</summary>
    private static bool IsHeld(ConfigurableAction action)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;
        foreach (Key? key in Bindings[(int)action])
            if (key.HasValue && keyboard[key.Value].isPressed) return true;
        return false;
    }

    // 방향키는 한 번 누를 때 한 항목 이동. 숫자키는 1~9번 즉시 선택.
    public static bool ChoiceNavigationHeld
    {
        get
        {
            bool held = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null)
                held = keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed ||
                    keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            held |= Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) ||
                Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow);
#endif
            return held;
        }
    }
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

    /// <summary>월드 상호작용은 메뉴의 확인 키와 같은 사용자 설정을 공유합니다.</summary>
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

    /// <summary>달리기는 현재 조작 설정과 분리된 Shift 고정 동작입니다.</summary>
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

    public static bool CancelPressed => MenuPressed || WasPressed(ConfigurableAction.FastDialogue);

    /// <summary>대화 가속 키를 누르고 있는지 반환합니다. 자동 가속 여부는 DialogueSystem이 별도로 합칩니다.</summary>
    public static bool FastDialogueHeld
    {
        get
        {
            return IsHeld(ConfigurableAction.FastDialogue);
        }
    }

    public static bool NotebookPressed
    {
        get
        {
            bool useB = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/MainGameScene.unity";
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            // 두 입력 시스템이 활성화돼 있어도 메모장 키는 한쪽에서만 읽습니다.
            // 같은 키가 서로 다른 프레임에 감지되어 열자마자 닫히는 것을 방지합니다.
            return keyboard != null && (useB ? keyboard.bKey.wasPressedThisFrame : keyboard.cKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(useB ? KeyCode.B : KeyCode.C);
#else
            return false;
#endif
        }
    }
    public static bool HistoryPressed => WasPressed(ConfigurableAction.History);

    public static bool HistoryClosePressed => MenuPressed;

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

    public static bool ClickHeld
    {
        get
        {
            bool held = false;
#if ENABLE_INPUT_SYSTEM
            held = Mouse.current != null && Mouse.current.leftButton.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            held |= Input.GetMouseButton(0);
#endif
            return held;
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
