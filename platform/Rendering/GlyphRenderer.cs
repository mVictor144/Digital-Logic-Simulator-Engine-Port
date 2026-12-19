// Отрисовка текста: для каждой буквы на CPU строится текстура покрытия нужного размера (кэшируется),
// затем буквы рисуются как картинки. Разметка текста (позиции букв, якоря, цветные теги) - оригинальный код SebText.
using System;
using System.Collections.Generic;
using Seb.Vis.Text.FontLoading;
using Seb.Vis.Text.Rendering;
using UnityEngine;
using Raylib = Raylib_cs.Raylib;
using RTexture = Raylib_cs.Texture2D;
using RRect = Raylib_cs.Rectangle;
using NVec = System.Numerics.Vector2;

namespace DLS.Platform.Rendering
{
	internal sealed class GlyphTexture
	{
		public RTexture Texture;
		public int Width;
		public int Height;
	}

	internal static class GlyphCache
	{
		const int MaxEntries = 6000;
		static readonly Dictionary<(Glyph glyph, int ppem), GlyphTexture> cache = new();

		public static GlyphTexture Get(Glyph glyph, int ppem)
		{
			if (cache.TryGetValue((glyph, ppem), out GlyphTexture existing)) return existing;

			GlyphTexture created = Create(glyph, ppem);
			cache[(glyph, ppem)] = created; // null тоже кэшируем (пробелы и т.п.)
			return created;
		}

		static unsafe GlyphTexture Create(Glyph glyph, int ppem)
		{
			if (glyph.Contours == null || glyph.Contours.Length == 0 || glyph.Size.x <= 0 || glyph.Size.y <= 0) return null;

			byte[] rgba = GlyphRasterizer.Rasterize(glyph, ppem, out int w, out int h);
			if (w <= 0 || h <= 0) return null;

			RTexture tex;
			fixed (byte* p = rgba)
			{
				Raylib_cs.Image img = new()
				{
					Data = p,
					Width = w,
					Height = h,
					Mipmaps = 1,
					Format = Raylib_cs.PixelFormat.UncompressedR8G8B8A8
				};
				tex = Raylib.LoadTextureFromImage(img);
			}

			Raylib.SetTextureFilter(tex, Raylib_cs.TextureFilter.Bilinear);
			return new GlyphTexture { Texture = tex, Width = w, Height = h };
		}

		// Вызывать между кадрами (после EndDrawing): текстуры нельзя выгружать, пока они в очереди отрисовки
		public static void EndFrame()
		{
			if (cache.Count <= MaxEntries) return;
			ReleaseAll();
		}

		public static void ReleaseAll()
		{
			foreach (GlyphTexture g in cache.Values)
			{
				if (g != null) Raylib.UnloadTexture(g.Texture);
			}

			cache.Clear();
		}
	}

	internal static class GlyphRenderer
	{
		// Размер буквы (em в пикселях) -> размер, в котором растеризуем.
		// До 40 px - целые значения (чёткий текст интерфейса), выше - шаги в четверть октавы (при зуме мира).
		static int QuantizePpem(float emPx)
		{
			if (emPx <= 40f) return Math.Max(3, (int)MathF.Round(emPx));
			float steps = MathF.Round(MathF.Log2(emPx / 40f) * 4f);
			return Math.Min(768, (int)MathF.Round(40f * MathF.Pow(2f, steps / 4f)));
		}

		public static void Draw(List<TextRenderer.InstanceData> instances, List<TextRenderer.TextGroup> groups)
		{
			if (instances.Count == 0) return;

			ScissorState scissor = default;
			float worldPpu = RenderSpace.PxPerWorldUnit;
			int lastGroup = -1;

			for (int i = 0; i < instances.Count; i++)
			{
				TextRenderer.InstanceData inst = instances[i];
				TextRenderer.TextGroup group = groups[inst.groupIndex];
				bool screenSpace = group.UseScreenSpace != 0;

				if (inst.groupIndex != lastGroup)
				{
					lastGroup = inst.groupIndex;
					bool hasMask = !RenderSpace.IsInfiniteMask(group.MaskMin);
					if (hasMask) scissor.Set(true, RenderSpace.ToPx(group.MaskMin, screenSpace), RenderSpace.ToPx(group.MaskMax, screenSpace));
					else scissor.Set(false, default, default);
				}

				if (scissor.Empty) continue;

				float emPx = inst.fontSize * (screenSpace ? 1f : worldPpu);
				if (emPx < 1f) continue;

				int ppem = QuantizePpem(emPx);
				GlyphTexture gt = GlyphCache.Get(inst.glyph, ppem);
				if (gt == null) continue;

				// Центр буквы (в тех же единицах, что и позиция группы)
				NVec centre = RenderSpace.ToPx(inst.pos + group.Offset, screenSpace);

				float scale = emPx / ppem;
				float w = gt.Width * scale;
				float h = gt.Height * scale;
				float x = centre.X - w * 0.5f;
				float y = centre.Y - h * 0.5f;

				// Почти 1:1 - привязываем к пикселям, чтобы текст оставался чётким
				if (MathF.Abs(scale - 1f) < 0.02f)
				{
					w = gt.Width;
					h = gt.Height;
					x = MathF.Round(centre.X - w * 0.5f);
					y = MathF.Round(centre.Y - h * 0.5f);
				}

				Raylib.DrawTexturePro(gt.Texture, new RRect(0, 0, gt.Width, gt.Height), new RRect(x, y, w, h), NVec.Zero, 0f, RenderSpace.ToRaylib(inst.col));
			}

			scissor.End();
		}
	}
}
