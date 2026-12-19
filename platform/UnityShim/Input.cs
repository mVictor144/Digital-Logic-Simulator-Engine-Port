// Замена UnityEngine.Input / KeyCode поверх Raylib.
// Значения KeyCode совпадают с Unity (важно: код делает KeyCode.Mouse0 + (int)button).
using System;
using System.Collections.Generic;
using System.Text;
using Raylib_cs;

namespace UnityEngine
{
	public enum KeyCode
	{
		None = 0,
		Backspace = 8,
		Tab = 9,
		Clear = 12,
		Return = 13,
		Pause = 19,
		Escape = 27,
		Space = 32,
		Exclaim = 33,
		DoubleQuote = 34,
		Hash = 35,
		Dollar = 36,
		Percent = 37,
		Ampersand = 38,
		Quote = 39,
		LeftParen = 40,
		RightParen = 41,
		Asterisk = 42,
		Plus = 43,
		Comma = 44,
		Minus = 45,
		Period = 46,
		Slash = 47,
		Alpha0 = 48,
		Alpha1 = 49,
		Alpha2 = 50,
		Alpha3 = 51,
		Alpha4 = 52,
		Alpha5 = 53,
		Alpha6 = 54,
		Alpha7 = 55,
		Alpha8 = 56,
		Alpha9 = 57,
		Colon = 58,
		Semicolon = 59,
		Less = 60,
		Equals = 61,
		Greater = 62,
		Question = 63,
		At = 64,
		LeftBracket = 91,
		Backslash = 92,
		RightBracket = 93,
		Caret = 94,
		Underscore = 95,
		BackQuote = 96,
		A = 97,
		B = 98,
		C = 99,
		D = 100,
		E = 101,
		F = 102,
		G = 103,
		H = 104,
		I = 105,
		J = 106,
		K = 107,
		L = 108,
		M = 109,
		N = 110,
		O = 111,
		P = 112,
		Q = 113,
		R = 114,
		S = 115,
		T = 116,
		U = 117,
		V = 118,
		W = 119,
		X = 120,
		Y = 121,
		Z = 122,
		Delete = 127,
		Keypad0 = 256,
		Keypad1 = 257,
		Keypad2 = 258,
		Keypad3 = 259,
		Keypad4 = 260,
		Keypad5 = 261,
		Keypad6 = 262,
		Keypad7 = 263,
		Keypad8 = 264,
		Keypad9 = 265,
		KeypadPeriod = 266,
		KeypadDivide = 267,
		KeypadMultiply = 268,
		KeypadMinus = 269,
		KeypadPlus = 270,
		KeypadEnter = 271,
		KeypadEquals = 272,
		UpArrow = 273,
		DownArrow = 274,
		RightArrow = 275,
		LeftArrow = 276,
		Insert = 277,
		Home = 278,
		End = 279,
		PageUp = 280,
		PageDown = 281,
		F1 = 282,
		F2 = 283,
		F3 = 284,
		F4 = 285,
		F5 = 286,
		F6 = 287,
		F7 = 288,
		F8 = 289,
		F9 = 290,
		F10 = 291,
		F11 = 292,
		F12 = 293,
		Numlock = 300,
		CapsLock = 301,
		ScrollLock = 302,
		RightShift = 303,
		LeftShift = 304,
		RightControl = 305,
		LeftControl = 306,
		RightAlt = 307,
		LeftAlt = 308,
		Mouse0 = 323,
		Mouse1 = 324,
		Mouse2 = 325,
		Mouse3 = 326,
		Mouse4 = 327,
		Mouse5 = 328,
		Mouse6 = 329
	}

	public static class Input
	{
		static readonly Dictionary<KeyCode, KeyboardKey> keyMap = BuildKeyMap();
		static readonly StringBuilder typedThisFrame = new();
		static bool anyKeyPressedThisFrame;
		static string inputStringCache = string.Empty;

		// Вызывается один раз в начале кадра (из главного цикла) - собирает набранные символы
		internal static void BeginFrame()
		{
			typedThisFrame.Clear();
			int codepoint;
			while ((codepoint = Raylib.GetCharPressed()) != 0)
			{
				if (codepoint >= 0x20 && codepoint != 0x7F) typedThisFrame.Append(char.ConvertFromUtf32(codepoint));
			}

			inputStringCache = typedThisFrame.ToString();

			// Очередь нажатых клавиш (читаем целиком, чтобы она не копилась)
			anyKeyPressedThisFrame = false;
			while (Raylib.GetKeyPressed() != 0) anyKeyPressedThisFrame = true;
		}

		// Позиция мыши в пикселях, начало координат внизу слева (как в Unity)
		public static Vector3 mousePosition
		{
			get
			{
				System.Numerics.Vector2 p = Raylib.GetMousePosition();
				return new Vector3(p.X, Raylib.GetScreenHeight() - p.Y, 0f);
			}
		}

		public static Vector2 mouseScrollDelta
		{
			get
			{
				System.Numerics.Vector2 w = Raylib.GetMouseWheelMoveV();
				return new Vector2(w.X, w.Y);
			}
		}

		public static string inputString => inputStringCache;

		public static bool anyKeyDown => anyKeyPressedThisFrame || AnyMouseButton(0);
		public static bool anyKey => AnyKeyHeld();

		public static bool GetKey(KeyCode key)
		{
			if (TryGetMouseButton(key, out MouseButton mb)) return Raylib.IsMouseButtonDown(mb);
			return keyMap.TryGetValue(key, out KeyboardKey k) && Raylib.IsKeyDown(k);
		}

		public static bool GetKeyDown(KeyCode key)
		{
			if (TryGetMouseButton(key, out MouseButton mb)) return Raylib.IsMouseButtonPressed(mb);
			return keyMap.TryGetValue(key, out KeyboardKey k) && Raylib.IsKeyPressed(k);
		}

		public static bool GetKeyUp(KeyCode key)
		{
			if (TryGetMouseButton(key, out MouseButton mb)) return Raylib.IsMouseButtonReleased(mb);
			return keyMap.TryGetValue(key, out KeyboardKey k) && Raylib.IsKeyReleased(k);
		}

		public static bool GetMouseButton(int button) => Raylib.IsMouseButtonDown(ToMouseButton(button));
		public static bool GetMouseButtonDown(int button) => Raylib.IsMouseButtonPressed(ToMouseButton(button));
		public static bool GetMouseButtonUp(int button) => Raylib.IsMouseButtonReleased(ToMouseButton(button));

		static MouseButton ToMouseButton(int unityButton) => unityButton switch
		{
			0 => MouseButton.Left,
			1 => MouseButton.Right,
			2 => MouseButton.Middle,
			3 => MouseButton.Side,
			4 => MouseButton.Extra,
			_ => MouseButton.Left
		};

		static bool TryGetMouseButton(KeyCode key, out MouseButton button)
		{
			if (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse4)
			{
				button = ToMouseButton((int)key - (int)KeyCode.Mouse0);
				return true;
			}

			button = MouseButton.Left;
			return false;
		}

		static bool AnyMouseButton(int mode)
		{
			for (int i = 0; i <= 4; i++)
			{
				MouseButton b = ToMouseButton(i);
				if (mode == 0 ? Raylib.IsMouseButtonPressed(b) : Raylib.IsMouseButtonDown(b)) return true;
			}

			return false;
		}

		static bool AnyKeyHeld()
		{
			if (AnyMouseButton(1)) return true;
			foreach (KeyboardKey k in keyMap.Values)
			{
				if (Raylib.IsKeyDown(k)) return true;
			}

			return false;
		}

		static Dictionary<KeyCode, KeyboardKey> BuildKeyMap()
		{
			Dictionary<KeyCode, KeyboardKey> m = new()
			{
				{ KeyCode.Backspace, KeyboardKey.Backspace },
				{ KeyCode.Tab, KeyboardKey.Tab },
				{ KeyCode.Return, KeyboardKey.Enter },
				{ KeyCode.Pause, KeyboardKey.Pause },
				{ KeyCode.Escape, KeyboardKey.Escape },
				{ KeyCode.Space, KeyboardKey.Space },
				{ KeyCode.Quote, KeyboardKey.Apostrophe },
				{ KeyCode.Comma, KeyboardKey.Comma },
				{ KeyCode.Minus, KeyboardKey.Minus },
				{ KeyCode.Period, KeyboardKey.Period },
				{ KeyCode.Slash, KeyboardKey.Slash },
				{ KeyCode.Semicolon, KeyboardKey.Semicolon },
				{ KeyCode.Equals, KeyboardKey.Equal },
				{ KeyCode.LeftBracket, KeyboardKey.LeftBracket },
				{ KeyCode.Backslash, KeyboardKey.Backslash },
				{ KeyCode.RightBracket, KeyboardKey.RightBracket },
				{ KeyCode.BackQuote, KeyboardKey.Grave },
				{ KeyCode.Delete, KeyboardKey.Delete },
				{ KeyCode.Insert, KeyboardKey.Insert },
				{ KeyCode.Home, KeyboardKey.Home },
				{ KeyCode.End, KeyboardKey.End },
				{ KeyCode.PageUp, KeyboardKey.PageUp },
				{ KeyCode.PageDown, KeyboardKey.PageDown },
				{ KeyCode.UpArrow, KeyboardKey.Up },
				{ KeyCode.DownArrow, KeyboardKey.Down },
				{ KeyCode.LeftArrow, KeyboardKey.Left },
				{ KeyCode.RightArrow, KeyboardKey.Right },
				{ KeyCode.KeypadPeriod, KeyboardKey.KpDecimal },
				{ KeyCode.KeypadDivide, KeyboardKey.KpDivide },
				{ KeyCode.KeypadMultiply, KeyboardKey.KpMultiply },
				{ KeyCode.KeypadMinus, KeyboardKey.KpSubtract },
				{ KeyCode.KeypadPlus, KeyboardKey.KpAdd },
				{ KeyCode.KeypadEnter, KeyboardKey.KpEnter },
				{ KeyCode.KeypadEquals, KeyboardKey.KpEqual },
				{ KeyCode.Numlock, KeyboardKey.NumLock },
				{ KeyCode.CapsLock, KeyboardKey.CapsLock },
				{ KeyCode.ScrollLock, KeyboardKey.ScrollLock },
				{ KeyCode.LeftShift, KeyboardKey.LeftShift },
				{ KeyCode.RightShift, KeyboardKey.RightShift },
				{ KeyCode.LeftControl, KeyboardKey.LeftControl },
				{ KeyCode.RightControl, KeyboardKey.RightControl },
				{ KeyCode.LeftAlt, KeyboardKey.LeftAlt },
				{ KeyCode.RightAlt, KeyboardKey.RightAlt }
			};

			// Буквы A..Z
			for (int i = 0; i < 26; i++) m[KeyCode.A + i] = KeyboardKey.A + i;

			// Цифры верхнего ряда
			KeyboardKey[] digits =
			{
				KeyboardKey.Zero, KeyboardKey.One, KeyboardKey.Two, KeyboardKey.Three, KeyboardKey.Four,
				KeyboardKey.Five, KeyboardKey.Six, KeyboardKey.Seven, KeyboardKey.Eight, KeyboardKey.Nine
			};
			for (int i = 0; i < 10; i++) m[KeyCode.Alpha0 + i] = digits[i];

			// Цифровая клавиатура
			KeyboardKey[] kp =
			{
				KeyboardKey.Kp0, KeyboardKey.Kp1, KeyboardKey.Kp2, KeyboardKey.Kp3, KeyboardKey.Kp4,
				KeyboardKey.Kp5, KeyboardKey.Kp6, KeyboardKey.Kp7, KeyboardKey.Kp8, KeyboardKey.Kp9
			};
			for (int i = 0; i < 10; i++) m[KeyCode.Keypad0 + i] = kp[i];

			// F1..F12
			KeyboardKey[] fk =
			{
				KeyboardKey.F1, KeyboardKey.F2, KeyboardKey.F3, KeyboardKey.F4, KeyboardKey.F5, KeyboardKey.F6,
				KeyboardKey.F7, KeyboardKey.F8, KeyboardKey.F9, KeyboardKey.F10, KeyboardKey.F11, KeyboardKey.F12
			};
			for (int i = 0; i < 12; i++) m[KeyCode.F1 + i] = fk[i];

			return m;
		}
	}
}
