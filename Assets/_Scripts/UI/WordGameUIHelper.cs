using System;
using System.Threading;
using Queens.Wordle.Model;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Queens.UI
{
	public enum GameHowToType
	{
		Queens,
		Patches,
		Wordle,
		MiddleWord,
		WordLadder,
		WordWheel,
		Sudoku,
		Flow
	}

	public sealed class DictionaryModalView
	{
		public GameObject Root;
		public TextMeshProUGUI Title;
		public TextMeshProUGUI Body;
		public TextMeshProUGUI CloseButtonText;
	}

	/// <summary>
	/// Kelime oyunları ve Queens arasındaki ortak buton, sözlük modalı ve "Nasıl Oynanır?" penceresi yardımcılarını sağlar.
	/// </summary>
	public static class WordGameUIHelper
	{
		private static TMP_FontAsset _cachedBoldFont;
		private static Sprite _cachedGearSprite;

		public static Sprite GetGearSprite()
		{
			if (_cachedGearSprite != null) return _cachedGearSprite;
			const int size = 64;
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			tex.wrapMode = TextureWrapMode.Clamp;
			tex.filterMode = FilterMode.Bilinear;
			Color[] pixels = new Color[size * size];
			float cx = (size - 1) * 0.5f;
			float cy = (size - 1) * 0.5f;

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float dx = x - cx;
					float dy = y - cy;
					float r = Mathf.Sqrt(dx * dx + dy * dy);
					float angle = Mathf.Atan2(dy, dx);
					float toothWave = Mathf.Cos(angle * 8f);
					float outerR = 20.5f + Mathf.Clamp(toothWave * 4.2f, -3.2f, 3.8f);
					float innerHoleR = 8.2f;

					float outerAlpha = Mathf.Clamp01(outerR - r + 0.8f);
					float innerAlpha = Mathf.Clamp01(r - innerHoleR + 0.8f);
					float a = outerAlpha * innerAlpha;
					pixels[y * size + x] = new Color(1f, 1f, 1f, a);
				}
			}
			tex.SetPixels(pixels);
			tex.Apply();
			_cachedGearSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
			return _cachedGearSprite;
		}

		public static void ApplyGearIcon(GameObject btnObj, float iconSize = 46f)
		{
			if (btnObj == null) return;
			TextMeshProUGUI tmp = btnObj.GetComponentInChildren<TextMeshProUGUI>(true);
			if (tmp != null) tmp.text = string.Empty;

			Transform existing = btnObj.transform.Find("GearIcon");
			GameObject iconObj = existing != null ? existing.gameObject : new GameObject("GearIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			if (existing == null) iconObj.transform.SetParent(btnObj.transform, false);

			RectTransform rt = iconObj.GetComponent<RectTransform>();
			rt.anchorMin = new Vector2(0.5f, 0.5f);
			rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = Vector2.zero;
			rt.sizeDelta = new Vector2(iconSize, iconSize);

			Image img = iconObj.GetComponent<Image>();
			img.sprite = GetGearSprite();
			img.color = ThemeManager.CurrentTheme.ButtonText;
			img.raycastTarget = false;
		}

		private static Sprite _shuffleSprite;

		public static Sprite GetShuffleSprite()
		{
			if (_shuffleSprite != null) return _shuffleSprite;

			const int size = 64;
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
			{
				filterMode = FilterMode.Bilinear,
				wrapMode = TextureWrapMode.Clamp
			};

			Color32 clear = new Color32(0, 0, 0, 0);
			Color32[] pixels = new Color32[size * size];
			for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

			void DrawDisk(float cx, float cy, float r)
			{
				int minX = Mathf.Max(0, Mathf.FloorToInt(cx - r - 1));
				int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(cx + r + 1));
				int minY = Mathf.Max(0, Mathf.FloorToInt(cy - r - 1));
				int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(cy + r + 1));
				for (int py = minY; py <= maxY; py++)
				{
					for (int px = minX; px <= maxX; px++)
					{
						float dist = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
						float alpha = Mathf.Clamp01(r + 0.7f - dist);
						if (alpha > 0f)
						{
							byte a = (byte)Mathf.RoundToInt(alpha * 255f);
							int idx = py * size + px;
							if (a > pixels[idx].a)
								pixels[idx] = new Color32(255, 255, 255, a);
						}
					}
				}
			}

			void DrawSegment(Vector2 a, Vector2 b, float thickness)
			{
				float dist = Vector2.Distance(a, b);
				int steps = Mathf.Max(2, Mathf.CeilToInt(dist * 2f));
				for (int s = 0; s <= steps; s++)
				{
					Vector2 p = Vector2.Lerp(a, b, s / (float)steps);
					DrawDisk(p.x, p.y, thickness);
				}
			}

			// Üstten alta & alttan üste iki çapraz ok
			float t = 3.2f;
			// Yol 1: sol-alt (12, 20) -> (26, 20) -> (38, 44) -> sağ-üst (52, 44)
			DrawSegment(new Vector2(12f, 20f), new Vector2(24f, 20f), t);
			DrawSegment(new Vector2(24f, 20f), new Vector2(40f, 44f), t);
			DrawSegment(new Vector2(40f, 44f), new Vector2(51f, 44f), t);
			// Sağ-üst ok ucu
			DrawSegment(new Vector2(52f, 44f), new Vector2(44f, 51f), t);
			DrawSegment(new Vector2(52f, 44f), new Vector2(44f, 37f), t);

			// Yol 2: sol-üst (12, 44) -> (24, 44) -> (40, 20) -> sağ-alt (52, 20)
			DrawSegment(new Vector2(12f, 44f), new Vector2(24f, 44f), t);
			DrawSegment(new Vector2(24f, 44f), new Vector2(40f, 20f), t);
			DrawSegment(new Vector2(40f, 20f), new Vector2(51f, 20f), t);
			// Sağ-alt ok ucu
			DrawSegment(new Vector2(52f, 20f), new Vector2(44f, 27f), t);
			DrawSegment(new Vector2(52f, 20f), new Vector2(44f, 13f), t);

			tex.SetPixels32(pixels);
			tex.Apply();
			_shuffleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
			return _shuffleSprite;
		}

		public static void ApplyShuffleIcon(GameObject btnObj, float iconSize = 44f)
		{
			if (btnObj == null) return;
			TextMeshProUGUI tmp = btnObj.GetComponentInChildren<TextMeshProUGUI>(true);
			if (tmp != null) tmp.text = string.Empty;

			Transform existing = btnObj.transform.Find("ShuffleIcon");
			GameObject iconObj = existing != null ? existing.gameObject : new GameObject("ShuffleIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			if (existing == null) iconObj.transform.SetParent(btnObj.transform, false);

			RectTransform rt = iconObj.GetComponent<RectTransform>();
			rt.anchorMin = new Vector2(0.5f, 0.5f);
			rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = Vector2.zero;
			rt.sizeDelta = new Vector2(iconSize, iconSize);

			Image img = iconObj.GetComponent<Image>();
			img.sprite = GetShuffleSprite();
			img.color = ThemeManager.CurrentTheme.ButtonText;
			img.raycastTarget = false;
		}

		private static Sprite _eyeSprite;

		public static Sprite GetEyeSprite()
		{
			if (_eyeSprite != null) return _eyeSprite;

			const int size = 64;
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
			{
				filterMode = FilterMode.Bilinear,
				wrapMode = TextureWrapMode.Clamp
			};

			Color32 clear = new Color32(0, 0, 0, 0);
			Color32 white = new Color32(255, 255, 255, 255);
			Color32[] pixels = new Color32[size * size];
			for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

			for (int py = 0; py < size; py++)
			{
				for (int px = 0; px < size; px++)
				{
					float nx = (px - 31.5f) / 23.5f;
					if (Mathf.Abs(nx) <= 1f)
					{
						float curve = 14f * (1f - nx * nx);
						float upper = 31.5f + curve;
						float lower = 31.5f - curve;
						if (Mathf.Abs(py - upper) <= 2.3f || Mathf.Abs(py - lower) <= 2.3f)
							pixels[py * size + px] = white;
					}

					float dx = px - 31.5f;
					float dy = py - 31.5f;
					float dist = Mathf.Sqrt(dx * dx + dy * dy);
					if ((dist >= 6.8f && dist <= 9.6f) || dist <= 4.0f)
						pixels[py * size + px] = white;
				}
			}

			tex.SetPixels32(pixels);
			tex.Apply();
			_eyeSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
			return _eyeSprite;
		}

		public static void ApplyEyeIcon(GameObject btnObj, float iconSize = 40f)
		{
			if (btnObj == null) return;
			Transform existing = btnObj.transform.Find("EyeIcon");
			GameObject iconObj = existing != null ? existing.gameObject : new GameObject("EyeIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			if (existing == null) iconObj.transform.SetParent(btnObj.transform, false);

			RectTransform rt = iconObj.GetComponent<RectTransform>();
			rt.anchorMin = new Vector2(0.5f, 0.5f);
			rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = Vector2.zero;
			rt.sizeDelta = new Vector2(iconSize, iconSize);

			Image img = iconObj.GetComponent<Image>();
			img.sprite = GetEyeSprite();
			img.color = ThemeManager.CurrentTheme.ButtonText;
			img.raycastTarget = false;
		}

		public static TMP_FontAsset GetSharedBoldFont(TMP_FontAsset fallback = null)
		{
			if (_cachedBoldFont != null) return _cachedBoldFont;

			Font modernFont = Resources.Load<Font>("Fonts/ModernUI-Bold");
			if (modernFont != null)
			{
				_cachedBoldFont = TMP_FontAsset.CreateFontAsset(modernFont);
				if (_cachedBoldFont != null)
				{
					_cachedBoldFont.TryAddCharacters("ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZabcçdefgğhıijklmnoöprsştuüvyz0123456789.,:/-!?()→↑↓▲▼←⌫ ");
					if (TMP_Settings.defaultFontAsset != null)
					{
						_cachedBoldFont.fallbackFontAssetTable ??= new System.Collections.Generic.List<TMP_FontAsset>();
						_cachedBoldFont.fallbackFontAssetTable.Add(TMP_Settings.defaultFontAsset);
					}
				}
			}

			return _cachedBoldFont != null ? _cachedBoldFont : fallback;
		}
		public static GameObject CreateStyledButton(
			Transform parent,
			string name,
			string label,
			TMP_FontAsset font,
			Vector2 anchor,
			Vector2 anchoredPos,
			Vector2 sizeDelta,
			UnityAction onClick,
			float fontSize = 26f)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button));
			obj.transform.SetParent(parent, false);

			RectTransform rt = obj.GetComponent<RectTransform>();
			rt.anchorMin = anchor;
			rt.anchorMax = anchor;
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = anchoredPos;
			rt.sizeDelta = sizeDelta;

			RoundedSpriteProvider.Apply(obj.GetComponent<Image>(), theme.ButtonBg, 16);
			Outline outline = obj.GetComponent<Outline>();
			outline.effectColor = theme.ButtonBorder;
			outline.effectDistance = new Vector2(2f, 2f);

			obj.GetComponent<Button>().onClick.AddListener(onClick);

			GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			txtObj.transform.SetParent(obj.transform, false);
			RectTransform trt = txtObj.GetComponent<RectTransform>();
			trt.anchorMin = Vector2.zero;
			trt.anchorMax = Vector2.one;
			trt.offsetMin = new Vector2(8f, 4f);
			trt.offsetMax = new Vector2(-8f, -4f);

			TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
			if (font != null) tmp.font = font;
			tmp.text = label;
			tmp.fontSize = fontSize;
			tmp.fontStyle = FontStyles.Bold;
			tmp.alignment = TextAlignmentOptions.Center;
			tmp.color = theme.ButtonText;
			tmp.raycastTarget = false;

			return obj;
		}

		public static DictionaryModalView CreateDictionaryModal(Transform parent, string modalName, TMP_FontAsset font, Action onClose)
		{
			GameObject modalObj = new GameObject(modalName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			modalObj.transform.SetParent(parent, false);
			RectTransform mRect = modalObj.GetComponent<RectTransform>();
			mRect.anchorMin = Vector2.zero;
			mRect.anchorMax = Vector2.one;
			mRect.offsetMin = new Vector2(-300f, -400f);
			mRect.offsetMax = new Vector2(300f, 400f);
			modalObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
			modalObj.GetComponent<Button>().onClick.AddListener(() => onClose?.Invoke());

			GameObject cardObj = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			cardObj.transform.SetParent(modalObj.transform, false);
			RectTransform cRect = cardObj.GetComponent<RectTransform>();
			cRect.anchorMin = new Vector2(0.5f, 0.5f);
			cRect.anchorMax = new Vector2(0.5f, 0.5f);
			cRect.sizeDelta = new Vector2(780f, 700f);
			RoundedSpriteProvider.Apply(cardObj.GetComponent<Image>(), new Color(0.11f, 0.09f, 0.14f, 0.97f), 20);
			Outline ol = cardObj.GetComponent<Outline>();
			ol.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.85f);
			ol.effectDistance = new Vector2(3f, 3f);

			GameObject tObj = new GameObject("DictTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			tObj.transform.SetParent(cardObj.transform, false);
			RectTransform tRect = tObj.GetComponent<RectTransform>();
			tRect.anchorMin = new Vector2(0f, 1f);
			tRect.anchorMax = new Vector2(1f, 1f);
			tRect.pivot = new Vector2(0.5f, 1f);
			tRect.anchoredPosition = new Vector2(0f, -24f);
			tRect.sizeDelta = new Vector2(-48f, 74f);
			TextMeshProUGUI titleTmp = tObj.GetComponent<TextMeshProUGUI>();
			if (font != null) titleTmp.font = font;
			titleTmp.fontSize = 42f;
			titleTmp.fontStyle = FontStyles.Bold;
			titleTmp.alignment = TextAlignmentOptions.Center;
			titleTmp.color = new Color(0.95f, 0.80f, 0.48f, 1f);

			GameObject bObj = new GameObject("DictBody", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			bObj.transform.SetParent(cardObj.transform, false);
			RectTransform bRect = bObj.GetComponent<RectTransform>();
			bRect.anchorMin = Vector2.zero;
			bRect.anchorMax = Vector2.one;
			bRect.offsetMin = new Vector2(36f, 120f);
			bRect.offsetMax = new Vector2(-36f, -110f);
			TextMeshProUGUI bodyTmp = bObj.GetComponent<TextMeshProUGUI>();
			if (font != null) bodyTmp.font = font;
			bodyTmp.fontSize = 27f;
			bodyTmp.alignment = TextAlignmentOptions.TopLeft;
			bodyTmp.textWrappingMode = TextWrappingModes.Normal;
			bodyTmp.color = new Color(0.95f, 0.94f, 0.90f, 1f);

			GameObject closeBtn = CreateStyledButton(
				cardObj.transform,
				"CloseDictBtn",
				ThemeManager.IsTurkish ? "Kapat" : "Close",
				font,
				new Vector2(0.5f, 0f),
				new Vector2(0f, 60f),
				new Vector2(280f, 76f),
				() => onClose?.Invoke(),
				28f);

			modalObj.SetActive(false);

			return new DictionaryModalView
			{
				Root = modalObj,
				Title = titleTmp,
				Body = bodyTmp,
				CloseButtonText = closeBtn.GetComponentInChildren<TextMeshProUGUI>(true)
			};
		}

		public static async void OpenDictionaryLookup(
			DictionaryModalView modal,
			WordleDictionaryService service,
			string word,
			WordleLanguage language,
			Func<CancellationToken> resetAndGetToken)
		{
			if (modal == null || modal.Root == null || service == null || string.IsNullOrEmpty(word))
				return;

			CancellationToken token = resetAndGetToken != null ? resetAndGetToken() : CancellationToken.None;
			modal.Root.SetActive(true);
			modal.Root.transform.SetAsLastSibling();
			modal.Title.text = word;
			modal.Body.text = language == WordleLanguage.TR ? "Sözlükten anlam yükleniyor..." : "Loading definition...";
			if (modal.CloseButtonText != null)
				modal.CloseButtonText.text = ThemeManager.IsTurkish ? "Kapat" : "Close";

			string definition = await service.GetDefinitionAsync(word, language, token);
			if (!token.IsCancellationRequested && modal.Root != null && modal.Root.activeSelf)
			{
				modal.Body.text = string.IsNullOrEmpty(definition)
					? (language == WordleLanguage.TR ? "Anlam bulunamadı." : "No definition found.")
					: definition;
			}
		}

		public static void ShowHowToPlay(Transform parent, GameHowToType gameType, TMP_FontAsset font, Sprite queenSprite = null)
		{
			if (parent == null) return;

			Transform existing = parent.Find("HowToPlayModal");
			GameObject modalObj;
			if (existing != null)
			{
				modalObj = existing.gameObject;
			}
			else
			{
				modalObj = new GameObject("HowToPlayModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
				modalObj.transform.SetParent(parent, false);
				RectTransform mRect = modalObj.GetComponent<RectTransform>();
				mRect.anchorMin = Vector2.zero;
				mRect.anchorMax = Vector2.one;
				mRect.offsetMin = new Vector2(-300f, -400f);
				mRect.offsetMax = new Vector2(300f, 400f);
				modalObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
				modalObj.GetComponent<Button>().onClick.AddListener(() => modalObj.SetActive(false));

				GameObject cardObj = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
				cardObj.transform.SetParent(modalObj.transform, false);
				RectTransform cRect = cardObj.GetComponent<RectTransform>();
				cRect.anchorMin = new Vector2(0.5f, 0.5f);
				cRect.anchorMax = new Vector2(0.5f, 0.5f);
				cRect.sizeDelta = new Vector2(920f, 1040f);
				RoundedSpriteProvider.Apply(cardObj.GetComponent<Image>(), new Color(0.11f, 0.09f, 0.14f, 1f), 22);
				Outline ol = cardObj.GetComponent<Outline>();
				ol.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.85f);
				ol.effectDistance = new Vector2(3f, 3f);

				GameObject tObj = new GameObject("HowToTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				tObj.transform.SetParent(cardObj.transform, false);
				RectTransform tRect = tObj.GetComponent<RectTransform>();
				tRect.anchorMin = new Vector2(0f, 1f);
				tRect.anchorMax = new Vector2(1f, 1f);
				tRect.pivot = new Vector2(0.5f, 1f);
				tRect.anchoredPosition = new Vector2(0f, -24f);
				tRect.sizeDelta = new Vector2(-48f, 70f);
				TextMeshProUGUI titleTmp = tObj.GetComponent<TextMeshProUGUI>();
				if (font != null) titleTmp.font = font;
				titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
				titleTmp.enableAutoSizing = true;
				titleTmp.fontSizeMin = 30f;
				titleTmp.fontSizeMax = 46f;
				titleTmp.fontStyle = FontStyles.Bold;
				titleTmp.alignment = TextAlignmentOptions.Center;
				titleTmp.color = new Color(0.95f, 0.80f, 0.48f, 1f);

				// Wordle görsel örnek satırı (sadece Wordle açıldığında görünür)
				GameObject exRow = new GameObject("WordleExampleRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
				exRow.transform.SetParent(cardObj.transform, false);
				RectTransform exRect = exRow.GetComponent<RectTransform>();
				exRect.anchorMin = new Vector2(0.5f, 1f);
				exRect.anchorMax = new Vector2(0.5f, 1f);
				exRect.pivot = new Vector2(0.5f, 1f);
				exRect.anchoredPosition = new Vector2(0f, -126f);
				exRect.sizeDelta = new Vector2(560f, 104f);
				HorizontalLayoutGroup exHlg = exRow.GetComponent<HorizontalLayoutGroup>();
				exHlg.spacing = 12f;
				exHlg.childAlignment = TextAnchor.MiddleCenter;
				exHlg.childControlWidth = false;
				exHlg.childControlHeight = false;
				for (int i = 0; i < 5; i++)
				{
					GameObject tile = new GameObject($"ExTile_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
					tile.transform.SetParent(exRow.transform, false);
					tile.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 96f);
					GameObject lt = new GameObject("L", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
					lt.transform.SetParent(tile.transform, false);
					RectTransform lrt = lt.GetComponent<RectTransform>();
					lrt.anchorMin = Vector2.zero;
					lrt.anchorMax = Vector2.one;
					lrt.offsetMin = Vector2.zero;
					lrt.offsetMax = Vector2.zero;
					TextMeshProUGUI ltmp = lt.GetComponent<TextMeshProUGUI>();
					if (font != null) ltmp.font = font;
					ltmp.fontSize = 42f;
					ltmp.fontStyle = FontStyles.Bold;
					ltmp.alignment = TextAlignmentOptions.Center;
					ltmp.color = Color.white;
				}
				exRow.SetActive(false);

				// Middle Word görsel örnek diyagramı (ARABA ↓ ? ↑ ZEBRA)
				GameObject mwEx = new GameObject("MiddleWordExample", typeof(RectTransform), typeof(VerticalLayoutGroup));
				mwEx.transform.SetParent(cardObj.transform, false);
				RectTransform mwRect = mwEx.GetComponent<RectTransform>();
				mwRect.anchorMin = new Vector2(0.5f, 1f);
				mwRect.anchorMax = new Vector2(0.5f, 1f);
				mwRect.pivot = new Vector2(0.5f, 1f);
				mwRect.anchoredPosition = new Vector2(0f, -126f);
				mwRect.sizeDelta = new Vector2(480f, 210f);
				VerticalLayoutGroup mwV = mwEx.GetComponent<VerticalLayoutGroup>();
				mwV.spacing = 6f;
				mwV.childAlignment = TextAnchor.MiddleCenter;
				mwV.childControlWidth = true;
				mwV.childControlHeight = true;
				mwV.childForceExpandWidth = true;
				mwV.childForceExpandHeight = true;
				for (int i = 0; i < 3; i++)
				{
					GameObject pill = new GameObject($"MwPill_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
					pill.transform.SetParent(mwEx.transform, false);
					Outline pol = pill.GetComponent<Outline>();
					pol.effectDistance = new Vector2(2f, 2f);
					GameObject lt = new GameObject("L", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
					lt.transform.SetParent(pill.transform, false);
					RectTransform lrt = lt.GetComponent<RectTransform>();
					lrt.anchorMin = Vector2.zero;
					lrt.anchorMax = Vector2.one;
					lrt.offsetMin = Vector2.zero;
					lrt.offsetMax = Vector2.zero;
					TextMeshProUGUI ltmp = lt.GetComponent<TextMeshProUGUI>();
					if (font != null) ltmp.font = font;
					ltmp.fontSize = 32f;
					ltmp.fontStyle = FontStyles.Bold;
					ltmp.alignment = TextAlignmentOptions.Center;
					ltmp.color = Color.white;
				}
				mwEx.SetActive(false);

				// Queens 4x4 örnek çözülmüş tahta
				GameObject qEx = new GameObject("QueensExampleBoard", typeof(RectTransform), typeof(GridLayoutGroup));
				qEx.transform.SetParent(cardObj.transform, false);
				RectTransform qRect = qEx.GetComponent<RectTransform>();
				qRect.anchorMin = new Vector2(0.5f, 1f);
				qRect.anchorMax = new Vector2(0.5f, 1f);
				qRect.pivot = new Vector2(0.5f, 1f);
				qRect.anchoredPosition = new Vector2(0f, -126f);
				qRect.sizeDelta = new Vector2(284f, 284f);
				GridLayoutGroup qGrid = qEx.GetComponent<GridLayoutGroup>();
				qGrid.cellSize = new Vector2(68f, 68f);
				qGrid.spacing = new Vector2(4f, 4f);
				qGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				qGrid.constraintCount = 4;
				for (int i = 0; i < 16; i++)
				{
					GameObject cell = new GameObject($"QCell_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
					cell.transform.SetParent(qEx.transform, false);

					GameObject iconObj = new GameObject("QIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
					iconObj.transform.SetParent(cell.transform, false);
					RectTransform irt = iconObj.GetComponent<RectTransform>();
					irt.anchorMin = new Vector2(0.16f, 0.16f);
					irt.anchorMax = new Vector2(0.84f, 0.84f);
					irt.offsetMin = Vector2.zero;
					irt.offsetMax = Vector2.zero;
					Image iImg = iconObj.GetComponent<Image>();
					iImg.preserveAspect = true;
					iImg.raycastTarget = false;
					iconObj.SetActive(false);

					GameObject lt = new GameObject("L", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
					lt.transform.SetParent(cell.transform, false);
					RectTransform lrt = lt.GetComponent<RectTransform>();
					lrt.anchorMin = Vector2.zero;
					lrt.anchorMax = Vector2.one;
					lrt.offsetMin = Vector2.zero;
					lrt.offsetMax = Vector2.zero;
					TextMeshProUGUI ltmp = lt.GetComponent<TextMeshProUGUI>();
					if (font != null) ltmp.font = font;
					ltmp.fontSize = 32f;
					ltmp.fontStyle = FontStyles.Bold;
					ltmp.alignment = TextAlignmentOptions.Center;
				}
				qEx.SetActive(false);

				// Word Ladder görsel örnek merdiven
				GameObject wlEx = new GameObject("WordLadderExample", typeof(RectTransform), typeof(VerticalLayoutGroup));
				wlEx.transform.SetParent(cardObj.transform, false);
				RectTransform wlRect = wlEx.GetComponent<RectTransform>();
				wlRect.anchorMin = new Vector2(0.5f, 1f);
				wlRect.anchorMax = new Vector2(0.5f, 1f);
				wlRect.pivot = new Vector2(0.5f, 1f);
				wlRect.anchoredPosition = new Vector2(0f, -128f);
				wlRect.sizeDelta = new Vector2(320f, 290f);
				VerticalLayoutGroup wlV = wlEx.GetComponent<VerticalLayoutGroup>();
				wlV.spacing = 8f;
				wlV.childAlignment = TextAnchor.MiddleCenter;
				wlV.childControlWidth = true;
				wlV.childControlHeight = false;
				wlV.childForceExpandWidth = true;
				wlV.childForceExpandHeight = false;
				for (int r = 0; r < 4; r++)
				{
					GameObject row = new GameObject($"WlRow_{r}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
					row.transform.SetParent(wlEx.transform, false);
					row.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 66f);
					HorizontalLayoutGroup rh = row.GetComponent<HorizontalLayoutGroup>();
					rh.spacing = 6f;
					rh.childAlignment = TextAnchor.MiddleCenter;
					rh.childControlWidth = false;
					rh.childControlHeight = false;
					for (int c = 0; c < 4; c++)
					{
						GameObject tile = new GameObject($"T_{c}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
						tile.transform.SetParent(row.transform, false);
						tile.GetComponent<RectTransform>().sizeDelta = new Vector2(64f, 64f);
						GameObject lt = new GameObject("L", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
						lt.transform.SetParent(tile.transform, false);
						RectTransform lrt = lt.GetComponent<RectTransform>();
						lrt.anchorMin = Vector2.zero;
						lrt.anchorMax = Vector2.one;
						lrt.offsetMin = Vector2.zero;
						lrt.offsetMax = Vector2.zero;
						TextMeshProUGUI ltmp = lt.GetComponent<TextMeshProUGUI>();
						if (font != null) ltmp.font = font;
						ltmp.fontSize = 32f;
						ltmp.fontStyle = FontStyles.Bold;
						ltmp.alignment = TextAlignmentOptions.Center;
						ltmp.color = Color.white;
					}
				}
				wlEx.SetActive(false);

				GameObject bObj = new GameObject("HowToBody", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				bObj.transform.SetParent(cardObj.transform, false);
				RectTransform bRect = bObj.GetComponent<RectTransform>();
				bRect.anchorMin = Vector2.zero;
				bRect.anchorMax = Vector2.one;
				bRect.offsetMin = new Vector2(48f, 136f);
				bRect.offsetMax = new Vector2(-48f, -120f);
				TextMeshProUGUI bodyTmp = bObj.GetComponent<TextMeshProUGUI>();
				if (font != null) bodyTmp.font = font;
				bodyTmp.fontSize = 32f;
				bodyTmp.alignment = TextAlignmentOptions.TopLeft;
				bodyTmp.textWrappingMode = TextWrappingModes.Normal;
				bodyTmp.color = new Color(0.95f, 0.94f, 0.90f, 1f);

				CreateStyledButton(
					cardObj.transform,
					"CloseHowToBtn",
					ThemeManager.IsTurkish ? "Anladım" : "Got It",
					font,
					new Vector2(0.5f, 0f),
					new Vector2(0f, 68f),
					new Vector2(340f, 86f),
					() => modalObj.SetActive(false),
					30f);
			}

			bool tr = ThemeManager.IsTurkish;
			ThemePalette theme = ThemeManager.CurrentTheme;

			Transform card = modalObj.transform.Find("Card");
			if (card != null)
			{
				Color opaqueCard = theme.BarBg;
				opaqueCard.a = 1f;
				RoundedSpriteProvider.Apply(card.GetComponent<Image>(), opaqueCard, 20);
				Outline ol = card.GetComponent<Outline>();
				if (ol != null) ol.effectColor = theme.ButtonBorder;

				Transform exTr = card.Find("WordleExampleRow");
				Transform mwExTr = card.Find("MiddleWordExample");
				Transform qExTr = card.Find("QueensExampleBoard");
				Transform wlExTr = card.Find("WordLadderExample");
				Transform wwExTr = card.Find("WordWheelExample");
				if (wwExTr == null)
				{
					GameObject wwEx = new GameObject("WordWheelExample", typeof(RectTransform));
					wwEx.transform.SetParent(card, false);
					RectTransform wwRect = wwEx.GetComponent<RectTransform>();
					wwRect.anchorMin = new Vector2(0.5f, 1f);
					wwRect.anchorMax = new Vector2(0.5f, 1f);
					wwRect.pivot = new Vector2(0.5f, 1f);
					wwRect.anchoredPosition = new Vector2(0f, -122f);
					wwRect.sizeDelta = new Vector2(460f, 320f);
					wwExTr = wwEx.transform;
				}
				TextMeshProUGUI titleTmp = card.Find("HowToTitle")?.GetComponent<TextMeshProUGUI>();
				TextMeshProUGUI bodyTmp = card.Find("HowToBody")?.GetComponent<TextMeshProUGUI>();
				TextMeshProUGUI closeTmp = card.Find("CloseHowToBtn")?.GetComponentInChildren<TextMeshProUGUI>(true);

				bool isWordle = gameType == GameHowToType.Wordle;
				bool isMiddle = gameType == GameHowToType.MiddleWord;
				bool isQueens = gameType == GameHowToType.Queens;
				bool isPatches = gameType == GameHowToType.Patches;
				bool isLadder = gameType == GameHowToType.WordLadder;
				bool isWheel = gameType == GameHowToType.WordWheel;

				if (exTr != null)
				{
					exTr.gameObject.SetActive(isWordle);
					if (isWordle)
					{
						string letters = tr ? "KALEM" : "PLANT";
						Color green = new Color(0.24f, 0.62f, 0.40f, 1f);
						Color yellow = new Color(0.78f, 0.60f, 0.18f, 1f);
						Color gray = new Color(0.32f, 0.31f, 0.36f, 1f);
						Color[] cols = { green, gray, yellow, gray, gray };
						for (int i = 0; i < 5; i++)
						{
							Transform t = exTr.Find($"ExTile_{i}");
							if (t == null) continue;
							RoundedSpriteProvider.Apply(t.GetComponent<Image>(), cols[i], 12);
							var ltmp = t.GetComponentInChildren<TextMeshProUGUI>(true);
							if (ltmp != null) ltmp.text = letters[i].ToString();
						}
					}
				}
				if (mwExTr != null)
				{
					mwExTr.gameObject.SetActive(isMiddle);
					if (isMiddle)
					{
						string[] labels = tr
							? new[] { "ARABA  ▼", "?  (KAPI)", "ZEBRA  ▲" }
							: new[] { "APPLE  ▼", "?  (MANGO)", "ZEBRA  ▲" };
						Color midBg = Color.Lerp(theme.ButtonBg, theme.AccentText, 0.25f);
						Color[] bgs = { theme.ButtonBg, midBg, theme.ButtonBg };
						Color[] borders = { theme.ButtonBorder, theme.AccentText, theme.ButtonBorder };
						Color[] txtCols = { theme.ButtonText, theme.AccentText, theme.ButtonText };
						for (int i = 0; i < 3; i++)
						{
							Transform p = mwExTr.Find($"MwPill_{i}");
							if (p == null) continue;
							RoundedSpriteProvider.Apply(p.GetComponent<Image>(), bgs[i], 12);
							Outline pol = p.GetComponent<Outline>();
							if (pol != null) pol.effectColor = borders[i];
							var ltmp = p.GetComponentInChildren<TextMeshProUGUI>(true);
							if (ltmp != null)
							{
								ltmp.text = labels[i];
								ltmp.color = txtCols[i];
							}
						}
					}
				}
				if (qExTr != null)
				{
					qExTr.gameObject.SetActive(isQueens || isPatches);
					if (isQueens)
					{
						int[] regions =
						{
							0, 0, 1, 1,
							0, 2, 1, 1,
							2, 2, 3, 3,
							2, 3, 3, 3
						};
						bool[] hasQueen =
						{
							false, true,  false, false,
							false, false, false, true,
							true,  false, false, false,
							false, false, true,  false
						};
						Color[] pal = ThemeManager.CurrentQueensPalette.Colors;
						bool hasCrown = (font != null && font.HasCharacter('\u265B')) ||
										(TMP_Settings.defaultFontAsset != null && TMP_Settings.defaultFontAsset.HasCharacter('\u265B'));
						string qChar = hasCrown ? "\u265B" : "Q";
						for (int i = 0; i < 16; i++)
						{
							Transform cell = qExTr.Find($"QCell_{i}");
							if (cell == null) continue;
							Color c = (pal != null && regions[i] < pal.Length) ? pal[regions[i]] : Color.gray;
							RoundedSpriteProvider.Apply(cell.GetComponent<Image>(), c, 10);
							Transform qIconTr = cell.Find("QIcon");
							var ltmp = cell.GetComponentInChildren<TextMeshProUGUI>(true);
							bool showImg = hasQueen[i] && queenSprite != null && qIconTr != null;
							if (qIconTr != null)
							{
								qIconTr.gameObject.SetActive(showImg);
								if (showImg)
								{
									Image qi = qIconTr.GetComponent<Image>();
									if (qi != null)
									{
										qi.sprite = queenSprite;
										qi.color = Color.white;
									}
								}
							}
							if (ltmp != null)
							{
								ltmp.text = showImg ? string.Empty : (hasQueen[i] ? qChar : "×");
								ltmp.color = hasQueen[i] ? new Color(0.10f, 0.08f, 0.12f, 1f) : new Color(0.15f, 0.15f, 0.18f, 0.55f);
							}
						}
					}
					else if (isPatches)
					{
						string[] clueAt =
						{
							"4", "",  "",  "",
							"",  "",  "4", "",
							"2", "",  "6", "",
							"",  "",  "",  ""
						};
						for (int i = 0; i < 16; i++)
						{
							Transform cell = qExTr.Find($"QCell_{i}");
							if (cell == null) continue;
							RoundedSpriteProvider.Apply(cell.GetComponent<Image>(), new Color(0.20f, 0.17f, 0.24f, 1f), 8);
							Transform qIconTr = cell.Find("QIcon");
							if (qIconTr != null) qIconTr.gameObject.SetActive(false);
							var ltmp = cell.GetComponentInChildren<TextMeshProUGUI>(true);
							if (ltmp != null)
							{
								ltmp.text = clueAt[i];
								ltmp.color = Color.white;
							}
						}

						Transform pOv = card.Find("PatchesExampleOverlay");
						if (pOv == null)
						{
							GameObject ovObj = new GameObject("PatchesExampleOverlay", typeof(RectTransform));
							ovObj.transform.SetParent(card, false);
							RectTransform ovRt = ovObj.GetComponent<RectTransform>();
							ovRt.anchorMin = new Vector2(0.5f, 1f);
							ovRt.anchorMax = new Vector2(0.5f, 1f);
							ovRt.pivot = new Vector2(0.5f, 1f);
							ovRt.anchoredPosition = new Vector2(0f, -126f);
							ovRt.sizeDelta = new Vector2(284f, 284f);
							pOv = ovObj.transform;
						}
						for (int i = pOv.childCount - 1; i >= 0; i--)
							UnityEngine.Object.Destroy(pOv.GetChild(i).gameObject);

						pOv.gameObject.SetActive(true);
						Color[] pal = ThemeManager.CurrentPatchesPalette.Colors;
						(int x, int y, int w, int h, int cIdx)[] merged =
						{
							(0, 0, 2, 2, 0),
							(2, 0, 2, 2, 1),
							(0, 2, 1, 2, 2),
							(1, 2, 3, 2, 3)
						};
						const float cellSz = 68f;
						const float sp = 4f;
						foreach (var m in merged)
						{
							Color c = (pal != null && m.cIdx < pal.Length) ? pal[m.cIdx] : Color.gray;
							GameObject pObj = new GameObject("ExPatch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
							pObj.transform.SetParent(pOv, false);
							RectTransform prt = pObj.GetComponent<RectTransform>();
							prt.anchorMin = new Vector2(0f, 1f);
							prt.anchorMax = new Vector2(0f, 1f);
							prt.pivot = new Vector2(0f, 1f);
							prt.anchoredPosition = new Vector2(m.x * (cellSz + sp), -m.y * (cellSz + sp));
							prt.sizeDelta = new Vector2(m.w * cellSz + (m.w - 1) * sp, m.h * cellSz + (m.h - 1) * sp);
							Image pImg = pObj.GetComponent<Image>();
							RoundedSpriteProvider.Apply(pImg, new Color(c.r, c.g, c.b, 0.28f), 10);
							pImg.raycastTarget = false;

							GameObject bObj = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
							bObj.transform.SetParent(pObj.transform, false);
							RectTransform brt = bObj.GetComponent<RectTransform>();
							brt.anchorMin = Vector2.zero;
							brt.anchorMax = Vector2.one;
							brt.offsetMin = Vector2.zero;
							brt.offsetMax = Vector2.zero;
							Image bImg = bObj.GetComponent<Image>();
							RoundedSpriteProvider.ApplyBorder(bImg, new Color(c.r, c.g, c.b, 0.96f), 10, 4);
							bImg.raycastTarget = false;
						}
					}
					if (!isPatches)
					{
						Transform pOv = card.Find("PatchesExampleOverlay");
						if (pOv != null) pOv.gameObject.SetActive(false);
						Transform leg = card.Find("PatchesShapeLegend");
						if (leg != null) leg.gameObject.SetActive(false);
					}
					else
					{
						Transform leg = card.Find("PatchesShapeLegend");
						if (leg == null)
						{
							GameObject legObj = new GameObject("PatchesShapeLegend", typeof(RectTransform), typeof(HorizontalLayoutGroup));
							legObj.transform.SetParent(card, false);
							RectTransform lrt = legObj.GetComponent<RectTransform>();
							lrt.anchorMin = new Vector2(0.5f, 1f);
							lrt.anchorMax = new Vector2(0.5f, 1f);
							lrt.pivot = new Vector2(0.5f, 1f);
							lrt.anchoredPosition = new Vector2(0f, -422f);
							lrt.sizeDelta = new Vector2(680f, 76f);
							HorizontalLayoutGroup lhlg = legObj.GetComponent<HorizontalLayoutGroup>();
							lhlg.spacing = 12f;
							lhlg.childAlignment = TextAnchor.MiddleCenter;
							lhlg.childControlWidth = true;
							lhlg.childControlHeight = true;
							lhlg.childForceExpandWidth = true;
							lhlg.childForceExpandHeight = true;
							leg = legObj.transform;
						}
						for (int i = leg.childCount - 1; i >= 0; i--)
							UnityEngine.Object.Destroy(leg.GetChild(i).gameObject);

						leg.gameObject.SetActive(true);
						(string label, Vector2 sz, float rot)[] items =
						{
							(tr ? "Kare" : "Square", new Vector2(36f, 36f), 0f),
							(tr ? "Yatay" : "Wide", new Vector2(44f, 24f), 0f),
							(tr ? "Dikey" : "Tall", new Vector2(24f, 44f), 0f),
							(tr ? "Serbest" : "Free", new Vector2(30f, 30f), 45f)
						};
						foreach (var it in items)
						{
							GameObject itemObj = new GameObject("LegItem", typeof(RectTransform));
							itemObj.transform.SetParent(leg, false);

							GameObject iconBox = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
							iconBox.transform.SetParent(itemObj.transform, false);
							RectTransform irt = iconBox.GetComponent<RectTransform>();
							irt.anchorMin = new Vector2(0.5f, 0.66f);
							irt.anchorMax = new Vector2(0.5f, 0.66f);
							irt.sizeDelta = it.sz;
							irt.localRotation = Quaternion.Euler(0f, 0f, it.rot);
							Image iImg = iconBox.GetComponent<Image>();
							iImg.color = new Color(1f, 1f, 1f, 0.22f);
							iImg.raycastTarget = false;
							Outline iOl = iconBox.GetComponent<Outline>();
							iOl.effectColor = new Color(0.96f, 0.94f, 0.90f, 0.78f);
							iOl.effectDistance = new Vector2(2f, 2f);

							GameObject lblObj = new GameObject("Lbl", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
							lblObj.transform.SetParent(itemObj.transform, false);
							RectTransform trt = lblObj.GetComponent<RectTransform>();
							trt.anchorMin = new Vector2(0f, 0f);
							trt.anchorMax = new Vector2(1f, 0.36f);
							trt.offsetMin = Vector2.zero;
							trt.offsetMax = Vector2.zero;
							TextMeshProUGUI ltmp = lblObj.GetComponent<TextMeshProUGUI>();
							if (font != null) ltmp.font = font;
							ltmp.text = it.label;
							ltmp.fontSize = 20f;
							ltmp.fontStyle = FontStyles.Bold;
							ltmp.alignment = TextAlignmentOptions.Center;
							ltmp.color = theme.ButtonText;
							ltmp.raycastTarget = false;
						}
					}
				}
				if (wlExTr != null)
				{
					wlExTr.gameObject.SetActive(isLadder);
					if (isLadder)
					{
						string[] words = tr
							? new[] { "KAPI", "YAPI", "YALI", "SALI" }
							: new[] { "HEAD", "HEAL", "TEAL", "TALL" };
						int[] changedIdx = tr
							? new[] { -1, 0, 2, 0 }
							: new[] { -1, 3, 0, 2 };
						Color normalCol = new Color(0.24f, 0.20f, 0.28f, 1f);
						Color changedCol = new Color(0.84f, 0.58f, 0.24f, 1f);
						Color targetCol = new Color(0.24f, 0.62f, 0.40f, 1f);
						for (int r = 0; r < 4; r++)
						{
							Transform row = wlExTr.Find($"WlRow_{r}");
							if (row == null) continue;
							for (int c = 0; c < 4; c++)
							{
								Transform tile = row.Find($"T_{c}");
								if (tile == null) continue;
								Color col = (r == 3 && c != changedIdx[r]) ? targetCol : (c == changedIdx[r] ? changedCol : normalCol);
								RoundedSpriteProvider.Apply(tile.GetComponent<Image>(), col, 10);
								var ltmp = tile.GetComponentInChildren<TextMeshProUGUI>(true);
								if (ltmp != null) ltmp.text = words[r][c].ToString();
							}
						}
					}
				}
				if (wwExTr != null)
				{
					wwExTr.gameObject.SetActive(isWheel);
					if (isWheel)
					{
						for (int i = wwExTr.childCount - 1; i >= 0; i--)
							UnityEngine.Object.Destroy(wwExTr.GetChild(i).gameObject);

						Color greenCol = new Color(0.24f, 0.62f, 0.40f, 1f);
						Color emptyCol = theme.ButtonBg;
						// Üstte mini kesişen bulmaca: UZAK (yatay) ve AKIL (dikey, A üzerinden)
						string hWord = tr ? "UZAK" : "STAR";
						string vWord = tr ? "AKIL" : "ARTS";
						float ts = 48f;
						float gap = 5f;
						float gridLeftX = -225f;
						void MakeCell(string ch, float x, float y, Color bg, bool revealed)
						{
							GameObject cObj = new GameObject("WCell", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
							cObj.transform.SetParent(wwExTr, false);
							RectTransform crt = cObj.GetComponent<RectTransform>();
							crt.anchorMin = new Vector2(0.5f, 1f);
							crt.anchorMax = new Vector2(0.5f, 1f);
							crt.pivot = new Vector2(0.5f, 0.5f);
							crt.anchoredPosition = new Vector2(x, y);
							crt.sizeDelta = new Vector2(ts, ts);
							RoundedSpriteProvider.Apply(cObj.GetComponent<Image>(), bg, 10);
							Outline col = cObj.GetComponent<Outline>();
							col.effectColor = theme.ButtonBorder;
							col.effectDistance = new Vector2(2f, 2f);
							if (revealed)
							{
								GameObject lObj = new GameObject("L", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
								lObj.transform.SetParent(cObj.transform, false);
								RectTransform lrt = lObj.GetComponent<RectTransform>();
								lrt.anchorMin = Vector2.zero;
								lrt.anchorMax = Vector2.one;
								lrt.offsetMin = Vector2.zero;
								lrt.offsetMax = Vector2.zero;
								TextMeshProUGUI ltmp = lObj.GetComponent<TextMeshProUGUI>();
								if (font != null) ltmp.font = font;
								ltmp.text = ch;
								ltmp.fontSize = 26f;
								ltmp.fontStyle = FontStyles.Bold;
								ltmp.alignment = TextAlignmentOptions.Center;
								ltmp.color = Color.white;
							}
						}

						// Sol tarafta mini kesişen bulmaca
						for (int c = 0; c < 4; c++)
							MakeCell(hWord[c].ToString(), gridLeftX + c * (ts + gap), -42f, greenCol, true);
						float vx = gridLeftX + 2 * (ts + gap);
						for (int r = 1; r < 4; r++)
							MakeCell(vWord[r].ToString(), vx, -42f - r * (ts + gap), r == 1 ? greenCol : emptyCol, r == 1);

						// Sağ tarafta aktif kelime hapı + büyük mini çark
						GameObject pill = new GameObject("MiniPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
						pill.transform.SetParent(wwExTr, false);
						RectTransform prt = pill.GetComponent<RectTransform>();
						prt.anchorMin = new Vector2(0.5f, 1f);
						prt.anchorMax = new Vector2(0.5f, 1f);
						prt.pivot = new Vector2(0.5f, 0.5f);
						prt.anchoredPosition = new Vector2(145f, -20f);
						prt.sizeDelta = new Vector2(160f, 38f);
						RoundedSpriteProvider.Apply(pill.GetComponent<Image>(), theme.ButtonBg, 14);
						Outline pol = pill.GetComponent<Outline>();
						pol.effectColor = theme.AccentText;
						pol.effectDistance = new Vector2(2f, 2f);
						GameObject plObj = new GameObject("L", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
						plObj.transform.SetParent(pill.transform, false);
						RectTransform plrt = plObj.GetComponent<RectTransform>();
						plrt.anchorMin = Vector2.zero;
						plrt.anchorMax = Vector2.one;
						plrt.offsetMin = Vector2.zero;
						plrt.offsetMax = Vector2.zero;
						TextMeshProUGUI pltmp = plObj.GetComponent<TextMeshProUGUI>();
						if (font != null) pltmp.font = font;
						pltmp.text = hWord;
						pltmp.fontSize = 22f;
						pltmp.fontStyle = FontStyles.Bold;
						pltmp.alignment = TextAlignmentOptions.Center;
						pltmp.color = theme.AccentText;

						GameObject wheelDisc = new GameObject("MiniWheel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
						wheelDisc.transform.SetParent(wwExTr, false);
						RectTransform wdr = wheelDisc.GetComponent<RectTransform>();
						wdr.anchorMin = new Vector2(0.5f, 1f);
						wdr.anchorMax = new Vector2(0.5f, 1f);
						wdr.pivot = new Vector2(0.5f, 0.5f);
						wdr.anchoredPosition = new Vector2(145f, -138f);
						wdr.sizeDelta = new Vector2(180f, 180f);
						RoundedSpriteProvider.ApplyCircle(wheelDisc.GetComponent<Image>(), theme.BarBg);

						Vector2[] nodePos = { new Vector2(0f, 58f), new Vector2(58f, 0f), new Vector2(0f, -58f), new Vector2(-58f, 0f) };
						for (int s = 0; s < 3; s++)
						{
							Vector2 a = nodePos[s];
							Vector2 b = nodePos[s + 1];
							Vector2 dir = b - a;
							GameObject seg = new GameObject($"Line_{s}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
							seg.transform.SetParent(wheelDisc.transform, false);
							RectTransform srt = seg.GetComponent<RectTransform>();
							srt.anchorMin = new Vector2(0.5f, 0.5f);
							srt.anchorMax = new Vector2(0.5f, 0.5f);
							srt.anchoredPosition = (a + b) * 0.5f;
							srt.sizeDelta = new Vector2(dir.magnitude, 9f);
							srt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
							Image simg = seg.GetComponent<Image>();
							simg.color = theme.AccentText;
							simg.raycastTarget = false;
						}

						for (int i = 0; i < 4; i++)
						{
							GameObject nd = new GameObject($"N_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
							nd.transform.SetParent(wheelDisc.transform, false);
							RectTransform nrt = nd.GetComponent<RectTransform>();
							nrt.anchorMin = new Vector2(0.5f, 0.5f);
							nrt.anchorMax = new Vector2(0.5f, 0.5f);
							nrt.sizeDelta = new Vector2(48f, 48f);
							nrt.anchoredPosition = nodePos[i];
							RoundedSpriteProvider.ApplyCircle(nd.GetComponent<Image>(), theme.AccentText);
							GameObject lt = new GameObject("L", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
							lt.transform.SetParent(nd.transform, false);
							RectTransform lrt = lt.GetComponent<RectTransform>();
							lrt.anchorMin = Vector2.zero;
							lrt.anchorMax = Vector2.one;
							lrt.offsetMin = Vector2.zero;
							lrt.offsetMax = Vector2.zero;
							TextMeshProUGUI ltmp = lt.GetComponent<TextMeshProUGUI>();
							if (font != null) ltmp.font = font;
							ltmp.text = hWord[i].ToString();
							ltmp.fontSize = 24f;
							ltmp.fontStyle = FontStyles.Bold;
							ltmp.alignment = TextAlignmentOptions.Center;
							ltmp.color = theme.BarBg;
						}
					}
				}
				if (bodyTmp != null)
				{
					RectTransform cardRt = card.GetComponent<RectTransform>();
					if (cardRt != null)
						cardRt.sizeDelta = new Vector2(920f, isPatches ? 1280f : 1160f);

					RectTransform bRect = bodyTmp.GetComponent<RectTransform>();
					float topOffset = isWordle ? -256f : (isMiddle ? -358f : (isPatches ? -512f : (isQueens ? -432f : (isLadder ? -440f : (isWheel ? -390f : -120f)))));
					bRect.offsetMin = new Vector2(48f, 136f);
					bRect.offsetMax = new Vector2(-48f, topOffset);
					bodyTmp.enableAutoSizing = true;
					bodyTmp.fontSizeMin = 26f;
					bodyTmp.fontSizeMax = 35f;
				}

				if (titleTmp != null)
				{
					titleTmp.color = theme.AccentText;
					titleTmp.text = GetHowToTitle(gameType, tr);
				}
				if (bodyTmp != null)
				{
					bodyTmp.color = theme.ButtonText;
					bodyTmp.text = GetHowToBody(gameType, tr);
				}
				if (closeTmp != null)
					closeTmp.text = tr ? "Anladım" : "Got It";
			}

			modalObj.SetActive(true);
			modalObj.transform.SetAsLastSibling();
		}

		private static string GetHowToTitle(GameHowToType type, bool tr)
		{
			switch (type)
			{
				case GameHowToType.Queens: return tr ? "QUEENS — NASIL OYNANIR?" : "QUEENS — HOW TO PLAY";
				case GameHowToType.Patches: return tr ? "PATCHES — NASIL OYNANIR?" : "PATCHES — HOW TO PLAY";
				case GameHowToType.Wordle: return tr ? "WORDLE — NASIL OYNANIR?" : "WORDLE — HOW TO PLAY";
				case GameHowToType.MiddleWord: return tr ? "MIDDLE WORD — NASIL OYNANIR?" : "MIDDLE WORD — HOW TO PLAY";
				case GameHowToType.WordLadder: return tr ? "KELİME MERDİVENİ — NASIL OYNANIR?" : "WORD LADDER — HOW TO PLAY";
				case GameHowToType.WordWheel: return tr ? "KELİME ÇARKI — NASIL OYNANIR?" : "WORD WHEEL — HOW TO PLAY";
				case GameHowToType.Sudoku: return tr ? "SUDOKU — NASIL OYNANIR?" : "SUDOKU — HOW TO PLAY";
				case GameHowToType.Flow: return tr ? "FLOW — NASIL OYNANIR?" : "FLOW — HOW TO PLAY";
				default: return tr ? "NASIL OYNANIR?" : "HOW TO PLAY";
			}
		}

		private static string GetHowToBody(GameHowToType type, bool tr)
		{
			switch (type)
			{
				case GameHowToType.Queens:
					return tr
						? "• Her satır, her sütun ve her renkli bölgede tam olarak 1 vezir bulunmalıdır.\n\n• Vezirler birbirine çapraz veya yan yana (komşu) olamaz.\n\n• Kareye 1. dokunuşta X (çarpı), 2. dokunuşta Vezir konur.\n\n• Boş karelere basılı tutup sürükleyerek hızlıca X işaretleyebilirsin."
						: "• Place exactly 1 Queen in every row, column, and colored region.\n\n• Queens cannot touch each other, even diagonally.\n\n• Tap once for X, twice for a Queen.\n\n• Drag across empty squares to mark multiple Xs quickly.";
				case GameHowToType.Patches:
					return tr
						? "• Tahtanın tamamını çakışmayan dikdörtgen/kare parsellerle kapla.\n\n• Her parselde tam 1 sayı bulunmalı ve alanı o sayıya eşit olmalıdır.\n\n• Sayı arkasındaki şekil ipucu: Kare, Yatay/Dikey Dikdörtgen veya Serbest (eşkenar dörtgen).\n\n• Kenarından çekerek büyüt/küçült; sayıya veya parsele dokunarak silebilirsin."
						: "• Cover the entire board with non-overlapping rectangles.\n\n• Each patch must contain 1 number and match that exact area.\n\n• Shape behind the number: Square, Horizontal/Vertical Rectangle, or Free (diamond).\n\n• Drag from an edge to resize/expand; tap a patch or clue to remove it.";
				case GameHowToType.Wordle:
					return tr
						? "• Gizli kelimeyi 6 denemede bul.\n\n• Yeşil: Harf kelimede var ve doğru yerde.\n\n• Sarı: Harf kelimede var ama yanlış yerde.\n\n• Gri: Harf kelimede yok.\n\n• Oyun bitince kelimenin anlamını görmek için sonuç bandına dokunabilirsin."
						: "• Guess the hidden word in 6 tries.\n\n• Green: Letter is in the word and in the right spot.\n\n• Yellow: Letter is in the word but in another spot.\n\n• Gray: Letter is not in the word.\n\n• Tap the end banner to view the word's definition.";
				case GameHowToType.MiddleWord:
					return tr
						? "• Gizli kelimeyi alfabetik sıraya göre daraltarak bul (maks. 12 deneme).\n\n• Tahminin hedef kelimeden alfabetik olarak önceyse üst sınır olarak güncellenir.\n\n• Tahminin hedef kelimeden sonraysa alt sınır olarak güncellenir.\n\n• Hedef kelime her zaman üst ve alt sınırın arasındadır!"
						: "• Find the hidden word by alphabetical narrowing (max 12 guesses).\n\n• If your guess comes before the target alphabetically, it becomes the new top bound.\n\n• If it comes after, it becomes the new bottom bound.\n\n• The target is always between the two bounds!";
				case GameHowToType.WordLadder:
					return tr
						? "• Üstteki başlangıç kelimesinden alttaki hedef kelimeye ulaş.\n\n• Her adımda yalnızca 1 harf değiştirebilirsin ve her ara kelime sözlükte bulunmalıdır.\n\n• Tüm bulmacalar en fazla 7 adımda çözülebilir.\n\n• İhtiyaç duyduğunda İpucu, Geri Al veya Sıfırla butonlarını kullanabilirsin."
						: "• Transform the top start word into the bottom target word.\n\n• Change only 1 letter per step; each step must be a valid word.\n\n• Every puzzle is solvable in at most 7 steps.\n\n• Use Hint, Undo, or Reset anytime.";
				case GameHowToType.WordWheel:
					return tr
						? "• Alttaki çarkta bulunan harfleri parmağınla birleştirerek yukarıdaki bulmacayı doldur.\n\n• Bulmacada olmayan ama geçerli olan kelimeler Bonus olarak sayılır.\n\n• Ortadaki Karıştır butonuyla harflerin yerini değiştirebilirsin."
						: "• Swipe across the letters in the wheel to form words and fill the crossword above.\n\n• Valid words not in the grid count as Bonus words.\n\n• Tap the center Shuffle button to rearrange the letters.";
				case GameHowToType.Sudoku:
					return tr
						? "• Her satırda, her sütunda ve her 3x3 kutuda 1'den 9'a kadar tüm rakamlar tam olarak bir kez yer almalıdır.\n\n• Bir kareye dokunup alttaki rakam tuşlarıyla doldur.\n\n• Emin olmadığın aday rakamları yazmak için 'Not' modunu açabilirsin."
						: "• Fill every row, column, and 3x3 box with the digits 1 to 9 without repeats.\n\n• Tap a cell and choose a digit from the pad below.\n\n• Toggle 'Notes' mode to pencil in candidate digits.";
				case GameHowToType.Flow:
					return tr
						? "• Aynı renkteki iki noktayı parmağınla sürükleyerek birleştir.\n\n• Çizgiler birbirini kesemez ve kazanmak için tahtadaki tüm karelerin dolu olması gerekir.\n\n• Bir yola tekrar dokunarak kısaltabilir veya baştan çizebilirsin."
						: "• Drag from a colored dot to connect it to its matching dot.\n\n• Paths cannot cross each other, and every square on the board must be filled to win.\n\n• Tap anywhere on a path to trim or redraw it.";
				default:
					return string.Empty;
			}
		}
	}
}
