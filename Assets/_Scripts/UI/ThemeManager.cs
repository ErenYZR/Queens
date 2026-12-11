using System;
using System.Collections.Generic;
using Queens.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Queens.UI
{
	public readonly struct ThemePalette
	{
		public readonly string Id;
		public readonly string DisplayName;
		public readonly string EnglishName;
		public readonly Color BackdropOverlay;
		public readonly Color BarBg;
		public readonly Color ButtonBg;
		public readonly Color ButtonBorder;
		public readonly Color ButtonText;
		public readonly Color AccentText;

		public ThemePalette(
			string id,
			string displayName,
			string englishName,
			Color backdropOverlay,
			Color barBg,
			Color buttonBg,
			Color buttonBorder,
			Color buttonText,
			Color accentText)
		{
			Id = id;
			DisplayName = displayName;
			EnglishName = englishName;
			BackdropOverlay = backdropOverlay;
			BarBg = barBg;
			ButtonBg = buttonBg;
			ButtonBorder = buttonBorder;
			ButtonText = buttonText;
			AccentText = accentText;
		}

		public string GetName(bool isTurkish) => isTurkish ? DisplayName : EnglishName;
	}

	public readonly struct BackgroundOption
	{
		public readonly string Id;
		public readonly string DisplayName;
		public readonly string EnglishName;
		public readonly string ResourcePath;

		public BackgroundOption(string id, string displayName, string englishName, string resourcePath)
		{
			Id = id;
			DisplayName = displayName;
			EnglishName = englishName;
			ResourcePath = resourcePath;
		}

		public string GetName(bool isTurkish) => isTurkish ? DisplayName : EnglishName;
	}

	public readonly struct QueensPalette
	{
		public readonly string Id;
		public readonly string DisplayName;
		public readonly string EnglishName;
		public readonly Color[] Colors;

		public QueensPalette(string id, string displayName, string englishName, Color[] colors)
		{
			Id = id;
			DisplayName = displayName;
			EnglishName = englishName;
			Colors = colors;
		}

		public string GetName(bool isTurkish) => isTurkish ? DisplayName : EnglishName;
	}

	public static class ThemeManager
	{
		public static bool IsTurkish => StatsSaveService.Data.appLanguage != "en";
		public static string T(string tr, string en) => IsTurkish ? tr : en;

		public static void ToggleAppLanguage()
		{
			StatsSaveService.Data.appLanguage = IsTurkish ? "en" : "tr";
			StatsSaveService.Save();
		}

		public static readonly ThemePalette[] Themes =
		{
			new ThemePalette(
				"espresso",
				"Koyu Tema",
				"Dark Theme",
				new Color(0.08f, 0.06f, 0.10f, 0.76f),
				new Color(0.10f, 0.08f, 0.12f, 0.90f),
				new Color(0.165f, 0.137f, 0.188f, 1f),
				new Color(0.91f, 0.72f, 0.43f, 0.85f),
				new Color(0.96f, 0.94f, 0.90f, 1f),
				new Color(0.95f, 0.80f, 0.48f, 1f)),

			new ThemePalette(
				"daylight",
				"Aydınlık Tema",
				"Light Theme",
				new Color(0.95f, 0.92f, 0.87f, 0.64f),
				new Color(0.95f, 0.92f, 0.86f, 0.97f),
				new Color(0.97f, 0.94f, 0.90f, 1f),
				new Color(0.72f, 0.44f, 0.24f, 0.92f),
				new Color(0.15f, 0.12f, 0.14f, 1f),
				new Color(0.52f, 0.24f, 0.08f, 1f)),

			new ThemePalette(
				"calm",
				"Sakin Tema",
				"Calm Theme",
				new Color(0.07f, 0.12f, 0.13f, 0.64f),
				new Color(0.09f, 0.15f, 0.16f, 0.90f),
				new Color(0.13f, 0.21f, 0.22f, 1f),
				new Color(0.56f, 0.77f, 0.71f, 0.88f),
				new Color(0.91f, 0.95f, 0.94f, 1f),
				new Color(0.60f, 0.83f, 0.76f, 1f)),

			new ThemePalette(
				"space",
				"Gece / Uzay",
				"Night / Space",
				new Color(0.04f, 0.05f, 0.12f, 0.74f),
				new Color(0.06f, 0.08f, 0.17f, 0.92f),
				new Color(0.10f, 0.12f, 0.24f, 1f),
				new Color(0.49f, 0.66f, 0.95f, 0.88f),
				new Color(0.92f, 0.94f, 0.98f, 1f),
				new Color(0.61f, 0.75f, 0.98f, 1f)),

			new ThemePalette(
				"midnight",
				"Gece Mavisi",
				"Midnight Blue",
				new Color(0.04f, 0.07f, 0.16f, 0.76f),
				new Color(0.06f, 0.10f, 0.22f, 0.94f),
				new Color(0.10f, 0.15f, 0.30f, 1f),
				new Color(0.44f, 0.68f, 0.98f, 0.90f),
				new Color(0.94f, 0.97f, 1.00f, 1f),
				new Color(0.54f, 0.82f, 1.00f, 1f)),

			new ThemePalette(
				"emerald",
				"Zümrüt Orman",
				"Emerald Forest",
				new Color(0.04f, 0.11f, 0.09f, 0.76f),
				new Color(0.06f, 0.16f, 0.13f, 0.94f),
				new Color(0.10f, 0.22f, 0.18f, 1f),
				new Color(0.36f, 0.84f, 0.60f, 0.90f),
				new Color(0.93f, 0.98f, 0.95f, 1f),
				new Color(0.92f, 0.80f, 0.44f, 1f)),

			new ThemePalette(
				"royal",
				"Kraliyet Moru",
				"Royal Plum",
				new Color(0.09f, 0.05f, 0.14f, 0.76f),
				new Color(0.13f, 0.08f, 0.20f, 0.94f),
				new Color(0.19f, 0.12f, 0.28f, 1f),
				new Color(0.84f, 0.56f, 0.96f, 0.90f),
				new Color(0.97f, 0.94f, 1.00f, 1f),
				new Color(0.98f, 0.74f, 0.56f, 1f))
		};

		public static readonly BackgroundOption[] Backgrounds =
		{
			new BackgroundOption("bg_meadow", "Çayır", "Meadow", "Backgrounds/bg_meadow"),
			new BackgroundOption("bg_lake", "Göl", "Lake", "Backgrounds/bg_lake"),
			new BackgroundOption("bg_mountain_lake", "Dağ Gölü", "Mountain Lake", "Backgrounds/bg_mountain_lake"),
			new BackgroundOption("bg_forest", "Orman", "Forest", "Backgrounds/bg_forest"),
			new BackgroundOption("bg_cabin", "Orman Kulübesi", "Forest Cabin", "Backgrounds/bg_cabin"),
			new BackgroundOption("bg_stars", "Yıldızlar", "Starry Night", "Backgrounds/bg_stars"),
			new BackgroundOption("bg_space", "Uzay", "Outer Space", "Backgrounds/bg_space"),
			new BackgroundOption("bg_desert_night", "Çöl Gecesi", "Desert Night", "Backgrounds/bg_desert_night"),
			new BackgroundOption("bg_autumn_park", "Sonbahar", "Autumn", "Backgrounds/bg_autumn_park"),
			new BackgroundOption("bg_cherry_blossom", "Kiraz Çiçeği", "Cherry Blossom", "Backgrounds/bg_cherry_blossom"),
			new BackgroundOption("bg_aurora_snow", "Kutup Işıkları", "Polar Lights", "Backgrounds/bg_aurora_snow")
		};

		public static readonly QueensPalette[] QueensPalettes =
		{
			new QueensPalette("classic", "Canlı", "Vibrant", new[]
			{
				new Color(0.90f, 0.50f, 0.39f, 1f),
				new Color(0.45f, 0.74f, 0.58f, 1f),
				new Color(0.91f, 0.75f, 0.39f, 1f),
				new Color(0.69f, 0.59f, 0.84f, 1f),
				new Color(0.43f, 0.67f, 0.89f, 1f),
				new Color(0.85f, 0.48f, 0.63f, 1f),
				new Color(0.92f, 0.64f, 0.45f, 1f),
				new Color(0.38f, 0.76f, 0.75f, 1f)
			}),
			new QueensPalette("pastel", "Pastel", "Pastel", new[]
			{
				new Color(0.96f, 0.74f, 0.76f, 1f),
				new Color(0.71f, 0.87f, 0.78f, 1f),
				new Color(0.97f, 0.89f, 0.68f, 1f),
				new Color(0.81f, 0.77f, 0.94f, 1f),
				new Color(0.70f, 0.85f, 0.95f, 1f),
				new Color(0.96f, 0.80f, 0.69f, 1f),
				new Color(0.76f, 0.90f, 0.89f, 1f),
				new Color(0.89f, 0.83f, 0.76f, 1f)
			}),
			new QueensPalette("calm", "Sonbahar", "Autumn", new[]
			{
				new Color(0.80f, 0.38f, 0.25f, 1f), // Kiremit
				new Color(0.24f, 0.56f, 0.44f, 1f), // Çam yeşili
				new Color(0.86f, 0.62f, 0.22f, 1f), // Safran hardal
				new Color(0.54f, 0.34f, 0.58f, 1f), // Mürdüm
				new Color(0.24f, 0.49f, 0.68f, 1f), // Deniz mavisi
				new Color(0.75f, 0.34f, 0.46f, 1f), // Nar çiçeği
				new Color(0.55f, 0.64f, 0.27f, 1f), // Zeytin yeşili
				new Color(0.76f, 0.48f, 0.30f, 1f)  // Tarçın
			}),
			new QueensPalette("dark", "Mücevher", "Jewel", new[]
			{
				new Color(0.72f, 0.20f, 0.28f, 1f), // Yakut
				new Color(0.14f, 0.56f, 0.42f, 1f), // Zümrüt
				new Color(0.82f, 0.58f, 0.14f, 1f), // Kehribar
				new Color(0.46f, 0.26f, 0.72f, 1f), // Ametist
				new Color(0.18f, 0.44f, 0.78f, 1f), // Safir
				new Color(0.72f, 0.24f, 0.56f, 1f), // Fuşya
				new Color(0.14f, 0.60f, 0.66f, 1f), // Turkuaz
				new Color(0.78f, 0.38f, 0.16f, 1f)  // Bakır
			})
		};

		public static QueensPalette CurrentQueensPalette
		{
			get
			{
				string id = StatsSaveService.Data.selectedQueensPaletteId;
				for (int i = 0; i < QueensPalettes.Length; i++)
				{
					if (QueensPalettes[i].Id == id) return QueensPalettes[i];
				}
				return QueensPalettes[0];
			}
		}

		public static void CycleQueensPalette()
		{
			string currentId = CurrentQueensPalette.Id;
			int idx = 0;
			for (int i = 0; i < QueensPalettes.Length; i++)
			{
				if (QueensPalettes[i].Id == currentId)
				{
					idx = (i + 1) % QueensPalettes.Length;
					break;
				}
			}
			StatsSaveService.Data.selectedQueensPaletteId = QueensPalettes[idx].Id;
			StatsSaveService.Save();
		}

		public static readonly QueensPalette[] PatchesPalettes =
		{
			new QueensPalette("vivid", "Canlı", "Vivid", new[]
			{
				new Color(1.00f, 0.78f, 0.18f, 1f), // Parlak Altın
				new Color(0.16f, 0.70f, 1.00f, 1f), // Canlı Gök Mavisi
				new Color(1.00f, 0.48f, 0.14f, 1f), // Canlı Turuncu
				new Color(0.16f, 0.84f, 0.50f, 1f), // Parlak Zümrüt
				new Color(0.68f, 0.42f, 1.00f, 1f), // Canlı Mor
				new Color(1.00f, 0.28f, 0.36f, 1f), // Parlak Mercan
				new Color(0.98f, 0.28f, 0.76f, 1f), // Parlak Fuşya
				new Color(0.18f, 0.82f, 0.84f, 1f), // Parlak Turkuaz
				new Color(0.62f, 0.88f, 0.22f, 1f), // Lime Yeşil
				new Color(0.32f, 0.54f, 1.00f, 1f)  // Kobalt Mavi
			}),
			new QueensPalette("pastel", "Sıcak Pastel", "Warm Pastel", new[]
			{
				new Color(1.00f, 0.68f, 0.58f, 1f), // Canlı Şeftali
				new Color(0.56f, 0.94f, 0.76f, 1f), // Canlı Nane
				new Color(1.00f, 0.88f, 0.48f, 1f), // Parlak Tereyağı
				new Color(0.80f, 0.68f, 1.00f, 1f), // Canlı Leylak
				new Color(0.54f, 0.84f, 1.00f, 1f), // Parlak Bebek Mavisi
				new Color(1.00f, 0.62f, 0.78f, 1f), // Canlı Gül
				new Color(0.74f, 0.94f, 0.52f, 1f), // Canlı Fıstık
				new Color(1.00f, 0.76f, 0.42f, 1f), // Parlak Kayısı
				new Color(0.54f, 0.94f, 0.92f, 1f), // Parlak Buz Turkuaz
				new Color(0.94f, 0.76f, 0.62f, 1f)  // Sıcak Krem
			}),
			new QueensPalette("autumn", "Sonbahar", "Autumn", new[]
			{
				new Color(0.94f, 0.38f, 0.24f, 1f), // Parlak Kiremit
				new Color(0.24f, 0.74f, 0.52f, 1f), // Canlı Çam
				new Color(0.98f, 0.72f, 0.16f, 1f), // Parlak Safran
				new Color(0.72f, 0.38f, 0.82f, 1f), // Canlı Mürdüm
				new Color(0.26f, 0.60f, 0.88f, 1f), // Canlı Deniz
				new Color(0.94f, 0.34f, 0.54f, 1f), // Parlak Nar
				new Color(0.68f, 0.80f, 0.24f, 1f), // Canlı Zeytin
				new Color(0.92f, 0.54f, 0.24f, 1f), // Parlak Tarçın
				new Color(0.22f, 0.76f, 0.78f, 1f), // Parlak Teal
				new Color(0.84f, 0.26f, 0.40f, 1f)  // Parlak Bordo
			}),
			new QueensPalette("jewel", "Mücevher", "Jewel", new[]
			{
				new Color(0.94f, 0.24f, 0.36f, 1f), // Parlak Yakut
				new Color(0.16f, 0.78f, 0.52f, 1f), // Parlak Zümrüt
				new Color(0.98f, 0.70f, 0.14f, 1f), // Parlak Kehribar
				new Color(0.58f, 0.32f, 0.94f, 1f), // Parlak Ametist
				new Color(0.22f, 0.56f, 0.98f, 1f), // Parlak Safir
				new Color(0.94f, 0.26f, 0.70f, 1f), // Parlak Fuşya
				new Color(0.14f, 0.80f, 0.84f, 1f), // Parlak Turkuaz
				new Color(0.96f, 0.44f, 0.16f, 1f), // Parlak Bakır
				new Color(0.46f, 0.84f, 0.26f, 1f), // Parlak Yeşim
				new Color(0.84f, 0.24f, 0.54f, 1f)  // Parlak Şarap
			})
		};

		public static QueensPalette CurrentPatchesPalette
		{
			get
			{
				string id = StatsSaveService.Data.selectedPatchesPaletteId;
				for (int i = 0; i < PatchesPalettes.Length; i++)
				{
					if (PatchesPalettes[i].Id == id) return PatchesPalettes[i];
				}
				return PatchesPalettes[0];
			}
		}

		public static void CyclePatchesPalette()
		{
			string currentId = CurrentPatchesPalette.Id;
			int idx = 0;
			for (int i = 0; i < PatchesPalettes.Length; i++)
			{
				if (PatchesPalettes[i].Id == currentId)
				{
					idx = (i + 1) % PatchesPalettes.Length;
					break;
				}
			}
			StatsSaveService.Data.selectedPatchesPaletteId = PatchesPalettes[idx].Id;
			StatsSaveService.Save();
		}

		private static string _activeBgId;
		private static Texture2D _activeBgTexture;
		private static Sprite _activeBgSprite;

		public static ThemePalette CurrentTheme
		{
			get
			{
				string id = StatsSaveService.Data.selectedThemeId;
				for (int i = 0; i < Themes.Length; i++)
				{
					if (Themes[i].Id == id) return Themes[i];
				}
				return Themes[0];
			}
		}

		public static BackgroundOption CurrentBackground
		{
			get
			{
				string id = StatsSaveService.Data.selectedBackgroundId;
				for (int i = 0; i < Backgrounds.Length; i++)
				{
					if (Backgrounds[i].Id == id) return Backgrounds[i];
				}
				return Backgrounds[0];
			}
		}

		public static void CycleTheme()
		{
			string currentId = CurrentTheme.Id;
			int idx = 0;
			for (int i = 0; i < Themes.Length; i++)
			{
				if (Themes[i].Id == currentId)
				{
					idx = (i + 1) % Themes.Length;
					break;
				}
			}
			StatsSaveService.Data.selectedThemeId = Themes[idx].Id;
			StatsSaveService.Save();
		}

		public static void CycleBackground()
		{
			string currentId = CurrentBackground.Id;
			int idx = 0;
			for (int i = 0; i < Backgrounds.Length; i++)
			{
				if (Backgrounds[i].Id == currentId)
				{
					idx = (i + 1) % Backgrounds.Length;
					break;
				}
			}
			StatsSaveService.Data.selectedBackgroundId = Backgrounds[idx].Id;
			StatsSaveService.Save();
		}

		public static void ApplyToScene(Transform canvasRoot, GameObject menuBackdrop)
		{
			ThemePalette theme = CurrentTheme;
			BackgroundOption bg = CurrentBackground;

			// 1. Arka Plan Görseli
			if (canvasRoot != null)
			{
				Transform bgTr = canvasRoot.Find("Background");
				if (bgTr != null)
				{
					Image bgImg = bgTr.GetComponent<Image>();
					Sprite sp = LoadBackgroundSprite(bg);
					if (bgImg != null && sp != null)
					{
						bgImg.sprite = sp;
					}
				}
			}

			// 2. Menü Karartması
			if (menuBackdrop != null)
			{
				Image bdImg = menuBackdrop.GetComponent<Image>();
				if (bdImg != null) bdImg.color = theme.BackdropOverlay;
			}

			if (canvasRoot == null) return;

			// 3. Üst / Alt Bar Arka Planları ve Paneller / Kartlar
			Image[] allImages = canvasRoot.GetComponentsInChildren<Image>(true);
			foreach (Image img in allImages)
			{
				string n = img.gameObject.name;
				if (n == "TopFullBg" || n == "BottomFullBg")
				{
					img.color = theme.BarBg;
				}
				else if (n == "QueensHintBox" || n == "StatsScroll")
				{
					RoundedSpriteProvider.Apply(img, theme.BarBg, 16);
					Outline ol = img.GetComponent<Outline>();
					if (ol != null) ol.effectColor = theme.ButtonBorder;
					if (n == "QueensHintBox")
					{
						TextMeshProUGUI ht = img.GetComponentInChildren<TextMeshProUGUI>(true);
						if (ht != null) ht.color = theme.ButtonText;
					}
				}
				else if (n == "VictoryTitleCard")
				{
					RoundedSpriteProvider.Apply(img, theme.BarBg, 22);
					Outline ol = img.GetComponent<Outline>();
					if (ol != null) ol.effectColor = theme.ButtonBorder;
				}
				else if (n == "AppearanceCard" || n == "AudioCard" || n == "GameplayCard" || n == "Card" || n == "ResultCard")
				{
					Color cardBg = theme.BarBg;
					cardBg.a = 0.94f;
					img.color = cardBg;
					Outline ol = img.GetComponent<Outline>();
					if (ol != null) ol.effectColor = theme.ButtonBorder;
				}
				else if (n == "VictoryFullBleed")
				{
					img.color = theme.BackdropOverlay;
				}
				else if (n == "QueensHintDismissOverlay" || n == "PatchesHintDismissOverlay")
				{
					img.color = Color.clear;
				}
			}

			// 4. Tüm Tema Uyumlu Butonlar (Wordle sanal klavye tuşları ve Queens hücreleri hariç)
			Button[] buttons = canvasRoot.GetComponentsInChildren<Button>(true);
			foreach (Button btn in buttons)
			{
				string n = btn.gameObject.name;
				if (n.StartsWith("Key_") || n == "StatusToast" || n == "DictionaryModal" || n == "MiddleDictModal" || n == "QueensHintBox" || n == "DailyResultModal" || n == "QueensHintDismissOverlay" || n == "PatchesHintDismissOverlay" || n == "HowToPlayModal" || n == "ModeSelectModal" ||
					n == "ResetStatsBtn" || n == "DeleteAccBtn" || n == "ConfirmResetBtn" || n == "ConfirmDelBtn" || n == "AcceptBtn" || n == "RejectBtn" || n == "RemoveBtn")
					continue;
				if (btn.GetComponent<Queens.View.CellView>() != null)
					continue;

				StyleButtonWithTheme(btn.gameObject, theme);
			}

			// 5. Başlıklar ve Sayaçlar
			string[] titleNames = { "HubTitle", "StatsTitle", "SettingsTitle", "DailyTitle", "Title", "WordleTitle", "QueensTimer", "PatchesTimer", "DailyDate", "Header" };
			string[] subtitleNames = { "GuessCount", "SubTitleLabel", "StepCount" };
			TextMeshProUGUI[] tmps = canvasRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
			foreach (var tmp in tmps)
			{
				string tn = tmp.gameObject.name;
				bool matched = false;
				for (int i = 0; i < titleNames.Length; i++)
				{
					if (tn == titleNames[i])
					{
						tmp.color = theme.AccentText;
						matched = true;
						break;
					}
				}
				if (!matched)
				{
					for (int i = 0; i < subtitleNames.Length; i++)
					{
						if (tn == subtitleNames[i])
						{
							tmp.color = theme.ButtonText;
							break;
						}
					}
				}
			}
		}

		public static void StyleButtonWithTheme(GameObject btnObj, ThemePalette theme)
		{
			if (btnObj == null || btnObj.GetComponent<Queens.View.CellView>() != null) return;

			// MiddleWordController'ın CreateButton'unda iç "Inner" görseli varsa onu boya
			Transform innerTr = btnObj.transform.Find("Inner");
			if (innerTr != null)
			{
				Image borderImg = btnObj.GetComponent<Image>();
				if (borderImg != null) RoundedSpriteProvider.Apply(borderImg, theme.ButtonBorder, 18);

				Image innerImg = innerTr.GetComponent<Image>();
				if (innerImg != null) RoundedSpriteProvider.Apply(innerImg, theme.ButtonBg, 18);
			}
			else
			{
				Image img = btnObj.GetComponent<Image>();
				if (img != null) RoundedSpriteProvider.Apply(img, theme.ButtonBg, 18);

				Outline outline = btnObj.GetComponent<Outline>();
				if (outline != null) outline.effectColor = theme.ButtonBorder;
			}

			TextMeshProUGUI tmp = btnObj.GetComponentInChildren<TextMeshProUGUI>(true);
			if (tmp != null) tmp.color = theme.ButtonText;

			Transform gearTr = btnObj.transform.Find("GearIcon");
			if (gearTr != null)
			{
				Image gearImg = gearTr.GetComponent<Image>();
				if (gearImg != null) gearImg.color = theme.ButtonText;
			}
		}

		private static Sprite LoadBackgroundSprite(BackgroundOption bg)
		{
			if (_activeBgId == bg.Id && _activeBgSprite != null)
				return _activeBgSprite;

			if (_activeBgSprite != null)
			{
				UnityEngine.Object.Destroy(_activeBgSprite);
				_activeBgSprite = null;
			}
			if (_activeBgTexture != null)
			{
				Resources.UnloadAsset(_activeBgTexture);
				_activeBgTexture = null;
			}

			Texture2D tex = Resources.Load<Texture2D>(bg.ResourcePath);
			if (tex == null) return null;

			_activeBgId = bg.Id;
			_activeBgTexture = tex;
			_activeBgSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
			return _activeBgSprite;
		}

		private static readonly System.Collections.Generic.Dictionary<string, Sprite> _previewBgSprites =
			new System.Collections.Generic.Dictionary<string, Sprite>();

		public static Sprite LoadBackgroundPreviewSprite(string bgId)
		{
			BackgroundOption chosen = Backgrounds[0];
			if (!string.IsNullOrEmpty(bgId))
			{
				for (int i = 0; i < Backgrounds.Length; i++)
				{
					if (Backgrounds[i].Id == bgId)
					{
						chosen = Backgrounds[i];
						break;
					}
				}
			}

			if (_previewBgSprites.TryGetValue(chosen.Id, out Sprite cached) && cached != null)
				return cached;

			Texture2D tex = Resources.Load<Texture2D>(chosen.ResourcePath);
			if (tex == null) return null;
			Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
			_previewBgSprites[chosen.Id] = sp;
			return sp;
		}
	}
}
