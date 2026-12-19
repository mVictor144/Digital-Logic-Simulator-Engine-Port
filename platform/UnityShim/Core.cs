// Замена части UnityEngine (Time, Screen, Application, Debug, Camera, ...), реализованная поверх Raylib.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Raylib_cs;

namespace UnityEngine
{
	// ---------- Атрибуты Unity (ничего не делают) ----------

	[AttributeUsage(AttributeTargets.All)]
	public class HeaderAttribute : Attribute
	{
		public HeaderAttribute(string header) { }
	}

	[AttributeUsage(AttributeTargets.All)]
	public class SpaceAttribute : Attribute
	{
		public SpaceAttribute() { }
		public SpaceAttribute(float height) { }
	}

	[AttributeUsage(AttributeTargets.Field)]
	public class RangeAttribute : Attribute
	{
		public RangeAttribute(float min, float max) { }
	}

	[AttributeUsage(AttributeTargets.Field)]
	public class SerializeFieldAttribute : Attribute { }

	public enum RuntimeInitializeLoadType
	{
		AfterSceneLoad = 0,
		BeforeSceneLoad = 1,
		AfterAssembliesLoaded = 2,
		BeforeSplashScreen = 3,
		SubsystemRegistration = 4
	}

	[AttributeUsage(AttributeTargets.Method)]
	public class RuntimeInitializeOnLoadMethodAttribute : Attribute
	{
		public RuntimeInitializeOnLoadMethodAttribute() { }
		public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) { }
	}

	// ---------- Время ----------

	public static class Time
	{
		static double lastTime;

		public static float deltaTime { get; private set; } = 1f / 60f;
		public static float unscaledDeltaTime => deltaTime;
		public static float time { get; private set; }
		public static int frameCount { get; private set; }

		// Вызывается один раз в начале каждого кадра (из главного цикла)
		internal static void BeginFrame()
		{
			double now = Raylib.GetTime();
			deltaTime = frameCount == 0 ? 1f / 60f : (float)(now - lastTime);
			lastTime = now;
			time = (float)now;
			frameCount++;
		}
	}

	// ---------- Экран / окно ----------

	public enum FullScreenMode
	{
		ExclusiveFullScreen = 0,
		FullScreenWindow = 1,
		MaximizedWindow = 2,
		Windowed = 3,
		// PORT: добавлено в порте - обычное окно заданного размера, но без рамки и заголовка
		WindowedNoBorder = 4
	}

	public static class Screen
	{
		static FullScreenMode currentMode = FullScreenMode.Windowed;

		public static int width => Raylib.GetScreenWidth();
		public static int height => Raylib.GetScreenHeight();
		public static FullScreenMode fullScreenMode => currentMode;

		public static void SetResolution(int w, int h, FullScreenMode mode)
		{
			// 1) Выйти из текущего режима, если он меняется
			if (currentMode != mode)
			{
				switch (currentMode)
				{
					case FullScreenMode.ExclusiveFullScreen:
						if (Raylib.IsWindowFullscreen()) Raylib.ToggleFullscreen();
						break;
					case FullScreenMode.FullScreenWindow:
						Raylib.ToggleBorderlessWindowed();
						break;
					case FullScreenMode.MaximizedWindow:
						Raylib.RestoreWindow();
						break;
					case FullScreenMode.WindowedNoBorder:
						Raylib.ClearWindowState(ConfigFlags.UndecoratedWindow);
						break;
				}
			}

			// 2) Войти в новый режим
			switch (mode)
			{
				case FullScreenMode.Windowed:
					Raylib.SetWindowSize(w, h);
					CenterWindow();
					break;
				case FullScreenMode.WindowedNoBorder:
					Raylib.SetWindowState(ConfigFlags.UndecoratedWindow);
					Raylib.SetWindowSize(w, h);
					CenterWindow();
					break;
				case FullScreenMode.ExclusiveFullScreen:
					if (currentMode != mode) Raylib.ToggleFullscreen();
					break;
				case FullScreenMode.FullScreenWindow:
					if (currentMode != mode) Raylib.ToggleBorderlessWindowed();
					break;
				case FullScreenMode.MaximizedWindow:
					if (currentMode != mode) Raylib.MaximizeWindow();
					break;
			}

			currentMode = mode;
		}

		// Окно по центру текущего монитора (чтобы при смене размера не уезжало за край экрана)
		static void CenterWindow()
		{
			int monitor = Raylib.GetCurrentMonitor();
			System.Numerics.Vector2 monitorPos = Raylib.GetMonitorPosition(monitor);
			int x = (int)monitorPos.X + (Raylib.GetMonitorWidth(monitor) - Raylib.GetScreenWidth()) / 2;
			int y = (int)monitorPos.Y + (Raylib.GetMonitorHeight(monitor) - Raylib.GetScreenHeight()) / 2;
			Raylib.SetWindowPosition(Math.Max(x, (int)monitorPos.X), Math.Max(y, (int)monitorPos.Y));
		}
	}

	public class Display
	{
		public static Display main { get; } = new();

		public int systemWidth => Raylib.GetMonitorWidth(Raylib.GetCurrentMonitor());
		public int systemHeight => Raylib.GetMonitorHeight(Raylib.GetCurrentMonitor());
	}

	public static class QualitySettings
	{
		static int vSync = 1;

		public static int vSyncCount
		{
			get => vSync;
			set
			{
				vSync = value;
				if (value > 0) Raylib.SetWindowState(ConfigFlags.VSyncHint);
				else Raylib.ClearWindowState(ConfigFlags.VSyncHint);
			}
		}
	}

	// ---------- Приложение ----------

	public static class Application
	{
		const string CompanyName = "SebastianLague";
		const string ProductName = "Digital-Logic-Sim";

		internal static bool quitRequested;

		public static bool isPlaying => true;
		public static bool isEditor => false;

		// Тот же путь, что у оригинальной Unity-сборки на Windows (…\AppData\LocalLow\SebastianLague\Digital-Logic-Sim),
		// поэтому сохранения совместимы между оригиналом и этим портом.
		public static string persistentDataPath
		{
			get
			{
				string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
				return Path.Combine(home, "AppData", "LocalLow", CompanyName, ProductName);
			}
		}

		// Папка, у которой есть родитель (используется только в логике "editor" в SavePaths)
		public static string dataPath => Path.Combine(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), "DLS_Data");

		public static void Quit() => quitRequested = true;

		public static void OpenURL(string url)
		{
			try
			{
				Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
			}
			catch (Exception e)
			{
				Debug.LogError("Failed to open URL: " + e.Message);
			}
		}
	}

	public static class Debug
	{
		// Консоли у программы нет (WinExe), поэтому всё пишется в файл log.txt рядом с сохранениями
		static readonly object logLock = new();
		static string logPathCache;

		public static string LogPath => logPathCache ??= Path.Combine(Application.persistentDataPath, "log.txt");

		public static void Log(object message) => Write("", message);
		public static void LogWarning(object message) => Write("[warning] ", message);
		public static void LogError(object message) => Write("[error] ", message);

		public static void Assert(bool condition, string message = null)
		{
			if (!condition) Write("[assert] ", message ?? "Assertion failed");
		}

		// Очистить лог при запуске
		internal static void ResetLog()
		{
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
				File.WriteAllText(LogPath, string.Empty);
			}
			catch (Exception)
			{
				// логирование не должно ронять программу
			}
		}

		static void Write(string level, object message)
		{
			string line = $"{DateTime.Now:HH:mm:ss} {level}{message}";
			Console.WriteLine(line);
			lock (logLock)
			{
				try
				{
					Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
					File.AppendAllText(LogPath, line + Environment.NewLine);
				}
				catch (Exception)
				{
					// логирование не должно ронять программу
				}
			}
		}
	}

	public static class GUIUtility
	{
		// Буфер обмена через native-функции самого Raylib (не зависит от версии обёртки Raylib-cs)
		[DllImport("raylib", EntryPoint = "GetClipboardText")]
		static extern IntPtr RaylibGetClipboardText();

		[DllImport("raylib", EntryPoint = "SetClipboardText")]
		static extern void RaylibSetClipboardText(IntPtr utf8Text);

		public static string systemCopyBuffer
		{
			get
			{
				try
				{
					IntPtr p = RaylibGetClipboardText();
					return p == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUTF8(p) ?? string.Empty;
				}
				catch (Exception)
				{
					return string.Empty;
				}
			}
			set
			{
				IntPtr p = IntPtr.Zero;
				try
				{
					p = Marshal.StringToCoTaskMemUTF8(value ?? string.Empty);
					RaylibSetClipboardText(p);
				}
				catch (Exception)
				{
					// буфер обмена недоступен - игнорируем
				}
				finally
				{
					if (p != IntPtr.Zero) Marshal.FreeCoTaskMem(p);
				}
			}
		}
	}

	// ---------- Объекты / камера ----------

	public class Object
	{
		public static T FindAnyObjectByType<T>() where T : Object
		{
			if (typeof(T) == typeof(Camera)) return (T)(object)Camera.main;
			return null;
		}

		public static void Destroy(Object obj) { }
		public static void DestroyImmediate(Object obj) { }
	}

	public class Transform : Object
	{
		public Vector3 position;
		public Vector3 localPosition
		{
			get => position;
			set => position = value;
		}
	}

	// Ортографическая 2D-камера. Преобразования такие же, как у Unity (экран: начало внизу слева, y вверх).
	public class Camera : Object
	{
		public static Camera main { get; } = new();

		public Transform transform { get; } = new() { position = new Vector3(0, 0, -10) };
		public float orthographicSize = 5f;
		public Color backgroundColor = new(0.1f, 0.1f, 0.1f, 1f);

		public int pixelWidth => Screen.width;
		public int pixelHeight => Screen.height;
		public float aspect => pixelHeight > 0 ? (float)pixelWidth / pixelHeight : 1f;

		public Vector3 ScreenToWorldPoint(Vector3 screenPos)
		{
			float halfH = orthographicSize;
			float halfW = orthographicSize * aspect;
			float nx = pixelWidth > 0 ? screenPos.x / pixelWidth * 2f - 1f : 0f;
			float ny = pixelHeight > 0 ? screenPos.y / pixelHeight * 2f - 1f : 0f;
			return new Vector3(transform.position.x + nx * halfW, transform.position.y + ny * halfH, transform.position.z);
		}

		public Vector3 WorldToScreenPoint(Vector3 worldPos)
		{
			float halfH = orthographicSize;
			float halfW = orthographicSize * aspect;
			float nx = (worldPos.x - transform.position.x) / halfW;
			float ny = (worldPos.y - transform.position.y) / halfH;
			return new Vector3((nx + 1f) * 0.5f * pixelWidth, (ny + 1f) * 0.5f * pixelHeight, 0f);
		}
	}
}

namespace UnityEngine.Rendering
{
	// Пустая заглушка: в оригинале команды рисования шли через CommandBuffer.
	// В порте фигуры рисуются сразу (см. platform/Rendering), но сигнатуры Drawer<T> остались прежними.
	public class CommandBuffer
	{
		public string name;
		public void Clear() { }
	}
}
