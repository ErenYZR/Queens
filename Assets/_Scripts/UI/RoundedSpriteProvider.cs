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
	}
}
