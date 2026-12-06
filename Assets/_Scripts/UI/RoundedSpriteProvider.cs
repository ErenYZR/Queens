using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Queens.UI
{
	/// <summary>
	/// Tüm UI kartları, butonlar, klavye tuşları ve kutucuklar için önbellekli 9-slice yuvarlatılmış dikdörtgen sprite üretir.
	/// </summary>
	public static class RoundedSpriteProvider
	{
		private static readonly Dictionary<int, Sprite> Cache = new Dictionary<int, Sprite>();
		private static readonly Dictionary<int, Sprite> BorderCache = new Dictionary<int, Sprite>();

		public static Sprite Get(int radius = 16)
		{
			radius = Mathf.Clamp(radius, 4, 28);
			if (Cache.TryGetValue(radius, out Sprite cached) && cached != null)
				return cached;

			const int size = 64;
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			tex.wrapMode = TextureWrapMode.Clamp;
			tex.filterMode = FilterMode.Bilinear;

			Color[] pixels = new Color[size * size];
			float r = radius;
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float dx = Mathf.Max(0f, Mathf.Max(r - x - 0.5f, x + 0.5f - (size - r)));
					float dy = Mathf.Max(0f, Mathf.Max(r - y - 0.5f, y + 0.5f - (size - r)));
					float dist = Mathf.Sqrt(dx * dx + dy * dy);
					float alpha = Mathf.Clamp01(r - dist + 0.5f);
					pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
				}
			}

			tex.SetPixels(pixels);
			tex.Apply();

			Vector4 border = new Vector4(radius, radius, radius, radius);
			Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
			Cache[radius] = sprite;
			return sprite;
		}

		public static void Apply(Image img, int radius = 16)
		{
			if (img == null) return;
			img.sprite = Get(radius);
			img.type = Image.Type.Sliced;
		}

		public static void Apply(Image img, Color color, int radius = 16)
		{
			if (img == null) return;
			img.sprite = Get(radius);
			img.type = Image.Type.Sliced;
			img.color = color;
		}

		public static Sprite GetBorder(int radius = 14, int thickness = 4)
		{
			radius = Mathf.Clamp(radius, 4, 24);
			thickness = Mathf.Clamp(thickness, 2, 10);
			int key = (radius << 8) | thickness;
			if (BorderCache.TryGetValue(key, out Sprite cached) && cached != null)
				return cached;

			const int size = 64;
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			tex.wrapMode = TextureWrapMode.Clamp;
			tex.filterMode = FilterMode.Bilinear;

			Color[] pixels = new Color[size * size];
			float r = radius;
			float innerR = Mathf.Max(2f, r - thickness);
			float innerOffset = thickness + innerR;

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float dx = Mathf.Max(0f, Mathf.Max(r - x - 0.5f, x + 0.5f - (size - r)));
					float dy = Mathf.Max(0f, Mathf.Max(r - y - 0.5f, y + 0.5f - (size - r)));
					float dist = Mathf.Sqrt(dx * dx + dy * dy);
					float outerAlpha = Mathf.Clamp01(r - dist + 0.5f);

					float idx = Mathf.Max(0f, Mathf.Max(innerOffset - x - 0.5f, x + 0.5f - (size - innerOffset)));
					float idy = Mathf.Max(0f, Mathf.Max(innerOffset - y - 0.5f, y + 0.5f - (size - innerOffset)));
					float innerDist = Mathf.Sqrt(idx * idx + idy * idy);
					float innerAlpha = Mathf.Clamp01(innerR - innerDist + 0.5f);

					float alpha = Mathf.Clamp01(outerAlpha - innerAlpha);
					pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
				}
			}

			tex.SetPixels(pixels);
			tex.Apply();

			int slice = Mathf.Max(radius, thickness + 4);
			Vector4 border = new Vector4(slice, slice, slice, slice);
			Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
			BorderCache[key] = sprite;
			return sprite;
		}

		public static void ApplyBorder(Image img, Color color, int radius = 14, int thickness = 4)
		{
			if (img == null) return;
			img.sprite = GetBorder(radius, thickness);
			img.type = Image.Type.Sliced;
			img.color = color;
		}

		private static Sprite _circleSprite;
		private static readonly Dictionary<int, Sprite> CircleBorderCache = new Dictionary<int, Sprite>();

		public static void ApplyCircle(Image img, Color color)
		{
			if (img == null) return;
			if (_circleSprite == null)
			{
				const int size = 256;
				Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
				{
					wrapMode = TextureWrapMode.Clamp,
					filterMode = FilterMode.Bilinear
				};
				Color[] pixels = new Color[size * size];
				float center = (size - 1) * 0.5f;
				float radius = size * 0.5f - 1.5f;
				for (int y = 0; y < size; y++)
				{
					for (int x = 0; x < size; x++)
					{
						float dist = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
						float alpha = Mathf.Clamp01(radius - dist + 0.8f);
						pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
					}
				}
				tex.SetPixels(pixels);
				tex.Apply();
				_circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
			}
			img.sprite = _circleSprite;
			img.type = Image.Type.Simple;
			img.preserveAspect = true;
			img.color = color;
		}

		public static void ApplyCircleBorder(Image img, Color color, int thickness = 6)
		{
			if (img == null) return;
			thickness = Mathf.Clamp(thickness, 2, 16);
			if (!CircleBorderCache.TryGetValue(thickness, out Sprite sprite) || sprite == null)
			{
				const int size = 256;
				Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
				{
					wrapMode = TextureWrapMode.Clamp,
					filterMode = FilterMode.Bilinear
				};
				Color[] pixels = new Color[size * size];
				float center = (size - 1) * 0.5f;
				float outerR = size * 0.5f - 1.5f;
				float innerR = outerR - thickness;
				for (int y = 0; y < size; y++)
				{
					for (int x = 0; x < size; x++)
					{
						float dist = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
						float outerAlpha = Mathf.Clamp01(outerR - dist + 0.8f);
						float innerAlpha = Mathf.Clamp01(innerR - dist + 0.8f);
						float alpha = Mathf.Clamp01(outerAlpha - innerAlpha);
						pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
					}
				}
				tex.SetPixels(pixels);
				tex.Apply();
				sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
				CircleBorderCache[thickness] = sprite;
			}
			img.sprite = sprite;
			img.type = Image.Type.Simple;
			img.preserveAspect = true;
			img.color = color;
		}
	}
}
