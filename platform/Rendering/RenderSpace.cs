// Общая математика отрисовки: перевод координат слоя/мира в пиксели Raylib (начало слева-сверху, y вниз)
// и управление обрезкой по маске (scissor).
using System;
using Raylib = Raylib_cs.Raylib;
using RColor = Raylib_cs.Color;
using NVec = System.Numerics.Vector2;
using Seb.Vis;
using UnityEngine;

namespace DLS.Platform.Rendering
{
	internal static class RenderSpace
	{
		// Сколько пикселей занимает одна мировая единица при текущем зуме камеры
		public static float PxPerWorldUnit => Screen.height / (2f * Camera.main.orthographicSize);

		// Точка из мирового пространства (или экранного, если screenSpace=true; там начало слева-снизу, как в Unity)
		// в пиксели Raylib.
		public static NVec ToPx(Vector2 p, bool screenSpace)
		{
			float sh = Screen.height;
			if (screenSpace) return new NVec(p.x, sh - p.y);

			Camera cam = Camera.main;
			float ppu = sh / (2f * cam.orthographicSize);
			float x = (p.x - cam.transform.position.x) * ppu + Screen.width * 0.5f;
			float y = (p.y - cam.transform.position.y) * ppu + sh * 0.5f;
			return new NVec(x, sh - y);
		}

		public static RColor ToRaylib(Color c)
		{
			byte r = (byte)(Mathf.Clamp01(c.r) * 255f + 0.5f);
			byte g = (byte)(Mathf.Clamp01(c.g) * 255f + 0.5f);
			byte b = (byte)(Mathf.Clamp01(c.b) * 255f + 0.5f);
			byte a = (byte)(Mathf.Clamp01(c.a) * 255f + 0.5f);
			return new RColor(r, g, b, a);
		}

		// Маска "бесконечная"? (Draw.cs инициализирует её значениями около +-float.MaxValue/2)
		public static bool IsInfiniteMask(Vector2 min) => min.x < -1e20f;
	}

	// Преобразование слоя: локальные координаты -> (offset + local * scale) -> пиксели
	internal readonly struct LayerTransform
	{
		readonly Vector2 offset;
		readonly float scale;
		public readonly bool ScreenSpace;
		public readonly float PxPerLocal; // пикселей на одну локальную единицу слоя

		public LayerTransform(Draw.LayerInfo layer)
		{
			offset = layer.offset;
			scale = layer.scale;
			ScreenSpace = layer.useScreenSpace;
			PxPerLocal = scale * (ScreenSpace ? 1f : RenderSpace.PxPerWorldUnit);
		}

		public NVec Pt(Vector2 local) => RenderSpace.ToPx(local * scale + offset, ScreenSpace);
	}

	// Состояние обрезки (scissor). Raylib принимает прямоугольник в пикселях (начало слева-сверху).
	internal struct ScissorState
	{
		bool hasLast;
		bool lastHasMask;
		int lastX, lastY, lastW, lastH;
		bool on;

		// Маска пустая: всё, что рисуется сейчас, нужно пропустить
		public bool Empty { get; private set; }

		public void Set(bool hasMask, NVec a, NVec b)
		{
			int x = 0, y = 0, w = 0, h = 0;
			if (hasMask)
			{
				float minX = MathF.Min(a.X, b.X), maxX = MathF.Max(a.X, b.X);
				float minY = MathF.Min(a.Y, b.Y), maxY = MathF.Max(a.Y, b.Y);
				int x0 = Math.Clamp((int)MathF.Floor(minX), 0, Screen.width);
				int y0 = Math.Clamp((int)MathF.Floor(minY), 0, Screen.height);
				int x1 = Math.Clamp((int)MathF.Ceiling(maxX), 0, Screen.width);
				int y1 = Math.Clamp((int)MathF.Ceiling(maxY), 0, Screen.height);
				x = x0;
				y = y0;
				w = x1 - x0;
				h = y1 - y0;
			}

			if (hasLast && lastHasMask == hasMask && lastX == x && lastY == y && lastW == w && lastH == h) return;

			End();
			hasLast = true;
			lastHasMask = hasMask;
			lastX = x;
			lastY = y;
			lastW = w;
			lastH = h;

			if (!hasMask)
			{
				Empty = false;
				return;
			}

			if (w <= 0 || h <= 0)
			{
				Empty = true;
				return;
			}

			Empty = false;
			Raylib.BeginScissorMode(x, y, w, h);
			on = true;
		}

		public void End()
		{
			if (on)
			{
				Raylib.EndScissorMode();
				on = false;
			}
		}
	}
}
