using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SlimeRancher
{
    internal enum PlayerCommand
    {
        Forward, Back, Left, Right, Jump, Sprint, Interact, Primary, Secondary,
        WorkMode, Expand, Codex, Beacon, Slot1, Slot2, Slot3, Slot4, Slot5, Party
    }

    internal sealed class GameplayBindings
    {
        const string PrefPrefix = "Controls.";
        const int MouseLeft = -1, MouseRight = -2, MouseMiddle = -3, MouseBack = -4, MouseForward = -5;

        readonly struct Binding
        {
            internal readonly string Label;
            internal readonly int Default, Alternate;

            internal Binding(string label, Key key, Key alternate = Key.None) : this(label, (int)key, (int)alternate) { }
            internal Binding(string label, int key, int alternate = 0) =>
                (Label, Default, Alternate) = (label, key, alternate);
        }

        static readonly Binding[] Defaults =
        {
            new("앞으로 이동", Key.W, Key.UpArrow),
            new("뒤로 이동", Key.S, Key.DownArrow),
            new("왼쪽 이동", Key.A, Key.LeftArrow),
            new("오른쪽 이동", Key.D, Key.RightArrow),
            new("점프", Key.Space),
            new("달리기 · 보조 조작", Key.LeftShift, Key.RightShift),
            new("상호작용", Key.E),
            new("발사 · 작업 지시", MouseLeft),
            new("흡입 · 작업 취소", MouseRight),
            new("작업 모드", Key.G),
            new("부지 확장", Key.B),
            new("슬라임 도감", Key.J),
            new("작은 등대", Key.Q),
            new("슬롯 1", Key.Digit1, Key.Numpad1),
            new("슬롯 2", Key.Digit2, Key.Numpad2),
            new("슬롯 3", Key.Digit3, Key.Numpad3),
            new("슬롯 4", Key.Digit4, Key.Numpad4),
            new("슬롯 5", Key.Digit5, Key.Numpad5),
            new("파티 준비 현황", Key.P)
        };

        readonly int[] keys = new int[Defaults.Length];
        readonly InputAction interactAction = InputSystem.actions?.FindAction("Player/Interact");

        internal GameplayBindings()
        {
            for (int i = 0; i < keys.Length; i++)
            {
                var command = (PlayerCommand)i;
                int key = PlayerPrefs.GetInt(PrefPrefix + command, Defaults[i].Default);
                keys[i] = IsAssignable(key) ? key : Defaults[i].Default;
            }
            // An older custom binding may already own P.
            int party = (int)PlayerCommand.Party;
            if (System.Array.IndexOf(keys, keys[party], 0, party) >= 0)
                for (var key = Key.A; key <= Key.Z; key++)
                    if (System.Array.IndexOf(keys, (int)key) < 0) { keys[party] = (int)key; break; }
        }

        internal static int Count => Defaults.Length;
        internal static bool EscapePressed => Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Input.GetKeyDown(KeyCode.Escape);
        internal static string Label(PlayerCommand command) => Defaults[(int)command].Label;
        internal string Display(PlayerCommand command) => DisplayKey(keys[(int)command]);
        internal string DisplayAll(PlayerCommand command)
        {
            int alternate = Alternate(command);
            return alternate == 0 ? Display(command) : $"{Display(command)} / {DisplayKey(alternate)}";
        }

        int Alternate(PlayerCommand command)
        {
            var binding = Defaults[(int)command];
            return keys[(int)command] == binding.Default ? binding.Alternate : 0;
        }

        static ButtonControl Control(int key) => key switch
        {
            MouseLeft => Mouse.current?.leftButton,
            MouseRight => Mouse.current?.rightButton,
            MouseMiddle => Mouse.current?.middleButton,
            MouseBack => Mouse.current?.backButton,
            MouseForward => Mouse.current?.forwardButton,
            > 0 => Keyboard.current?[(Key)key],
            _ => null
        };

        internal bool Held(PlayerCommand command) => Control(keys[(int)command])?.isPressed == true ||
            Control(Alternate(command))?.isPressed == true;

        internal bool Pressed(PlayerCommand command) => Control(keys[(int)command])?.wasPressedThisFrame == true ||
            Control(Alternate(command))?.wasPressedThisFrame == true ||
            (command == PlayerCommand.Interact && interactAction?.activeControl?.device is Gamepad &&
                interactAction.WasPressedThisFrame());

        internal Vector2 MoveDirection()
        {
            int horizontal = (Held(PlayerCommand.Right) ? 1 : 0) - (Held(PlayerCommand.Left) ? 1 : 0);
            int vertical = (Held(PlayerCommand.Forward) ? 1 : 0) - (Held(PlayerCommand.Back) ? 1 : 0);
            Vector2 stick = Gamepad.current?.leftStick.ReadUnprocessedValue() ??
                Joystick.current?.stick.ReadUnprocessedValue() ?? Vector2.zero;
            return new Vector2(horizontal != 0 || Mathf.Abs(stick.x) < .19f ? horizontal : stick.x,
                vertical != 0 || Mathf.Abs(stick.y) < .19f ? vertical : stick.y);
        }

        static string DisplayKey(int key) => key switch
        {
            MouseLeft => "좌클릭",
            MouseRight => "우클릭",
            MouseMiddle => "마우스 가운데",
            MouseBack => "마우스 뒤로",
            MouseForward => "마우스 앞으로",
            (int)Key.Space => "Space",
            (int)Key.LeftShift => "Shift",
            (int)Key.RightShift => "오른쪽 Shift",
            _ => Control(key)?.displayName ?? ((Key)key).ToString()
        };

        static bool IsAssignable(int key) => (key is >= MouseForward and <= MouseLeft ||
            key > 0 && System.Enum.IsDefined(typeof(Key), key)) && key != (int)Key.Escape && key != (int)Key.F8;

        internal static int ReadPressedKey()
        {
            if (Keyboard.current != null)
                foreach (var key in Keyboard.current.allKeys)
                    if (key.wasPressedThisFrame) return (int)key.keyCode;
            for (int key = MouseLeft; key >= MouseForward; key--)
                if (Control(key)?.wasPressedThisFrame == true) return key;
            return 0;
        }

        internal bool TrySet(PlayerCommand command, int key, out string error)
        {
            if (!IsAssignable(key))
            {
                error = "이 키는 지정할 수 없습니다.";
                return false;
            }
            for (int i = 0; i < keys.Length; i++)
            {
                var other = (PlayerCommand)i;
                if (other == command || (keys[i] != key && Defaults[i].Alternate != key)) continue;
                error = $"'{Label(other)}'에 지정된 키입니다. 다른 키를 누르세요.";
                return false;
            }
            keys[(int)command] = key;
            PlayerPrefs.SetInt(PrefPrefix + command, key);
            PlayerPrefs.Save();
            error = "";
            return true;
        }

        internal void Reset()
        {
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = Defaults[i].Default;
                PlayerPrefs.DeleteKey(PrefPrefix + (PlayerCommand)i);
            }
            PlayerPrefs.Save();
        }
    }
}
