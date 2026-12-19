// Точка входа. Заменяет UnityMain (MonoBehaviour): создаёт окно, инициализирует игру и крутит главный цикл.
using System;
using DLS.Game;
using DLS.Graphics;
using DLS.Platform.Audio;
using DLS.Platform.Rendering;
using DLS.Simulation;
using Raylib_cs;
using Seb.Vis;
using UnityEngine;

namespace DLS.Platform
{
	public static class Program
	{
		const string WindowTitle = "Digital Logic Sim";

		[System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
		static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

		static void ShowErrorBox(string text)
		{
			try
			{
				MessageBoxW(IntPtr.Zero, text, WindowTitle, 0x10); // MB_ICONERROR
			}
			catch (Exception)
			{
				// не Windows или user32 недоступна - достаточно записи в лог
			}
		}

		public static int Run()
		{
			Debug.ResetLog();

			// -- Окно --
			// MSAA даёт сглаживание краёв фигур (вместо сглаживания в шейдере оригинала)
			Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint | ConfigFlags.ResizableWindow | ConfigFlags.VSyncHint);
			Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
			Raylib.InitWindow(1280, 720, WindowTitle);
			Raylib.SetWindowMinSize(640, 360);
			Raylib.SetExitKey(KeyboardKey.Null); // Esc не должен закрывать программу - он нужен интерфейсу

			string iconPath = System.IO.Path.Combine(AppContext.BaseDirectory, "assets", "Icon.png");
			if (System.IO.File.Exists(iconPath))
			{
				Image icon = Raylib.LoadImage(iconPath);
				Raylib.SetWindowIcon(icon);
				Raylib.UnloadImage(icon);
			}

			AudioHost audioHost = null;

			try
			{
				// -- Инициализация (как UnityMain.Awake) --
				Draw.InitializeBackend();
				ResetStatics();

				AudioState audioState = new();
				audioHost = new AudioHost(audioState);
				audioHost.Start();

				DLS.Game.Main.Init(audioState);
				DLS.Game.Main.LoadMainMenu();

				// -- Главный цикл (как UnityMain.Update) --
				while (!Raylib.WindowShouldClose() && !Application.quitRequested)
				{
					Time.BeginFrame();
					Input.BeginFrame();

					Raylib.BeginDrawing();
					Raylib.ClearBackground(ToRaylib(UnityEngine.Camera.main.backgroundColor));

					DLS.Game.Main.Update(); // собирает команды рисования (Draw.*)
					Draw.RenderFrame(); // рисует собранное

					Raylib.EndDrawing();
					GlyphCache.EndFrame();
				}
			}
			catch (Exception e)
			{
				// Консоли нет (WinExe) - пишем в лог и показываем окно с ошибкой
				Debug.LogError("Fatal error: " + e);
				ShowErrorBox("Программа завершилась с ошибкой:\n\n" + e.Message + "\n\nПодробности: " + Debug.LogPath);
				return 1;
			}
			finally
			{
				// как UnityMain.OnDestroy
				if (Project.ActiveProject != null) Project.ActiveProject.NotifyExit();
				audioHost?.Stop();
				GlyphCache.ReleaseAll();
				Raylib.CloseWindow();
			}

			return 0;
		}

		// Сброс статических данных (как UnityMain.ResetStatics)
		static void ResetStatics()
		{
			Simulator.Reset();
			UIDrawer.Reset();
			InteractionState.Reset();
			CameraController.Reset();
			WorldDrawer.Reset();
		}

		static Raylib_cs.Color ToRaylib(UnityEngine.Color c) => RenderSpace.ToRaylib(c);
	}
}

// Глобальная точка входа
internal static class EntryPoint
{
	private static int Main() => DLS.Platform.Program.Run();
}
