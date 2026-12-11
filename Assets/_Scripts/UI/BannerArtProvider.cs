using System.Collections.Generic;
using UnityEngine;

namespace Queens.UI
{
	/// <summary>
	/// Arkadaş ve sıralama satırları için Rocket League tarzı kompozisyonlu prosedürel flama görselleri üretir.
	/// </summary>
	public static class BannerArtProvider
	{
		private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

		public static Sprite GetBannerSprite(string bannerId)
		{
			if (string.IsNullOrEmpty(bannerId) || bannerId == "default")
				return null;

			if (Cache.TryGetValue(bannerId, out Sprite existing) && existing != null)
				return existing;

			Texture2D resTex = Resources.Load<Texture2D>($"Banners/{bannerId}");
			if (resTex != null)
			{
				Sprite resSp = Sprite.Create(resTex, new Rect(0, 0, resTex.width, resTex.height), new Vector2(0.5f, 0.5f), 100f);
				Cache[bannerId] = resSp;
				return resSp;
			}

			const int w = 512;
			const int h = 96;
			Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
			tex.filterMode = FilterMode.Bilinear;
			tex.wrapMode = TextureWrapMode.Clamp;

			Color[] px = new Color[w * h];
			for (int y = 0; y < h; y++)
			{
				float v = y / (float)(h - 1);
				for (int x = 0; x < w; x++)
				{
					float u = x / (float)(w - 1);
					Color c;
					switch (bannerId)
					{
						case "aurora":
						{
							// Kuzey göğü + sağda yükselen dağ silueti + dalgalı aurora perdesi
							c = Color.Lerp(new Color(0.04f, 0.09f, 0.16f, 0.98f), new Color(0.06f, 0.22f, 0.26f, 0.98f), u);
							float curtain = Mathf.Sin(u * 6.5f + v * 2.2f) * Mathf.Cos(u * 11f - v * 1.8f);
							float glow = Mathf.Clamp01(curtain * 0.65f + 0.35f) * Mathf.SmoothStep(0.15f, 0.95f, v);
							c = Color.Lerp(c, new Color(0.18f, 0.92f, 0.72f, 1f), glow * 0.42f * Mathf.SmoothStep(0.1f, 0.85f, u));
							float ridge = 0.22f + 0.14f * Mathf.Sin(u * 9f + 0.8f) + 0.07f * Mathf.Sin(u * 21f);
							if (v < ridge * u) c = new Color(0.02f, 0.05f, 0.09f, 0.98f);
							uint st = (uint)(x * 49979687 ^ y * 15485863);
							if (v > ridge && (st % 263) == 0) c = Color.Lerp(c, Color.white, 0.75f);
							break;
						}
						case "crimson":
						{
							// Koyu karbon zemin + sağdan gelen iki keskin ejderha/hız kesiği
							c = Color.Lerp(new Color(0.12f, 0.05f, 0.08f, 0.98f), new Color(0.24f, 0.07f, 0.10f, 0.98f), u);
							float slash1 = Mathf.Abs((u - 0.72f) * 2.4f + (v - 0.5f) * 0.75f);
							float slash2 = Mathf.Abs((u - 0.84f) * 2.4f + (v - 0.5f) * 0.75f);
							if (slash1 < 0.08f) c = Color.Lerp(c, new Color(0.96f, 0.32f, 0.26f, 1f), 0.72f);
							else if (slash1 < 0.16f) c = Color.Lerp(c, new Color(0.96f, 0.32f, 0.26f, 1f), 0.20f);
							if (slash2 < 0.05f) c = Color.Lerp(c, new Color(1.00f, 0.70f, 0.32f, 1f), 0.80f);
							break;
						}
						case "royal":
						{
							// Kadife mor gradyan + sağda büyük taç/mühür parıltısı
							c = Color.Lerp(new Color(0.09f, 0.06f, 0.20f, 0.98f), new Color(0.22f, 0.10f, 0.36f, 0.98f), u);
							float dx = (u - 0.84f) * 4.8f;
							float dy = v - 0.50f;
							float d = Mathf.Sqrt(dx * dx + dy * dy);
							float halo = Mathf.Exp(-d * d * 2.2f);
							c = Color.Lerp(c, new Color(0.78f, 0.48f, 1.00f, 1f), halo * 0.45f);
							// Sağda stilize taç silueti
							if (u > 0.76f && u < 0.92f && v > 0.26f && v < 0.76f)
							{
								float lu = (u - 0.76f) / 0.16f;
								float peak = v < 0.44f ? 1f : Mathf.Abs(Mathf.Sin(lu * Mathf.PI * 2.5f));
								if (v < 0.40f + peak * 0.32f)
									c = Color.Lerp(c, new Color(0.98f, 0.82f, 0.36f, 1f), 0.42f);
							}
							break;
						}
						case "sunset":
						{
							// Sağda ufukta batan dev retro güneş + dağ silueti
							c = Color.Lerp(new Color(0.14f, 0.07f, 0.16f, 0.98f), new Color(0.36f, 0.15f, 0.12f, 0.98f), u);
							float dx = (u - 0.82f) * 4.5f;
							float dy = v - 0.42f;
							float dist = Mathf.Sqrt(dx * dx + dy * dy);
							if (dist < 0.36f && (v > 0.30f || (y % 6) > 1))
								c = Color.Lerp(new Color(1.00f, 0.82f, 0.28f, 1f), new Color(0.98f, 0.34f, 0.28f, 1f), 1f - v);
							else
								c = Color.Lerp(c, new Color(1.00f, 0.56f, 0.22f, 1f), Mathf.Exp(-dist * dist * 1.8f) * 0.35f);
							if (v < 0.22f) c = Color.Lerp(new Color(0.07f, 0.04f, 0.10f, 0.98f), c, 0.25f);
							break;
						}
						case "cosmic":
						{
							// Uzay derinliği + sağda halkalı gezegen ve altın yıldızlar
							c = Color.Lerp(new Color(0.05f, 0.06f, 0.13f, 0.98f), new Color(0.14f, 0.11f, 0.22f, 0.98f), u);
							float dx = (u - 0.83f) * 5.0f;
							float dy = v - 0.52f;
							float pd = Mathf.Sqrt(dx * dx + dy * dy);
							if (pd < 0.26f)
								c = Color.Lerp(new Color(0.96f, 0.78f, 0.34f, 1f), new Color(0.45f, 0.28f, 0.14f, 1f), pd / 0.26f);
							// Eğik gezegen halkası
							float ringDist = Mathf.Abs(dy * 1.8f - dx * 0.55f);
							float ringLen = Mathf.Sqrt(dx * dx + dy * dy);
							if (ringDist < 0.09f && ringLen > 0.24f && ringLen < 0.56f)
								c = Color.Lerp(c, new Color(1.00f, 0.88f, 0.48f, 1f), 0.75f);
							uint st = (uint)(x * 73856093 ^ y * 19349663);
							if ((st % 191) == 0) c = Color.Lerp(c, new Color(1f, 0.94f, 0.65f, 1f), 0.85f);
							break;
						}
						case "sakura":
						{
							// Akşam erik göğü + organik kiraz ağacı dalı, 5 yapraklı sakura çiçekleri ve uçuşan taçyapraklar
							c = Color.Lerp(new Color(0.16f, 0.07f, 0.18f, 0.98f), new Color(0.36f, 0.14f, 0.27f, 0.98f), u);
							// Ana dal + 2 yan dal
							float mainY = 0.78f - (u - 0.50f) * 0.42f + 0.04f * Mathf.Sin(u * 14f);
							float twig1Y = mainY - 0.18f * Mathf.Clamp01((0.86f - u) * 4f);
							float twig2Y = mainY + 0.14f * Mathf.Clamp01((0.76f - u) * 4f);
							if ((u > 0.48f && Mathf.Abs(v - mainY) < 0.028f * (1.2f - (1f - u))) ||
								(u > 0.62f && u < 0.86f && Mathf.Abs(v - twig1Y) < 0.016f) ||
								(u > 0.56f && u < 0.76f && Mathf.Abs(v - twig2Y) < 0.014f))
								c = new Color(0.15f, 0.07f, 0.10f, 1f);

							// 5 taçyapraklı sakura çiçekleri
							Vector2[] blossoms = {
								new Vector2(0.88f, 0.62f), new Vector2(0.79f, 0.72f),
								new Vector2(0.71f, 0.48f), new Vector2(0.62f, 0.66f),
								new Vector2(0.84f, 0.34f), new Vector2(0.54f, 0.56f)
							};
							for (int b = 0; b < blossoms.Length; b++)
							{
								float dx = (u - blossoms[b].x) * (w / (float)h);
								float dy = v - blossoms[b].y;
								float rad = Mathf.Sqrt(dx * dx + dy * dy);
								float ang = Mathf.Atan2(dy, dx) + b * 0.7f;
								float petalShape = 0.11f + 0.045f * Mathf.Cos(5f * ang);
								if (rad < petalShape)
								{
									Color pCol = (rad < 0.035f)
										? new Color(1.00f, 0.88f, 0.56f, 1f)
										: Color.Lerp(new Color(1.00f, 0.82f, 0.92f, 1f), new Color(0.98f, 0.48f, 0.72f, 1f), rad / petalShape);
									c = Color.Lerp(c, pCol, 0.92f);
								}
							}

							// Sola doğru süzülen taçyapraklar
							Vector2[] petals = {
								new Vector2(0.42f, 0.70f), new Vector2(0.34f, 0.38f),
								new Vector2(0.24f, 0.62f), new Vector2(0.15f, 0.30f), new Vector2(0.47f, 0.25f)
							};
							for (int p = 0; p < petals.Length; p++)
							{
								float dx = (u - petals[p].x) * (w / (float)h);
								float dy = v - petals[p].y;
								if (dx * dx * 1.4f + dy * dy * 2.8f < 0.0045f)
									c = Color.Lerp(c, new Color(1.00f, 0.72f, 0.86f, 1f), 0.75f);
							}
							break;
						}
						case "glacier":
						{
							// Kutup mavisi + sağda keskin kristal buz dağları
							c = Color.Lerp(new Color(0.05f, 0.13f, 0.22f, 0.98f), new Color(0.11f, 0.28f, 0.40f, 0.98f), u);
							float p1 = 0.82f - Mathf.Abs(u - 0.82f) * 5.2f;
							float p2 = 0.64f - Mathf.Abs(u - 0.72f) * 4.8f;
							float peak = Mathf.Max(p1, p2);
							if (v < peak && u > 0.58f)
							{
								bool leftLit = (u < 0.82f && p1 >= p2) || (u < 0.72f && p2 > p1);
								c = leftLit ? new Color(0.46f, 0.86f, 0.98f, 0.95f) : new Color(0.14f, 0.36f, 0.52f, 0.98f);
							}
							break;
						}
						case "emerald_grid":
						{
							// Zümrüt vadi: parlayan zümrüt kristali ve ateşböcekleri
							c = Color.Lerp(new Color(0.03f, 0.12f, 0.09f, 0.98f), new Color(0.07f, 0.26f, 0.18f, 0.98f), u);
							float aspect = w / (float)h;
							float dx = Mathf.Abs(u - 0.83f) * aspect;
							float dy = Mathf.Abs(v - 0.50f);
							float crystal = dx * 1.15f + dy * 0.85f;
							c = Color.Lerp(c, new Color(0.26f, 0.96f, 0.58f, 1f), Mathf.Exp(-crystal * crystal * 5f) * 0.32f);
							if (crystal < 0.34f)
							{
								float facet = (u > 0.83f ? 0.45f : 0.85f) * (v > 0.50f ? 1.0f : 0.70f);
								c = Color.Lerp(c, new Color(0.32f, 0.96f, 0.62f, 1f), facet * 0.82f);
							}
							Vector2[] fireflies = { new Vector2(0.45f, 0.68f), new Vector2(0.58f, 0.32f), new Vector2(0.70f, 0.74f), new Vector2(0.32f, 0.44f), new Vector2(0.93f, 0.66f) };
							for (int f = 0; f < fireflies.Length; f++)
							{
								float fx = (u - fireflies[f].x) * aspect;
								float fy = v - fireflies[f].y;
								float fd = Mathf.Sqrt(fx * fx + fy * fy);
								c = Color.Lerp(c, new Color(0.65f, 1.00f, 0.76f, 1f), Mathf.Exp(-fd * fd * 140f) * 0.9f);
							}
							break;
						}
						case "neon_pulse":
						{
							// Yumuşak neon cyan-magenta aura ve sağda parlak enerji halkası
							c = Color.Lerp(new Color(0.05f, 0.06f, 0.16f, 0.98f), new Color(0.13f, 0.07f, 0.24f, 0.98f), u);
							float fade = Mathf.SmoothStep(0.10f, 0.70f, u);
							float arc1 = Mathf.Abs(v - (0.50f + 0.22f * Mathf.Sin(u * 5.2f)));
							float arc2 = Mathf.Abs(v - (0.50f - 0.18f * Mathf.Sin(u * 5.2f + 0.7f)));
							c = Color.Lerp(c, new Color(0.20f, 0.94f, 0.98f, 1f), Mathf.Exp(-arc1 * arc1 * 180f) * 0.72f * fade);
							c = Color.Lerp(c, new Color(0.96f, 0.36f, 0.84f, 1f), Mathf.Exp(-arc2 * arc2 * 220f) * 0.65f * fade);
							break;
						}
						case "obsidian":
						{
							// Fırçalanmış koyu titanyum + yumuşak gümüş ışık kırılması
							c = Color.Lerp(new Color(0.06f, 0.07f, 0.09f, 0.98f), new Color(0.14f, 0.16f, 0.20f, 0.98f), u);
							float blade = Mathf.Abs((u - 0.80f) * 2.1f - (v - 0.5f) * 0.85f);
							c = Color.Lerp(c, new Color(0.84f, 0.90f, 0.98f, 1f), Mathf.Exp(-blade * blade * 95f) * 0.62f);
							c = Color.Lerp(c, new Color(0.55f, 0.64f, 0.78f, 1f), Mathf.Exp(-blade * blade * 12f) * 0.24f);
							break;
						}
						case "astral":
						{
							// Gece göğü + parlak Hilal ve 4 köşeli parlayan yıldızlar
							c = Color.Lerp(new Color(0.05f, 0.05f, 0.15f, 0.98f), new Color(0.13f, 0.10f, 0.28f, 0.98f), u);
							float aspect = w / (float)h;
							float mx = (u - 0.84f) * aspect;
							float my = v - 0.52f;
							float outerMoon = Mathf.Sqrt(mx * mx + my * my);
							float innerMoon = Mathf.Sqrt((mx - 0.13f) * (mx - 0.13f) + (my - 0.06f) * (my - 0.06f));
							// Hilal etrafı yumuşak hale
							c = Color.Lerp(c, new Color(0.95f, 0.82f, 0.42f, 1f), Mathf.Exp(-outerMoon * outerMoon * 4.5f) * 0.25f);
							if (outerMoon < 0.34f && innerMoon > 0.27f)
								c = Color.Lerp(c, new Color(1.00f, 0.90f, 0.52f, 1f), 0.95f);

							// 4 köşeli büyük yıldızlar
							Vector2[] stars = { new Vector2(0.74f, 0.68f), new Vector2(0.66f, 0.34f), new Vector2(0.56f, 0.72f), new Vector2(0.92f, 0.28f) };
							for (int s = 0; s < stars.Length; s++)
							{
								float sx = (u - stars[s].x) * aspect;
								float sy = v - stars[s].y;
								float sr = Mathf.Sqrt(sx * sx + sy * sy);
								float flare = Mathf.Exp(-(Mathf.Abs(sx) * 18f + Mathf.Abs(sy) * 4f)) + Mathf.Exp(-(Mathf.Abs(sy) * 18f + Mathf.Abs(sx) * 4f));
								if (sr < 0.18f)
									c = Color.Lerp(c, new Color(1f, 0.95f, 0.72f, 1f), Mathf.Clamp01(flare * 0.85f));
							}
							uint st = (uint)(x * 91827364 ^ y * 31415927);
							if ((st % 157) == 0) c = Color.Lerp(c, new Color(1f, 0.96f, 0.80f, 1f), 0.80f);
							break;
						}
						case "volcano":
						{
							// Bazalt siyahı + sağda parlayan volkan krateri parıltısı ve yumuşak kor kıvılcımları
							c = Color.Lerp(new Color(0.08f, 0.04f, 0.05f, 0.98f), new Color(0.20f, 0.06f, 0.04f, 0.98f), u);
							float dx = (u - 0.84f) * (w / (float)h);
							float dy = v - 0.15f;
							float glow = Mathf.Exp(-(dx * dx + dy * dy) * 1.8f);
							c = Color.Lerp(c, new Color(1.00f, 0.42f, 0.12f, 1f), glow * 0.55f);
							float peak = 0.58f - Mathf.Abs(u - 0.84f) * 4.4f;
							if (v < peak && u > 0.66f)
								c = Color.Lerp(new Color(0.04f, 0.02f, 0.03f, 0.98f), new Color(0.95f, 0.34f, 0.10f, 1f), Mathf.SmoothStep(0.35f, 0.60f, v) * 0.5f);
							uint st = (uint)(x * 83492791 ^ y * 19349663);
							if (u > 0.50f && (st % 211) == 0) c = Color.Lerp(c, new Color(1.00f, 0.78f, 0.28f, 1f), 0.85f);
							break;
						}
						case "cyber_wave":
						{
							// Synthwave mor-lacivert + yumuşak neon ufuk parıltısı
							c = Color.Lerp(new Color(0.08f, 0.04f, 0.16f, 0.98f), new Color(0.20f, 0.06f, 0.30f, 0.98f), u);
							float fade = Mathf.SmoothStep(0.10f, 0.70f, u);
							float hor = Mathf.Abs(v - 0.34f);
							c = Color.Lerp(c, new Color(0.98f, 0.30f, 0.88f, 1f), Mathf.Exp(-hor * hor * 220f) * 0.78f * fade);
							float wave = Mathf.Abs(v - (0.60f + 0.14f * Mathf.Sin(u * 10f)));
							c = Color.Lerp(c, new Color(0.24f, 0.94f, 0.98f, 1f), Mathf.Exp(-wave * wave * 240f) * 0.72f * fade);
							break;
						}
						case "forest_mist":
						{
							// Zümrüt orman: dolunay, sis ve katmanlı çam ağacı silüetleri
							c = Color.Lerp(new Color(0.04f, 0.10f, 0.10f, 0.98f), new Color(0.08f, 0.22f, 0.18f, 0.98f), u);
							float aspect = w / (float)h;
							float mx = (u - 0.84f) * aspect;
							float my = v - 0.68f;
							float mr = Mathf.Sqrt(mx * mx + my * my);
							c = Color.Lerp(c, new Color(0.78f, 0.98f, 0.86f, 1f), Mathf.Exp(-mr * mr * 6f) * 0.32f);
							if (mr < 0.18f) c = Color.Lerp(c, new Color(0.90f, 1.00f, 0.94f, 1f), 0.88f);

							// Çam ağaçları (katmanlı koniler)
							float[] treeX = { 0.52f, 0.60f, 0.68f, 0.76f, 0.83f, 0.91f };
							float[] treeH = { 0.42f, 0.58f, 0.48f, 0.66f, 0.52f, 0.62f };
							for (int t = 0; t < treeX.Length; t++)
							{
								float dx = Mathf.Abs(u - treeX[t]) * aspect;
								float hTree = treeH[t];
								if (v < hTree)
								{
									float tier = Mathf.Repeat((hTree - v) * 3.2f, 1f);
									float halfW = (0.06f + (hTree - v) * 0.22f) * (0.55f + 0.45f * tier);
									if (dx < halfW)
										c = Color.Lerp(c, new Color(0.02f, 0.07f, 0.05f, 0.98f), 0.94f);
								}
							}
							break;
						}
						case "lightning":
						{
							// Fırtına laciverti + yumuşak elektrik parıltılı şimşek
							c = Color.Lerp(new Color(0.05f, 0.07f, 0.16f, 0.98f), new Color(0.11f, 0.16f, 0.32f, 0.98f), u);
							float zig = 0.80f + (v > 0.66f ? (v - 0.66f) * 0.26f : (v > 0.33f ? -(v - 0.33f) * 0.38f : (v * 0.28f)));
							float d = Mathf.Abs(u - zig);
							c = Color.Lerp(c, new Color(0.32f, 0.74f, 1.00f, 1f), Mathf.Exp(-d * d * 450f) * 0.55f);
							c = Color.Lerp(c, new Color(0.82f, 0.96f, 1.00f, 1f), Mathf.Exp(-d * d * 3600f) * 0.92f);
							break;
						}
						case "phoenix":
						{
							// Koyu kızıl + yumuşak altın-turuncu kanat parıltısı
							c = Color.Lerp(new Color(0.14f, 0.04f, 0.06f, 0.98f), new Color(0.28f, 0.09f, 0.07f, 0.98f), u);
							float fade = Mathf.SmoothStep(0.12f, 0.74f, u);
							for (int f = 0; f < 3; f++)
							{
								float arc = Mathf.Abs(v - (0.24f + f * 0.19f + 0.22f * Mathf.Pow(u, 1.6f)));
								Color wCol = f == 2 ? new Color(1.00f, 0.84f, 0.34f, 1f) : new Color(0.98f, 0.46f, 0.18f, 1f);
								c = Color.Lerp(c, wCol, Mathf.Exp(-arc * arc * 220f) * 0.78f * fade);
							}
							break;
						}
						case "diamond":
						{
							// Safir lacivert + sağda keskin elmas prizma parıltısı
							c = Color.Lerp(new Color(0.05f, 0.10f, 0.20f, 0.98f), new Color(0.12f, 0.24f, 0.38f, 0.98f), u);
							float dx = Mathf.Abs(u - 0.83f) * 5.0f;
							float dy = Mathf.Abs(v - 0.50f);
							float dmd = dx + dy;
							if (dmd < 0.42f)
							{
								float shade = (u > 0.83f ? 0.55f : 0.85f) * (v > 0.50f ? 1.0f : 0.75f);
								c = Color.Lerp(c, new Color(0.72f, 0.96f, 1.00f, 1f), shade * 0.65f);
							}
							break;
						}
						default:
							c = new Color(0.14f, 0.16f, 0.28f, 0.95f);
							break;
					}

					// Yumuşak köşe yuvarlama
					int r = 14;
					int cx = x < r ? r - x : (x >= w - r ? x - (w - 1 - r) : 0);
					int cy = y < r ? r - y : (y >= h - r ? y - (h - 1 - r) : 0);
					if (cx > 0 && cy > 0 && (cx * cx + cy * cy) > r * r)
						c.a = 0f;

					px[y * w + x] = c;
				}
			}

			tex.SetPixels(px);
			tex.Apply();
			Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
			Cache[bannerId] = sp;
			return sp;
		}
	}
}
