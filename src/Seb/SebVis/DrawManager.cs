using System;
using System.Collections.Generic;
using System.IO;
using DLS.Platform.Rendering;
using Seb.Types;
using Seb.Vis.Internal;
using Seb.Vis.Text.FontLoading;
using UnityEngine;
using UnityEngine.Rendering;

namespace Seb.Vis
{
	// (Partial) Draw class: contains the management code
	// PORT: вместо CommandBuffer + шейдеров слои теперь рисуются Raylib-ом при вызове Draw.RenderFrame()
	// (один раз в конце кадра, из главного цикла).
	public static partial class Draw
	{
		// Drawing helpers
		static Drawer<ShapeData> shapeDrawer;
		static Drawer<TextDrawData> textDrawer;

		static FontData[] defaultFontsData;

		// Заглушка: Drawer<T>.DrawNextLayer всё ещё принимает CommandBuffer (сигнатуры оригинала сохранены)
		static readonly CommandBuffer cmd = new() { name = "Vis Draw Commands" };

		static bool isInitSinceCleanup;

		static readonly Scope<MaskScope> maskScopes = new();
		static Vector2 activeMaskMin;
		static Vector2 activeMaskMax;

		static readonly Stack<LayerInfo> layers = new();

		// Рисует все слои, накопленные за кадр. Вызывать между BeginDrawing/EndDrawing.
		public static void RenderFrame()
		{
			if (!isInitSinceCleanup) return;

			for (int i = 0; i < layers.Count; i++)
			{
				shapeDrawer.DrawNextLayer(cmd);
				textDrawer.DrawNextLayer(cmd);
			}

			layers.Clear();
		}

		// Вызвать один раз при старте (после создания окна: нужен для текстур букв)
		public static void InitializeBackend()
		{
			Init();
		}

		static void Cleanup()
		{
			isInitSinceCleanup = false;
			ReleaseDrawer(shapeDrawer);
			ReleaseDrawer(textDrawer);
			shapeDrawer = null;
			textDrawer = null;
			layers.Clear();

			static void ReleaseDrawer<T>(Drawer<T> drawer) where T : struct
			{
				if (drawer != null)
				{
					drawer.Release();
				}
			}
		}

		static void Init()
		{
			bool failed = false;
			Cleanup();

			try
			{
				LoadDefaultFonts();
			}
			catch (Exception e)
			{
				Debug.LogError("Failed to load fonts: " + e);
				defaultFontsData = null;
				failed = true;
			}

			if (!failed)
			{
				shapeDrawer = new ShapeRenderer();
				textDrawer = new TextDrawManager();

				// Set active mask to 'infinite' bounds. Note: dividing by 2 so that translating layer doesn't cause immediate over/underflow
				activeMaskMin = Vector2.one * float.MinValue / 2;
				activeMaskMax = Vector2.one * float.MaxValue / 2;

				isInitSinceCleanup = true;
			}

			static void LoadDefaultFonts()
			{
				if (defaultFontsData == null || defaultFontsData.Length != FontMap.map.Length)
				{
					defaultFontsData = new FontData[FontMap.map.Length];
					HashSet<FontType> fontCoverageTest = new((FontType[])Enum.GetValues(typeof(FontType)));

					for (int i = 0; i < FontMap.map.Length; i++)
					{
						(FontType font, string path) = FontMap.map[i];

						// PORT: шрифты лежат в assets/fonts/<ИмяФайла>.ttf (в оригинале - Resources/Fonts/<Папка>/<ИмяФайла>.bytes)
						string fileName = Path.GetFileName(path) + ".ttf";
						string fullPath = Path.Combine(AppContext.BaseDirectory, "assets", "fonts", fileName);
						byte[] raw = File.ReadAllBytes(fullPath);
						defaultFontsData[(int)font] = FontParser.Parse(raw);
						fontCoverageTest.Remove(font);
					}

					if (fontCoverageTest.Count != 0)
					{
						foreach (FontType f in fontCoverageTest)
						{
							Debug.LogError("Font not found in map: " + f);
						}
					}
				}
			}
		}

		public readonly struct LayerInfo
		{
			public readonly Vector2 offset;
			public readonly float scale;
			public readonly bool useScreenSpace;

			public LayerInfo(Vector2 offset, float scale, bool useScreenSpace)
			{
				this.offset = offset;
				this.scale = scale;
				this.useScreenSpace = useScreenSpace;
			}
		}


		public class MaskScope : IDisposable
		{
			public Vector2 boundsMax;
			public Vector2 boundsMin;

			public void Dispose()
			{
				maskScopes.ExitScope();
				if (maskScopes.TryGetCurrentScope(out MaskScope parent))
				{
					activeMaskMin = parent.boundsMin;
					activeMaskMax = parent.boundsMax;
				}
				else
				{
					activeMaskMin = Vector2.one * float.MinValue;
					activeMaskMax = Vector2.one * float.MaxValue;
				}
			}

			public void Init(Vector2 min, Vector2 max)
			{
				boundsMin = activeMaskMin = min;
				boundsMax = activeMaskMax = max;
			}
		}
	}
}
