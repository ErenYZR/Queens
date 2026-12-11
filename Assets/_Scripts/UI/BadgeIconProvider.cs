using System.Collections.Generic;
using UnityEngine;

namespace Queens.UI
{
	/// <summary>
	/// Başarım ve vitrin rozetleri için prosedürel 64x64 ikon sprite'ları üretir.
	/// </summary>
	public static class BadgeIconProvider
	{
		private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

		public static Color GetBadgeColor(string badgeId)
		{
			switch (badgeId)
			{
				case "first_win": return new Color(0.98f, 0.78f, 0.24f, 1f);
				case "puzzle_10": return new Color(0.36f, 0.74f, 0.96f, 1f);
				case "puzzle_50": return new Color(0.76f, 0.82f, 0.92f, 1f);
				case "puzzle_100": return new Color(1.00f, 0.82f, 0.26f, 1f);
				case "puzzle_250": return new Color(0.98f, 0.48f, 0.90f, 1f);
				case "puzzle_500": return new Color(1.00f, 0.86f, 0.34f, 1f);
				case "streak_3": return new Color(0.98f, 0.58f, 0.22f, 1f);
				case "streak_7": return new Color(0.96f, 0.36f, 0.24f, 1f);
				case "streak_14": return new Color(0.94f, 0.28f, 0.48f, 1f);
				case "streak_30": return new Color(0.74f, 0.42f, 0.98f, 1f);
				case "streak_60": return new Color(0.42f, 0.52f, 0.98f, 1f);
				case "streak_100": return new Color(0.26f, 0.90f, 0.86f, 1f);
				case "queens_10": return new Color(0.98f, 0.74f, 0.20f, 1f);
				case "queens_25": return new Color(0.96f, 0.56f, 0.18f, 1f);
				case "queens_50":
				case "queens_100": return new Color(1.00f, 0.84f, 0.28f, 1f);
				case "patches_10": return new Color(0.30f, 0.80f, 0.68f, 1f);
				case "patches_25": return new Color(0.24f, 0.72f, 0.88f, 1f);
				case "patches_50":
				case "patches_100": return new Color(0.38f, 0.92f, 0.72f, 1f);
				case "wordle_10":
				case "wordle_50":
				case "word_master": return new Color(0.34f, 0.78f, 0.40f, 1f);
				case "middle_10":
				case "middle_25": return new Color(0.36f, 0.68f, 0.98f, 1f);
				case "ladder_10":
				case "ladder_25": return new Color(0.56f, 0.84f, 0.36f, 1f);
				case "wheel_10":
				case "wheel_25":
				case "wheel_bonus_25":
				case "wheel_bonus_100": return new Color(0.38f, 0.84f, 0.92f, 1f);
				case "all_rounder": return new Color(0.94f, 0.46f, 0.76f, 1f);
				default: return new Color(0.85f, 0.72f, 0.36f, 1f);
			}
		}

		public static Sprite GetIcon(string badgeId)
		{
			string key = badgeId ?? "default";
			if (Cache.TryGetValue(key, out Sprite existing) && existing != null)
				return existing;

			const int size = 64;
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			tex.filterMode = FilterMode.Bilinear;
			tex.wrapMode = TextureWrapMode.Clamp;

			Color[] pixels = new Color[size * size];
			for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

			Color mainCol = GetBadgeColor(key);
			Color bgCol = new Color(mainCol.r * 0.22f, mainCol.g * 0.22f, mainCol.b * 0.22f, 0.92f);
			Color rimCol = new Color(mainCol.r, mainCol.g, mainCol.b, 0.95f);

			// Dairesel rozet zemini + kenarlık
			DrawCircle(pixels, size, 32f, 32f, 29f, bgCol);
			DrawRing(pixels, size, 32f, 32f, 26f, 29.5f, rimCol);

			// Rozete özel basit ikon şekli (beyaz / açık vurgu)
			Color fg = new Color(1f, 0.98f, 0.92f, 1f);
			switch (key)
			{
				case "first_win":
					DrawStar(pixels, size, 32f, 32f, 16f, 7f, fg);
					break;
				case "streak_3":
				case "streak_7":
				case "streak_14":
				case "streak_30":
				case "streak_60":
				case "streak_100":
					DrawFlame(pixels, size, fg, mainCol);
					break;
				case "queens_10":
				case "queens_25":
				case "queens_50":
				case "queens_100":
					DrawCrown(pixels, size, fg);
					break;
				case "patches_10":
				case "patches_25":
				case "patches_50":
				case "patches_100":
					DrawRect(pixels, size, 17, 34, 29, 46, fg);
					DrawRect(pixels, size, 35, 34, 47, 46, mainCol);
					DrawRect(pixels, size, 17, 18, 29, 30, mainCol);
					DrawRect(pixels, size, 35, 18, 47, 30, fg);
					break;
				case "wordle_10":
				case "wordle_50":
				case "word_master":
					DrawRect(pixels, size, 14, 24, 24, 40, fg);
					DrawRect(pixels, size, 27, 24, 37, 40, mainCol);
					DrawRect(pixels, size, 40, 24, 50, 40, fg);
					break;
				case "middle_10":
				case "middle_25":
					DrawTriangleUp(pixels, size, 32, 46, 10, 10, fg);
					DrawRect(pixels, size, 22, 29, 42, 35, mainCol);
					DrawTriangleDown(pixels, size, 32, 18, 10, 10, fg);
					break;
				case "ladder_10":
				case "ladder_25":
					DrawRect(pixels, size, 20, 16, 24, 48, fg);
					DrawRect(pixels, size, 40, 16, 44, 48, fg);
					DrawRect(pixels, size, 20, 22, 44, 25, mainCol);
					DrawRect(pixels, size, 20, 31, 44, 34, mainCol);
					DrawRect(pixels, size, 20, 40, 44, 43, mainCol);
					break;
				case "wheel_10":
				case "wheel_25":
				case "wheel_bonus_25":
				case "wheel_bonus_100":
					DrawRing(pixels, size, 32f, 32f, 12f, 17f, fg);
					DrawCircle(pixels, size, 32f, 32f, 5f, mainCol);
					DrawCircle(pixels, size, 32f, 47f, 4f, fg);
					DrawCircle(pixels, size, 19f, 24f, 4f, fg);
					DrawCircle(pixels, size, 45f, 24f, 4f, fg);
					break;
				case "all_rounder":
					DrawRing(pixels, size, 32f, 32f, 15f, 18f, fg);
					DrawStar(pixels, size, 32f, 32f, 13f, 6f, mainCol);
					break;
				case "puzzle_10":
					DrawTriangleUp(pixels, size, 32, 46, 12, 14, fg);
					DrawRect(pixels, size, 23, 20, 41, 30, mainCol);
					break;
				default: // puzzle_50, puzzle_100
					DrawTrophy(pixels, size, fg);
					break;
			}

			tex.SetPixels(pixels);
			tex.Apply();

			Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
			Cache[key] = sp;
			return sp;
		}

		private static void DrawCircle(Color[] px, int s, float cx, float cy, float r, Color col)
		{
			float r2 = r * r;
			for (int y = 0; y < s; y++)
				for (int x = 0; x < s; x++)
				{
					float dx = x - cx, dy = y - cy;
					if (dx * dx + dy * dy <= r2) px[y * s + x] = col;
				}
		}

		private static void DrawRing(Color[] px, int s, float cx, float cy, float rIn, float rOut, Color col)
		{
			float rIn2 = rIn * rIn, rOut2 = rOut * rOut;
			for (int y = 0; y < s; y++)
				for (int x = 0; x < s; x++)
				{
					float d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
					if (d2 >= rIn2 && d2 <= rOut2) px[y * s + x] = col;
				}
		}

		private static void DrawRect(Color[] px, int s, int x0, int y0, int x1, int y1, Color col)
		{
			for (int y = Mathf.Max(0, y0); y <= Mathf.Min(s - 1, y1); y++)
				for (int x = Mathf.Max(0, x0); x <= Mathf.Min(s - 1, x1); x++)
					px[y * s + x] = col;
		}

		private static void DrawTriangleUp(Color[] px, int s, int cx, int topY, int halfW, int h, Color col)
		{
			for (int dy = 0; dy <= h; dy++)
			{
				int y = topY - dy;
				int w = Mathf.RoundToInt(halfW * (dy / (float)Mathf.Max(1, h)));
				DrawRect(px, s, cx - w, y, cx + w, y, col);
			}
		}

		private static void DrawTriangleDown(Color[] px, int s, int cx, int botY, int halfW, int h, Color col)
		{
			for (int dy = 0; dy <= h; dy++)
			{
				int y = botY + dy;
				int w = Mathf.RoundToInt(halfW * (dy / (float)Mathf.Max(1, h)));
				DrawRect(px, s, cx - w, y, cx + w, y, col);
			}
		}

		private static void DrawCrown(Color[] px, int s, Color col)
		{
			DrawRect(px, s, 17, 20, 47, 29, col);
			DrawTriangleUp(px, s, 20, 43, 6, 14, col);
			DrawTriangleUp(px, s, 32, 46, 7, 17, col);
			DrawTriangleUp(px, s, 44, 43, 6, 14, col);
		}

		private static void DrawFlame(Color[] px, int s, Color outerCol, Color innerCol)
		{
			DrawCircle(px, s, 32f, 27f, 12f, outerCol);
			DrawTriangleUp(px, s, 32, 49, 12, 22, outerCol);
			DrawCircle(px, s, 32f, 25f, 6f, innerCol);
			DrawTriangleUp(px, s, 32, 38, 6, 13, innerCol);
		}

		private static void DrawTrophy(Color[] px, int s, Color col)
		{
			DrawRect(px, s, 21, 31, 43, 46, col);
			DrawCircle(px, s, 32f, 31f, 11f, col);
			DrawRect(px, s, 30, 20, 34, 28, col);
			DrawRect(px, s, 22, 16, 42, 20, col);
			DrawRing(px, s, 20f, 38f, 4f, 6.5f, col);
			DrawRing(px, s, 44f, 38f, 4f, 6.5f, col);
		}

		private static void DrawStar(Color[] px, int s, float cx, float cy, float rOut, float rIn, Color col)
		{
			for (int y = 0; y < s; y++)
			{
				for (int x = 0; x < s; x++)
				{
					float dx = x - cx, dy = y - cy;
					float dist = Mathf.Sqrt(dx * dx + dy * dy);
					if (dist > rOut) continue;
					float angle = Mathf.Atan2(dy, dx) + Mathf.PI * 0.5f;
					float sector = Mathf.Abs(Mathf.Cos(angle * 2.5f));
					float rLimit = Mathf.Lerp(rIn, rOut, sector);
					if (dist <= rLimit) px[y * s + x] = col;
				}
			}
		}
	}
}
