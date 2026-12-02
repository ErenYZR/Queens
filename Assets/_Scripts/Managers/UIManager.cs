using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using Queens.Controller;
using Queens.Data;
using Queens.Generation;
using Queens.MiddleWord.Controller;
using Queens.Patches.Controller;
using Queens.Patches.Model;
using Queens.WordLadder.Controller;
using Queens.Wordle.Controller;
using Queens.Wordle.Model;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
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
		private PatchesController _patchesController;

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
		private TextMeshProUGUI _queensSubtitleText;
		private int _lastQueensTimerSec = -1;
		private float _lastActiveInputOrTweenTime;
		private GameObject _queensHintBoxObj;
		private GameObject _queensHintDismissOverlay;
		private TextMeshProUGUI _queensHintText;
		private Sequence _queensHintSequence;
		private bool _settingsOpenedFromGame;
		private TextMeshProUGUI _autoCrossBtnText;
		private TextMeshProUGUI _vibrationBtnText;
		private TextMeshProUGUI _themeBtnText;
		private TextMeshProUGUI _bgBtnText;
		private TextMeshProUGUI _queensPaletteBtnText;
		private TextMeshProUGUI _patchesPaletteBtnText;
		private TextMeshProUGUI _fpsBtnText;
		private Button _queens6Btn;
		private Button _queens7Btn;
		private GameObject _modeSelectModal;
		private TextMeshProUGUI _modeSelectTitle;
		private Transform _modeSelectListRoot;
		private GameObject _modeSelectBackBtn;
		private System.Action _modeSelectBackAction;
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
				gameController = FindAnyObjectByType<GameController>();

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

			if (_patchesController != null)
			{
				_patchesController.OnBackToMenuRequested += ShowGameSelectMenu;
				_patchesController.OnBackToDailyMenuRequested += ShowDailyMenu;
				_patchesController.OnSettingsRequested += ShowSettingsOverlayFromGame;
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

			if (_patchesController != null)
			{
				_patchesController.OnBackToMenuRequested -= ShowGameSelectMenu;
				_patchesController.OnBackToDailyMenuRequested -= ShowDailyMenu;
				_patchesController.OnSettingsRequested -= ShowSettingsOverlayFromGame;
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

			// 1d. PatchesPanel oluştur
			GameObject patchesObj = new GameObject("PatchesPanel", typeof(RectTransform), typeof(PatchesController));
			patchesObj.transform.SetParent(canvasRoot, false);
			StretchFull(patchesObj.GetComponent<RectTransform>());
			patchesObj.SetActive(false);

			_patchesController = patchesObj.GetComponent<PatchesController>();
			_patchesController.OnBackToMenuRequested += ShowGameSelectMenu;
			_patchesController.OnBackToDailyMenuRequested += ShowDailyMenu;
			_patchesController.OnSettingsRequested += ShowSettingsOverlayFromGame;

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
						Transform child = levelPanel.GetChild(0);
						child.SetParent(mainMenuPanel.transform, false);
						Button b = child.GetComponent<Button>();
						if (b != null)
						{
							if (_queens6Btn == null) _queens6Btn = b;
							else if (_queens7Btn == null) _queens7Btn = b;
							child.gameObject.SetActive(false);
						}
					}
					levelPanel.gameObject.SetActive(false);
				}
			}

			CreateSquareModeButton(mainMenuPanel.transform, "QueensGameCard", "QUEENS", Vector2.zero, OpenQueensSelectModal);
			CreateSquareModeButton(mainMenuPanel.transform, "PatchesGameCard", "PATCHES", Vector2.zero, OpenPatchesSizeModal);
			CreateSquareModeButton(mainMenuPanel.transform, "WordleGameCard", "WORDLE", Vector2.zero, OpenWordleLangModal);
			CreateSquareModeButton(mainMenuPanel.transform, "MiddleGameCard", "MIDDLE\nWORD", Vector2.zero, OpenMiddleWordModal);
			CreateSquareModeButton(mainMenuPanel.transform, "LadderGameCard", "KELİME\nMERDİVENİ", Vector2.zero, OpenWordLadderModal);

			GameObject backBtn = CreateHubButton(mainMenuPanel.transform, "GameSelectBackBtn", "Geri", new Vector2(0f, 1f), new Vector2(120f, -85f), new Vector2(160f, 84f), ShowMainMenu);
			backBtn.AddComponent<LayoutElement>().ignoreLayout = true;

			BuildModeSelectModal(mainMenuPanel.transform);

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
					// Sahnedeki ReturnToMenuButton (X) boyutunu ve konumunu diğer oyunlarla (BackBtn) birebir standartlaştır
					Transform backTr = topBarTr.Find("ReturnToMenuButton");
					if (backTr != null)
					{
						RectTransform brt = backTr as RectTransform;
						if (brt != null)
						{
							brt.anchorMin = new Vector2(0f, 0.5f);
							brt.anchorMax = new Vector2(0f, 0.5f);
							brt.pivot = new Vector2(0.5f, 0.5f);
							brt.anchoredPosition = new Vector2(76f, 0f);
							brt.sizeDelta = new Vector2(100f, 100f);
						}
						Image bImg = backTr.GetComponent<Image>();
						if (bImg != null) RoundedSpriteProvider.Apply(bImg, 16);
						Outline bOl = backTr.GetComponent<Outline>();
						if (bOl == null) bOl = backTr.gameObject.AddComponent<Outline>();
						bOl.effectDistance = new Vector2(2f, 2f);
						TextMeshProUGUI bTmp = backTr.GetComponentInChildren<TextMeshProUGUI>(true);
						if (bTmp != null)
						{
							if (_sharedFont != null) bTmp.font = _sharedFont;
							bTmp.text = "X";
							bTmp.fontSize = 36f;
							bTmp.fontStyle = FontStyles.Bold;
							bTmp.alignment = TextAlignmentOptions.Center;
						}
					}

					_queensGiveUpBtn = CreateHubButton(topBarTr, "QueensGiveUpBtn", "Pes", new Vector2(0f, 0.5f), new Vector2(184f, 0f), new Vector2(100f, 96f), () =>
					{
						gameController?.GiveUpLevel();
						if (_queensGiveUpBtn != null) _queensGiveUpBtn.SetActive(false);
						if (_queensNextAfterGiveUpBtn != null && (gameController == null || !gameController.IsDailyMode))
							_queensNextAfterGiveUpBtn.SetActive(true);
					});

					CreateHubButton(topBarTr, "QueensHowToBtn", "?", new Vector2(1f, 0.5f), new Vector2(-178f, 0f), new Vector2(88f, 92f), () =>
					{
						WordGameUIHelper.ShowHowToPlay(inGamePanel.transform, GameHowToType.Queens, _sharedFont, gameController?.GetQueenSprite());
					});

					GameObject qSetBtn = CreateHubButton(topBarTr, "QueensSettingsBtn", "", new Vector2(1f, 0.5f), new Vector2(-76f, 0f), new Vector2(104f, 92f), ShowSettingsOverlayFromGame);
					WordGameUIHelper.ApplyGearIcon(qSetBtn, 46f);

					// Queens üst bar orta süre sayacı
					GameObject timerObj = new GameObject("QueensTimer", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
					timerObj.transform.SetParent(topBarTr, false);
					RectTransform tRect = timerObj.GetComponent<RectTransform>();
					tRect.anchorMin = new Vector2(0.5f, 0.5f);
					tRect.anchorMax = new Vector2(0.5f, 0.5f);
					tRect.anchoredPosition = Vector2.zero;
					tRect.sizeDelta = new Vector2(260f, 80f);
					_queensTimerText = timerObj.GetComponent<TextMeshProUGUI>();
					if (_sharedFont != null) _queensTimerText.font = _sharedFont;
					_queensTimerText.fontSize = 40f;
					_queensTimerText.fontStyle = FontStyles.Bold;
					_queensTimerText.alignment = TextAlignmentOptions.Center;
					_queensTimerText.color = new Color(0.95f, 0.80f, 0.48f, 1f);
					_queensTimerText.text = "00:00";
					_queensTimerText.raycastTarget = false;

					GameObject qSubObj = new GameObject("QueensModeSubtitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(Shadow));
					qSubObj.transform.SetParent(inGamePanel.transform, false);
					RectTransform qSubRt = qSubObj.GetComponent<RectTransform>();
					qSubRt.anchorMin = new Vector2(0.5f, 0.875f);
					qSubRt.anchorMax = new Vector2(0.5f, 0.875f);
					qSubRt.sizeDelta = new Vector2(780f, 64f);
					_queensSubtitleText = qSubObj.GetComponent<TextMeshProUGUI>();
					if (_sharedFont != null) _queensSubtitleText.font = _sharedFont;
					_queensSubtitleText.fontSize = 42f;
					_queensSubtitleText.fontStyle = FontStyles.Bold;
					_queensSubtitleText.alignment = TextAlignmentOptions.Center;
					_queensSubtitleText.color = ThemeManager.CurrentTheme.AccentText;
					_queensSubtitleText.outlineWidth = 0.28f;
					_queensSubtitleText.outlineColor = new Color32(10, 8, 16, 255);
					_queensSubtitleText.raycastTarget = false;
					Shadow qSubSh = qSubObj.GetComponent<Shadow>();
					qSubSh.effectColor = new Color(0f, 0f, 0f, 0.75f);
					qSubSh.effectDistance = new Vector2(0f, -3f);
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

				// Tüm ekrana dokununca ipucu açıklamasını ve vurgusunu kapatan şeffaf katman
				_queensHintDismissOverlay = new GameObject("QueensHintDismissOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
				_queensHintDismissOverlay.transform.SetParent(inGamePanel.transform, false);
				RectTransform ovRect = _queensHintDismissOverlay.GetComponent<RectTransform>();
				ovRect.anchorMin = Vector2.zero;
				ovRect.anchorMax = Vector2.one;
				ovRect.offsetMin = new Vector2(-300f, -400f);
				ovRect.offsetMax = new Vector2(300f, 400f);
				_queensHintDismissOverlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
				Button ovBtn = _queensHintDismissOverlay.GetComponent<Button>();
				ovBtn.transition = Selectable.Transition.None;
				ovBtn.onClick.AddListener(() => gameController?.ClearHintFeedback());
				_queensHintDismissOverlay.SetActive(false);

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
			if (bgImg != null && victoryPanel.transform.Find("VictoryFullBleed") == null)
			{
				Color c = bgImg.color.a > 0.01f ? bgImg.color : ThemeManager.CurrentTheme.BackdropOverlay;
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

			// Tebrikler başlığını büyüt, tek satıra sığdır ve arkasına şık bir kart koy
			foreach (TextMeshProUGUI tmp in victoryPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
			{
				if (tmp.GetComponentInParent<Button>() != null) continue;
				string t = (tmp.text ?? string.Empty).Trim().ToLowerInvariant();
				if (t.Contains("win") || t.Contains("tebrik") || tmp.gameObject.name.ToLowerInvariant().Contains("title"))
				{
					tmp.textWrappingMode = TextWrappingModes.NoWrap;
					tmp.enableAutoSizing = true;
					tmp.fontSizeMin = 48f;
					tmp.fontSizeMax = 84f;
					tmp.fontStyle = FontStyles.Bold;
					tmp.alignment = TextAlignmentOptions.Center;

					RectTransform trt = tmp.GetComponent<RectTransform>();
					trt.anchorMin = new Vector2(0.5f, 0.62f);
					trt.anchorMax = new Vector2(0.5f, 0.62f);
					trt.pivot = new Vector2(0.5f, 0.5f);
					trt.anchoredPosition = Vector2.zero;
					trt.sizeDelta = new Vector2(860f, 150f);

					if (victoryPanel.transform.Find("VictoryTitleCard") == null)
					{
						GameObject card = new GameObject("VictoryTitleCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
						card.transform.SetParent(tmp.transform.parent, false);
						card.transform.SetSiblingIndex(tmp.transform.GetSiblingIndex());
						RectTransform crt = card.GetComponent<RectTransform>();
						crt.anchorMin = trt.anchorMin;
						crt.anchorMax = trt.anchorMax;
						crt.pivot = trt.pivot;
						crt.anchoredPosition = Vector2.zero;
						crt.sizeDelta = new Vector2(760f, 148f);
						ThemePalette theme = ThemeManager.CurrentTheme;
						RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 22);
						Outline ol = card.GetComponent<Outline>();
						ol.effectColor = theme.ButtonBorder;
						ol.effectDistance = new Vector2(3f, 3f);
						card.GetComponent<Image>().raycastTarget = false;
					}
					break;
				}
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
					rt.anchorMin = new Vector2(0.5f, 0.36f);
					rt.anchorMax = new Vector2(0.5f, 0.36f);
					rt.pivot = new Vector2(0.5f, 0.5f);
					rt.anchoredPosition = Vector2.zero;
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
				if (btn.gameObject.name == "ModeSelectModal") continue;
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

			CreateHubButton(cardObj.transform, "CloseDailyResBtn", "Kapat / Close", new Vector2(0.5f, 0f), new Vector2(-165f, 60f), new Vector2(280f, 76f), () => _dailyResultModal.SetActive(false));

			GameObject shareBtn = CreateHubButton(cardObj.transform, "ShareDailyResBtn", "Paylaş", new Vector2(0.5f, 0f), new Vector2(165f, 60f), new Vector2(280f, 76f), () =>
			{
				if (!string.IsNullOrEmpty(_currentDailyShareText))
				{
					GUIUtility.systemCopyBuffer = _currentDailyShareText;
					if (_dailyResultShareBtnText != null)
						_dailyResultShareBtnText.text = ThemeManager.IsTurkish ? "Kopyalandı!" : "Copied!";
				}
			});
			_dailyResultShareBtnText = shareBtn.GetComponentInChildren<TextMeshProUGUI>(true);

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

			int[] queensSizes = { 6, 7 };
			QueensDifficulty[] queensDiffs = { QueensDifficulty.Easy, QueensDifficulty.Medium, QueensDifficulty.Hard };
			int qSizeSeed = DailySaveService.GetDeterministicSeed(todayKey, "queens_daily_size");
			int qSize = queensSizes[Mathf.Abs(qSizeSeed) % queensSizes.Length];
			QueensDifficulty qDiff = queensDiffs[Mathf.Abs(qSizeSeed / 7) % queensDiffs.Length];
			string qDiffTr = qDiff == QueensDifficulty.Easy ? "Kolay" : (qDiff == QueensDifficulty.Hard ? "Zor" : "Orta");
			string qDiffEn = qDiff == QueensDifficulty.Easy ? "Easy" : (qDiff == QueensDifficulty.Hard ? "Hard" : "Medium");

			int[] patchesSizes = { 6, 7 };
			PatchesDifficulty[] patchesDiffs = { PatchesDifficulty.Easy, PatchesDifficulty.Medium, PatchesDifficulty.Hard };
			int pCfgSeed = DailySaveService.GetDeterministicSeed(todayKey, "patches_daily_cfg");
			int pSize = patchesSizes[Mathf.Abs(pCfgSeed) % patchesSizes.Length];
			PatchesDifficulty pDiff = patchesDiffs[Mathf.Abs(pCfgSeed / 7) % patchesDiffs.Length];
			string pDiffTr = pDiff == PatchesDifficulty.Easy ? "Kolay" : (pDiff == PatchesDifficulty.Hard ? "Zor" : "Orta");
			string pDiffEn = pDiff == PatchesDifficulty.Easy ? "Easy" : (pDiff == PatchesDifficulty.Hard ? "Hard" : "Medium");

			(string modeKey, string trName, string enName, System.Action launch)[] entries =
			{
				("queens_daily", $"Günlük Queens ({qSize}x{qSize} {qDiffTr})", $"Daily Queens ({qSize}x{qSize} {qDiffEn})", () =>
				{
					HideAllPanels();
					gameController?.StartDailyMode(qSize, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "queens_daily"), qDiff);
				}),
				("patches_daily", $"Günlük Patches ({pSize}x{pSize} {pDiffTr})", $"Daily Patches ({pSize}x{pSize} {pDiffEn})", () =>
				{
					HideAllPanels();
					_patchesController?.OpenDailyPatches(pSize, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "patches_daily"), pDiff);
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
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
					string cleanSummary = res.scoreSummary ?? string.Empty;
					int dashIdx = cleanSummary.IndexOf(" — ");
					if (dashIdx >= 0) cleanSummary = cleanSummary.Substring(0, dashIdx);
					string timePart = !string.IsNullOrEmpty(cleanSummary) ? $" ({cleanSummary})" : "";
					string hintPart = res.usedHint ? (tr ? " · İpucu" : " · Hint") : "";
					string checkPart = res.usedCheck ? (tr ? " · Kontrol" : " · Check") : "";
					statusBadge = $"{baseSolved}{timePart}{hintPart}{checkPart}";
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
						if (capturedEntry.modeKey == "queens_daily" || capturedEntry.modeKey == "queens_6" || capturedEntry.modeKey == "queens_7")
						{
							HideAllPanels();
							if (gameController != null && gameController.OpenCompletedDailyQueens(capturedRes))
							{
								ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
								return;
							}
							ShowDailyMenu();
						}
						else if (capturedRes.detailLines != null && capturedRes.detailLines.Count > 0)
						{
							capturedEntry.launch();
							return;
						}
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
			if (res.modeKey == "queens_6" || res.modeKey == "queens_7" || res.modeKey == "patches_6" || res.modeKey == "patches_7")
			{
				sb.AppendLine(res.usedCheck
					? (tr ? "Kontrol Kullanıldı: Evet" : "Check Used: Yes")
					: (tr ? "Kontrol Kullanıldı: Hayır" : "Check Used: No"));
			}

			if (res.detailLines != null && res.detailLines.Count > 0)
			{
				sb.AppendLine();
				sb.AppendLine(tr ? "Tahminler:" : "Guesses:");
				foreach (string line in res.detailLines)
					sb.AppendLine(line);
			}

			_dailyResultBody.text = sb.ToString().TrimEnd();
			_currentDailyShareText = DailySaveService.BuildShareText(res.dateKey, modeTitle, res.won, res.scoreSummary, res.usedHint, tr, res.usedCheck);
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

			GameObject autoCrossBtn = CreateHubButton(_settingsPanel.transform, "AutoCrossBtn", "", new Vector2(0.5f, 0.785f), Vector2.zero, new Vector2(580f, 68f), ToggleAutoCross);
			_autoCrossBtnText = autoCrossBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject vibBtn = CreateHubButton(_settingsPanel.transform, "VibrationBtn", "", new Vector2(0.5f, 0.700f), Vector2.zero, new Vector2(580f, 68f), ToggleVibration);
			_vibrationBtnText = vibBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject themeBtn = CreateHubButton(_settingsPanel.transform, "ThemeBtn", "", new Vector2(0.5f, 0.615f), Vector2.zero, new Vector2(580f, 68f), CycleTheme);
			_themeBtnText = themeBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject bgBtn = CreateHubButton(_settingsPanel.transform, "BackgroundBtn", "", new Vector2(0.5f, 0.530f), Vector2.zero, new Vector2(580f, 68f), CycleBackground);
			_bgBtnText = bgBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject queensPalBtn = CreateHubButton(_settingsPanel.transform, "QueensPaletteBtn", "", new Vector2(0.5f, 0.445f), Vector2.zero, new Vector2(580f, 68f), CycleQueensPalette);
			_queensPaletteBtnText = queensPalBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject patchesPalBtn = CreateHubButton(_settingsPanel.transform, "PatchesPaletteBtn", "", new Vector2(0.5f, 0.360f), Vector2.zero, new Vector2(580f, 68f), CyclePatchesPalette);
			_patchesPaletteBtnText = patchesPalBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject fpsBtn = CreateHubButton(_settingsPanel.transform, "FpsBtn", "", new Vector2(0.5f, 0.275f), Vector2.zero, new Vector2(580f, 68f), CycleTargetFps);
			_fpsBtnText = fpsBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject langBtn = CreateHubButton(_settingsPanel.transform, "AppLangBtn", "", new Vector2(0.5f, 0.190f), Vector2.zero, new Vector2(580f, 68f), ToggleAppLanguage);
			_appLangBtnText = langBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject resetBtn = CreateHubButton(_settingsPanel.transform, "ResetStatsBtn", "İstatistikleri Sıfırla", new Vector2(0.5f, 0.100f), Vector2.zero, new Vector2(580f, 68f), OpenResetConfirmModal);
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

		private void ToggleVibration()
		{
			StatsSaveService.Data.vibrationEnabled = !StatsSaveService.Data.vibrationEnabled;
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

		private void CyclePatchesPalette()
		{
			ThemeManager.CyclePatchesPalette();
			_patchesController?.RefreshThemeColors();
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
			if (_vibrationBtnText != null)
			{
				string vibText = StatsSaveService.Data.vibrationEnabled ? (tr ? "AÇIK" : "ON") : (tr ? "KAPALI" : "OFF");
				_vibrationBtnText.text = tr ? $"Klavye Titreşimi: {vibText}" : $"Keyboard Vibration: {vibText}";
			}
			if (_themeBtnText != null)
				_themeBtnText.text = tr ? $"Tema: {ThemeManager.CurrentTheme.GetName(true)}" : $"Theme: {ThemeManager.CurrentTheme.GetName(false)}";
			if (_bgBtnText != null)
				_bgBtnText.text = tr ? $"Arka Plan: {ThemeManager.CurrentBackground.GetName(true)}" : $"Background: {ThemeManager.CurrentBackground.GetName(false)}";
			if (_queensPaletteBtnText != null)
				_queensPaletteBtnText.text = tr ? $"Queens Blokları: {ThemeManager.CurrentQueensPalette.GetName(true)}" : $"Queens Blocks: {ThemeManager.CurrentQueensPalette.GetName(false)}";
			if (_patchesPaletteBtnText != null)
				_patchesPaletteBtnText.text = tr ? $"Patches Renkleri: {ThemeManager.CurrentPatchesPalette.GetName(true)}" : $"Patches Palette: {ThemeManager.CurrentPatchesPalette.GetName(false)}";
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
			int totalWins = d.queens6Solved + d.queens7Solved + d.patches6Solved + d.patches7Solved + d.wordleWon + d.middleWon + d.ladderWon;
			bool tr = ThemeManager.IsTurkish;
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool isLight = theme.Id == "daylight";
			Color primaryText = theme.ButtonText;
			Color greenAccent = isLight ? new Color(0.10f, 0.50f, 0.26f, 1f) : new Color(0.42f, 0.86f, 0.58f, 1f);
			Color blueAccent = isLight ? new Color(0.12f, 0.42f, 0.68f, 1f) : new Color(0.56f, 0.80f, 0.98f, 1f);
			Color queensAccent = isLight ? new Color(0.64f, 0.36f, 0.08f, 1f) : new Color(0.91f, 0.72f, 0.43f, 1f);

			// 1. ÜST ÖZET KARTI (Toplam Süre & Toplam Galibiyet)
			AddStatsKpiRow(new (string label, string val, Color accent)[]
			{
				(tr ? "TOPLAM SÜRE" : "PLAY TIME", StatsSaveService.FormatDuration(d.totalPlayTimeSeconds), theme.AccentText),
				(tr ? "TOPLAM GALİBİYET" : "TOTAL WINS", totalWins.ToString(), greenAccent)
			});

			// 2. QUEENS VE PATCHES GÖRSEL KARTLARI (6x6 & 7x7 yan yana kutular)
			AddBoardGameStatsCard(
				"QUEENS",
				queensAccent,
				("6x6", d.queens6Solved, d.queens6BestTime),
				("7x7", d.queens7Solved, d.queens7BestTime),
				tr);

			AddBoardGameStatsCard(
				"PATCHES",
				blueAccent,
				("6x6", d.patches6Solved, d.patches6BestTime),
				("7x7", d.patches7Solved, d.patches7BestTime),
				tr);

			// 3. WORDLE GENEL & MOD DAĞILIMLARI
			AddWordleDistributionBlock(tr ? "WORDLE — GENEL" : "WORDLE — OVERALL", d.wordlePlayed, d.wordleWon, d.wordleCurrentStreak, d.wordleBestStreak, d.wordleGuessDistribution);

			(string key, string title)[] modes =
			{
				("TR_5", tr ? "WORDLE — TR 5 HARF" : "WORDLE — TR 5 LETTERS"),
				("TR_6", tr ? "WORDLE — TR 6 HARF" : "WORDLE — TR 6 LETTERS"),
				("TR_7", tr ? "WORDLE — TR 7 HARF" : "WORDLE — TR 7 LETTERS"),
				("EN_5", tr ? "WORDLE — EN 5 HARF" : "WORDLE — EN 5 LETTERS"),
				("EN_6", tr ? "WORDLE — EN 6 HARF" : "WORDLE — EN 6 LETTERS"),
				("EN_7", tr ? "WORDLE — EN 7 HARF" : "WORDLE — EN 7 LETTERS")
			};

			foreach (var m in modes)
			{
				WordleModeStats ms = StatsSaveService.GetOrCreateWordleMode(m.key);
				if (ms.played > 0)
					AddWordleDistributionBlock(m.title, ms.played, ms.won, ms.currentStreak, ms.bestStreak, ms.guessDistribution);
			}

			// 4. MIDDLE WORD İSTATİSTİKLERİ (GENEL + TR + EN)
			AddWordleDistributionBlock(tr ? "MIDDLE WORD — GENEL" : "MIDDLE WORD — OVERALL", d.middlePlayed, d.middleWon, d.middleCurrentStreak, d.middleBestStreak, d.middleGuessDistribution);
			MiddleWordModeStats mwTr = StatsSaveService.GetOrCreateMiddleWordMode("TR");
			if (mwTr.played > 0)
				AddWordleDistributionBlock("MIDDLE WORD — TR", mwTr.played, mwTr.won, mwTr.currentStreak, mwTr.bestStreak, mwTr.guessDistribution);
			MiddleWordModeStats mwEn = StatsSaveService.GetOrCreateMiddleWordMode("EN");
			if (mwEn.played > 0)
				AddWordleDistributionBlock("MIDDLE WORD — EN", mwEn.played, mwEn.won, mwEn.currentStreak, mwEn.bestStreak, mwEn.guessDistribution);

			// 5. KELİME MERDİVENİ KARTI
			AddStatsSectionHeader(tr ? "KELİME MERDİVENİ" : "WORD LADDER");
			int ladderWinRate = d.ladderPlayed > 0 ? Mathf.RoundToInt((d.ladderWon * 100f) / d.ladderPlayed) : 0;
			float avgSteps = d.ladderWon > 0 ? (float)d.ladderTotalSteps / d.ladderWon : 0f;
			AddStatsKpiRow(new (string label, string val, Color accent)[]
			{
				(tr ? "OYNANAN" : "PLAYED", d.ladderPlayed.ToString(), primaryText),
				(tr ? "KAZANMA" : "WIN %", $"%{ladderWinRate}", greenAccent),
				(tr ? "SERİ" : "STREAK", d.ladderCurrentStreak.ToString(), theme.AccentText),
				(tr ? "ORT. ADIM" : "AVG STEPS", $"{avgSteps:0.0}", blueAccent)
			});

			// 6. SON ÇÖZÜLEN KELİMELER (Çip Grid)
			AddStatsSectionHeader(tr ? "SON ÇÖZÜLEN KELİMELER" : "RECENT SOLVED WORDS");
			if (d.solvedWords.Count == 0)
			{
				AddStatsTextBlock(tr ? "• Henüz çözülen kelime yok." : "• No solved words yet.");
			}
			else
			{
				AddSolvedWordsChipGrid(d.solvedWords);
			}

			_statsContentRoot.anchoredPosition = Vector2.zero;
		}

		private void AddStatsKpiRow((string label, string val, Color accent)[] items)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool isLight = theme.Id == "daylight";
			Color mutedLbl = isLight ? new Color(0.36f, 0.32f, 0.35f, 1f) : new Color(0.76f, 0.78f, 0.84f, 0.90f);
			GameObject rowObj = new GameObject("KpiRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
			rowObj.transform.SetParent(_statsContentRoot, false);
			rowObj.GetComponent<LayoutElement>().minHeight = 96f;

			HorizontalLayoutGroup hlg = rowObj.GetComponent<HorizontalLayoutGroup>();
			hlg.spacing = 12f;
			hlg.childControlWidth = true;
			hlg.childControlHeight = true;
			hlg.childForceExpandWidth = true;
			hlg.childForceExpandHeight = true;

			foreach (var item in items)
			{
				GameObject box = new GameObject("KpiBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
				box.transform.SetParent(rowObj.transform, false);
				RoundedSpriteProvider.Apply(box.GetComponent<Image>(), Color.Lerp(theme.BarBg, theme.ButtonBg, 0.55f), 14);
				Outline ol = box.GetComponent<Outline>();
				ol.effectColor = new Color(theme.ButtonBorder.r, theme.ButtonBorder.g, theme.ButtonBorder.b, 0.45f);
				ol.effectDistance = new Vector2(2f, 2f);

				GameObject valObj = new GameObject("Val", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				valObj.transform.SetParent(box.transform, false);
				RectTransform vrt = valObj.GetComponent<RectTransform>();
				vrt.anchorMin = new Vector2(0f, 0.36f);
				vrt.anchorMax = new Vector2(1f, 0.94f);
				vrt.offsetMin = new Vector2(6f, 0f);
				vrt.offsetMax = new Vector2(-6f, 0f);
				TextMeshProUGUI vTmp = valObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) vTmp.font = _sharedFont;
				vTmp.text = item.val;
				vTmp.fontSize = 32f;
				vTmp.fontStyle = FontStyles.Bold;
				vTmp.alignment = TextAlignmentOptions.Center;
				vTmp.color = item.accent;
				vTmp.enableAutoSizing = true;
				vTmp.fontSizeMin = 20f;
				vTmp.fontSizeMax = 34f;

				GameObject lblObj = new GameObject("Lbl", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				lblObj.transform.SetParent(box.transform, false);
				RectTransform lrt = lblObj.GetComponent<RectTransform>();
				lrt.anchorMin = new Vector2(0f, 0.06f);
				lrt.anchorMax = new Vector2(1f, 0.38f);
				lrt.offsetMin = new Vector2(6f, 0f);
				lrt.offsetMax = new Vector2(-6f, 0f);
				TextMeshProUGUI lTmp = lblObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) lTmp.font = _sharedFont;
				lTmp.text = item.label;
				lTmp.fontSize = 17f;
				lTmp.fontStyle = FontStyles.Bold;
				lTmp.alignment = TextAlignmentOptions.Center;
				lTmp.color = mutedLbl;
				lTmp.enableAutoSizing = true;
				lTmp.fontSizeMin = 12f;
				lTmp.fontSizeMax = 18f;
			}
		}

		private void AddBoardGameStatsCard(
			string title,
			Color accentColor,
			(string sizeLabel, int solved, float bestTime) modeA,
			(string sizeLabel, int solved, float bestTime) modeB,
			bool tr)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject card = new GameObject($"Card_{title}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(VerticalLayoutGroup), typeof(LayoutElement));
			card.transform.SetParent(_statsContentRoot, false);
			card.GetComponent<LayoutElement>().minHeight = 206f;
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), Color.Lerp(theme.BarBg, theme.ButtonBg, 0.42f), 18);
			Outline col = card.GetComponent<Outline>();
			col.effectColor = new Color(accentColor.r, accentColor.g, accentColor.b, 0.65f);
			col.effectDistance = new Vector2(2.5f, 2.5f);

			VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
			vlg.padding = new RectOffset(18, 18, 14, 16);
			vlg.spacing = 12f;
			vlg.childControlWidth = true;
			vlg.childControlHeight = true;
			vlg.childForceExpandWidth = true;
			vlg.childForceExpandHeight = false;

			// Başlık Satırı
			GameObject hdr = new GameObject("Header", typeof(RectTransform), typeof(LayoutElement));
			hdr.transform.SetParent(card.transform, false);
			hdr.GetComponent<LayoutElement>().minHeight = 38f;
			GameObject hdrTxt = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			hdrTxt.transform.SetParent(hdr.transform, false);
			StretchFull(hdrTxt.GetComponent<RectTransform>());
			TextMeshProUGUI hTmp = hdrTxt.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) hTmp.font = _sharedFont;
			hTmp.text = title;
			hTmp.fontSize = 26f;
			hTmp.fontStyle = FontStyles.Bold;
			hTmp.alignment = TextAlignmentOptions.MidlineLeft;
			hTmp.color = accentColor;

			// 6x6 ve 7x7 Yan Yana Kutular
			GameObject row = new GameObject("ModesRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
			row.transform.SetParent(card.transform, false);
			row.GetComponent<LayoutElement>().minHeight = 126f;
			HorizontalLayoutGroup rh = row.GetComponent<HorizontalLayoutGroup>();
			rh.spacing = 14f;
			rh.childControlWidth = true;
			rh.childControlHeight = true;
			rh.childForceExpandWidth = true;
			rh.childForceExpandHeight = true;

			bool isLight = theme.Id == "daylight";
			Color subBg = isLight ? new Color(0.88f, 0.83f, 0.76f, 0.95f) : new Color(0.08f, 0.07f, 0.11f, 0.72f);
			Color primaryText = theme.ButtonText;
			Color mutedText = isLight ? new Color(0.36f, 0.32f, 0.35f, 1f) : new Color(0.78f, 0.82f, 0.88f, 0.92f);

			(string sizeLabel, int solved, float bestTime)[] list = { modeA, modeB };
			foreach (var m in list)
			{
				GameObject sub = new GameObject($"Box_{m.sizeLabel}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
				sub.transform.SetParent(row.transform, false);
				RoundedSpriteProvider.Apply(sub.GetComponent<Image>(), subBg, 14);
				Outline sol = sub.GetComponent<Outline>();
				sol.effectColor = new Color(accentColor.r, accentColor.g, accentColor.b, 0.35f);
				sol.effectDistance = new Vector2(1.5f, 1.5f);

				GameObject szObj = new GameObject("SizeBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				szObj.transform.SetParent(sub.transform, false);
				RectTransform szRt = szObj.GetComponent<RectTransform>();
				szRt.anchorMin = new Vector2(0f, 0.68f);
				szRt.anchorMax = new Vector2(1f, 0.96f);
				szRt.offsetMin = Vector2.zero;
				szRt.offsetMax = Vector2.zero;
				TextMeshProUGUI szTmp = szObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) szTmp.font = _sharedFont;
				szTmp.text = m.sizeLabel;
				szTmp.fontSize = 22f;
				szTmp.fontStyle = FontStyles.Bold;
				szTmp.alignment = TextAlignmentOptions.Center;
				szTmp.color = accentColor;

				GameObject numObj = new GameObject("SolvedCount", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				numObj.transform.SetParent(sub.transform, false);
				RectTransform nRt = numObj.GetComponent<RectTransform>();
				nRt.anchorMin = new Vector2(0f, 0.30f);
				nRt.anchorMax = new Vector2(1f, 0.72f);
				nRt.offsetMin = Vector2.zero;
				nRt.offsetMax = Vector2.zero;
				TextMeshProUGUI nTmp = numObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) nTmp.font = _sharedFont;
				nTmp.text = tr ? $"{m.solved} Çözüm" : $"{m.solved} Solved";
				nTmp.fontSize = 28f;
				nTmp.fontStyle = FontStyles.Bold;
				nTmp.alignment = TextAlignmentOptions.Center;
				nTmp.color = primaryText;

				GameObject bestObj = new GameObject("BestTime", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				bestObj.transform.SetParent(sub.transform, false);
				RectTransform bRt = bestObj.GetComponent<RectTransform>();
				bRt.anchorMin = new Vector2(0f, 0.04f);
				bRt.anchorMax = new Vector2(1f, 0.32f);
				bRt.offsetMin = Vector2.zero;
				bRt.offsetMax = Vector2.zero;
				TextMeshProUGUI bTmp = bestObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) bTmp.font = _sharedFont;
				string bestStr = m.bestTime > 0.1f ? StatsSaveService.FormatDuration(m.bestTime) : "--:--";
				bTmp.text = tr ? $"En Hızlı: {bestStr}" : $"Best: {bestStr}";
				bTmp.fontSize = 20f;
				bTmp.alignment = TextAlignmentOptions.Center;
				bTmp.color = mutedText;
			}
		}

		private void AddSolvedWordsChipGrid(List<string> words)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			int maxShow = Mathf.Min(15, words.Count);
			GameObject gridObj = new GameObject("SolvedWordsGrid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(LayoutElement));
			gridObj.transform.SetParent(_statsContentRoot, false);
			int rows = Mathf.CeilToInt(maxShow / 3f);
			gridObj.GetComponent<LayoutElement>().minHeight = rows * 52f + Mathf.Max(0, rows - 1) * 10f;

			GridLayoutGroup grid = gridObj.GetComponent<GridLayoutGroup>();
			grid.cellSize = new Vector2(260f, 50f);
			grid.spacing = new Vector2(10f, 10f);
			grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			grid.constraintCount = 3;
			grid.childAlignment = TextAnchor.UpperCenter;

			for (int i = 0; i < maxShow; i++)
			{
				GameObject chip = new GameObject($"WordChip_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
				chip.transform.SetParent(gridObj.transform, false);
				RoundedSpriteProvider.Apply(chip.GetComponent<Image>(), Color.Lerp(theme.BarBg, theme.ButtonBg, 0.6f), 12);
				Outline ol = chip.GetComponent<Outline>();
				ol.effectColor = new Color(theme.ButtonBorder.r, theme.ButtonBorder.g, theme.ButtonBorder.b, 0.45f);
				ol.effectDistance = new Vector2(1.5f, 1.5f);

				GameObject tObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				tObj.transform.SetParent(chip.transform, false);
				StretchFull(tObj.GetComponent<RectTransform>());
				TextMeshProUGUI tmp = tObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) tmp.font = _sharedFont;
				tmp.text = words[i];
				tmp.fontSize = 22f;
				tmp.fontStyle = FontStyles.Bold;
				tmp.alignment = TextAlignmentOptions.Center;
				tmp.color = theme.ButtonText;
				tmp.enableAutoSizing = true;
				tmp.fontSizeMin = 15f;
				tmp.fontSizeMax = 22f;
			}
		}

		private void AddWordleDistributionBlock(string title, int played, int won, int streak, int bestStreak, int[] dist)
		{
			int winRate = played > 0 ? Mathf.RoundToInt((won / (float)played) * 100f) : 0;
			AddStatsSectionHeader(title);
			bool tr = ThemeManager.IsTurkish;
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool isLight = theme.Id == "daylight";
			Color greenAccent = isLight ? new Color(0.10f, 0.50f, 0.26f, 1f) : new Color(0.42f, 0.86f, 0.58f, 1f);
			Color orangeAccent = isLight ? new Color(0.72f, 0.34f, 0.08f, 1f) : new Color(0.95f, 0.65f, 0.36f, 1f);
			AddStatsKpiRow(new (string label, string val, Color accent)[]
			{
				(tr ? "OYNANAN" : "PLAYED", played.ToString(), theme.ButtonText),
				(tr ? "KAZANMA" : "WIN %", $"%{winRate}", greenAccent),
				(tr ? "SERİ" : "STREAK", streak.ToString(), theme.AccentText),
				(tr ? "REKOR" : "BEST", bestStreak.ToString(), orangeAccent)
			});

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
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool isLight = theme.Id == "daylight";
			numTmp.alignment = TextAlignmentOptions.Center;
			numTmp.color = theme.ButtonText;

			// Yatay Çubuk (Bar) — sayı büyüklüğüne göre belirgin şekilde uzar
			float ratio = count > 0 ? count / (float)maxVal : 0f;
			float barWidth = count > 0 ? Mathf.Lerp(64f, 700f, ratio) : 44f;

			GameObject barObj = new GameObject("Bar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
			barObj.transform.SetParent(rowObj.transform, false);
			LayoutElement barLe = barObj.GetComponent<LayoutElement>();
			barLe.minWidth = barWidth;
			barLe.preferredWidth = barWidth;
			barObj.GetComponent<RectTransform>().sizeDelta = new Vector2(barWidth, 34f);
			Color emptyBarCol = isLight ? new Color(0.84f, 0.79f, 0.72f, 1f) : new Color(0.20f, 0.17f, 0.24f, 1f);
			RoundedSpriteProvider.Apply(
				barObj.GetComponent<Image>(),
				count > 0 ? new Color(0.85f, 0.51f, 0.17f, 1f) : emptyBarCol,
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
			countTmp.color = count > 0 ? Color.white : theme.ButtonText;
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
			tmp.color = ThemeManager.CurrentTheme.AccentText;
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
			tmp.color = ThemeManager.CurrentTheme.ButtonText;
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

		private void BuildModeSelectModal(Transform parent)
		{
			_modeSelectModal = new GameObject("ModeSelectModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
			_modeSelectModal.GetComponent<LayoutElement>().ignoreLayout = true;
			_modeSelectModal.transform.SetParent(parent, false);
			RectTransform mr = _modeSelectModal.GetComponent<RectTransform>();
			mr.anchorMin = Vector2.zero;
			mr.anchorMax = Vector2.one;
			mr.offsetMin = new Vector2(-300f, -400f);
			mr.offsetMax = new Vector2(300f, 400f);
			_modeSelectModal.GetComponent<Image>().color = Color.clear;
			Button bgBtn = _modeSelectModal.GetComponent<Button>();
			bgBtn.transition = Selectable.Transition.None;
			bgBtn.onClick.AddListener(() => _modeSelectModal.SetActive(false));

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			card.transform.SetParent(_modeSelectModal.transform, false);
			RectTransform cr = card.GetComponent<RectTransform>();
			cr.anchorMin = new Vector2(0.5f, 0.5f);
			cr.anchorMax = new Vector2(0.5f, 0.5f);
			cr.sizeDelta = new Vector2(780f, 640f);
			ThemePalette theme = ThemeManager.CurrentTheme;
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 24);
			Outline co = card.GetComponent<Outline>();
			co.effectColor = theme.ButtonBorder;
			co.effectDistance = new Vector2(3.5f, 3.5f);

			GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			titleObj.transform.SetParent(card.transform, false);
			RectTransform trt = titleObj.GetComponent<RectTransform>();
			trt.anchorMin = new Vector2(0f, 1f);
			trt.anchorMax = new Vector2(1f, 1f);
			trt.pivot = new Vector2(0.5f, 1f);
			trt.anchoredPosition = new Vector2(0f, -28f);
			trt.sizeDelta = new Vector2(-180f, 82f);
			_modeSelectTitle = titleObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _modeSelectTitle.font = _sharedFont;
			_modeSelectTitle.fontSize = 40f;
			_modeSelectTitle.fontStyle = FontStyles.Bold;
			_modeSelectTitle.alignment = TextAlignmentOptions.Center;
			_modeSelectTitle.color = theme.AccentText;

			CreateHubButton(card.transform, "CloseModeBtn", "X", new Vector2(1f, 1f), new Vector2(-56f, -56f), new Vector2(80f, 80f), () => _modeSelectModal.SetActive(false));
			_modeSelectBackBtn = CreateHubButton(card.transform, "BackModeBtn", "<", new Vector2(0f, 1f), new Vector2(56f, -56f), new Vector2(80f, 80f), () => _modeSelectBackAction?.Invoke());

			GameObject listObj = new GameObject("OptionsList", typeof(RectTransform), typeof(VerticalLayoutGroup));
			listObj.transform.SetParent(card.transform, false);
			_modeSelectListRoot = listObj.transform;
			RectTransform lr = listObj.GetComponent<RectTransform>();
			lr.anchorMin = new Vector2(0f, 0f);
			lr.anchorMax = new Vector2(1f, 1f);
			lr.offsetMin = new Vector2(56f, 48f);
			lr.offsetMax = new Vector2(-56f, -124f);
			VerticalLayoutGroup vlg = listObj.GetComponent<VerticalLayoutGroup>();
			vlg.spacing = 22f;
			vlg.childAlignment = TextAnchor.MiddleCenter;
			vlg.childControlWidth = true;
			vlg.childControlHeight = true;
			vlg.childForceExpandWidth = true;
			vlg.childForceExpandHeight = false;

			_modeSelectModal.SetActive(false);
		}

		private void ShowModeSelectModal(string title, (string label, System.Action onClick)[] options, System.Action onBack = null)
		{
			if (_modeSelectModal == null || _modeSelectListRoot == null) return;
			for (int i = _modeSelectListRoot.childCount - 1; i >= 0; i--)
				Destroy(_modeSelectListRoot.GetChild(i).gameObject);

			ThemePalette theme = ThemeManager.CurrentTheme;
			Transform cardTr = _modeSelectModal.transform.Find("Card");
			if (cardTr != null)
			{
				Image cImg = cardTr.GetComponent<Image>();
				if (cImg != null) cImg.color = theme.BarBg;
				Outline cOl = cardTr.GetComponent<Outline>();
				if (cOl != null) cOl.effectColor = theme.ButtonBorder;
			}

			if (_modeSelectTitle != null)
			{
				_modeSelectTitle.text = title;
				_modeSelectTitle.color = theme.AccentText;
			}
			_modeSelectBackAction = onBack;
			if (_modeSelectBackBtn != null) _modeSelectBackBtn.SetActive(onBack != null);

			foreach (var opt in options)
			{
				GameObject btnObj = CreateHubButton(_modeSelectListRoot, "ModeOptBtn", opt.label, Vector2.zero, Vector2.zero, new Vector2(0f, 122f), () =>
				{
					opt.onClick?.Invoke();
				});
				TextMeshProUGUI bTmp = btnObj.GetComponentInChildren<TextMeshProUGUI>(true);
				if (bTmp != null) bTmp.fontSize = 36f;
				LayoutElement le = btnObj.AddComponent<LayoutElement>();
				le.preferredHeight = 122f;
				le.minHeight = 112f;
			}

			_modeSelectModal.transform.SetAsLastSibling();
			_modeSelectModal.SetActive(true);
		}

		private void OpenQueensSelectModal()
		{
			bool tr = ThemeManager.IsTurkish;
			ShowModeSelectModal(
				tr ? "QUEENS - Boyut Seç" : "QUEENS - Select Size",
				new (string, System.Action)[]
				{
					("6 x 6", () => OpenQueensDifficultyModal(6)),
					("7 x 7", () => OpenQueensDifficultyModal(7))
				});
		}

		private void OpenQueensDifficultyModal(int boardSize)
		{
			bool tr = ThemeManager.IsTurkish;
			ShowModeSelectModal(
				$"QUEENS {boardSize}x{boardSize} - " + (tr ? "Zorluk" : "Difficulty"),
				new (string, System.Action)[]
				{
					(tr ? "Kolay" : "Easy", () => { _modeSelectModal.SetActive(false); gameController?.StartGameWithDifficulty(boardSize, QueensDifficulty.Easy); }),
					(tr ? "Orta" : "Medium", () => { _modeSelectModal.SetActive(false); gameController?.StartGameWithDifficulty(boardSize, QueensDifficulty.Medium); }),
					(tr ? "Zor" : "Hard", () => { _modeSelectModal.SetActive(false); gameController?.StartGameWithDifficulty(boardSize, QueensDifficulty.Hard); })
				},
				OpenQueensSelectModal);
		}

		private void OpenPatchesSizeModal()
		{
			bool tr = ThemeManager.IsTurkish;
			ShowModeSelectModal(
				tr ? "PATCHES - Boyut Seç" : "PATCHES - Select Size",
				new (string, System.Action)[]
				{
					("6 x 6", () => OpenPatchesDifficultyModal(6)),
					("7 x 7", () => OpenPatchesDifficultyModal(7))
				});
		}

		private void OpenPatchesDifficultyModal(int boardSize)
		{
			bool tr = ThemeManager.IsTurkish;
			ShowModeSelectModal(
				$"PATCHES {boardSize}x{boardSize} - " + (tr ? "Zorluk" : "Difficulty"),
				new (string, System.Action)[]
				{
					(tr ? "Kolay" : "Easy", () => { _modeSelectModal.SetActive(false); OpenPatchesMode(boardSize, PatchesDifficulty.Easy); }),
					(tr ? "Orta" : "Medium", () => { _modeSelectModal.SetActive(false); OpenPatchesMode(boardSize, PatchesDifficulty.Medium); }),
					(tr ? "Zor" : "Hard", () => { _modeSelectModal.SetActive(false); OpenPatchesMode(boardSize, PatchesDifficulty.Hard); })
				},
				OpenPatchesSizeModal);
		}

		private void OpenWordleLangModal()
		{
			bool tr = ThemeManager.IsTurkish;
			ShowModeSelectModal(
				tr ? "WORDLE - Dil Seç" : "WORDLE - Language",
				new (string, System.Action)[]
				{
					("Türkçe (TR)", () => OpenWordleLengthModal(WordleLanguage.TR)),
					("English (EN)", () => OpenWordleLengthModal(WordleLanguage.EN))
				});
		}

		private void OpenWordleLengthModal(WordleLanguage lang)
		{
			bool tr = ThemeManager.IsTurkish;
			string langTag = lang == WordleLanguage.TR ? "TR" : "EN";
			ShowModeSelectModal(
				$"WORDLE ({langTag}) - " + (tr ? "Harf Sayısı" : "Word Length"),
				new (string, System.Action)[]
				{
					(tr ? "5 Harf" : "5 Letters", () => { _modeSelectModal.SetActive(false); OpenWordleMode(lang, 5); }),
					(tr ? "6 Harf" : "6 Letters", () => { _modeSelectModal.SetActive(false); OpenWordleMode(lang, 6); }),
					(tr ? "7 Harf" : "7 Letters", () => { _modeSelectModal.SetActive(false); OpenWordleMode(lang, 7); })
				},
				OpenWordleLangModal);
		}

		private void OpenMiddleWordModal()
		{
			bool tr = ThemeManager.IsTurkish;
			ShowModeSelectModal(
				tr ? "MIDDLE WORD - Dil Seç" : "MIDDLE WORD - Language",
				new (string, System.Action)[]
				{
					("Türkçe (TR)", () => { _modeSelectModal.SetActive(false); OpenMiddleWordMode(WordleLanguage.TR); }),
					("English (EN)", () => { _modeSelectModal.SetActive(false); OpenMiddleWordMode(WordleLanguage.EN); })
				});
		}

		private void OpenWordLadderModal()
		{
			bool tr = ThemeManager.IsTurkish;
			ShowModeSelectModal(
				tr ? "KELİME MERDİVENİ - Dil Seç" : "WORD LADDER - Language",
				new (string, System.Action)[]
				{
					("Türkçe (TR)", () => { _modeSelectModal.SetActive(false); OpenWordLadderMode(WordleLanguage.TR); }),
					("English (EN)", () => { _modeSelectModal.SetActive(false); OpenWordLadderMode(WordleLanguage.EN); })
				});
		}

		private void OpenPatchesMode(int boardSize, PatchesDifficulty difficulty = PatchesDifficulty.Medium)
		{
			HideAllPanels();
			_patchesController?.OpenPatches(boardSize, difficulty);
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
		}

		private void OpenWordleMode(WordleLanguage language, int wordLength = 5)
		{
			HideAllPanels();
			_wordleController?.OpenWordle(language, wordLength);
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
			if (_modeSelectModal != null) _modeSelectModal.SetActive(false);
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
				_patchesController?.RefreshThemeColors();
				ApplyLocalization();
				return;
			}
			ShowMainMenu();
		}

		private void Update()
		{
			// Dinamik FPS (OnDemandRendering): Dokunma veya tween animasyonu yokken render aralığını düşürerek pil/ısı tasarrufu sağlar
			bool hasActivity = Input.touchCount > 0 ||
							   Input.GetMouseButton(0) ||
							   Input.GetMouseButtonDown(0) ||
							   Input.GetMouseButtonUp(0) ||
							   Input.anyKeyDown ||
							   DOTween.TotalPlayingTweens() > 0;

			if (hasActivity)
			{
				_lastActiveInputOrTweenTime = Time.unscaledTime;
				if (OnDemandRendering.renderFrameInterval != 1)
					OnDemandRendering.renderFrameInterval = 1;
			}
			else if (Time.unscaledTime - _lastActiveInputOrTweenTime > 0.6f)
			{
				int target = Application.targetFrameRate > 0 ? Application.targetFrameRate : 60;
				int idleInterval = Mathf.Max(1, target / 15);
				if (OnDemandRendering.renderFrameInterval != idleInterval)
					OnDemandRendering.renderFrameInterval = idleInterval;
			}

			if (_queensTimerText != null && inGamePanel != null && inGamePanel.activeSelf && gameController != null)
			{
				int totalSec = Mathf.FloorToInt(gameController.CurrentElapsedSeconds);
				if (totalSec != _lastQueensTimerSec)
				{
					_lastQueensTimerSec = totalSec;
					int mins = totalSec / 60;
					int rem = totalSec % 60;
					_queensTimerText.text = $"{mins:00}:{rem:00}";
				}
			}
		}

		private void ShowQueensHintExplanation(string reasonTr, string reasonEn)
		{
			if (_queensHintBoxObj == null || _queensHintText == null) return;
			_queensHintSequence?.Kill();
			if (_queensHintDismissOverlay != null)
			{
				bool isConflict = gameController != null && gameController.IsShowingConflictWarning;
				bool isNoMistake = (!string.IsNullOrEmpty(reasonEn) && reasonEn.Contains("0 mistakes")) ||
								   (!string.IsNullOrEmpty(reasonTr) && reasonTr.Contains("hata yok"));
				bool blockWithOverlay = !isConflict && !isNoMistake;
				Image ovImg = _queensHintDismissOverlay.GetComponent<Image>();
				if (ovImg != null) ovImg.color = Color.clear;
				_queensHintDismissOverlay.SetActive(blockWithOverlay);
				if (blockWithOverlay) _queensHintDismissOverlay.transform.SetAsLastSibling();
			}
			_queensHintBoxObj.transform.SetAsLastSibling();
			_queensHintText.text = ThemeManager.IsTurkish ? reasonTr : reasonEn;
			_queensHintBoxObj.SetActive(true);
			_queensHintBoxObj.transform.localScale = Vector3.one * 0.95f;
			_queensHintSequence = DOTween.Sequence()
				.Append(_queensHintBoxObj.transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack));
		}

		private void HideQueensHintExplanation()
		{
			_queensHintSequence?.Kill();
			if (_queensHintDismissOverlay != null) _queensHintDismissOverlay.SetActive(false);
			if (_queensHintBoxObj != null) _queensHintBoxObj.SetActive(false);
		}

		public void ShowInGameUI()
		{
			HideAllPanels();
			_lastQueensTimerSec = -1;
			if (_queensGiveUpBtn != null) _queensGiveUpBtn.SetActive(true);
			if (_queensNextAfterGiveUpBtn != null) _queensNextAfterGiveUpBtn.SetActive(false);
			if (_queensHintDismissOverlay != null) _queensHintDismissOverlay.SetActive(false);
			if (_queensHintBoxObj != null) _queensHintBoxObj.SetActive(false);
			if (_queensSubtitleText != null && gameController != null)
			{
				bool tr = ThemeManager.IsTurkish;
				string prefix = gameController.IsDailyMode ? (tr ? "Günlük Queens" : "Daily Queens") : "Queens";
				int sz = gameController.CurrentBoardSize;
				QueensDifficulty qd = gameController.CurrentDifficulty;
				string diffStr = qd == QueensDifficulty.Easy ? (tr ? "Kolay" : "Easy") : (qd == QueensDifficulty.Hard ? (tr ? "Zor" : "Hard") : (tr ? "Orta" : "Medium"));
				_queensSubtitleText.text = $"{prefix} • {sz}x{sz} {diffStr}";
				_queensSubtitleText.color = ThemeManager.CurrentTheme.AccentText;
			}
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
						curTr,
						gameController.UsedCheckInCurrentLevel);
					GUIUtility.systemCopyBuffer = shareText;
					if (_queensVictoryShareBtnText != null)
						_queensVictoryShareBtnText.text = curTr ? "Kopyalandı!" : "Copied!";
				});
				_queensVictoryShareBtnText = _queensVictoryShareBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			}
			_queensVictoryShareBtn.SetActive(isDaily);
			if (_queensVictoryShareBtnText != null)
				_queensVictoryShareBtnText.text = tr ? "Paylaş" : "Share";

			SpawnQueensConfettiBurst(victoryPanel.transform);
		}

		private void SpawnQueensConfettiBurst(Transform parent)
		{
			if (parent == null) return;
			Color[] palette =
			{
				new Color(0.95f, 0.80f, 0.35f, 1f),
				new Color(0.30f, 0.78f, 0.52f, 1f),
				new Color(0.92f, 0.42f, 0.44f, 1f),
				new Color(0.45f, 0.72f, 0.96f, 1f),
				new Color(0.96f, 0.62f, 0.28f, 1f)
			};
			Sprite sp = RoundedSpriteProvider.Get(8);

			for (int i = 0; i < 36; i++)
			{
				GameObject piece = new GameObject("QueensConfetti", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
				piece.transform.SetParent(parent, false);
				RectTransform rt = piece.GetComponent<RectTransform>();
				rt.anchorMin = new Vector2(0.5f, 0.58f);
				rt.anchorMax = new Vector2(0.5f, 0.58f);
				rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-180f, 180f), UnityEngine.Random.Range(-20f, 20f));
				rt.sizeDelta = new Vector2(UnityEngine.Random.Range(14f, 24f), UnityEngine.Random.Range(10f, 18f));
				rt.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

				Image img = piece.GetComponent<Image>();
				if (sp != null)
				{
					img.sprite = sp;
					img.type = Image.Type.Sliced;
				}
				img.color = palette[i % palette.Length];
				img.raycastTarget = false;

				float dx = UnityEngine.Random.Range(-440f, 440f);
				float peakY = UnityEngine.Random.Range(180f, 460f);
				float endY = UnityEngine.Random.Range(-420f, -140f);
				float duration = UnityEngine.Random.Range(1.05f, 1.7f);
				float spin = UnityEngine.Random.Range(-540f, 540f);

				Sequence seq = DOTween.Sequence();
				seq.Join(rt.DOAnchorPosX(rt.anchoredPosition.x + dx, duration).SetEase(Ease.OutQuad));
				seq.Join(
					DOTween.Sequence()
						.Append(rt.DOAnchorPosY(rt.anchoredPosition.y + peakY, duration * 0.42f).SetEase(Ease.OutCubic))
						.Append(rt.DOAnchorPosY(rt.anchoredPosition.y + endY, duration * 0.58f).SetEase(Ease.InQuad))
				);
				seq.Join(rt.DORotate(new Vector3(0f, 0f, spin), duration, RotateMode.FastBeyond360));
				seq.Join(img.DOFade(0f, duration * 0.35f).SetDelay(duration * 0.65f));
				seq.OnComplete(() =>
				{
					if (piece != null) Destroy(piece);
				});
			}
		}

		private void HideAllPanels()
		{
			_wordleController?.CloseWordle();
			_middleWordController?.CloseMiddleWord();
			_wordLadderController?.CloseWordLadder();
			_patchesController?.ClosePatches();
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

			foreach (Graphic g in popupGroup.GetComponentsInChildren<Graphic>(true))
				g.raycastTarget = false;

			ThemePalette theme = ThemeManager.CurrentTheme;
			Image popupBg = popupGroup.GetComponent<Image>();
			if (popupBg == null) popupBg = popupGroup.GetComponentInChildren<Image>(true);
			if (popupBg != null)
			{
				RoundedSpriteProvider.Apply(popupBg, theme.BarBg, 18);
				Outline ol = popupBg.GetComponent<Outline>();
				if (ol == null) ol = popupBg.gameObject.AddComponent<Outline>();
				ol.effectColor = theme.ButtonBorder;
				ol.effectDistance = new Vector2(2.5f, 2.5f);
			}

			TextMeshProUGUI toastTmp = popupGroup.GetComponentInChildren<TextMeshProUGUI>(true);
			if (toastTmp != null)
			{
				toastTmp.color = theme.ButtonText;
				toastTmp.text = ThemeManager.IsTurkish ? "Harika, hiç hata yok!" : "You made 0 mistakes!";
			}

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
