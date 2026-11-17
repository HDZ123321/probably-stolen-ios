using System.Collections.Generic;
using UnityEngine;

namespace MobilePort
{
	/// <summary>
	/// Rebuilds every paper-window sprite from the genuine retail atlas pages and pushes the result
	/// into <see cref="RenderHandler"/>.
	///
	/// Why this exists: AssetRipper flattened the retail <c>WindowUIAtlas</c> into
	/// <c>sactx-0-256x128-Uncompressed-WindowUIAtlas-41fdf8c5.png</c> and rewrote every sprite's
	/// <c>m_Rect</c> to that new packed layout. The rects therefore no longer match the pixels the
	/// original pages carry, so the paper windows rendered as flat grey blocks with no border, no
	/// grid and no title bar.
	///
	/// The genuine retail pages are still byte-identical to the shipped PNGs:
	///   Window/background_0.png      (128x94)  window borders, grid squares, colour blocks
	///   Window/elements_inner_0.png  (512x512) buttons, playback glyphs, sliders, screens
	///   Window/elements_outer_0.png  (512x512) title bars, close button, scrollbars, paper fill
	///   Window/background_fill.png   (32x32)   legacy red-brown fill variant
	///
	/// <see cref="MWindowSpriteTable"/> carries the retail rect/border/pivot/ppu for each sprite name
	/// together with the page that actually contains those pixels. Both files are generated from the
	/// retail bundle by port/gen_window_table2.py.
	/// </summary>
	public static class MWindowAtlas
	{
		/// <summary>Retail page carrying the paper-window interior fill (178,107,78).</summary>
		private const string PAPER_FILL_ATLAS = "Window/elements_outer_0";
		private const int PAPER_FILL_X = 96;
		private const int PAPER_FILL_Y = 448;
		private const int PAPER_FILL_W = 16;
		private const int PAPER_FILL_H = 16;

		private const string PAPER_FILL_KEY = "__paper_fill";

		private static readonly Dictionary<string, Texture2D> pageCache = new Dictionary<string, Texture2D>();
		private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
		private static bool built;

		/// <summary>
		/// Cuts every retail sprite once, before any window is constructed.
		///
		/// <see cref="RenderHandler.Awake"/> calls this at the end of its own setup, so the sprite
		/// fields it just filled from the broken <c>Window/</c> assets get overwritten with the retail
		/// pixels before the first <c>PixelWindow</c> reads them.
		/// </summary>
		internal static void Install(RenderHandler handler)
		{
			if (handler == null)
			{
				return;
			}
			BuildAll();
			handler.fill = Get(PAPER_FILL_KEY);
			handler.redSquare = Get("grid_red");
			handler.greenSquare = Get("grid_green");
			handler.blueSquare = Get("grid_blue");
			handler.whiteSquare = Get("grid_white");
			handler.blackSquare = Get("grid_black");
			handler.tanSquare = Get("grid_tan");
			handler.red = Get("red");
			handler.green = Get("green");
			handler.blue = Get("blue");
			handler.white = Get("white");
			handler.black = Get("black");
			handler.tan = Get("tan");
			handler.redBorder = Get("border_red");
			handler.greenBorder = Get("border_green");
			handler.blueBorder = Get("border_blue");
			handler.whiteBorder = Get("border_white");
			handler.blackBorder = Get("border_black");
			handler.tanBorder = Get("border_tan");
			handler.inside = Get("inside");
			handler.outside = Get("outside");
			handler.outsideCrop = Get("outside_crop");
			handler.outsideBottomRight = Get("outside_bottom_right");
			handler.outsideBottomLeft = Get("outside_bottom_left");
			handler.outsideBottom = Get("outside_bottom");
			handler.outsideTopRight = Get("outside_top_right");
			handler.outsideTopLeft = Get("outside_top_left");
			handler.outsideTop = Get("outside_top");
			handler.outsideLeft = Get("outside_left");
			handler.outsideRight = Get("outside_right");
			handler.borderOutsideTopRounded = Get("border_outside_top_rounded");
			handler.borderOutsideTopRoundedCrop = Get("border_outside_top_rounded_crop");
			UnityEngine.Debug.Log("[MWindowAtlas] installed " + spriteCache.Count + " retail sprites from " + pageCache.Count + " pages");
		}

		private static void BuildAll()
		{
			if (built)
			{
				return;
			}
			built = true;
			MWindowSpriteTable.Row[] rows = MWindowSpriteTable.Rows;
			for (int i = 0; i < rows.Length; i++)
			{
				MWindowSpriteTable.Row row = rows[i];
				if (spriteCache.ContainsKey(row.name))
				{
					continue;
				}
				Sprite sprite = Build(row.atlas, row.x, row.y, row.w, row.h, row.borderLeft, row.borderBottom, row.borderRight, row.borderTop, row.pivotX, row.pivotY, row.pixelsPerUnit, row.name);
				if (sprite != null)
				{
					spriteCache.Add(row.name, sprite);
				}
			}
			// The retail game fills a paper window with the brown (178,107,78) tile that lives in the
			// elements_outer page, not with either of the red-brown background_fill pages.
			Sprite paperFill = Build(PAPER_FILL_ATLAS, PAPER_FILL_X, PAPER_FILL_Y, PAPER_FILL_W, PAPER_FILL_H, 1, 1, 1, 1, 0.5f, 0.5f, 100f, "background_fill_paper");
			if (paperFill != null)
			{
				spriteCache[PAPER_FILL_KEY] = paperFill;
			}
		}

		private static Texture2D Page(string atlas)
		{
			Texture2D texture;
			if (pageCache.TryGetValue(atlas, out texture) && texture != null)
			{
				return texture;
			}
			texture = Resources.Load<Texture2D>(atlas);
			if (texture == null)
			{
				UnityEngine.Debug.LogWarning("[MWindowAtlas] atlas page '" + atlas + "' could not be loaded from Resources");
				return null;
			}
			pageCache[atlas] = texture;
			return texture;
		}

		private static Sprite Build(string atlas, int x, int y, int w, int h, int borderLeft, int borderBottom, int borderRight, int borderTop, float pivotX, float pivotY, float pixelsPerUnit, string name)
		{
			Texture2D texture = Page(atlas);
			if (texture == null || w <= 0 || h <= 0)
			{
				return null;
			}
			if (x < 0 || y < 0 || x + w > texture.width || y + h > texture.height)
			{
				UnityEngine.Debug.LogWarning("[MWindowAtlas] '" + name + "' rect " + x + "," + y + " " + w + "x" + h + " exceeds " + atlas + " (" + texture.width + "x" + texture.height + ")");
				return null;
			}
			Sprite sprite = Sprite.Create(
				texture,
				new Rect(x, y, w, h),
				new Vector2(pivotX, pivotY),
				pixelsPerUnit <= 0f ? 100f : pixelsPerUnit,
				0u,
				SpriteMeshType.FullRect,
				new Vector4(borderLeft, borderBottom, borderRight, borderTop));
			sprite.name = name;
			return sprite;
		}

		private static Sprite Get(string name)
		{
			Sprite sprite;
			return spriteCache.TryGetValue(name, out sprite) ? sprite : null;
		}

		/// <summary>
		/// Answers <see cref="RenderHandler.LoadFromAtlas"/> lookups for anything under Window/ so
		/// per-element sprites (buttons, close glyph, scrollbars) also get the retail pixels.
		/// </summary>
		internal static bool TryGetSprite(string name, out Sprite sprite)
		{
			if (string.IsNullOrEmpty(name))
			{
				sprite = null;
				return false;
			}
			if (!built)
			{
				BuildAll();
			}
			if (name == "background_fill")
			{
				// Three retail sprites share this name; the paper interior always wants the brown one.
				return spriteCache.TryGetValue(PAPER_FILL_KEY, out sprite);
			}
			return spriteCache.TryGetValue(name, out sprite);
		}
	}
}
