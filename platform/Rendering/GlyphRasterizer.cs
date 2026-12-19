// Растеризация букв на CPU: контуры из FontParser (цепочки квадратичных кривых Безье в единицах em)
// превращаются в 8-битную маску покрытия. Заменяет шейдер TextShader.shader.
// Правило заливки - ненулевой порядок обхода (как в оригинальном шейдере), горизонтальное покрытие считается точно,
// по вертикали - SS подвыборок на пиксель.
using System;
using System.Collections.Generic;
using Seb.Vis.Text.FontLoading;
using UnityEngine;

namespace DLS.Platform.Rendering
{
	internal static class GlyphRasterizer
	{
		const int SS = 4; // вертикальных подвыборок на пиксель
		const int Pad = 2; // прозрачная рамка вокруг буквы (для билинейной фильтрации)

		struct Edge
		{
			public float x0, y0, x1, y1;
		}

		static readonly List<Edge> edges = new();
		static readonly Comparison<(float x, int dir)> byX = (p, q) => p.x.CompareTo(q.x);

		// Возвращает RGBA-пиксели (белые, альфа = покрытие), строки сверху вниз.
		// Размер буквы масштабируется так, что 1 em = ppem пикселей. Буква центрируется в текстуре.
		public static byte[] Rasterize(Glyph glyph, int ppem, out int width, out int height)
		{
			float sizeX = glyph.Size.x * ppem;
			float sizeY = glyph.Size.y * ppem;
			width = (int)MathF.Ceiling(sizeX) + Pad * 2;
			height = (int)MathF.Ceiling(sizeY) + Pad * 2;
			float offX = (width - sizeX) * 0.5f;
			float offY = (height - sizeY) * 0.5f;

			// -- Рёбра (кривые разбиваются на отрезки), координаты в пикселях текстуры, y вверх --
			edges.Clear();
			foreach (Vector2[] contour in glyph.Contours)
			{
				for (int i = 0; i + 2 < contour.Length; i += 2)
				{
					Vector2 p0 = ToPx(contour[i], glyph, ppem, offX, offY);
					Vector2 p1 = ToPx(contour[i + 1], glyph, ppem, offX, offY);
					Vector2 p2 = ToPx(contour[i + 2], glyph, ppem, offX, offY);

					float approxLen = (p1 - p0).magnitude + (p2 - p1).magnitude;
					int steps = Math.Clamp((int)(approxLen / 3f) + 2, 2, 24);
					Vector2 prev = p0;
					for (int s = 1; s <= steps; s++)
					{
						float t = s / (float)steps;
						float u = 1f - t;
						Vector2 cur = p0 * (u * u) + p1 * (2f * u * t) + p2 * (t * t);
						edges.Add(new Edge { x0 = prev.x, y0 = prev.y, x1 = cur.x, y1 = cur.y });
						prev = cur;
					}
				}
			}

			// -- Пересечения рёбер с центрами подстрок --
			int subRows = height * SS;
			List<(float x, int dir)>[] rows = new List<(float, int)>[subRows];

			foreach (Edge e in edges)
			{
				if (e.y0 == e.y1) continue;

				int dir = e.y1 > e.y0 ? 1 : -1;
				float xa, ya, xb, yb;
				if (e.y0 < e.y1)
				{
					xa = e.x0; ya = e.y0; xb = e.x1; yb = e.y1;
				}
				else
				{
					xa = e.x1; ya = e.y1; xb = e.x0; yb = e.y0;
				}

				// подстроки k, центр которых (k + 0.5) / SS лежит в [ya, yb)
				int kStart = Math.Max(0, (int)MathF.Ceiling(ya * SS - 0.5f));
				int kEnd = Math.Min(subRows - 1, (int)MathF.Ceiling(yb * SS - 0.5f) - 1);
				for (int k = kStart; k <= kEnd; k++)
				{
					float ys = (k + 0.5f) / SS;
					float x = xa + (ys - ya) / (yb - ya) * (xb - xa);
					(rows[k] ??= new List<(float, int)>()).Add((x, dir));
				}
			}

			// -- Покрытие --
			byte[] rgba = new byte[width * height * 4];
			float[] rowCoverage = new float[width];

			for (int pixelRow = 0; pixelRow < height; pixelRow++)
			{
				Array.Clear(rowCoverage, 0, width);

				for (int sub = 0; sub < SS; sub++)
				{
					List<(float x, int dir)> crossings = rows[pixelRow * SS + sub];
					if (crossings == null || crossings.Count == 0) continue;
					crossings.Sort(byX);

					int winding = 0;
					float spanStart = 0;
					foreach ((float x, int dir) c in crossings)
					{
						int prevWinding = winding;
						winding += c.dir;
						if (prevWinding == 0 && winding != 0) spanStart = c.x;
						else if (prevWinding != 0 && winding == 0) AddSpan(rowCoverage, spanStart, c.x, width);
					}
				}

				int imageRow = height - 1 - pixelRow; // в текстуре строка 0 - верхняя
				for (int x = 0; x < width; x++)
				{
					int idx = (imageRow * width + x) * 4;
					rgba[idx + 0] = 255;
					rgba[idx + 1] = 255;
					rgba[idx + 2] = 255;
					rgba[idx + 3] = (byte)(Mathf.Clamp01(rowCoverage[x]) * 255f + 0.5f);
				}
			}

			return rgba;
		}

		static Vector2 ToPx(Vector2 p, Glyph glyph, int ppem, float offX, float offY)
		{
			return new Vector2((p.x - glyph.BottomLeft.x) * ppem + offX, (p.y - glyph.BottomLeft.y) * ppem + offY);
		}

		static void AddSpan(float[] rowCoverage, float xa, float xb, int width)
		{
			if (xb <= xa) return;
			xa = Math.Clamp(xa, 0, width);
			xb = Math.Clamp(xb, 0, width);
			int first = (int)MathF.Floor(xa);
			int last = Math.Min(width - 1, (int)MathF.Floor(xb));
			for (int ix = first; ix <= last; ix++)
			{
				float overlap = MathF.Min(xb, ix + 1) - MathF.Max(xa, ix);
				if (overlap > 0) rowCoverage[ix] += overlap / SS;
			}
		}
	}
}
