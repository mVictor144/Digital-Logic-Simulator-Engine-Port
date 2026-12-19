// Отрисовка фигур библиотеки SebVis (линия, круг, прямоугольник, треугольник, ромб, палитры цвета)
// средствами Raylib. Заменяет шейдер Draw.shader + InstancedDrawer из оригинала.
// Сглаживание краёв даёт MSAA (включается при создании окна).
using System;
using Seb.Vis;
using Seb.Vis.Internal;
using UnityEngine;
using UnityEngine.Rendering;
using Raylib = Raylib_cs.Raylib;
using RColor = Raylib_cs.Color;
using RRect = Raylib_cs.Rectangle;
using NVec = System.Numerics.Vector2;

namespace DLS.Platform.Rendering
{
	public sealed class ShapeRenderer : Drawer<ShapeData>
	{
		// Рабочие буферы (чтобы не создавать мусор каждый кадр)
		static readonly NVec[] poly = new NVec[128];
		static readonly NVec[] clipA = new NVec[32];
		static readonly NVec[] clipB = new NVec[32];

		protected override void InitFrame()
		{
		}

		protected override void DrawLayer(CommandBuffer cmd, int startIndex, int count, Draw.LayerInfo layerInfo)
		{
			LayerTransform t = new(layerInfo);
			ScissorState scissor = default;

			for (int i = startIndex; i < startIndex + count; i++)
			{
				ShapeData s = allDrawData[i];

				// Маска
				bool hasMask = !RenderSpace.IsInfiniteMask(s.maskMin);
				if (hasMask) scissor.Set(true, t.Pt(s.maskMin), t.Pt(s.maskMax));
				else scissor.Set(false, default, default);
				if (scissor.Empty) continue;

				DrawShape(s, t);
			}

			scissor.End();
		}

		static void DrawShape(in ShapeData s, in LayerTransform t)
		{
			if (s.col.a <= 0f && (ShapeType)s.type != ShapeType.SatVal && (ShapeType)s.type != ShapeType.HueQuad) return;
			RColor col = RenderSpace.ToRaylib(s.col);

			switch ((ShapeType)s.type)
			{
				case ShapeType.Line:
				{
					NVec a = t.Pt(s.a);
					NVec b = t.Pt(s.b);
					// s.c - это "радиус" линии (половина толщины), как и в оригинальном шейдере
					float r = MathF.Max(MathF.Abs(s.c) * t.PxPerLocal, 0.5f);
					FillCapsule(a, b, r, col);
					break;
				}
				case ShapeType.Point:
				{
					NVec c = t.Pt(s.a);
					FillEllipse(c, MathF.Abs(s.b.x) * t.PxPerLocal, MathF.Abs(s.b.y) * t.PxPerLocal, col);
					break;
				}
				case ShapeType.PointOutline:
				{
					NVec c = t.Pt(s.a);
					float outer = MathF.Abs(s.b.x) * t.PxPerLocal;
					float inner = outer * Mathf.Clamp01(s.c);
					FillRing(c, inner, outer, col);
					break;
				}
				case ShapeType.Quad:
				{
					DrawQuad(s, t, col);
					break;
				}
				case ShapeType.Triangle:
				{
					Tri(t.Pt(s.a), t.Pt(s.b), t.Pt(s.triC), col);
					break;
				}
				case ShapeType.Diamond:
				{
					NVec c = t.Pt(s.a);
					float sx = MathF.Abs(s.b.x) * t.PxPerLocal;
					float sy = MathF.Abs(s.b.y) * t.PxPerLocal;
					FillDiamond(c, sx, sy, col);
					break;
				}
				case ShapeType.SatVal:
				{
					DrawSatVal(s, t);
					break;
				}
				case ShapeType.HueQuad:
				{
					DrawHue(s, t);
					break;
				}
			}
		}

		// ---------- Примитивы ----------

		// Raylib рисует только треугольники, обход которых против часовой стрелки на экране.
		// Порядок вершин приводим к нужному автоматически.
		static void Tri(NVec a, NVec b, NVec c, RColor col)
		{
			float cross = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
			if (cross > 0) Raylib.DrawTriangle(a, c, b, col);
			else Raylib.DrawTriangle(a, b, c, col);
		}

		static int SegmentCount(float radiusPx)
		{
			if (radiusPx < 0.5f) return 8;
			// допуск отклонения от окружности ~0.2 px
			float x = Math.Clamp(1f - 0.2f / radiusPx, -1f, 1f);
			int n = (int)MathF.Ceiling(MathF.PI / MathF.Acos(x));
			return Math.Clamp(n, 10, 160);
		}

		static void FillEllipse(NVec c, float rx, float ry, RColor col)
		{
			if (rx <= 0 || ry <= 0) return;
			int segs = SegmentCount(MathF.Max(rx, ry));
			NVec prev = new(c.X + rx, c.Y);
			for (int i = 1; i <= segs; i++)
			{
				float ang = 2f * MathF.PI * i / segs;
				NVec cur = new(c.X + MathF.Cos(ang) * rx, c.Y + MathF.Sin(ang) * ry);
				Tri(c, prev, cur, col);
				prev = cur;
			}
		}

		static void FillRing(NVec c, float inner, float outer, RColor col)
		{
			if (outer <= 0) return;
			if (inner <= 0.01f)
			{
				FillEllipse(c, outer, outer, col);
				return;
			}

			int segs = SegmentCount(outer);
			NVec prevO = new(c.X + outer, c.Y);
			NVec prevI = new(c.X + inner, c.Y);
			for (int i = 1; i <= segs; i++)
			{
				float ang = 2f * MathF.PI * i / segs;
				float cos = MathF.Cos(ang), sin = MathF.Sin(ang);
				NVec curO = new(c.X + cos * outer, c.Y + sin * outer);
				NVec curI = new(c.X + cos * inner, c.Y + sin * inner);
				Tri(prevO, curO, prevI, col);
				Tri(prevI, curO, curI, col);
				prevO = curO;
				prevI = curI;
			}
		}

		// Линия с круглыми концами одним выпуклым многоугольником (без наложения - важно для полупрозрачных линий)
		static void FillCapsule(NVec a, NVec b, float r, RColor col)
		{
			NVec d = b - a;
			float len = d.Length();
			if (len < 0.01f)
			{
				FillEllipse(a, r, r, col);
				return;
			}

			d /= len;
			NVec n = new(-d.Y, d.X);
			int capSegs = Math.Clamp((int)MathF.Ceiling(r * 0.9f), 3, 16);

			int count = 0;
			for (int i = 0; i <= capSegs; i++)
			{
				float ang = MathF.PI * i / capSegs;
				poly[count++] = a + n * (MathF.Cos(ang) * r) - d * (MathF.Sin(ang) * r);
			}

			for (int i = 0; i <= capSegs; i++)
			{
				float ang = MathF.PI * i / capSegs;
				poly[count++] = b - n * (MathF.Cos(ang) * r) + d * (MathF.Sin(ang) * r);
			}

			NVec centre = (a + b) * 0.5f;
			for (int i = 0; i < count; i++)
			{
				Tri(centre, poly[i], poly[(i + 1) % count], col);
			}
		}

		static void DrawQuad(in ShapeData s, in LayerTransform t, RColor col)
		{
			NVec p0 = t.Pt(s.a - s.b * 0.5f);
			NVec p1 = t.Pt(s.a + s.b * 0.5f);
			float x0 = MathF.Min(p0.X, p1.X), x1 = MathF.Max(p0.X, p1.X);
			float y0 = MathF.Min(p0.Y, p1.Y), y1 = MathF.Max(p0.Y, p1.Y);

			// В экранном пространстве в оригинале у прямоугольников нет сглаживания: привязываем к пикселям,
			// чтобы между соседними элементами не появлялись щели.
			if (t.ScreenSpace)
			{
				x0 = MathF.Round(x0);
				x1 = MathF.Round(x1);
				y0 = MathF.Round(y0);
				y1 = MathF.Round(y1);
			}

			if (x1 <= x0 || y1 <= y0) return;
			Raylib.DrawRectangleRec(new RRect(x0, y0, x1 - x0, y1 - y0), col);
		}

		// Ромб, обрезанный по прямоугольнику size (как в оригинальном шейдере)
		static void FillDiamond(NVec c, float sx, float sy, RColor col)
		{
			if (sx <= 0 || sy <= 0) return;
			float h = MathF.Max(sx, sy) * 0.5f;

			int n = 4;
			clipA[0] = new NVec(-h, 0);
			clipA[1] = new NVec(0, -h);
			clipA[2] = new NVec(h, 0);
			clipA[3] = new NVec(0, h);

			if (sx != sy)
			{
				n = ClipAxis(clipA, n, clipB, true, -sx * 0.5f, true);
				n = ClipAxis(clipB, n, clipA, true, sx * 0.5f, false);
				n = ClipAxis(clipA, n, clipB, false, -sy * 0.5f, true);
				n = ClipAxis(clipB, n, clipA, false, sy * 0.5f, false);
			}

			if (n < 3) return;
			for (int i = 1; i < n - 1; i++)
			{
				Tri(c + clipA[0], c + clipA[i], c + clipA[i + 1], col);
			}
		}

		// Sutherland-Hodgman: обрезка многоугольника одной полуплоскостью (по оси x или y)
		static int ClipAxis(NVec[] input, int count, NVec[] output, bool axisX, float bound, bool keepGreater)
		{
			int outCount = 0;
			for (int i = 0; i < count; i++)
			{
				NVec cur = input[i];
				NVec next = input[(i + 1) % count];
				float vc = axisX ? cur.X : cur.Y;
				float vn = axisX ? next.X : next.Y;
				bool curIn = keepGreater ? vc >= bound : vc <= bound;
				bool nextIn = keepGreater ? vn >= bound : vn <= bound;

				if (curIn) output[outCount++] = cur;
				if (curIn != nextIn)
				{
					float tt = (bound - vc) / (vn - vc);
					output[outCount++] = cur + (next - cur) * tt;
				}
			}

			return outCount;
		}

		// Квадрат насыщенность/яркость для выбора цвета. Билинейная интерполяция по HSV точна, поэтому делим на сетку.
		static void DrawSatVal(in ShapeData s, in LayerTransform t)
		{
			float hue = s.c;
			NVec p0 = t.Pt(s.a - s.b * 0.5f);
			NVec p1 = t.Pt(s.a + s.b * 0.5f);
			float left = MathF.Min(p0.X, p1.X), right = MathF.Max(p0.X, p1.X);
			float top = MathF.Min(p0.Y, p1.Y), bottom = MathF.Max(p0.Y, p1.Y);
			const int N = 16;
			float cw = (right - left) / N;
			float ch = (bottom - top) / N;

			for (int iy = 0; iy < N; iy++)
			{
				float vTop = 1f - iy / (float)N;
				float vBot = 1f - (iy + 1) / (float)N;
				for (int ix = 0; ix < N; ix++)
				{
					float sL = ix / (float)N;
					float sR = (ix + 1) / (float)N;
					RColor tl = RenderSpace.ToRaylib(Color.HSVToRGB(hue, sL, vTop));
					RColor bl = RenderSpace.ToRaylib(Color.HSVToRGB(hue, sL, vBot));
					RColor br = RenderSpace.ToRaylib(Color.HSVToRGB(hue, sR, vBot));
					RColor tr = RenderSpace.ToRaylib(Color.HSVToRGB(hue, sR, vTop));
					// +0.5 px перекрытия, чтобы между ячейками не было щелей
					Raylib.DrawRectangleGradientEx(new RRect(left + ix * cw, top + iy * ch, cw + 0.5f, ch + 0.5f), tl, bl, br, tr);
				}
			}
		}

		// Вертикальная полоса оттенка: внизу 0, вверху 1
		static void DrawHue(in ShapeData s, in LayerTransform t)
		{
			NVec p0 = t.Pt(s.a - s.b * 0.5f);
			NVec p1 = t.Pt(s.a + s.b * 0.5f);
			float left = MathF.Min(p0.X, p1.X), right = MathF.Max(p0.X, p1.X);
			float top = MathF.Min(p0.Y, p1.Y), bottom = MathF.Max(p0.Y, p1.Y);
			const int N = 36;
			float ch = (bottom - top) / N;

			for (int i = 0; i < N; i++)
			{
				float hTop = 1f - i / (float)N;
				float hBot = 1f - (i + 1) / (float)N;
				RColor cTop = RenderSpace.ToRaylib(Color.HSVToRGB(hTop, 1, 1));
				RColor cBot = RenderSpace.ToRaylib(Color.HSVToRGB(hBot, 1, 1));
				Raylib.DrawRectangleGradientEx(new RRect(left, top + i * ch, right - left, ch + 0.5f), cTop, cBot, cBot, cTop);
			}
		}
	}
}
