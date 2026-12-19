using System;
using System.Collections.Generic;
using DLS.Platform.Rendering;
using Seb.Vis.Text.FontLoading;
using Seb.Vis.Text.Rendering.Helpers;
using UnityEngine;
using UnityEngine.Rendering;

namespace Seb.Vis.Text.Rendering
{
	// PORT: разметка текста (позиции букв, якоря, границы, цветные теги) осталась оригинальной.
	// Заменена только финальная отрисовка: вместо шейдера и ComputeBuffer буквы рисуются через GlyphRenderer (Raylib).
	public class TextRenderer
	{
		readonly List<InstanceData> perGlyphInstanceData = new();
		readonly List<TextGroup> textGroups = new();

		readonly TextRenderData textRenderData;

		(Vector2 min, Vector2 max) bounds;
		int lastInitFrame = -1;

		// Create a text renderer that can share the font data it loads with other text renderers
		public TextRenderer(TextRenderData sharedTextRenderData)
		{
			textRenderData = sharedTextRenderData;
		}

		public TextRenderer()
		{
			textRenderData = new TextRenderData();
		}

		public Vector2 BoundsSize => bounds.max - bounds.min;

		void InitFrame()
		{
			if (Time.frameCount > lastInitFrame)
			{
				lastInitFrame = Time.frameCount;

				perGlyphInstanceData.Clear();
				textGroups.Clear();
			}
		}

		public void AddTextGroup(ReadOnlySpan<char> text, FontData fontData, LayoutSettings settings, Vector2 pos, Color textCol, bool useScreenspace, Vector2 maskMin, Vector2 maskMax, Anchor anchor)
		{
			InitFrame();
			BoundingBox localBounds = CreateTextLayout(text, fontData, settings, textCol, true, perGlyphInstanceData, textRenderData, textGroups.Count);
			Vector2 worldOffset = CalculateWorldOffset(localBounds, fontData, pos, anchor, settings);

			TextGroup groupData = new(worldOffset, maskMin, maskMax, useScreenspace ? 1 : 0);
			textGroups.Add(groupData);
		}

		public void Render(CommandBuffer cmd)
		{
			GlyphRenderer.Draw(perGlyphInstanceData, textGroups);
		}

		public static BoundingBox CalculateLocalBounds(ReadOnlySpan<char> text, FontData fontData, LayoutSettings settings) => CreateTextLayout(text, fontData, settings);

		// Note: bounding box does not respect layer offset or scale
		public static BoundingBox CalculateWorldBounds(ReadOnlySpan<char> text, FontData fontData, LayoutSettings settings, Vector2 pos, Anchor anchor)
		{
			BoundingBox local = CalculateLocalBounds(text, fontData, settings);
			Vector2 worldOffset = CalculateWorldOffset(local, fontData, pos, anchor, settings);
			return new BoundingBox(local.BoundsMin + worldOffset, local.BoundsMax + worldOffset);
		}

		static Vector2 CalculateWorldOffset(BoundingBox localBounds, FontData fontData, Vector2 pos, Anchor anchor, LayoutSettings settings)
		{
			Vector2 centre = localBounds.Centre;
			Vector2 size = localBounds.Size;
			float halfWidth = size.x / 2;
			float halfHeight = size.y / 2;

			return anchor switch
			{
				Anchor.Centre => pos - centre,
				Anchor.CentreLeft => pos - centre + Vector2.right * halfWidth,
				Anchor.CentreRight => pos - centre - Vector2.right * halfWidth,
				Anchor.CentreTop => pos - centre - Vector2.up * halfHeight,
				Anchor.CentreBottom => pos - centre + Vector2.up * halfHeight,
				Anchor.TopLeft => pos - centre + new Vector2(halfWidth, -halfHeight),
				Anchor.TopRight => pos - centre + new Vector2(-halfWidth, -halfHeight),
				Anchor.BottomLeft => pos - centre + size / 2,
				Anchor.BottomRight => pos - centre + new Vector2(-halfWidth, halfHeight),
				Anchor.TextCentreLeft => pos - new Vector2(centre.x, CalculateLocalBounds("M".AsSpan(), fontData, settings).Size.y / 2) + new Vector2(size.x, 0) / 2,
				Anchor.TextCentreRight => pos - new Vector2(centre.x, CalculateLocalBounds("M".AsSpan(), fontData, settings).Size.y / 2) - new Vector2(size.x, 0) / 2,
				Anchor.TextFirstLineCentre => pos - new Vector2(centre.x, CalculateLocalBounds("M".AsSpan(), fontData, settings).Size.y / 2),
				Anchor.TextCentre => pos - new Vector2(centre.x, centre.y),
				_ => pos
			};
		}

		static BoundingBox CreateTextLayout(ReadOnlySpan<char> text, FontData fontData, LayoutSettings settings) => CreateTextLayout(text, fontData, settings, Color.white, false, null, null, 0);

		// Calculates positions of all glyphs and adds each to the supplied instances array.
		// Returns the local bounding box of the text (i.e. not transformed by anchor or world pos)
		// Note: bounding box does not respect layer offset or scale
		// Note2: instances list can be null if only the bounding box is needed.
		static BoundingBox CreateTextLayout(ReadOnlySpan<char> text, FontData fontData, LayoutSettings settings, Color textCol, bool populateInstances, List<InstanceData> instances, TextRenderData renderData, int groupIndex)
		{
			Color currCol = textCol;
			Vector2 advanceEm = Vector2.zero;

			const float boundsMinX = 0;
			float boundsMaxX = boundsMinX;
			float boundsMinY = 0;
			float boundsMaxY = 0;

			for (int i = 0; i < text.Length; i++)
			{
				TextLayoutHelper.Info info = TextLayoutHelper.CalculateNextAdvance(text, i, fontData, settings, advanceEm);
				// Handle rich text chunks
				if (info.type is TextLayoutHelper.ChunkType.RichTextTag)
				{
					TextLayoutHelper.RichTextInfo richTextInfo = info.richTextInfo;
					i += richTextInfo.indexJump;

					if (richTextInfo.tagType is TextLayoutHelper.RichTextTagType.ColorBlockStart)
					{
						currCol = richTextInfo.richTextCol;
						continue;
					}
					else if (richTextInfo.tagType is TextLayoutHelper.RichTextTagType.ColorBlockEnd)
					{
						currCol = textCol;
						continue;
					}
				}

				Vector2 nextAdvanceEm = info.advance;
				boundsMaxX = Mathf.Max(boundsMaxX, nextAdvanceEm.x * settings.FontSize);

				if (info.type is TextLayoutHelper.ChunkType.Glyph)
				{
					Vector2 centre = (advanceEm + info.glyph.Centre) * settings.FontSize;
					Vector2 size = info.glyph.Size * settings.FontSize;
					boundsMinY = Mathf.Min(boundsMinY, centre.y - size.y / 2);
					boundsMaxY = Mathf.Max(boundsMaxY, centre.y + size.y / 2);

					// Create instance data for this glyph
					if (populateInstances)
					{
						instances.Add(new InstanceData(centre, info.glyph.Size, currCol, settings.FontSize, info.glyph, groupIndex));
					}
				}

				advanceEm = nextAdvanceEm;
			}

			return new BoundingBox(new Vector2(boundsMinX, boundsMinY), new Vector2(boundsMaxX, boundsMaxY));
		}


		public void Release()
		{
			// PORT: GPU-ресурсов больше нет
		}

		public readonly struct InstanceData
		{
			public readonly Vector2 pos;
			public readonly Vector2 sizeEm;
			public readonly Color col;
			public readonly float fontSize;
			public readonly Glyph glyph; // PORT: вместо смещения в буфере метаданных шейдера
			public readonly int groupIndex;

			public InstanceData(Vector2 pos, Vector2 sizeEm, Color col, float fontSize, Glyph glyph, int groupIndex)
			{
				this.pos = pos;
				this.sizeEm = sizeEm;
				this.fontSize = fontSize;
				this.glyph = glyph;
				this.groupIndex = groupIndex;
				this.col = col;
			}
		}

		public readonly struct TextGroup
		{
			public readonly Vector2 Offset;
			public readonly Vector2 MaskMin;
			public readonly Vector2 MaskMax;
			public readonly int UseScreenSpace;

			public TextGroup(Vector2 offset, Vector2 maskMin, Vector2 maskMax, int useScreenSpace)
			{
				Offset = offset;
				MaskMin = maskMin;
				MaskMax = maskMax;
				UseScreenSpace = useScreenSpace;
			}
		}

		public readonly struct BoundingBox
		{
			public readonly Vector2 BoundsMin;
			public readonly Vector2 BoundsMax;

			public Vector2 Centre => (BoundsMin + BoundsMax) * 0.5f;
			public Vector2 Size => BoundsMax - BoundsMin;

			public BoundingBox(Vector2 boundsMin, Vector2 boundsMax)
			{
				BoundsMin = boundsMin;
				BoundsMax = boundsMax;
			}
		}

		[Serializable]
		public struct LayoutSettings : IEquatable<LayoutSettings>
		{
			public float FontSize;
			public float LineSpacing;
			public float LetterSpacing;
			public float WordSpacing;

			public LayoutSettings(float fontSize, float lineSpacing, float letterSpacing, float wordSpacing)
			{
				FontSize = fontSize;
				LineSpacing = lineSpacing;
				LetterSpacing = letterSpacing;
				WordSpacing = wordSpacing;
			}

			public bool Equals(LayoutSettings other) => FontSize == other.FontSize && LineSpacing == other.LineSpacing && LetterSpacing == other.LetterSpacing && WordSpacing == other.WordSpacing;

			public static LayoutSettings CreateDefault(float fontSize) => new(fontSize, 1, 1, 1);
		}
	}
}
