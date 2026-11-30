using System.Text;
using DG.Tweening;
using Queens.Controller;
using Queens.Data;
using Queens.MiddleWord.Controller;
using Queens.WordLadder.Controller;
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
		private WordLadderController _wordLadderController;

		private GameObject _menuBackdrop;
		private GameObject _homeMenuPanel;
		private GameObject _dailyMenuPanel;
		private GameObject _statsPanel;
		private GameObject _settingsPanel;
		private RectTransform _dailyContentRoot;
		private TextMeshProUGUI _dailyDateText;
		private GameObject _dailyResultModal;
		private TextMeshProUGUI _dailyResultTitle;
		private TextMeshProUGUI _dailyResultBody;
		private TextMeshProUGUI _dailyResultShareBtnText;
		private string _currentDailyShareText;
		private GameObject _queensVictoryShareBtn;
		private TextMeshProUGUI _queensVictoryShareBtnText;

		private RectTransform _statsContentRoot;
		private Transform _canvasRoot;
		private GameObject _queensGiveUpBtn;
		private GameObject _queensNextAfterGiveUpBtn;
		private TextMeshProUGUI _queensTimerText;
		private GameObject _queensHintBoxObj;
		private TextMeshProUGUI _queensHintText;
		private Sequence _queensHintSequence;
		private bool _settingsOpenedFromGame;
		private TextMeshProUGUI _autoCrossBtnText;
		private TextMeshProUGUI _themeBtnText;
		private TextMeshProUGUI _bgBtnText;
		private TextMeshProUGUI _queensPaletteBtnText;
		private TextMeshProUGUI _fpsBtnText;
		private TextMeshProUGUI _appLangBtnText;
		private TextMeshProUGUI _resetStatsBtnText;
		private GameObject _resetConfirmModal;
		private TextMeshProUGUI _resetConfirmBodyText;
		private TextMeshProUGUI _resetConfirmYesText;
		private TextMeshProUGUI _resetConfirmNoText;
		private TMP_FontAsset _sharedFont;

		private void OnEnable()
		{
			if (gameController == null)
				gameController = FindFirstObjectByType<GameController>();

			if (gameController != null)
			{
				gameController.OnMenuRequested += ShowMainMenu;
				gameController.OnBackToGameSelectRequested += ShowGameSelectMenu;
				gameController.OnBackToDailyMenuRequested += ShowDailyMenu;
				gameController.OnGameStarted += ShowInGameUI;
				gameController.OnLevelWon += ShowVictoryPanel;
				gameController.OnNoErrorsFound += ShowToastMessage;
				gameController.OnHintExplained += ShowQueensHintExplanation;
				gameController.OnHintCleared += HideQueensHintExplanation;
			}

			if (_wordleController != null)
			{
				_wordleController.OnBackToMenuRequested += ShowGameSelectMenu;
				_wordleController.OnBackToDailyMenuRequested += ShowDailyMenu;
				_wordleController.OnSettingsRequested += ShowSettingsOverlayFromGame;
			}

			if (_middleWordController != null)
			{
				_middleWordController.OnBackToMenuRequested += ShowGameSelectMenu;
				_middleWordController.OnBackToDailyMenuRequested += ShowDailyMenu;
				_middleWordController.OnSettingsRequested += ShowSettingsOverlayFromGame;
			}

			if (_wordLadderController != null)
			{
				_wordLadderController.OnBackToMenuRequested += ShowGameSelectMenu;
				_wordLadderController.OnBackToDailyMenuRequested += ShowDailyMenu;
				_wordLadderController.OnSettingsRequested += ShowSettingsOverlayFromGame;
			}
		}

		private void OnDisable()
		{
			if (gameController != null)
			{
				gameController.OnMenuRequested -= ShowMainMenu;
				gameController.OnBackToGameSelectRequested -= ShowGameSelectMenu;
				gameController.OnBackToDailyMenuRequested -= ShowDailyMenu;
				gameController.OnGameStarted -= ShowInGameUI;
				gameController.OnLevelWon -= ShowVictoryPanel;
				gameController.OnNoErrorsFound -= ShowToastMessage;
				gameController.OnHintExplained -= ShowQueensHintExplanation;
				gameController.OnHintCleared -= HideQueensHintExplanation;
			}

			if (_wordleController != null)
			{
				_wordleController.OnBackToMenuRequested -= ShowGameSelectMenu;
				_wordleController.OnBackToDailyMenuRequested -= ShowDailyMenu;
				_wordleController.OnSettingsRequested -= ShowSettingsOverlayFromGame;
			}

			if (_middleWordController != null)
			{
				_middleWordController.OnBackToMenuRequested -= ShowGameSelectMenu;
				_middleWordController.OnBackToDailyMenuRequested -= ShowDailyMenu;
				_middleWordController.OnSettingsRequested -= ShowSettingsOverlayFromGame;
			}

			if (_wordLadderController != null)
			{
				_wordLadderController.OnBackToMenuRequested -= ShowGameSelectMenu;
				_wordLadderController.OnBackToDailyMenuRequested -= ShowDailyMenu;
				_wordLadderController.OnSettingsRequested -= ShowSettingsOverlayFromGame;
			}
		}

		private void Awake()
		{
			Screen.orientation = ScreenOrientation.Portrait;
			Screen.autorotateToPortrait = true;
			Screen.autorotateToPortraitUpsideDown = false;
			Screen.autorotateToLandscapeLeft = false;
			Screen.autorotateToLandscapeRight = false;

			StatsSaveService.Load();
			DailySaveService.Load();
			ApplyTargetFps();

			// Middle Word ve Kelime Merdiveni sözlüklerini arka planda önceden hazırla
			Queens.MiddleWord.Model.MiddleWordBank.PreloadAsync(WordleLanguage.TR);
			Queens.MiddleWord.Model.MiddleWordBank.PreloadAsync(WordleLanguage.EN);
			Queens.WordLadder.Model.WordLadderBank.PreloadAsync(WordleLanguage.TR);
			Queens.WordLadder.Model.WordLadderBank.PreloadAsync(WordleLanguage.EN);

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
			_wordleController.OnBackToDailyMenuRequested += ShowDailyMenu;
			_wordleController.OnSettingsRequested += ShowSettingsOverlayFromGame;

			// 1b. MiddleWordPanel oluştur
			GameObject middleObj = new GameObject("MiddleWordPanel", typeof(RectTransform), typeof(MiddleWordController));
			middleObj.transform.SetParent(canvasRoot, false);
			StretchFull(middleObj.GetComponent<RectTransform>());
			middleObj.SetActive(false);

			_middleWordController = middleObj.GetComponent<MiddleWordController>();
			_middleWordController.OnBackToMenuRequested += ShowGameSelectMenu;
			_middleWordController.OnBackToDailyMenuRequested += ShowDailyMenu;
			_middleWordController.OnSettingsRequested += ShowSettingsOverlayFromGame;

			// 1c. WordLadderPanel oluştur
			GameObject ladderObj = new GameObject("WordLadderPanel", typeof(RectTransform), typeof(WordLadderController));
			ladderObj.transform.SetParent(canvasRoot, false);
			StretchFull(ladderObj.GetComponent<RectTransform>());
			ladderObj.SetActive(false);

			_wordLadderController = ladderObj.GetComponent<WordLadderController>();
			_wordLadderController.OnBackToMenuRequested += ShowGameSelectMenu;
			_wordLadderController.OnBackToDailyMenuRequested += ShowDailyMenu;
			_wordLadderController.OnSettingsRequested += ShowSettingsOverlayFromGame;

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
			CreateSquareModeButton(mainMenuPanel.transform, "LadderTRButton", "MERDİVEN\nTR", Vector2.zero, () => OpenWordLadderMode(WordleLanguage.TR));
			CreateSquareModeButton(mainMenuPanel.transform, "LadderENButton", "MERDİVEN\nEN", Vector2.zero, () => OpenWordLadderMode(WordleLanguage.EN));

			GameObject backBtn = CreateHubButton(mainMenuPanel.transform, "GameSelectBackBtn", "Geri", new Vector2(0f, 1f), new Vector2(120f, -85f), new Vector2(160f, 84f), ShowMainMenu);
			backBtn.AddComponent<LayoutElement>().ignoreLayout = true;

			// 3. Ana Menü (Oyna / Günlük / İstatistikler / Ayarlar)
			BuildHomeMenuPanel(canvasRoot);
			BuildDailyMenuPanel(canvasRoot);
			BuildStatsPanel(canvasRoot);
			BuildSettingsPanel(canvasRoot);

			// 4. Sahnedeki mevcut tüm butonları (6x6, 7x7, Hint, Check, Undo, Victory, Geri) tek paletle birleştir
			ApplyConsistentButtonStyle(mainMenuPanel);
			ApplyConsistentButtonStyle(inGamePanel);
			ApplyConsistentButtonStyle(victoryPanel);

			// 4b. Queens oyun içi üst bara "Pes Et" butonu ekle
			if (inGamePanel != null)
			{
				Transform topBarTr = null;
				foreach (Transform ch in inGamePanel.transform)
				{
					RectTransform crt = ch as RectTransform;
					if (crt != null && crt.anchorMin.y >= 0.85f && crt.anchorMax.y >= 0.99f)
					{
						topBarTr = ch;
						break;
					}
				}
				if (topBarTr != null && topBarTr.Find("QueensGiveUpBtn") == null)
				{
					_queensGiveUpBtn = CreateHubButton(topBarTr, "QueensGiveUpBtn", "Pes Et", new Vector2(1f, 0.5f), new Vector2(-235f, 0f), new Vector2(140f, 92f), () =>
					{
						gameController?.GiveUpLevel();
						if (_queensGiveUpBtn != null) _queensGiveUpBtn.SetActive(false);
						if (_queensNextAfterGiveUpBtn != null && (gameController == null || !gameController.IsDailyMode))
							_queensNextAfterGiveUpBtn.SetActive(true);
					});

					CreateHubButton(topBarTr, "QueensSettingsBtn", "Ayar", new Vector2(1f, 0.5f), new Vector2(-85f, 0f), new Vector2(120f, 92f), ShowSettingsOverlayFromGame);

					// Queens üst bar orta süre sayacı
					GameObject timerObj = new GameObject("QueensTimer", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
					timerObj.transform.SetParent(topBarTr, false);
					RectTransform tRect = timerObj.GetComponent<RectTransform>();
					tRect.anchorMin = new Vector2(0.5f, 0.5f);
					tRect.anchorMax = new Vector2(0.5f, 0.5f);
					tRect.anchoredPosition = new Vector2(-55f, 0f);
					tRect.sizeDelta = new Vector2(260f, 80f);
					_queensTimerText = timerObj.GetComponent<TextMeshProUGUI>();
					if (_sharedFont != null) _queensTimerText.font = _sharedFont;
					_queensTimerText.fontSize = 40f;
					_queensTimerText.fontStyle = FontStyles.Bold;
					_queensTimerText.alignment = TextAlignmentOptions.Center;
					_queensTimerText.color = new Color(0.95f, 0.80f, 0.48f, 1f);
					_queensTimerText.text = "00:00";
					_queensTimerText.raycastTarget = false;
				}

				// Alt barda Undo butonunun yanına "Temizle" (Tahtayı Temizle) butonu ekle
				if (inGamePanel.transform.Find("QueensClearBtn") == null)
				{
					Button undoBtn = null;
					foreach (Button btn in inGamePanel.GetComponentsInChildren<Button>(true))
					{
						if (btn.GetComponent<Queens.View.CellView>() != null) continue;
						string n = btn.gameObject.name.ToLowerInvariant();
						if (n.Contains("undo"))
						{
							undoBtn = btn;
							break;
						}
					}

					if (undoBtn != null && undoBtn.transform.parent != null)
					{
						Transform bottomBar = undoBtn.transform.parent;
						GameObject clearObj = Instantiate(undoBtn.gameObject, bottomBar);
						clearObj.name = "QueensClearBtn";
						Button clearBtn = clearObj.GetComponent<Button>();
						clearBtn.onClick.RemoveAllListeners();
						clearBtn.onClick.AddListener(() => gameController?.ClearBoardMoves());
						TextMeshProUGUI clearTmp = clearObj.GetComponentInChildren<TextMeshProUGUI>(true);
						if (clearTmp != null) clearTmp.text = ThemeManager.IsTurkish ? "Temizle" : "Clear";

						HorizontalLayoutGroup hlg = bottomBar.GetComponent<HorizontalLayoutGroup>();
						if (hlg == null) hlg = bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
						hlg.spacing = 14f;
						hlg.padding = new RectOffset(24, 24, 16, 16);
						hlg.childAlignment = TextAnchor.MiddleCenter;
						hlg.childControlWidth = true;
						hlg.childControlHeight = true;
						hlg.childForceExpandWidth = true;
						hlg.childForceExpandHeight = true;

						foreach (Button b in bottomBar.GetComponentsInChildren<Button>(true))
						{
							TextMeshProUGUI bTmp = b.GetComponentInChildren<TextMeshProUGUI>(true);
							if (bTmp != null)
							{
								bTmp.enableAutoSizing = true;
								bTmp.fontSizeMin = 18f;
								bTmp.fontSizeMax = 28f;
							}
						}
					}
				}

				// Tahtanın hemen altındaki açıklayıcı ipucu kutusu (dokununca kapanır)
				_queensHintBoxObj = new GameObject("QueensHintBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button));
				_queensHintBoxObj.transform.SetParent(inGamePanel.transform, false);
				Button hbBtn = _queensHintBoxObj.GetComponent<Button>();
				hbBtn.transition = Selectable.Transition.None;
				hbBtn.onClick.AddListener(() => gameController?.ClearHintFeedback());
				RectTransform hbRect = _queensHintBoxObj.GetComponent<RectTransform>();
				hbRect.anchorMin = new Vector2(0.5f, 0.165f);
				hbRect.anchorMax = new Vector2(0.5f, 0.165f);
				hbRect.sizeDelta = new Vector2(880f, 92f);
				RoundedSpriteProvider.Apply(_queensHintBoxObj.GetComponent<Image>(), new Color(0.11f, 0.09f, 0.14f, 0.94f), 16);
				Outline hbOutline = _queensHintBoxObj.GetComponent<Outline>();
				hbOutline.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.85f);
				hbOutline.effectDistance = new Vector2(2.5f, 2.5f);

				GameObject htObj = new GameObject("HintText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				htObj.transform.SetParent(_queensHintBoxObj.transform, false);
				RectTransform htRect = htObj.GetComponent<RectTransform>();
				htRect.anchorMin = Vector2.zero;
				htRect.anchorMax = Vector2.one;
				htRect.offsetMin = new Vector2(20f, 8f);
				htRect.offsetMax = new Vector2(-20f, -8f);
				_queensHintText = htObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) _queensHintText.font = _sharedFont;
				_queensHintText.fontSize = 24f;
				_queensHintText.fontStyle = FontStyles.Bold;
				_queensHintText.alignment = TextAlignmentOptions.Center;
				_queensHintText.textWrappingMode = TextWrappingModes.Normal;
				_queensHintText.color = new Color(0.96f, 0.94f, 0.90f, 1f);
				_queensHintText.raycastTarget = false;
				_queensHintBoxObj.SetActive(false);

				_queensNextAfterGiveUpBtn = CreateHubButton(inGamePanel.transform, "QueensNextAfterGiveUpBtn", "Yeni Bölüm", new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(420f, 96f), () =>
				{
					gameController?.LoadNextLevel();
				});
				_queensNextAfterGiveUpBtn.SetActive(false);
			}

			// 5. Queens üst/alt bar karartılarını ve victory arka planını safe area dışına taşır; Next Level butonunu ortala ve dikdörtgen yap
			ExtendBarsPastSafeArea(inGamePanel);
			FixVictoryPanelLayout();

			// 6. Kayıtlı tema, arka plan ve dil ayarını uygula
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
			ApplyLocalization();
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
			GameObject bleed = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
			bleed.GetComponent<LayoutElement>().ignoreLayout = true;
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

			CreateLabel(_homeMenuPanel.transform, "HubTitle", "PUZZLE HUB", 60f, new Vector2(0.5f, 0.77f), new Vector2(700f, 120f), new Color(0.95f, 0.80f, 0.48f, 1f));

			CreateHubButton(_homeMenuPanel.transform, "PlayBtn", "OYNA", new Vector2(0.5f, 0.59f), Vector2.zero, new Vector2(460f, 108f), ShowGameSelectMenu);
			CreateHubButton(_homeMenuPanel.transform, "DailyBtn", "GÜNLÜK BULMACALAR", new Vector2(0.5f, 0.455f), Vector2.zero, new Vector2(460f, 108f), ShowDailyMenu);
			CreateHubButton(_homeMenuPanel.transform, "StatsBtn", "İSTATİSTİKLER", new Vector2(0.5f, 0.32f), Vector2.zero, new Vector2(460f, 108f), ShowStatsPanel);
			CreateHubButton(_homeMenuPanel.transform, "SettingsBtn", "AYARLAR", new Vector2(0.5f, 0.185f), Vector2.zero, new Vector2(460f, 108f), ShowSettingsPanel);
		}

		private void BuildDailyMenuPanel(Transform canvasRoot)
		{
			_dailyMenuPanel = CreateOverlayPanel("DailyMenuPanel", canvasRoot, Color.clear);

			CreateLabel(_dailyMenuPanel.transform, "DailyTitle", "GÜNLÜK BULMACALAR", 42f, new Vector2(0.5f, 0.92f), new Vector2(640f, 70f), new Color(0.95f, 0.80f, 0.48f, 1f));
			CreateHubButton(_dailyMenuPanel.transform, "DailyBackBtn", "Geri", new Vector2(0f, 1f), new Vector2(110f, -72f), new Vector2(140f, 76f), ShowMainMenu);

			GameObject dateObj = new GameObject("DailyDateLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			dateObj.transform.SetParent(_dailyMenuPanel.transform, false);
			RectTransform dRect = dateObj.GetComponent<RectTransform>();
			dRect.anchorMin = new Vector2(0.5f, 0.855f);
			dRect.anchorMax = new Vector2(0.5f, 0.855f);
			dRect.sizeDelta = new Vector2(600f, 48f);
			_dailyDateText = dateObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _dailyDateText.font = _sharedFont;
			_dailyDateText.fontSize = 26f;
			_dailyDateText.alignment = TextAlignmentOptions.Center;
			_dailyDateText.color = new Color(0.90f, 0.88f, 0.84f, 0.92f);

			GameObject contentObj = new GameObject("DailyList", typeof(RectTransform), typeof(VerticalLayoutGroup));
			contentObj.transform.SetParent(_dailyMenuPanel.transform, false);
			_dailyContentRoot = contentObj.GetComponent<RectTransform>();
			_dailyContentRoot.anchorMin = new Vector2(0.08f, 0.08f);
			_dailyContentRoot.anchorMax = new Vector2(0.92f, 0.80f);
			_dailyContentRoot.offsetMin = Vector2.zero;
			_dailyContentRoot.offsetMax = Vector2.zero;

			VerticalLayoutGroup vLayout = contentObj.GetComponent<VerticalLayoutGroup>();
			vLayout.spacing = 18f;
			vLayout.childAlignment = TextAnchor.UpperCenter;
			vLayout.childControlWidth = true;
			vLayout.childControlHeight = true;
			vLayout.childForceExpandWidth = true;
			vLayout.childForceExpandHeight = true;

			// Tamamlanmış günlük bulmacanın sonucunu gösteren modal
			_dailyResultModal = new GameObject("DailyResultModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_dailyResultModal.transform.SetParent(_dailyMenuPanel.transform, false);
			RectTransform modRect = _dailyResultModal.GetComponent<RectTransform>();
			modRect.anchorMin = Vector2.zero;
			modRect.anchorMax = Vector2.one;
			modRect.offsetMin = new Vector2(-300f, -400f);
			modRect.offsetMax = new Vector2(300f, 400f);
			_dailyResultModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
			_dailyResultModal.GetComponent<Button>().onClick.AddListener(() => _dailyResultModal.SetActive(false));

			GameObject cardObj = new GameObject("ResultCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			cardObj.transform.SetParent(_dailyResultModal.transform, false);
			RectTransform cardRect = cardObj.GetComponent<RectTransform>();
			cardRect.anchorMin = new Vector2(0.5f, 0.5f);
			cardRect.anchorMax = new Vector2(0.5f, 0.5f);
			cardRect.sizeDelta = new Vector2(720f, 540f);
			RoundedSpriteProvider.Apply(cardObj.GetComponent<Image>(), new Color(0.11f, 0.09f, 0.14f, 0.98f), 20);
			Outline co = cardObj.GetComponent<Outline>();
			co.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.90f);
			co.effectDistance = new Vector2(3f, 3f);

			GameObject rtObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			rtObj.transform.SetParent(cardObj.transform, false);
			RectTransform rtRect = rtObj.GetComponent<RectTransform>();
			rtRect.anchorMin = new Vector2(0f, 1f);
			rtRect.anchorMax = new Vector2(1f, 1f);
			rtRect.anchoredPosition = new Vector2(0f, -55f);
			rtRect.sizeDelta = new Vector2(-60f, 70f);
			_dailyResultTitle = rtObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _dailyResultTitle.font = _sharedFont;
			_dailyResultTitle.fontSize = 38f;
			_dailyResultTitle.fontStyle = FontStyles.Bold;
			_dailyResultTitle.alignment = TextAlignmentOptions.Center;
			_dailyResultTitle.color = new Color(0.95f, 0.80f, 0.48f, 1f);

			GameObject rbObj = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			rbObj.transform.SetParent(cardObj.transform, false);
			RectTransform rbRect = rbObj.GetComponent<RectTransform>();
			rbRect.anchorMin = Vector2.zero;
			rbRect.anchorMax = Vector2.one;
			rbRect.offsetMin = new Vector2(40f, 120f);
			rbRect.offsetMax = new Vector2(-40f, -110f);
			_dailyResultBody = rbObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _dailyResultBody.font = _sharedFont;
			_dailyResultBody.fontSize = 28f;
			_dailyResultBody.alignment = TextAlignmentOptions.Center;
			_dailyResultBody.textWrappingMode = TextWrappingModes.Normal;
			_dailyResultBody.color = new Color(0.94f, 0.96f, 0.99f, 1f);

			GameObject shareBtn = CreateHubButton(cardObj.transform, "ShareDailyResBtn", "Paylaş", new Vector2(0.5f, 0f), new Vector2(-165f, 60f), new Vector2(280f, 76f), () =>
			{
				if (!string.IsNullOrEmpty(_currentDailyShareText))
				{
					GUIUtility.systemCopyBuffer = _currentDailyShareText;
					if (_dailyResultShareBtnText != null)
						_dailyResultShareBtnText.text = ThemeManager.IsTurkish ? "Kopyalandı!" : "Copied!";
				}
			});
			_dailyResultShareBtnText = shareBtn.GetComponentInChildren<TextMeshProUGUI>(true);

			CreateHubButton(cardObj.transform, "CloseDailyResBtn", "Kapat / Close", new Vector2(0.5f, 0f), new Vector2(165f, 60f), new Vector2(280f, 76f), () => _dailyResultModal.SetActive(false));

			_dailyResultModal.SetActive(false);
			_dailyMenuPanel.SetActive(false);
		}

		private void RefreshDailyMenuUI()
		{
			if (_dailyContentRoot == null) return;
			for (int i = _dailyContentRoot.childCount - 1; i >= 0; i--)
				Destroy(_dailyContentRoot.GetChild(i).gameObject);

			string todayKey = DailySaveService.GetTodayKey();
			bool tr = ThemeManager.IsTurkish;
			if (_dailyDateText != null)
				_dailyDateText.text = System.DateTime.Now.ToString("dd.MM.yyyy");

			(string modeKey, string trName, string enName, System.Action launch)[] entries =
			{
				("queens_6", "Günlük Queens 6x6", "Daily Queens 6x6", () =>
				{
					HideAllPanels();
					gameController?.StartDailyMode(6, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "queens_6"));
				}),
				("queens_7", "Günlük Queens 7x7", "Daily Queens 7x7", () =>
				{
					HideAllPanels();
					gameController?.StartDailyMode(7, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "queens_7"));
				}),
				("wordle_tr", "Günlük Wordle (TR)", "Daily Wordle (TR)", () =>
				{
					HideAllPanels();
					_wordleController?.OpenDailyWordle(WordleLanguage.TR, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "wordle_tr"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("wordle_en", "Günlük Wordle (EN)", "Daily Wordle (EN)", () =>
				{
					HideAllPanels();
					_wordleController?.OpenDailyWordle(WordleLanguage.EN, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "wordle_en"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("middle_tr", "Günlük Middle Word (TR)", "Daily Middle Word (TR)", () =>
				{
					HideAllPanels();
					_middleWordController?.OpenDailyMiddleWord(WordleLanguage.TR, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "middle_tr"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("middle_en", "Günlük Middle Word (EN)", "Daily Middle Word (EN)", () =>
				{
					HideAllPanels();
					_middleWordController?.OpenDailyMiddleWord(WordleLanguage.EN, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "middle_en"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("ladder_tr", "Günlük Merdiven (TR)", "Daily Word Ladder (TR)", () =>
				{
					HideAllPanels();
					_wordLadderController?.OpenDailyWordLadder(WordleLanguage.TR, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "ladder_tr"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("ladder_en", "Günlük Merdiven (EN)", "Daily Word Ladder (EN)", () =>
				{
					HideAllPanels();
					_wordLadderController?.OpenDailyWordLadder(WordleLanguage.EN, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "ladder_en"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				})
			};

			foreach (var e in entries)
			{
				DailyPuzzleResult res = DailySaveService.GetResult(todayKey, e.modeKey);
				string baseTitle = tr ? e.trName : e.enName;
				string statusBadge;
				if (res == null || !res.completed)
				{
					statusBadge = tr ? "Oyna" : "Play";
				}
				else if (res.won)
				{
					string baseSolved = tr ? "Çözüldü" : "Solved";
					string timePart = !string.IsNullOrEmpty(res.scoreSummary) ? $" ({res.scoreSummary})" : "";
					string hintPart = res.usedHint ? (tr ? " · İpucu" : " · Hint") : "";
					statusBadge = $"{baseSolved}{timePart}{hintPart}";
				}
				else
				{
					statusBadge = tr ? "Tamamlandı" : "Finished";
				}

				string btnText = $"{baseTitle}   —   {statusBadge}";
				var capturedEntry = e;
				DailyPuzzleResult capturedRes = res;

				GameObject btn = CreateHubButton(_dailyContentRoot, $"Daily_{e.modeKey}", btnText, Vector2.zero, Vector2.zero, Vector2.zero, () =>
				{
					if (capturedRes != null && capturedRes.completed)
					{
						ShowDailyResultModal(tr ? capturedEntry.trName : capturedEntry.enName, capturedRes);
					}
					else
					{
						capturedEntry.launch();
					}
				});

				if (res != null && res.completed)
				{
					Image img = btn.GetComponent<Image>();
					if (img != null)
						img.color = res.won ? new Color(0.18f, 0.36f, 0.27f, 1f) : new Color(0.32f, 0.19f, 0.22f, 1f);
				}
			}
		}

		private void ShowDailyResultModal(string modeTitle, DailyPuzzleResult res)
		{
			if (_dailyResultModal == null || res == null) return;
			bool tr = ThemeManager.IsTurkish;
			_dailyResultTitle.text = modeTitle;

			StringBuilder sb = new StringBuilder();
			sb.AppendLine(res.won
				? (tr ? "Durum: Çözüldü!" : "Status: Solved!")
				: (tr ? "Durum: Tamamlanamadı" : "Status: Not Solved"));
			if (!string.IsNullOrEmpty(res.scoreSummary))
				sb.AppendLine(tr ? $"Sonuç / Süre: {res.scoreSummary}" : $"Result / Time: {res.scoreSummary}");
			sb.AppendLine(res.usedHint
				? (tr ? "İpucu Kullanıldı: Evet" : "Hint Used: Yes")
				: (tr ? "İpucu Kullanıldı: Hayır" : "Hint Used: No"));

			if (res.detailLines != null && res.detailLines.Count > 0)
			{
				sb.AppendLine();
				sb.AppendLine(tr ? "Tahminler:" : "Guesses:");
				foreach (string line in res.detailLines)
					sb.AppendLine(line);
			}

			_dailyResultBody.text = sb.ToString().TrimEnd();
			_currentDailyShareText = DailySaveService.BuildShareText(res.dateKey, modeTitle, res.won, res.scoreSummary, res.usedHint, tr);
			if (_dailyResultShareBtnText != null)
				_dailyResultShareBtnText.text = tr ? "Paylaş" : "Share";
			_dailyResultModal.SetActive(true);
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

			// Oyun içinden açıldığında oyunun üstünü temizce örten yarı saydam arka plan (SafeArea dışına da taşar)
			GameObject overlayBg = new GameObject("SettingsOverlayBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			overlayBg.transform.SetParent(_settingsPanel.transform, false);
			RectTransform obRect = overlayBg.GetComponent<RectTransform>();
			obRect.anchorMin = Vector2.zero;
			obRect.anchorMax = Vector2.one;
			obRect.offsetMin = new Vector2(-300f, -400f);
			obRect.offsetMax = new Vector2(300f, 400f);
			Image obImg = overlayBg.GetComponent<Image>();
			obImg.color = new Color(0.06f, 0.05f, 0.09f, 0.88f);
			obImg.raycastTarget = true;

			CreateLabel(_settingsPanel.transform, "SettingsTitle", "AYARLAR", 48f, new Vector2(0.5f, 0.88f), new Vector2(600f, 90f), new Color(0.95f, 0.80f, 0.48f, 1f));
			CreateHubButton(_settingsPanel.transform, "SettingsBackBtn", "Geri", new Vector2(0f, 1f), new Vector2(110f, -80f), new Vector2(150f, 80f), OnSettingsBackClicked);

			GameObject autoCrossBtn = CreateHubButton(_settingsPanel.transform, "AutoCrossBtn", "", new Vector2(0.5f, 0.76f), Vector2.zero, new Vector2(580f, 80f), ToggleAutoCross);
			_autoCrossBtnText = autoCrossBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject themeBtn = CreateHubButton(_settingsPanel.transform, "ThemeBtn", "", new Vector2(0.5f, 0.655f), Vector2.zero, new Vector2(580f, 80f), CycleTheme);
			_themeBtnText = themeBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject bgBtn = CreateHubButton(_settingsPanel.transform, "BackgroundBtn", "", new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(580f, 80f), CycleBackground);
			_bgBtnText = bgBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject queensPalBtn = CreateHubButton(_settingsPanel.transform, "QueensPaletteBtn", "", new Vector2(0.5f, 0.445f), Vector2.zero, new Vector2(580f, 80f), CycleQueensPalette);
			_queensPaletteBtnText = queensPalBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject fpsBtn = CreateHubButton(_settingsPanel.transform, "FpsBtn", "", new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(580f, 80f), CycleTargetFps);
			_fpsBtnText = fpsBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject langBtn = CreateHubButton(_settingsPanel.transform, "AppLangBtn", "", new Vector2(0.5f, 0.235f), Vector2.zero, new Vector2(580f, 80f), ToggleAppLanguage);
			_appLangBtnText = langBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject resetBtn = CreateHubButton(_settingsPanel.transform, "ResetStatsBtn", "İstatistikleri Sıfırla", new Vector2(0.5f, 0.13f), Vector2.zero, new Vector2(580f, 80f), OpenResetConfirmModal);
			_resetStatsBtnText = resetBtn.GetComponentInChildren<TextMeshProUGUI>();

			BuildResetConfirmModal();
			RefreshSettingsUI();

			_settingsPanel.SetActive(false);
		}

		private void BuildResetConfirmModal()
		{
			_resetConfirmModal = new GameObject("ResetConfirmModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_resetConfirmModal.transform.SetParent(_settingsPanel.transform, false);
			RectTransform mr = _resetConfirmModal.GetComponent<RectTransform>();
			mr.anchorMin = Vector2.zero;
			mr.anchorMax = Vector2.one;
			mr.offsetMin = new Vector2(-300f, -400f);
			mr.offsetMax = new Vector2(300f, 400f);
			_resetConfirmModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
			_resetConfirmModal.GetComponent<Button>().onClick.AddListener(() => _resetConfirmModal.SetActive(false));

			GameObject cardObj = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			cardObj.transform.SetParent(_resetConfirmModal.transform, false);
			RectTransform cardRect = cardObj.GetComponent<RectTransform>();
			cardRect.anchorMin = new Vector2(0.5f, 0.5f);
			cardRect.anchorMax = new Vector2(0.5f, 0.5f);
			cardRect.sizeDelta = new Vector2(680f, 360f);
			RoundedSpriteProvider.Apply(cardObj.GetComponent<Image>(), new Color(0.11f, 0.09f, 0.14f, 0.98f), 20);
			Outline co = cardObj.GetComponent<Outline>();
			co.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.90f);
			co.effectDistance = new Vector2(3f, 3f);

			GameObject bodyObj = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			bodyObj.transform.SetParent(cardObj.transform, false);
			RectTransform bRect = bodyObj.GetComponent<RectTransform>();
			bRect.anchorMin = new Vector2(0f, 0.40f);
			bRect.anchorMax = new Vector2(1f, 1f);
			bRect.offsetMin = new Vector2(36f, 0f);
			bRect.offsetMax = new Vector2(-36f, -28f);
			_resetConfirmBodyText = bodyObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _resetConfirmBodyText.font = _sharedFont;
			_resetConfirmBodyText.fontSize = 28f;
			_resetConfirmBodyText.fontStyle = FontStyles.Bold;
			_resetConfirmBodyText.alignment = TextAlignmentOptions.Center;
			_resetConfirmBodyText.textWrappingMode = TextWrappingModes.Normal;
			_resetConfirmBodyText.color = new Color(0.96f, 0.94f, 0.90f, 1f);

			GameObject noBtn = CreateHubButton(cardObj.transform, "CancelResetBtn", "İptal", new Vector2(0.28f, 0.22f), Vector2.zero, new Vector2(240f, 84f), () => _resetConfirmModal.SetActive(false));
			_resetConfirmNoText = noBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject yesBtn = CreateHubButton(cardObj.transform, "ConfirmResetBtn", "Sıfırla", new Vector2(0.72f, 0.22f), Vector2.zero, new Vector2(240f, 84f), () =>
			{
				StatsSaveService.ResetAll();
				_resetConfirmModal.SetActive(false);
				ShowToastMessage();
			});
			_resetConfirmYesText = yesBtn.GetComponentInChildren<TextMeshProUGUI>();
			Image yesImg = yesBtn.GetComponent<Image>();
			if (yesImg != null) yesImg.color = new Color(0.68f, 0.24f, 0.26f, 1f);

			_resetConfirmModal.SetActive(false);
		}

		private void OpenResetConfirmModal()
		{
			if (_resetConfirmModal == null) return;
			bool tr = ThemeManager.IsTurkish;
			if (_resetConfirmBodyText != null)
				_resetConfirmBodyText.text = tr
					? "Tüm oyun istatistiklerin sıfırlanacak.\nOnaylıyor musun?"
					: "All your game statistics will be reset.\nAre you sure?";
			if (_resetConfirmNoText != null) _resetConfirmNoText.text = tr ? "İptal" : "Cancel";
			if (_resetConfirmYesText != null) _resetConfirmYesText.text = tr ? "Evet, Sıfırla" : "Yes, Reset";
			_resetConfirmModal.SetActive(true);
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
			gameController?.RefreshRegionColors();
			RefreshSettingsUI();
		}

		private void CycleTargetFps()
		{
			int cur = StatsSaveService.Data.targetFps;
			StatsSaveService.Data.targetFps = cur == 60 ? 120 : (cur == 120 ? 30 : 60);
			StatsSaveService.Save();
			ApplyTargetFps();
			RefreshSettingsUI();
		}

		private static void ApplyTargetFps()
		{
			QualitySettings.vSyncCount = 0;
			int fps = StatsSaveService.Data.targetFps;
			Application.targetFrameRate = (fps == 30 || fps == 60 || fps == 120) ? fps : 60;
		}

		private void ToggleAppLanguage()
		{
			ThemeManager.ToggleAppLanguage();
			RefreshSettingsUI();
			ApplyLocalization();
		}

		private void RefreshSettingsUI()
		{
			bool tr = ThemeManager.IsTurkish;
			if (_autoCrossBtnText != null)
			{
				string stateText = StatsSaveService.Data.autoCrossEnabled ? (tr ? "AÇIK" : "ON") : (tr ? "KAPALI" : "OFF");
				_autoCrossBtnText.text = tr ? $"Queens Otomatik Çarpı: {stateText}" : $"Queens Auto Cross: {stateText}";
			}
			if (_themeBtnText != null)
				_themeBtnText.text = tr ? $"Tema: {ThemeManager.CurrentTheme.GetName(true)}" : $"Theme: {ThemeManager.CurrentTheme.GetName(false)}";
			if (_bgBtnText != null)
				_bgBtnText.text = tr ? $"Arka Plan: {ThemeManager.CurrentBackground.GetName(true)}" : $"Background: {ThemeManager.CurrentBackground.GetName(false)}";
			if (_queensPaletteBtnText != null)
				_queensPaletteBtnText.text = tr ? $"Queens Blokları: {ThemeManager.CurrentQueensPalette.GetName(true)}" : $"Queens Blocks: {ThemeManager.CurrentQueensPalette.GetName(false)}";
			if (_fpsBtnText != null)
				_fpsBtnText.text = tr ? $"Kare Hızı (FPS): {StatsSaveService.Data.targetFps}" : $"Frame Rate (FPS): {StatsSaveService.Data.targetFps}";
			if (_appLangBtnText != null)
				_appLangBtnText.text = tr ? "Dil: Türkçe" : "Language: English";
			if (_resetStatsBtnText != null)
				_resetStatsBtnText.text = tr ? "İstatistikleri Sıfırla" : "Reset Statistics";
		}

		private void ApplyLocalization()
		{
			bool tr = ThemeManager.IsTurkish;

			SetChildText(_homeMenuPanel, "PlayBtn", tr ? "OYNA" : "PLAY");
			SetChildText(_homeMenuPanel, "DailyBtn", tr ? "GÜNLÜK BULMACALAR" : "DAILY PUZZLES");
			SetChildText(_homeMenuPanel, "StatsBtn", tr ? "İSTATİSTİKLER" : "STATS");
			SetChildText(_homeMenuPanel, "SettingsBtn", tr ? "AYARLAR" : "SETTINGS");

			SetChildText(_dailyMenuPanel, "DailyTitle", tr ? "GÜNLÜK BULMACALAR" : "DAILY PUZZLES");
			SetChildText(_dailyMenuPanel, "DailyBackBtn", tr ? "Geri" : "Back");
			_wordleController?.RefreshLocalizedUI();

			SetChildText(mainMenuPanel, "GameSelectBackBtn", tr ? "Geri" : "Back");
			SetChildText(_statsPanel, "StatsTitle", tr ? "İSTATİSTİKLER" : "STATISTICS");
			SetChildText(_statsPanel, "StatsBackBtn", tr ? "Geri" : "Back");
			SetChildText(_settingsPanel, "SettingsTitle", tr ? "AYARLAR" : "SETTINGS");
			SetChildText(_settingsPanel, "SettingsBackBtn", tr ? "Geri" : "Back");

			// Queens oyun içi butonları (Hint -> İpucu, Check -> Kontrol, Undo -> Geri Al)
			if (inGamePanel != null)
			{
				foreach (Button btn in inGamePanel.GetComponentsInChildren<Button>(true))
				{
					if (btn.GetComponent<Queens.View.CellView>() != null) continue;
					TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
					if (tmp == null) continue;

					string n = (btn.gameObject.name ?? string.Empty).ToLowerInvariant();
					string t = (tmp.text ?? string.Empty).Trim().ToLowerInvariant();

					if (n.Contains("hint") || t == "hint" || t == "ipucu")
						tmp.text = tr ? "İpucu" : "Hint";
					else if (n.Contains("check") || t == "check" || t == "kontrol")
						tmp.text = tr ? "Kontrol" : "Check";
					else if (n.Contains("undo") || t == "undo" || t == "geri al")
						tmp.text = tr ? "Geri Al" : "Undo";
					else if (n == "queensclearbtn" || t == "temizle" || t == "clear")
						tmp.text = tr ? "Temizle" : "Clear";
					else if (n == "queensgiveupbtn")
						tmp.text = tr ? "Pes Et" : "Give Up";
					else if (n == "queensnextaftergiveupbtn")
						tmp.text = tr ? "Yeni Bölüm" : "New Level";
				}
			}

			// Queens victory panel yazıları
			if (victoryPanel != null)
			{
				foreach (TextMeshProUGUI tmp in victoryPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
				{
					string t = (tmp.text ?? string.Empty).Trim().ToLowerInvariant();
					if (t.Contains("win") || t.Contains("tebrik"))
						tmp.text = tr ? "TEBRİKLER!" : "YOU WIN!";
					else if (t.Contains("next") || t.Contains("sonraki"))
						tmp.text = tr ? "Sonraki Bölüm" : "Next Level";
					else if (t == "menu" || t == "main menu" || t == "ana menü")
						tmp.text = tr ? "Ana Menü" : "Main Menu";
				}
			}
		}

		private static void SetChildText(GameObject root, string childName, string text)
		{
			if (root == null) return;
			Transform tr = root.transform.Find(childName);
			if (tr == null) return;
			TextMeshProUGUI tmp = tr.GetComponentInChildren<TextMeshProUGUI>(true);
			if (tmp != null) tmp.text = text;
		}

		private void RefreshStatsUI()
		{
			if (_statsContentRoot == null) return;

			for (int i = _statsContentRoot.childCount - 1; i >= 0; i--)
			{
				Destroy(_statsContentRoot.GetChild(i).gameObject);
			}

			PlayerStatsData d = StatsSaveService.Data;
			int totalWins = d.queens6Solved + d.queens7Solved + d.wordleWon + d.middleWon + d.ladderWon;
			bool tr = ThemeManager.IsTurkish;

			// 1. GENEL & QUEENS ÖZET
			AddStatsSectionHeader(tr ? "GENEL & QUEENS" : "GENERAL & QUEENS");
			AddStatsTextBlock(tr
				? $"• Toplam Oyun Süresi: {StatsSaveService.FormatDuration(d.totalPlayTimeSeconds)}\n" +
				  $"• Toplam Kazanılan Oyun: {totalWins}\n" +
				  $"• Queens 6x6: {d.queens6Solved} çözüm  |  En Hızlı: {StatsSaveService.FormatDuration(d.queens6BestTime)}\n" +
				  $"• Queens 7x7: {d.queens7Solved} çözüm  |  En Hızlı: {StatsSaveService.FormatDuration(d.queens7BestTime)}"
				: $"• Total Play Time: {StatsSaveService.FormatDuration(d.totalPlayTimeSeconds)}\n" +
				  $"• Total Games Won: {totalWins}\n" +
				  $"• Queens 6x6: {d.queens6Solved} solved  |  Best: {StatsSaveService.FormatDuration(d.queens6BestTime)}\n" +
				  $"• Queens 7x7: {d.queens7Solved} solved  |  Best: {StatsSaveService.FormatDuration(d.queens7BestTime)}");

			// 2. WORDLE GENEL DAĞILIM
			AddWordleDistributionBlock(tr ? "WORDLE — GENEL DAĞILIM" : "WORDLE — OVERALL", d.wordlePlayed, d.wordleWon, d.wordleCurrentStreak, d.wordleBestStreak, d.wordleGuessDistribution);

			// 3. MOD BAZLI DAĞILIMLAR (TR 5/6/7, EN 5/6/7)
			(string key, string title)[] modes =
			{
				("TR_5", tr ? "WORDLE — TR 5 HARFLİ" : "WORDLE — TR 5 LETTERS"),
				("TR_6", tr ? "WORDLE — TR 6 HARFLİ" : "WORDLE — TR 6 LETTERS"),
				("TR_7", tr ? "WORDLE — TR 7 HARFLİ" : "WORDLE — TR 7 LETTERS"),
				("EN_5", tr ? "WORDLE — EN 5 HARFLİ" : "WORDLE — EN 5 LETTERS"),
				("EN_6", tr ? "WORDLE — EN 6 HARFLİ" : "WORDLE — EN 6 LETTERS"),
				("EN_7", tr ? "WORDLE — EN 7 HARFLİ" : "WORDLE — EN 7 LETTERS")
			};

			foreach (var m in modes)
			{
				WordleModeStats ms = StatsSaveService.GetOrCreateWordleMode(m.key);
				AddWordleDistributionBlock(m.title, ms.played, ms.won, ms.currentStreak, ms.bestStreak, ms.guessDistribution);
			}

			// 4. MIDDLE WORD İSTATİSTİKLERİ (GENEL + TR + EN)
			AddWordleDistributionBlock(tr ? "MIDDLE WORD — GENEL DAĞILIM" : "MIDDLE WORD — OVERALL", d.middlePlayed, d.middleWon, d.middleCurrentStreak, d.middleBestStreak, d.middleGuessDistribution);
			MiddleWordModeStats mwTr = StatsSaveService.GetOrCreateMiddleWordMode("TR");
			AddWordleDistributionBlock("MIDDLE WORD — TR", mwTr.played, mwTr.won, mwTr.currentStreak, mwTr.bestStreak, mwTr.guessDistribution);
			MiddleWordModeStats mwEn = StatsSaveService.GetOrCreateMiddleWordMode("EN");
			AddWordleDistributionBlock("MIDDLE WORD — EN", mwEn.played, mwEn.won, mwEn.currentStreak, mwEn.bestStreak, mwEn.guessDistribution);

			// 4.5. KELİME MERDİVENİ İSTATİSTİKLERİ
			AddStatsSectionHeader(tr ? "KELİME MERDİVENİ" : "WORD LADDER");
			int ladderWinRate = d.ladderPlayed > 0 ? Mathf.RoundToInt((d.ladderWon * 100f) / d.ladderPlayed) : 0;
			float avgSteps = d.ladderWon > 0 ? (float)d.ladderTotalSteps / d.ladderWon : 0f;
			AddStatsTextBlock(tr
				? $"• Oynanan: {d.ladderPlayed}  |  Kazanılan: {d.ladderWon} (%{ladderWinRate})\n" +
				  $"• Seri: {d.ladderCurrentStreak}  |  En İyi Seri: {d.ladderBestStreak}  |  Ort. Adım: {avgSteps:0.0}"
				: $"• Played: {d.ladderPlayed}  |  Won: {d.ladderWon} ({ladderWinRate}%)\n" +
				  $"• Streak: {d.ladderCurrentStreak}  |  Best Streak: {d.ladderBestStreak}  |  Avg Steps: {avgSteps:0.0}");

			// 5. SON ÇÖZÜLEN KELİMELER
			AddStatsSectionHeader(tr ? "SON ÇÖZÜLEN KELİMELER" : "RECENT SOLVED WORDS");
			if (d.solvedWords.Count == 0)
			{
				AddStatsTextBlock(tr ? "• Henüz çözülen kelime yok." : "• No solved words yet.");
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
			bool tr = ThemeManager.IsTurkish;
			AddStatsTextBlock(tr
				? $"Oynanan: {played}   |   Kazanılan: {won} (%{winRate})   |   Seri: {streak} (Rekor: {bestStreak})"
				: $"Played: {played}   |   Won: {won} ({winRate}%)   |   Streak: {streak} (Best: {bestStreak})");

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

		private void OpenWordLadderMode(WordleLanguage language)
		{
			HideAllPanels();
			_wordLadderController?.OpenWordLadder(language);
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

		public void ShowDailyMenu()
		{
			HideAllPanels();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(true);
			RefreshDailyMenuUI();
			if (_dailyMenuPanel != null) _dailyMenuPanel.SetActive(true);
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
			_settingsOpenedFromGame = false;
			HideAllPanels();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(true);
			RefreshSettingsUI();
			if (_settingsPanel != null) _settingsPanel.SetActive(true);
		}

		public void ShowSettingsOverlayFromGame()
		{
			_settingsOpenedFromGame = true;
			RefreshSettingsUI();
			if (_settingsPanel != null)
			{
				_settingsPanel.SetActive(true);
				_settingsPanel.transform.SetAsLastSibling();
			}
		}

		private void OnSettingsBackClicked()
		{
			if (_settingsOpenedFromGame)
			{
				_settingsOpenedFromGame = false;
				if (_settingsPanel != null) _settingsPanel.SetActive(false);
				ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				ApplyLocalization();
				return;
			}
			ShowMainMenu();
		}

		private void Update()
		{
			if (_queensTimerText != null && inGamePanel != null && inGamePanel.activeSelf && gameController != null)
			{
				float sec = gameController.CurrentElapsedSeconds;
				int mins = Mathf.FloorToInt(sec / 60f);
				int rem = Mathf.FloorToInt(sec % 60f);
				_queensTimerText.text = $"{mins:00}:{rem:00}";
			}
		}

		private void ShowQueensHintExplanation(string reasonTr, string reasonEn)
		{
			if (_queensHintBoxObj == null || _queensHintText == null) return;
			_queensHintSequence?.Kill();
			_queensHintText.text = ThemeManager.IsTurkish ? reasonTr : reasonEn;
			_queensHintBoxObj.SetActive(true);
			_queensHintBoxObj.transform.localScale = Vector3.one * 0.95f;
			_queensHintSequence = DOTween.Sequence()
				.Append(_queensHintBoxObj.transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack));
		}

		private void HideQueensHintExplanation()
		{
			_queensHintSequence?.Kill();
			if (_queensHintBoxObj != null) _queensHintBoxObj.SetActive(false);
		}

		public void ShowInGameUI()
		{
			HideAllPanels();
			if (_queensGiveUpBtn != null) _queensGiveUpBtn.SetActive(true);
			if (_queensNextAfterGiveUpBtn != null) _queensNextAfterGiveUpBtn.SetActive(false);
			if (_queensHintBoxObj != null) _queensHintBoxObj.SetActive(false);
			inGamePanel.SetActive(true);
		}

		public void ShowVictoryPanel()
		{
			bool isDaily = gameController != null && gameController.IsDailyMode;
			bool tr = ThemeManager.IsTurkish;
			HideAllPanels();
			victoryPanel.SetActive(true);
			victoryPanel.transform.DOKill(true);
			victoryPanel.transform.localScale = Vector3.one * 0.86f;
			victoryPanel.transform.DOScale(1f, 0.32f).SetEase(Ease.OutBack);

			foreach (Button btn in victoryPanel.GetComponentsInChildren<Button>(true))
			{
				string n = btn.gameObject.name.ToLowerInvariant();
				TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
				string label = tmp != null ? (tmp.text ?? string.Empty).Trim().ToLowerInvariant() : string.Empty;
				if (n.Contains("next") || label.Contains("next") || label.Contains("sonraki") || label.Contains("devam"))
				{
					btn.gameObject.SetActive(!isDaily);
				}
			}

			if (_queensVictoryShareBtn == null)
			{
				_queensVictoryShareBtn = CreateHubButton(victoryPanel.transform, "QueensDailyShareBtn", tr ? "Paylaş" : "Share", new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(360f, 84f), () =>
				{
					if (gameController == null) return;
					bool curTr = ThemeManager.IsTurkish;
					string modeKey = gameController.DailyModeKey;
					string modeTitle = modeKey == "queens_7"
						? (curTr ? "Günlük Queens 7x7" : "Daily Queens 7x7")
						: (curTr ? "Günlük Queens 6x6" : "Daily Queens 6x6");
					string shareText = DailySaveService.BuildShareText(
						gameController.DailyDateKey,
						modeTitle,
						true,
						StatsSaveService.FormatDuration(gameController.CurrentElapsedSeconds),
						gameController.UsedHintInCurrentLevel,
						curTr);
					GUIUtility.systemCopyBuffer = shareText;
					if (_queensVictoryShareBtnText != null)
						_queensVictoryShareBtnText.text = curTr ? "Kopyalandı!" : "Copied!";
				});
				_queensVictoryShareBtnText = _queensVictoryShareBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			}
			_queensVictoryShareBtn.SetActive(isDaily);
			if (_queensVictoryShareBtnText != null)
				_queensVictoryShareBtnText.text = tr ? "Paylaş" : "Share";
		}

		private void HideAllPanels()
		{
			_wordleController?.CloseWordle();
			_middleWordController?.CloseMiddleWord();
			_wordLadderController?.CloseWordLadder();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(false);
			if (_homeMenuPanel != null) _homeMenuPanel.SetActive(false);
			if (_dailyMenuPanel != null) _dailyMenuPanel.SetActive(false);
			if (_statsPanel != null) _statsPanel.SetActive(false);
			if (_settingsPanel != null) _settingsPanel.SetActive(false);
			mainMenuPanel.SetActive(false);
			inGamePanel.SetActive(false);
			victoryPanel.SetActive(false);
		}

		public void ShowToastMessage()
		{
			if (popupGroup == null) return;

			TextMeshProUGUI toastTmp = popupGroup.GetComponentInChildren<TextMeshProUGUI>(true);
			if (toastTmp != null)
				toastTmp.text = ThemeManager.IsTurkish ? "Harika, hiç hata yok!" : "You made 0 mistakes!";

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
			_queensHintSequence?.Kill();
		}
	}
}
