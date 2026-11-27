using System.Text;
using DG.Tweening;
using Queens.Controller;
using Queens.Data;
using Queens.MiddleWord.Controller;
using Queens.Wordle.Controller;
using Queens.Wordle.Model;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Queens.UI
{
	public class UIManager : MonoBehaviour
	{
		[Header("Bağımlılıklar")]
		[SerializeField] private GameController gameController;

		[Header("Paneller")]
		[SerializeField] private GameObject mainMenuPanel; // Oyun Seçimi (6x6, 7x7, Wordle TR, Wordle EN)
		[SerializeField] private GameObject inGamePanel;
		[SerializeField] private GameObject victoryPanel;

		[Header("Popup Bildirimi")]
		[SerializeField] private CanvasGroup popupGroup;
		[SerializeField] private float popDuration = 0.22f;

		private Sequence _popupSequence;
		private WordleController _wordleController;
		private MiddleWordController _middleWordController;

		private GameObject _menuBackdrop;
		private GameObject _homeMenuPanel;
		private GameObject _statsPanel;
		private GameObject _settingsPanel;

		private RectTransform _statsContentRoot;
		private Transform _canvasRoot;
		private TextMeshProUGUI _autoCrossBtnText;
		private TextMeshProUGUI _themeBtnText;
		private TextMeshProUGUI _bgBtnText;
		private TextMeshProUGUI _queensPaletteBtnText;
		private TMP_FontAsset _sharedFont;

		private void OnEnable()
		{
			if (gameController == null)
				gameController = FindFirstObjectByType<GameController>();

			if (gameController != null)
			{
				gameController.OnMenuRequested += ShowMainMenu;
				gameController.OnGameStarted += ShowInGameUI;
				gameController.OnLevelWon += ShowVictoryPanel;
				gameController.OnNoErrorsFound += ShowToastMessage;
			}

			if (_wordleController != null)
				_wordleController.OnBackToMenuRequested += ShowGameSelectMenu;

			if (_middleWordController != null)
				_middleWordController.OnBackToMenuRequested += ShowGameSelectMenu;
		}

		private void OnDisable()
		{
			if (gameController != null)
			{
				gameController.OnMenuRequested -= ShowMainMenu;
				gameController.OnGameStarted -= ShowInGameUI;
				gameController.OnLevelWon -= ShowVictoryPanel;
				gameController.OnNoErrorsFound -= ShowToastMessage;
			}

			if (_wordleController != null)
				_wordleController.OnBackToMenuRequested -= ShowGameSelectMenu;

			if (_middleWordController != null)
				_middleWordController.OnBackToMenuRequested -= ShowGameSelectMenu;
		}

		private void Awake()
		{
			StatsSaveService.Load();

			if (mainMenuPanel != null)
			{
				var sampleTmp = mainMenuPanel.GetComponentInChildren<TextMeshProUGUI>(true);
				if (sampleTmp != null) _sharedFont = sampleTmp.font;
			}

			SetupHubPanels();
		}

		private void Start()
		{
			if (popupGroup != null)
			{
				popupGroup.alpha = 0f;
				popupGroup.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
				popupGroup.gameObject.SetActive(false);
			}

			ShowMainMenu();
		}

		private void SetupHubPanels()
		{
			if (mainMenuPanel == null || mainMenuPanel.transform.parent == null) return;
			Transform canvasRoot = mainMenuPanel.transform.parent;
			_canvasRoot = canvasRoot;

			// 0. Tam ekran karartma arka planı (Safe Area'dan etkilenmez -> çentik üstünde açık şerit kalmaz!)
			_menuBackdrop = new GameObject("MenuBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			_menuBackdrop.transform.SetParent(canvasRoot, false);
			StretchFull(_menuBackdrop.GetComponent<RectTransform>());
			Image backdropImg = _menuBackdrop.GetComponent<Image>();
			backdropImg.color = new Color(0.08f, 0.06f, 0.10f, 0.76f);
			backdropImg.raycastTarget = false;
			_menuBackdrop.transform.SetSiblingIndex(mainMenuPanel.transform.GetSiblingIndex());

			// mainMenuPanel kendi karartmasını kapatıp sadece SafeArea içinde butonları tutsun
			Image mainMenuImg = mainMenuPanel.GetComponent<Image>();
			if (mainMenuImg != null)
			{
				mainMenuImg.color = new Color(0f, 0f, 0f, 0f);
				mainMenuImg.raycastTarget = false;
			}

			// 1. WordlePanel oluştur
			GameObject wordleObj = new GameObject("WordlePanel", typeof(RectTransform), typeof(WordleController));
			wordleObj.transform.SetParent(canvasRoot, false);
			StretchFull(wordleObj.GetComponent<RectTransform>());
			wordleObj.SetActive(false);

			_wordleController = wordleObj.GetComponent<WordleController>();
			_wordleController.OnBackToMenuRequested += ShowGameSelectMenu;

			// 1b. MiddleWordPanel oluştur
			GameObject middleObj = new GameObject("MiddleWordPanel", typeof(RectTransform), typeof(MiddleWordController));
			middleObj.transform.SetParent(canvasRoot, false);
			StretchFull(middleObj.GetComponent<RectTransform>());
			middleObj.SetActive(false);

			_middleWordController = middleObj.GetComponent<MiddleWordController>();
			_middleWordController.OnBackToMenuRequested += ShowGameSelectMenu;

			EnsureSafeArea(mainMenuPanel);
			EnsureSafeArea(inGamePanel);
			EnsureSafeArea(victoryPanel);

			// 2. Oyun Seçim Ekranında (mainMenuPanel) tüm mod butonlarını (6x6, 7x7, Wordle TR, Wordle EN)
			//    doğrudan GridLayoutGroup içine taşı ki soldan sağa sığdıkça dizilsinler
			if (mainMenuPanel.transform.childCount > 0)
			{
				Transform levelPanel = mainMenuPanel.transform.GetChild(0);
				if (levelPanel.name == "LevelPanel")
				{
					while (levelPanel.childCount > 0)
					{
						levelPanel.GetChild(0).SetParent(mainMenuPanel.transform, false);
					}
					levelPanel.gameObject.SetActive(false);
				}
			}

			CreateSquareModeButton(mainMenuPanel.transform, "WordleTRButton", "WORDLE\nTR", Vector2.zero, () => OpenWordleMode(WordleLanguage.TR));
			CreateSquareModeButton(mainMenuPanel.transform, "WordleENButton", "WORDLE\nEN", Vector2.zero, () => OpenWordleMode(WordleLanguage.EN));
			CreateSquareModeButton(mainMenuPanel.transform, "MiddleTRButton", "MIDDLE\nTR", Vector2.zero, () => OpenMiddleWordMode(WordleLanguage.TR));
			CreateSquareModeButton(mainMenuPanel.transform, "MiddleENButton", "MIDDLE\nEN", Vector2.zero, () => OpenMiddleWordMode(WordleLanguage.EN));

			GameObject backBtn = CreateHubButton(mainMenuPanel.transform, "GameSelectBackBtn", "Geri", new Vector2(0f, 1f), new Vector2(120f, -85f), new Vector2(160f, 84f), ShowMainMenu);
			backBtn.AddComponent<LayoutElement>().ignoreLayout = true;

			// 3. Ana Menü (Oyna / İstatistikler / Ayarlar)
			BuildHomeMenuPanel(canvasRoot);
			BuildStatsPanel(canvasRoot);
			BuildSettingsPanel(canvasRoot);

			// 4. Sahnedeki mevcut tüm butonları (6x6, 7x7, Hint, Check, Undo, Victory, Geri) tek paletle birleştir
			ApplyConsistentButtonStyle(mainMenuPanel);
			ApplyConsistentButtonStyle(inGamePanel);
			ApplyConsistentButtonStyle(victoryPanel);

			// 5. Queens üst/alt bar karartılarını ve victory arka planını safe area dışına taşır; Next Level butonunu ortala ve dikdörtgen yap
			ExtendBarsPastSafeArea(inGamePanel);
			FixVictoryPanelLayout();

			// 6. Kayıtlı tema ve arka planı uygula
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
		}

		private static void ExtendBarsPastSafeArea(GameObject root)
		{
			if (root == null) return;
			Image[] images = root.GetComponentsInChildren<Image>(true);
			foreach (Image img in images)
			{
				if (img.GetComponent<Button>() != null) continue;
				RectTransform rt = img.GetComponent<RectTransform>();
				if (rt == null) continue;

				bool isFullWidth = Mathf.Approximately(rt.anchorMin.x, 0f) && Mathf.Approximately(rt.anchorMax.x, 1f);
				if (!isFullWidth) continue;

				// Üst bar
				if (rt.anchorMin.y >= 0.85f && rt.anchorMax.y >= 0.99f)
				{
					Color c = img.color;
					img.color = Color.clear;
					img.raycastTarget = false;
					AddSeamlessBarBg(img.transform, "TopFullBg", new Vector2(-300f, 0f), new Vector2(300f, 400f), c);
				}
				// Alt bar
				else if (rt.anchorMin.y <= 0.01f && rt.anchorMax.y <= 0.25f)
				{
					Color c = img.color;
					img.color = Color.clear;
					img.raycastTarget = false;
					AddSeamlessBarBg(img.transform, "BottomFullBg", new Vector2(-300f, -400f), new Vector2(300f, 0f), c);
				}
			}
		}

		private static void AddSeamlessBarBg(Transform parent, string name, Vector2 offsetMin, Vector2 offsetMax, Color color)
		{
			if (parent.Find(name) != null) return;
			GameObject bleed = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			bleed.transform.SetParent(parent, false);
			bleed.transform.SetAsFirstSibling();

			RectTransform rt = bleed.GetComponent<RectTransform>();
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = offsetMin;
			rt.offsetMax = offsetMax;

			Image bleedImg = bleed.GetComponent<Image>();
			bleedImg.color = color;
			bleedImg.raycastTarget = false;
		}

		private void FixVictoryPanelLayout()
		{
			if (victoryPanel == null) return;

			// Victory panel kendi arka plan karartmasını SafeArea dışına da uzatsın
			Image bgImg = victoryPanel.GetComponent<Image>();
			if (bgImg != null && bgImg.color.a > 0.01f)
			{
				Color c = bgImg.color;
				bgImg.color = Color.clear;
				GameObject fullBg = new GameObject("VictoryFullBleed", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
				fullBg.transform.SetParent(victoryPanel.transform, false);
				fullBg.transform.SetAsFirstSibling();
				RectTransform rt = fullBg.GetComponent<RectTransform>();
				rt.anchorMin = Vector2.zero;
				rt.anchorMax = Vector2.one;
				rt.offsetMin = new Vector2(-300f, -400f);
				rt.offsetMax = new Vector2(300f, 400f);
				Image fullImg = fullBg.GetComponent<Image>();
				fullImg.color = c;
				fullImg.raycastTarget = false;
			}

			// Next Level butonunu ortala ve dikdörtgen yap
			Button[] buttons = victoryPanel.GetComponentsInChildren<Button>(true);
			foreach (Button btn in buttons)
			{
				string n = btn.gameObject.name.ToLowerInvariant();
				if (n.Contains("close") || n.Contains("back") || n.Contains("geri") || n.Contains("exit"))
					continue;

				TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
				string label = tmp != null ? tmp.text.Trim().ToLowerInvariant() : string.Empty;
				if (label == "x" || label == "geri")
					continue;

				if (n.Contains("next") || label.Contains("next") || label.Contains("sonraki") || label.Contains("devam"))
				{
					RectTransform rt = btn.GetComponent<RectTransform>();
					rt.anchorMin = new Vector2(0.5f, rt.anchorMin.y);
					rt.anchorMax = new Vector2(0.5f, rt.anchorMax.y);
					rt.pivot = new Vector2(0.5f, 0.5f);
					rt.anchoredPosition = new Vector2(0f, rt.anchoredPosition.y);
					rt.sizeDelta = new Vector2(400f, 104f);

					if (tmp != null)
					{
						StretchFull(tmp.GetComponent<RectTransform>());
						tmp.alignment = TextAlignmentOptions.Center;
					}
				}
			}
		}

		private static void EnsureSafeArea(GameObject panel)
		{
			if (panel != null && panel.GetComponent<SafeAreaFitter>() == null)
			{
				panel.AddComponent<SafeAreaFitter>();
			}
		}

		private static void ApplyConsistentButtonStyle(GameObject root)
		{
			if (root == null) return;
			Button[] buttons = root.GetComponentsInChildren<Button>(true);
			foreach (var btn in buttons)
			{
				if (btn.GetComponent<Queens.View.CellView>() != null) continue;
				StyleButton(btn.gameObject);
			}
		}

		private static void StyleButton(GameObject btnObj)
		{
			Image img = btnObj.GetComponent<Image>();
			if (img != null)
			{
				RoundedSpriteProvider.Apply(img, new Color(0.165f, 0.137f, 0.188f, 1f), 18);
			}

			Outline outline = btnObj.GetComponent<Outline>();
			if (outline == null) outline = btnObj.AddComponent<Outline>();
			outline.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.85f); // Sıcak kehribar-altın çerçeve
			outline.effectDistance = new Vector2(3f, 3f);

			TextMeshProUGUI tmp = btnObj.GetComponentInChildren<TextMeshProUGUI>(true);
			if (tmp != null)
				tmp.color = new Color(0.96f, 0.94f, 0.90f, 1f);
		}

		private void BuildHomeMenuPanel(Transform canvasRoot)
		{
			_homeMenuPanel = CreateOverlayPanel("HomeMenuPanel", canvasRoot, Color.clear);

			CreateLabel(_homeMenuPanel.transform, "HubTitle", "PUZZLE HUB", 60f, new Vector2(0.5f, 0.76f), new Vector2(700f, 120f), new Color(0.95f, 0.80f, 0.48f, 1f));

			CreateHubButton(_homeMenuPanel.transform, "PlayBtn", "OYNA", new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(440f, 120f), ShowGameSelectMenu);
			CreateHubButton(_homeMenuPanel.transform, "StatsBtn", "İSTATİSTİKLER", new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(440f, 120f), ShowStatsPanel);
			CreateHubButton(_homeMenuPanel.transform, "SettingsBtn", "AYARLAR", new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(440f, 120f), ShowSettingsPanel);
		}

		private void BuildStatsPanel(Transform canvasRoot)
		{
			_statsPanel = CreateOverlayPanel("StatsPanel", canvasRoot, Color.clear);

			CreateLabel(_statsPanel.transform, "StatsTitle", "İSTATİSTİKLER", 46f, new Vector2(0.5f, 0.92f), new Vector2(600f, 80f), new Color(0.95f, 0.80f, 0.48f, 1f));
			CreateHubButton(_statsPanel.transform, "StatsBackBtn", "Geri", new Vector2(0f, 1f), new Vector2(110f, -75f), new Vector2(150f, 76f), ShowMainMenu);

			// Kaydırılabilir ScrollRect Kartı
			GameObject scrollObj = new GameObject("StatsScroll", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(ScrollRect), typeof(RectMask2D));
			scrollObj.transform.SetParent(_statsPanel.transform, false);
			RectTransform scrollRectTransform = scrollObj.GetComponent<RectTransform>();
			scrollRectTransform.anchorMin = new Vector2(0.05f, 0.05f);
			scrollRectTransform.anchorMax = new Vector2(0.95f, 0.85f);
			scrollRectTransform.offsetMin = Vector2.zero;
			scrollRectTransform.offsetMax = Vector2.zero;
			scrollObj.GetComponent<Image>().color = new Color(0.11f, 0.09f, 0.14f, 0.95f);

			Outline outline = scrollObj.GetComponent<Outline>();
			outline.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.80f);
			outline.effectDistance = new Vector2(3f, 3f);

			GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			contentObj.transform.SetParent(scrollObj.transform, false);
			_statsContentRoot = contentObj.GetComponent<RectTransform>();
			_statsContentRoot.anchorMin = new Vector2(0f, 1f);
			_statsContentRoot.anchorMax = new Vector2(1f, 1f);
			_statsContentRoot.pivot = new Vector2(0.5f, 1f);
			_statsContentRoot.anchoredPosition = Vector2.zero;
			_statsContentRoot.sizeDelta = Vector2.zero;

			VerticalLayoutGroup vLayout = contentObj.GetComponent<VerticalLayoutGroup>();
			vLayout.padding = new RectOffset(32, 32, 28, 36);
			vLayout.spacing = 18f;
			vLayout.childAlignment = TextAnchor.UpperLeft;
			vLayout.childControlWidth = true;
			vLayout.childControlHeight = true;
			vLayout.childForceExpandWidth = true;
			vLayout.childForceExpandHeight = false;

			ContentSizeFitter fitter = contentObj.GetComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
			sr.viewport = scrollRectTransform;
			sr.content = _statsContentRoot;
			sr.horizontal = false;
			sr.vertical = true;
			sr.movementType = ScrollRect.MovementType.Elastic;
			sr.scrollSensitivity = 35f;

			_statsPanel.SetActive(false);
		}

		private void BuildSettingsPanel(Transform canvasRoot)
		{
			_settingsPanel = CreateOverlayPanel("SettingsPanel", canvasRoot, Color.clear);

			CreateLabel(_settingsPanel.transform, "SettingsTitle", "AYARLAR", 48f, new Vector2(0.5f, 0.88f), new Vector2(600f, 90f), new Color(0.95f, 0.80f, 0.48f, 1f));
			CreateHubButton(_settingsPanel.transform, "SettingsBackBtn", "Geri", new Vector2(0f, 1f), new Vector2(110f, -80f), new Vector2(150f, 80f), ShowMainMenu);

			GameObject autoCrossBtn = CreateHubButton(_settingsPanel.transform, "AutoCrossBtn", "", new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(580f, 96f), ToggleAutoCross);
			_autoCrossBtnText = autoCrossBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject themeBtn = CreateHubButton(_settingsPanel.transform, "ThemeBtn", "", new Vector2(0.5f, 0.59f), Vector2.zero, new Vector2(580f, 96f), CycleTheme);
			_themeBtnText = themeBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject bgBtn = CreateHubButton(_settingsPanel.transform, "BackgroundBtn", "", new Vector2(0.5f, 0.46f), Vector2.zero, new Vector2(580f, 96f), CycleBackground);
			_bgBtnText = bgBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject queensPalBtn = CreateHubButton(_settingsPanel.transform, "QueensPaletteBtn", "", new Vector2(0.5f, 0.33f), Vector2.zero, new Vector2(580f, 96f), CycleQueensPalette);
			_queensPaletteBtnText = queensPalBtn.GetComponentInChildren<TextMeshProUGUI>();

			RefreshSettingsUI();

			CreateHubButton(_settingsPanel.transform, "ResetStatsBtn", "İstatistikleri Sıfırla", new Vector2(0.5f, 0.19f), Vector2.zero, new Vector2(580f, 96f), () =>
			{
				StatsSaveService.ResetAll();
				ShowToastMessage();
			});

			_settingsPanel.SetActive(false);
		}

		private void ToggleAutoCross()
		{
			StatsSaveService.Data.autoCrossEnabled = !StatsSaveService.Data.autoCrossEnabled;
			StatsSaveService.Save();
			RefreshSettingsUI();
		}

		private void CycleTheme()
		{
			ThemeManager.CycleTheme();
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
			RefreshSettingsUI();
		}

		private void CycleBackground()
		{
			ThemeManager.CycleBackground();
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
			RefreshSettingsUI();
		}

		private void CycleQueensPalette()
		{
			ThemeManager.CycleQueensPalette();
			RefreshSettingsUI();
		}

		private void RefreshSettingsUI()
		{
			if (_autoCrossBtnText != null)
			{
				string stateText = StatsSaveService.Data.autoCrossEnabled ? "AÇIK" : "KAPALI";
				_autoCrossBtnText.text = $"Queens Otomatik Çarpı: {stateText}";
			}
			if (_themeBtnText != null)
				_themeBtnText.text = $"Tema: {ThemeManager.CurrentTheme.DisplayName}";
			if (_bgBtnText != null)
				_bgBtnText.text = $"Arka Plan: {ThemeManager.CurrentBackground.DisplayName}";
			if (_queensPaletteBtnText != null)
				_queensPaletteBtnText.text = $"Queens Blokları: {ThemeManager.CurrentQueensPalette.DisplayName}";
		}

		private void RefreshStatsUI()
		{
			if (_statsContentRoot == null) return;

			for (int i = _statsContentRoot.childCount - 1; i >= 0; i--)
			{
				Destroy(_statsContentRoot.GetChild(i).gameObject);
			}

			PlayerStatsData d = StatsSaveService.Data;
			int totalWins = d.queens6Solved + d.queens7Solved + d.wordleWon + d.middleWon;

			// 1. GENEL & QUEENS ÖZET
			AddStatsSectionHeader("GENEL & QUEENS");
			AddStatsTextBlock(
				$"• Toplam Oyun Süresi: {StatsSaveService.FormatDuration(d.totalPlayTimeSeconds)}\n" +
				$"• Toplam Kazanılan Oyun: {totalWins}\n" +
				$"• Queens 6x6: {d.queens6Solved} çözüm  |  En Hızlı: {StatsSaveService.FormatDuration(d.queens6BestTime)}\n" +
				$"• Queens 7x7: {d.queens7Solved} çözüm  |  En Hızlı: {StatsSaveService.FormatDuration(d.queens7BestTime)}");

			// 2. WORDLE GENEL DAĞILIM
			AddWordleDistributionBlock("WORDLE — GENEL DAĞILIM", d.wordlePlayed, d.wordleWon, d.wordleCurrentStreak, d.wordleBestStreak, d.wordleGuessDistribution);

			// 3. MOD BAZLI DAĞILIMLAR (TR 5/6/7, EN 5/6/7)
			(string key, string title)[] modes =
			{
				("TR_5", "WORDLE — TR 5 HARFLİ"),
				("TR_6", "WORDLE — TR 6 HARFLİ"),
				("TR_7", "WORDLE — TR 7 HARFLİ"),
				("EN_5", "WORDLE — EN 5 HARFLİ"),
				("EN_6", "WORDLE — EN 6 HARFLİ"),
				("EN_7", "WORDLE — EN 7 HARFLİ")
			};

			foreach (var m in modes)
			{
				WordleModeStats ms = StatsSaveService.GetOrCreateWordleMode(m.key);
				AddWordleDistributionBlock(m.title, ms.played, ms.won, ms.currentStreak, ms.bestStreak, ms.guessDistribution);
			}

			// 4. MIDDLE WORD İSTATİSTİKLERİ (GENEL + TR + EN)
			AddWordleDistributionBlock("MIDDLE WORD — GENEL DAĞILIM", d.middlePlayed, d.middleWon, d.middleCurrentStreak, d.middleBestStreak, d.middleGuessDistribution);
			MiddleWordModeStats mwTr = StatsSaveService.GetOrCreateMiddleWordMode("TR");
			AddWordleDistributionBlock("MIDDLE WORD — TR", mwTr.played, mwTr.won, mwTr.currentStreak, mwTr.bestStreak, mwTr.guessDistribution);
			MiddleWordModeStats mwEn = StatsSaveService.GetOrCreateMiddleWordMode("EN");
			AddWordleDistributionBlock("MIDDLE WORD — EN", mwEn.played, mwEn.won, mwEn.currentStreak, mwEn.bestStreak, mwEn.guessDistribution);

			// 5. SON ÇÖZÜLEN KELİMELER
			AddStatsSectionHeader("SON ÇÖZÜLEN KELİMELER");
			if (d.solvedWords.Count == 0)
			{
				AddStatsTextBlock("• Henüz çözülen kelime yok.");
			}
			else
			{
				StringBuilder sb = new StringBuilder();
				int maxShow = Mathf.Min(15, d.solvedWords.Count);
				for (int i = 0; i < maxShow; i++)
				{
					sb.AppendLine($"• {d.solvedWords[i]}");
				}
				AddStatsTextBlock(sb.ToString().TrimEnd());
			}

			_statsContentRoot.anchoredPosition = Vector2.zero;
		}

		private void AddWordleDistributionBlock(string title, int played, int won, int streak, int bestStreak, int[] dist)
		{
			int winRate = played > 0 ? Mathf.RoundToInt((won / (float)played) * 100f) : 0;
			AddStatsSectionHeader(title);
			AddStatsTextBlock($"Oynanan: {played}   |   Kazanılan: {won} (%{winRate})   |   Seri: {streak} (Rekor: {bestStreak})");

			if (dist == null || dist.Length == 0) return;

			int maxVal = 1;
			for (int i = 0; i < dist.Length; i++)
			{
				if (dist[i] > maxVal) maxVal = dist[i];
			}

			for (int i = 0; i < dist.Length; i++)
			{
				AddDistributionBarRow(i + 1, dist[i], maxVal);
			}
		}

		private void AddDistributionBarRow(int guessNum, int count, int maxVal)
		{
			GameObject rowObj = new GameObject($"BarRow_{guessNum}", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
			rowObj.transform.SetParent(_statsContentRoot, false);
			rowObj.GetComponent<LayoutElement>().minHeight = 36f;

			HorizontalLayoutGroup hLayout = rowObj.GetComponent<HorizontalLayoutGroup>();
			hLayout.spacing = 12f;
			hLayout.childAlignment = TextAnchor.MiddleLeft;
			hLayout.childControlWidth = true;
			hLayout.childControlHeight = true;
			hLayout.childForceExpandWidth = false;
			hLayout.childForceExpandHeight = true;

			// Sol sıra numarası (1..6)
			GameObject numObj = new GameObject("Num", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
			numObj.transform.SetParent(rowObj.transform, false);
			LayoutElement numLe = numObj.GetComponent<LayoutElement>();
			numLe.minWidth = 36f;
			numLe.preferredWidth = 36f;
			TextMeshProUGUI numTmp = numObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) numTmp.font = _sharedFont;
			numTmp.text = guessNum.ToString();
			numTmp.fontSize = 24f;
			numTmp.fontStyle = FontStyles.Bold;
			numTmp.alignment = TextAlignmentOptions.Center;
			numTmp.color = new Color(0.94f, 0.96f, 0.99f, 1f);

			// Yatay Çubuk (Bar) — sayı büyüklüğüne göre belirgin şekilde uzar
			float ratio = count > 0 ? count / (float)maxVal : 0f;
			float barWidth = count > 0 ? Mathf.Lerp(64f, 700f, ratio) : 44f;

			GameObject barObj = new GameObject("Bar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
			barObj.transform.SetParent(rowObj.transform, false);
			LayoutElement barLe = barObj.GetComponent<LayoutElement>();
			barLe.minWidth = barWidth;
			barLe.preferredWidth = barWidth;
			barObj.GetComponent<RectTransform>().sizeDelta = new Vector2(barWidth, 34f);
			RoundedSpriteProvider.Apply(
				barObj.GetComponent<Image>(),
				count > 0 ? new Color(0.85f, 0.51f, 0.17f, 1f) : new Color(0.20f, 0.17f, 0.24f, 1f),
				8);

			GameObject countObj = new GameObject("Count", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			countObj.transform.SetParent(barObj.transform, false);
			RectTransform cRect = countObj.GetComponent<RectTransform>();
			cRect.anchorMin = Vector2.zero;
			cRect.anchorMax = Vector2.one;
			cRect.offsetMin = new Vector2(8f, 0f);
			cRect.offsetMax = new Vector2(-10f, 0f);

			TextMeshProUGUI countTmp = countObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) countTmp.font = _sharedFont;
			countTmp.text = count.ToString();
			countTmp.fontSize = 22f;
			countTmp.fontStyle = FontStyles.Bold;
			countTmp.alignment = TextAlignmentOptions.MidlineRight;
			countTmp.color = Color.white;
		}

		private void AddStatsSectionHeader(string title)
		{
			GameObject obj = new GameObject("Header", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
			obj.transform.SetParent(_statsContentRoot, false);
			obj.GetComponent<LayoutElement>().minHeight = 40f;

			TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) tmp.font = _sharedFont;
			tmp.text = title;
			tmp.fontSize = 28f;
			tmp.fontStyle = FontStyles.Bold;
			tmp.color = new Color(0.95f, 0.80f, 0.48f, 1f);
		}

		private void AddStatsTextBlock(string content)
		{
			GameObject obj = new GameObject("TextBlock", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			obj.transform.SetParent(_statsContentRoot, false);

			TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) tmp.font = _sharedFont;
			tmp.text = content;
			tmp.fontSize = 24f;
			tmp.textWrappingMode = TextWrappingModes.Normal;
			tmp.color = new Color(0.92f, 0.94f, 0.98f, 1f);
		}

		private GameObject CreateOverlayPanel(string name, Transform parent, Color bgColor)
		{
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(SafeAreaFitter));
			obj.transform.SetParent(parent, false);
			StretchFull(obj.GetComponent<RectTransform>());
			return obj;
		}

		private void CreateLabel(Transform parent, string name, string text, float fontSize, Vector2 anchor, Vector2 size, Color color)
		{
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			obj.transform.SetParent(parent, false);
			RectTransform rect = obj.GetComponent<RectTransform>();
			rect.anchorMin = anchor;
			rect.anchorMax = anchor;
			rect.sizeDelta = size;

			TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) tmp.font = _sharedFont;
			tmp.text = text;
			tmp.fontSize = fontSize;
			tmp.fontStyle = FontStyles.Bold;
			tmp.alignment = TextAlignmentOptions.Center;
			tmp.color = color;
			tmp.raycastTarget = false;
		}

		private void CreateSquareModeButton(Transform parent, string name, string label, Vector2 anchoredPos, System.Action onClick)
		{
			CreateHubButton(parent, name, label, new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(200f, 200f), onClick);
		}

		private GameObject CreateHubButton(Transform parent, string name, string label, Vector2 anchor, Vector2 anchoredPos, Vector2 size, System.Action onClick)
		{
			GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			btnObj.transform.SetParent(parent, false);
			RectTransform rect = btnObj.GetComponent<RectTransform>();
			rect.anchorMin = anchor;
			rect.anchorMax = anchor;
			rect.anchoredPosition = anchoredPos;
			rect.sizeDelta = size;
			StyleButton(btnObj);

			GameObject labelObj = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			labelObj.transform.SetParent(btnObj.transform, false);
			StretchFull(labelObj.GetComponent<RectTransform>());

			TextMeshProUGUI tmp = labelObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) tmp.font = _sharedFont;
			tmp.text = label;
			tmp.fontSize = 30f;
			tmp.fontStyle = FontStyles.Bold;
			tmp.alignment = TextAlignmentOptions.Center;
			tmp.color = new Color(0.96f, 0.97f, 0.99f, 1f);
			tmp.raycastTarget = false;

			btnObj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
			return btnObj;
		}

		private static void StretchFull(RectTransform rect)
		{
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
		}

		private void OpenWordleMode(WordleLanguage language)
		{
			HideAllPanels();
			_wordleController?.OpenWordle(language);
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
		}

		private void OpenMiddleWordMode(WordleLanguage language)
		{
			HideAllPanels();
			_middleWordController?.OpenMiddleWord(language);
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
		}

		public void ShowMainMenu()
		{
			HideAllPanels();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(true);
			if (_homeMenuPanel != null) _homeMenuPanel.SetActive(true);
		}

		public void ShowGameSelectMenu()
		{
			HideAllPanels();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(true);
			mainMenuPanel.SetActive(true);
		}

		public void ShowStatsPanel()
		{
			HideAllPanels();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(true);
			RefreshStatsUI();
			if (_statsPanel != null) _statsPanel.SetActive(true);
		}

		public void ShowSettingsPanel()
		{
			HideAllPanels();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(true);
			RefreshSettingsUI();
			if (_settingsPanel != null) _settingsPanel.SetActive(true);
		}

		public void ShowInGameUI()
		{
			HideAllPanels();
			inGamePanel.SetActive(true);
		}

		public void ShowVictoryPanel()
		{
			HideAllPanels();
			victoryPanel.SetActive(true);
		}

		private void HideAllPanels()
		{
			_wordleController?.CloseWordle();
			_middleWordController?.CloseMiddleWord();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(false);
			if (_homeMenuPanel != null) _homeMenuPanel.SetActive(false);
			if (_statsPanel != null) _statsPanel.SetActive(false);
			if (_settingsPanel != null) _settingsPanel.SetActive(false);
			mainMenuPanel.SetActive(false);
			inGamePanel.SetActive(false);
			victoryPanel.SetActive(false);
		}

		public void ShowToastMessage()
		{
			if (popupGroup == null) return;

			_popupSequence?.Kill();
			popupGroup.gameObject.SetActive(true);
			popupGroup.alpha = 0f;
			popupGroup.transform.localScale = Vector3.one * 0.7f;

			_popupSequence = DOTween.Sequence()
				.Append(popupGroup.DOFade(1f, popDuration))
				.Join(popupGroup.transform.DOScale(1f, popDuration).SetEase(Ease.OutBack))
				.AppendInterval(1.4f)
				.Append(popupGroup.DOFade(0f, popDuration))
				.Join(popupGroup.transform.DOScale(0.85f, popDuration))
				.OnComplete(() => popupGroup.gameObject.SetActive(false));
		}

		private void OnDestroy()
		{
			_popupSequence?.Kill();
		}
	}
}
