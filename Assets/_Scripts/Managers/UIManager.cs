using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using Queens.Controller;
using Queens.Data;
using Queens.Generation;
using Queens.Managers;
using Queens.MiddleWord.Controller;
using Queens.Online;
using Queens.Patches.Controller;
using Queens.Patches.Model;
using Queens.Flow;
using Queens.Sudoku;
using Queens.WordLadder.Controller;
using Queens.WordWheel;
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
		private WordWheelController _wordWheelController;
		private SudokuController _sudokuController;
		private FlowController _flowController;

		private GameObject _menuBackdrop;
		private GameObject _homeMenuPanel;
		private GameObject _dailyMenuPanel;
		private GameObject _socialPanel;
		private bool _socialOpenedFromDaily;
		private GameObject _statsPanel;
		private GameObject _settingsPanel;
		private RectTransform _dailyContentRoot;
		private TextMeshProUGUI _dailyDateText;
		private GameObject _dailyResultModal;
		private TextMeshProUGUI _dailyResultTitle;
		private TextMeshProUGUI _dailyResultBody;
		private GameObject _friendsModal;
		private TMP_InputField _nicknameInput;
		private TextMeshProUGUI _myFriendCodeText;
		private TMP_InputField _addFriendCodeInput;
		private TextMeshProUGUI _friendsStatusText;
		private TextMeshProUGUI _friendsListText;
		private TextMeshProUGUI _accountStatusText;
		private TextMeshProUGUI _accountActionBtnText;
		private TextMeshProUGUI _myNicknameText;
		private GameObject _nicknameModal;
		private TextMeshProUGUI _nicknameModalStatusText;
		private GameObject _accountModal;
		private TextMeshProUGUI _accTitleText;
		private TMP_InputField _accountEmailInput;
		private TMP_InputField _accountPasswordInput;
		private TMP_InputField _regEmailInput;
		private TMP_InputField _regPasswordInput;
		private TMP_InputField _regPasswordConfirmInput;
		private TextMeshProUGUI _accountModalStatusText;
		private GameObject _accMainGroup;
		private GameObject _accRegisterGroup;
		private GameObject _accOtpGroup;
		private GameObject _accForgotGroup;
		private TMP_InputField _accOtpInput;
		private TMP_InputField _accForgotEmailInput;
		private TMP_InputField _accForgotCodeInput;
		private TMP_InputField _accForgotNewPassInput;
		private bool _accPendingUpgrade;
		private string _accPendingEmail;
		private GameObject _deleteAccountBtnObj;
		private GameObject _deleteAccountConfirmModal;
		private GameObject _privacyModal;
		private GameObject _leaderboardModal;
		private GameObject _lbGamesView;
		private GameObject _lbDetailView;
		private RectTransform _lbGamesContainer;
		private ScrollRect _lbGamesScrollRect;
		private ScrollRect _lbDetailScrollRect;
		private RectTransform _lbDetailIconRoot;
		private TextMeshProUGUI _lbMyStatusBannerText;
		private readonly List<TextMeshProUGUI> _lbGamePreviewTexts = new List<TextMeshProUGUI>();
		private readonly List<List<DailyLeaderboardEntry>> _lbCachedEntries = new List<List<DailyLeaderboardEntry>>();
		private TextMeshProUGUI _lbModeTitleText;
		private TextMeshProUGUI _lbBodyText;
		private TextMeshProUGUI _lbDateText;
		private GameObject _lbPrevDayBtn;
		private GameObject _lbNextDayBtn;
		private GameObject _lbPlayNowBtn;
		private RectTransform _lbListContainer;
		private int _lbModeIndex;
		private int _lbDayOffset;
		private int _socialTabIndex; // 0 = Arkadaşlar, 1 = Gelen, 2 = Giden
		private GameObject _tabFriendsObj;
		private GameObject _tabIncomingObj;
		private GameObject _tabOutgoingObj;
		private TextMeshProUGUI _tabFriendsText;
		private TextMeshProUGUI _tabIncomingText;
		private TextMeshProUGUI _tabOutgoingText;
		private RectTransform _socialPanelRect;
		private RectTransform _accountCardRect;
		private ScrollRect _socialScrollRect;
		private RectTransform _socialListContainer;
		private TextMeshProUGUI _dailyResultShareBtnText;
		private TextMeshProUGUI _dailyStreakBadgeText;
		private GameObject _achievementsModal;
		private RectTransform _achievementsListContainer;
		private TextMeshProUGUI _achievementsSubtitleText;
		private GameObject _friendProfileModal;
		private Image _friendProfileBgImg;
		private TextMeshProUGUI _friendProfileTitleText;
		private TextMeshProUGUI _friendProfileStatusText;
		private TextMeshProUGUI _friendProfileStreakValText;
		private TextMeshProUGUI _friendProfileWinsValText;
		private Transform _friendProfileBadgesRow;
		private TextMeshProUGUI _friendProfileFriendsHeaderText;
		private RectTransform _friendProfileFriendsContainer;
		private GameObject _friendProfileStatsBtnObj;
		private GameObject _friendProfileChangeBgBtnObj;
		private GameObject _friendProfileEditBadgesBtnObj;
		private bool _isViewingOwnProfile;
		private string _currentProfileStatsTitle;
		private int _currentProfileDailyStreak;
		private int _currentProfileTotalWins;
		private bool _currentProfileHasDetailedStats;
		private string _currentProfileBgId;
		private string _currentProfileFrameId;
		private SupabaseOnlineService.ProfileStatsSummary _currentProfileStatsSummary;
		private GameObject _profileStatsModal;
		private Image _profileStatsBgImg;
		private Outline _profileStatsFrameOutline;
		private TextMeshProUGUI _profileStatsTitleText;
		private Transform _profileStatsGridContainer;
		private GameObject _bugReportModal;
		private TMP_InputField _bugReportInput;
		private TextMeshProUGUI _bugReportStatusText;
		private TextMeshProUGUI _bugReportBtnText;
		private GameObject _removeFriendConfirmModal;
		private TextMeshProUGUI _removeFriendConfirmText;
		private string _pendingRemoveFriendId;
		private Outline _friendProfileFrameOutline;
		private GameObject _friendProfileCosmeticsBtnObj;
		private GameObject _cosmeticsModal;
		private RectTransform _cosmeticsListContainer;
		private GameObject _profileBgPickerModal;
		private Transform _profileBgPickerGrid;
		private TextMeshProUGUI _profileBgPickerTitleText;
		private bool _bgPickerForProfile = true;
		private GameObject _achievementToastObj;
		private RectTransform _achievementToastRect;
		private Image _achievementToastIcon;
		private Outline _achievementToastOutline;
		private TextMeshProUGUI _achievementToastTitle;
		private TextMeshProUGUI _achievementToastSub;
		private readonly System.Collections.Generic.Queue<string> _achievementToastQueue = new System.Collections.Generic.Queue<string>();
		private bool _achievementToastRunning;
		private GameObject _virtualKeyboardObj;
		private TMP_InputField _activeVirtualInput;
		private bool _vkShift = false;
		private bool _vkSymbols = false;
		private readonly System.Collections.Generic.List<TextMeshProUGUI> _vkKeyLabels = new System.Collections.Generic.List<TextMeshProUGUI>();
		private TextMeshProUGUI _homePlaySubText;
		private TextMeshProUGUI _homeDailySubText;
		private TextMeshProUGUI _notificationsBtnText;
		private TextMeshProUGUI _zenModeBtnText;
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
		private TextMeshProUGUI _soundBtnText;
		private TextMeshProUGUI _soundVolumeBtnText;
		private Slider _soundVolumeSlider;
		private GameObject _soundVolumeRowObj;
		private Image _soundVolumeTrackImg;
		private Image _soundVolumeFillImg;
		private Image _soundVolumeHandleImg;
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

			if (_flowController != null)
			{
				// Flow events handled via UIManager reference
			}
			StatsSaveService.OnProfileSyncNeeded += SyncOnlineProfileIfConfigured;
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

			if (_wordWheelController != null)
			{
				_wordWheelController.OnMenuRequested -= ShowGameSelectMenu;
				_wordWheelController.OnBackToDailyMenuRequested -= ShowDailyMenu;
				_wordWheelController.OnSettingsRequested -= ShowSettingsOverlayFromGame;
			}
			StatsSaveService.OnProfileSyncNeeded -= SyncOnlineProfileIfConfigured;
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
			Queens.Managers.DailyNotificationService.RefreshSchedule();
			StatsSaveService.OnAchievementsUnlocked += EnqueueAchievementToasts;
		}

		private void OnApplicationPause(bool pauseStatus)
		{
			if (pauseStatus)
				Queens.Managers.DailyNotificationService.RefreshSchedule();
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

			// 1b. MiddleWordPanel oluştur
			GameObject middleObj = new GameObject("MiddleWordPanel", typeof(RectTransform), typeof(MiddleWordController));
			middleObj.transform.SetParent(canvasRoot, false);
			StretchFull(middleObj.GetComponent<RectTransform>());
			middleObj.SetActive(false);

			_middleWordController = middleObj.GetComponent<MiddleWordController>();

			// 1c. WordLadderPanel oluştur
			GameObject ladderObj = new GameObject("WordLadderPanel", typeof(RectTransform), typeof(WordLadderController));
			ladderObj.transform.SetParent(canvasRoot, false);
			StretchFull(ladderObj.GetComponent<RectTransform>());
			ladderObj.SetActive(false);

			_wordLadderController = ladderObj.GetComponent<WordLadderController>();

			// 1d. PatchesPanel oluştur
			GameObject patchesObj = new GameObject("PatchesPanel", typeof(RectTransform), typeof(PatchesController));
			patchesObj.transform.SetParent(canvasRoot, false);
			StretchFull(patchesObj.GetComponent<RectTransform>());
			patchesObj.SetActive(false);

			_patchesController = patchesObj.GetComponent<PatchesController>();

			// 1e. WordWheelPanel oluştur
			GameObject wheelObj = new GameObject("WordWheelPanel", typeof(RectTransform), typeof(WordWheelController));
			wheelObj.transform.SetParent(canvasRoot, false);
			StretchFull(wheelObj.GetComponent<RectTransform>());
			wheelObj.SetActive(false);

			_wordWheelController = wheelObj.GetComponent<WordWheelController>();

			// 1f. SudokuPanel oluştur
			GameObject sudokuObj = new GameObject("SudokuPanel", typeof(RectTransform), typeof(SudokuController));
			sudokuObj.transform.SetParent(canvasRoot, false);
			StretchFull(sudokuObj.GetComponent<RectTransform>());
			sudokuObj.SetActive(false);

			_sudokuController = sudokuObj.GetComponent<SudokuController>();
			_sudokuController.Initialize(this, _sharedFont);

			// 1g. FlowPanel oluştur
			GameObject flowObj = new GameObject("FlowPanel", typeof(RectTransform), typeof(FlowController));
			flowObj.transform.SetParent(canvasRoot, false);
			StretchFull(flowObj.GetComponent<RectTransform>());
			flowObj.SetActive(false);

			_flowController = flowObj.GetComponent<FlowController>();
			_flowController.Initialize(this, _sharedFont);

			EnsureSafeArea(mainMenuPanel);
			EnsureSafeArea(inGamePanel);
			EnsureSafeArea(victoryPanel);
			EnsureSafeArea(wheelObj);
			EnsureSafeArea(sudokuObj);
			EnsureSafeArea(flowObj);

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

			GridLayoutGroup gameGrid = mainMenuPanel.GetComponent<GridLayoutGroup>();
			if (gameGrid != null)
			{
				gameGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				gameGrid.constraintCount = 2;
				gameGrid.cellSize = new Vector2(270f, 270f);
				gameGrid.spacing = new Vector2(34f, 34f);
				gameGrid.childAlignment = TextAnchor.MiddleCenter;
				gameGrid.padding = new RectOffset(20, 20, 120, 40);
			}

			CreateSquareModeButton(mainMenuPanel.transform, "QueensGameCard", "QUEENS", Vector2.zero, OpenQueensSelectModal);
			CreateSquareModeButton(mainMenuPanel.transform, "PatchesGameCard", "PATCHES", Vector2.zero, OpenPatchesSizeModal);
			CreateSquareModeButton(mainMenuPanel.transform, "WordleGameCard", "WORDLE", Vector2.zero, OpenWordleLangModal);
			CreateSquareModeButton(mainMenuPanel.transform, "MiddleGameCard", "MIDDLE WORD", Vector2.zero, OpenMiddleWordModal);
			CreateSquareModeButton(mainMenuPanel.transform, "LadderGameCard", "KELİME MERDİVENİ", Vector2.zero, OpenWordLadderModal);
			CreateSquareModeButton(mainMenuPanel.transform, "WheelGameCard", ThemeManager.IsTurkish ? "KELİME ÇARKI" : "WORD WHEEL", Vector2.zero, OpenWordWheelModal);
			CreateSquareModeButton(mainMenuPanel.transform, "SudokuGameCard", "SUDOKU", Vector2.zero, OpenSudokuDiffModal);
			CreateSquareModeButton(mainMenuPanel.transform, "FlowGameCard", "FLOW", Vector2.zero, OpenFlowDiffModal);

			GameObject selectTitleObj = new GameObject("GameSelectTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
			selectTitleObj.GetComponent<LayoutElement>().ignoreLayout = true;
			selectTitleObj.transform.SetParent(mainMenuPanel.transform, false);
			RectTransform stRt = selectTitleObj.GetComponent<RectTransform>();
			stRt.anchorMin = new Vector2(0.5f, 1f);
			stRt.anchorMax = new Vector2(0.5f, 1f);
			stRt.pivot = new Vector2(0.5f, 0.5f);
			stRt.anchoredPosition = new Vector2(40f, -85f);
			stRt.sizeDelta = new Vector2(560f, 70f);
			TextMeshProUGUI stTmp = selectTitleObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) stTmp.font = _sharedFont;
			stTmp.text = ThemeManager.IsTurkish ? "OYUN SEÇ" : "CHOOSE GAME";
			stTmp.fontSize = 40f;
			stTmp.fontStyle = FontStyles.Bold;
			stTmp.alignment = TextAlignmentOptions.Center;
			stTmp.color = ThemeManager.CurrentTheme.AccentText;
			stTmp.raycastTarget = false;

			GameObject backBtn = CreateHubButton(mainMenuPanel.transform, "GameSelectBackBtn", "Geri", new Vector2(0f, 1f), new Vector2(120f, -85f), new Vector2(160f, 84f), ShowMainMenu);
			backBtn.AddComponent<LayoutElement>().ignoreLayout = true;

			BuildModeSelectModal(mainMenuPanel.transform);

			// 3. Ana Menü (Oyna / Günlük / İstatistikler / Ayarlar)
			BuildHomeMenuPanel(canvasRoot);
			BuildDailyMenuPanel(canvasRoot);
			BuildSocialPanel(canvasRoot);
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

					_queensGiveUpBtn = CreateHubButton(topBarTr, "QueensGiveUpBtn", "Pes Et", new Vector2(0f, 0.5f), new Vector2(194f, 0f), new Vector2(116f, 96f), () =>
					{
						gameController?.GiveUpLevel();
						if (_queensGiveUpBtn != null) _queensGiveUpBtn.SetActive(false);
						if (_queensNextAfterGiveUpBtn != null && (gameController == null || !gameController.IsDailyMode))
							_queensNextAfterGiveUpBtn.SetActive(true);
					});
					TextMeshProUGUI qGiveUpTmp = _queensGiveUpBtn.GetComponentInChildren<TextMeshProUGUI>(true);
					if (qGiveUpTmp != null)
					{
						RectTransform qgr = qGiveUpTmp.GetComponent<RectTransform>();
						qgr.offsetMin = new Vector2(10f, 6f);
						qgr.offsetMax = new Vector2(-10f, -6f);
						qGiveUpTmp.enableAutoSizing = true;
						qGiveUpTmp.fontSizeMin = 16f;
						qGiveUpTmp.fontSizeMax = 24f;
					}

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

			CreateLabel(_homeMenuPanel.transform, "HubTitle", "PUZZLE HUB", 60f, new Vector2(0.5f, 0.78f), new Vector2(700f, 120f), new Color(0.95f, 0.80f, 0.48f, 1f));

			CreateHubButton(_homeMenuPanel.transform, "PlayBtn", "OYNA", new Vector2(0.5f, 0.655f), Vector2.zero, new Vector2(600f, 152f), ShowGameSelectMenu);
			CreateHubButton(_homeMenuPanel.transform, "DailyBtn", "GÜNLÜK BULMACALAR", new Vector2(0.5f, 0.495f), Vector2.zero, new Vector2(600f, 152f), ShowDailyMenu);
			CreateHubButton(_homeMenuPanel.transform, "SocialBtn", ThemeManager.IsTurkish ? "SOSYAL" : "SOCIAL", new Vector2(0.5f, 0.352f), Vector2.zero, new Vector2(480f, 84f), () => ShowSocialPanel(fromDaily: false));
			CreateHubButton(_homeMenuPanel.transform, "StatsBtn", "İSTATİSTİKLER", new Vector2(0.5f, 0.242f), Vector2.zero, new Vector2(480f, 84f), ShowStatsPanel);
			CreateHubButton(_homeMenuPanel.transform, "SettingsBtn", "AYARLAR", new Vector2(0.5f, 0.132f), Vector2.zero, new Vector2(480f, 84f), ShowSettingsPanel);

			Transform playTr = _homeMenuPanel.transform.Find("PlayBtn");
			if (playTr != null)
			{
				GameObject bar = new GameObject("PlayAccent", typeof(RectTransform), typeof(Image));
				bar.transform.SetParent(playTr, false);
				RectTransform brt = bar.GetComponent<RectTransform>();
				brt.anchorMin = new Vector2(0f, 0.12f); brt.anchorMax = new Vector2(0.025f, 0.88f);
				brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
				bar.GetComponent<Image>().color = new Color(0.32f, 0.88f, 0.56f, 1f);
				bar.GetComponent<Image>().raycastTarget = false;

				BuildGameCardIcon(playTr, "PatchesGameCard", new Vector2(0.05f, 0.18f), new Vector2(0.19f, 0.82f));
				TextMeshProUGUI pTmp = playTr.GetComponentInChildren<TextMeshProUGUI>(true);
				if (pTmp != null)
				{
					RectTransform pt = pTmp.GetComponentInChildren<RectTransform>();
					pt.anchorMin = new Vector2(0.22f, 0.44f); pt.anchorMax = new Vector2(0.95f, 0.90f);
					pt.offsetMin = Vector2.zero; pt.offsetMax = Vector2.zero;
					pTmp.alignment = TextAlignmentOptions.MidlineLeft;
					pTmp.fontSize = 38f;
				}
				_homePlaySubText = CreateTextLabel(playTr, "Sub", ThemeManager.IsTurkish ? "8 Farklı Bulmaca Modu" : "8 Puzzle Modes", 21f,
					Vector2.zero, Vector2.zero, new Color(0.45f, 0.90f, 0.64f, 1f));
				RectTransform st = _homePlaySubText.GetComponent<RectTransform>();
				st.anchorMin = new Vector2(0.22f, 0.10f); st.anchorMax = new Vector2(0.95f, 0.44f);
				st.offsetMin = Vector2.zero; st.offsetMax = Vector2.zero;
				_homePlaySubText.alignment = TextAlignmentOptions.MidlineLeft;
			}
			Transform dailyTr = _homeMenuPanel.transform.Find("DailyBtn");
			if (dailyTr != null)
			{
				GameObject bar = new GameObject("DailyAccent", typeof(RectTransform), typeof(Image));
				bar.transform.SetParent(dailyTr, false);
				RectTransform brt = bar.GetComponent<RectTransform>();
				brt.anchorMin = new Vector2(0f, 0.12f); brt.anchorMax = new Vector2(0.025f, 0.88f);
				brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
				bar.GetComponent<Image>().color = new Color(0.98f, 0.74f, 0.28f, 1f);
				bar.GetComponent<Image>().raycastTarget = false;

				BuildGameCardIcon(dailyTr, "QueensGameCard", new Vector2(0.05f, 0.18f), new Vector2(0.19f, 0.82f));
				TextMeshProUGUI dTmp = dailyTr.GetComponentInChildren<TextMeshProUGUI>(true);
				if (dTmp != null)
				{
					RectTransform dt = dTmp.GetComponent<RectTransform>();
					dt.anchorMin = new Vector2(0.22f, 0.44f); dt.anchorMax = new Vector2(0.95f, 0.90f);
					dt.offsetMin = Vector2.zero; dt.offsetMax = Vector2.zero;
					dTmp.alignment = TextAlignmentOptions.MidlineLeft;
					dTmp.fontSize = 34f;
				}
				_homeDailySubText = CreateTextLabel(dailyTr, "Sub", "", 21f, Vector2.zero, Vector2.zero, new Color(0.98f, 0.78f, 0.34f, 1f));
				RectTransform dst = _homeDailySubText.GetComponent<RectTransform>();
				dst.anchorMin = new Vector2(0.22f, 0.10f); dst.anchorMax = new Vector2(0.95f, 0.44f);
				dst.offsetMin = Vector2.zero; dst.offsetMax = Vector2.zero;
				_homeDailySubText.alignment = TextAlignmentOptions.MidlineLeft;
			}

			GameObject homeBugBtn = CreateHubButton(_homeMenuPanel.transform, "HomeBugBtn", ThemeManager.IsTurkish ? "! Hata Bildir" : "! Report Bug",
				new Vector2(1f, 1f), new Vector2(-120f, -72f), new Vector2(190f, 68f), OpenBugReportModal);
			homeBugBtn.GetComponent<Image>().color = new Color(0.56f, 0.34f, 0.14f, 1f);
			TextMeshProUGUI hbTxt = homeBugBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			if (hbTxt != null) { hbTxt.enableAutoSizing = true; hbTxt.fontSizeMin = 15f; hbTxt.fontSizeMax = 22f; }
		}

		private void BuildDailyMenuPanel(Transform canvasRoot)
		{
			_dailyMenuPanel = CreateOverlayPanel("DailyMenuPanel", canvasRoot, Color.clear);

			CreateLabel(_dailyMenuPanel.transform, "DailyTitle", "GÜNLÜK BULMACALAR", 42f, new Vector2(0.5f, 0.932f), new Vector2(640f, 66f), new Color(0.95f, 0.80f, 0.48f, 1f));
			_dailyStreakBadgeText = CreateTextLabel(_dailyMenuPanel.transform, "DailyStreakBadge", "", 22f,
				new Vector2(0.5f, 0.882f), new Vector2(680f, 36f), ThemeManager.CurrentTheme.AccentText);
			_dailyStreakBadgeText.fontStyle = FontStyles.Bold;
			CreateHubButton(_dailyMenuPanel.transform, "DailyBackBtn", "Geri", new Vector2(0f, 1f), new Vector2(110f, -72f), new Vector2(140f, 76f), ShowMainMenu);
			CreateHubButton(_dailyMenuPanel.transform, "DailyRankBtn", ThemeManager.IsTurkish ? "Sıralama" : "Ranking", new Vector2(1f, 1f), new Vector2(-130f, -72f), new Vector2(190f, 76f), OpenLeaderboardModal);

			GameObject dateObj = new GameObject("DailyDateLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			dateObj.transform.SetParent(_dailyMenuPanel.transform, false);
			RectTransform dRect = dateObj.GetComponent<RectTransform>();
			dRect.anchorMin = new Vector2(0.5f, 0.844f);
			dRect.anchorMax = new Vector2(0.5f, 0.844f);
			dRect.sizeDelta = new Vector2(600f, 36f);
			_dailyDateText = dateObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _dailyDateText.font = _sharedFont;
			_dailyDateText.fontSize = 24f;
			_dailyDateText.alignment = TextAlignmentOptions.Center;
			_dailyDateText.color = new Color(0.90f, 0.88f, 0.84f, 0.92f);

			GameObject scrollObj = new GameObject("DailyScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
			scrollObj.transform.SetParent(_dailyMenuPanel.transform, false);
			RectTransform sRect = scrollObj.GetComponent<RectTransform>();
			sRect.anchorMin = new Vector2(0.06f, 0.04f);
			sRect.anchorMax = new Vector2(0.94f, 0.812f);
			sRect.offsetMin = Vector2.zero;
			sRect.offsetMax = Vector2.zero;
			scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

			GameObject contentObj = new GameObject("DailyList", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			contentObj.transform.SetParent(scrollObj.transform, false);
			_dailyContentRoot = contentObj.GetComponent<RectTransform>();
			_dailyContentRoot.anchorMin = new Vector2(0f, 1f);
			_dailyContentRoot.anchorMax = new Vector2(1f, 1f);
			_dailyContentRoot.pivot = new Vector2(0.5f, 1f);
			_dailyContentRoot.anchoredPosition = Vector2.zero;
			_dailyContentRoot.sizeDelta = new Vector2(0f, 0f);

			VerticalLayoutGroup vLayout = contentObj.GetComponent<VerticalLayoutGroup>();
			vLayout.spacing = 14f;
			vLayout.padding = new RectOffset(4, 4, 6, 18);
			vLayout.childAlignment = TextAnchor.UpperCenter;
			vLayout.childControlWidth = true;
			vLayout.childControlHeight = true;
			vLayout.childForceExpandWidth = true;
			vLayout.childForceExpandHeight = false;

			ContentSizeFitter csf = contentObj.GetComponent<ContentSizeFitter>();
			csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			ScrollRect dsr = scrollObj.GetComponent<ScrollRect>();
			dsr.viewport = sRect;
			dsr.content = _dailyContentRoot;
			dsr.horizontal = false;
			dsr.vertical = true;
			dsr.movementType = ScrollRect.MovementType.Elastic;
			dsr.scrollSensitivity = 35f;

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
			BuildLeaderboardModal(_dailyMenuPanel.transform);

			_dailyMenuPanel.SetActive(false);
		}

		private void BuildSocialPanel(Transform canvasRoot)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_socialPanel = CreateOverlayPanel("SocialPanel", canvasRoot, Color.clear);
			_socialPanelRect = _socialPanel.GetComponent<RectTransform>();

			CreateLabel(_socialPanel.transform, "SocialTitle", tr ? "SOSYAL & HESAP" : "SOCIAL & ACCOUNT", 40f,
				new Vector2(0.5f, 0.92f), new Vector2(560f, 70f), theme.AccentText);
			CreateHubButton(_socialPanel.transform, "SocialBackBtn", tr ? "Geri" : "Back",
				new Vector2(0f, 1f), new Vector2(110f, -72f), new Vector2(140f, 76f), () =>
				{
					ClearSocialTransientInputs();
					if (_socialOpenedFromDaily) ShowDailyMenu();
					else ShowMainMenu();
				});
			GameObject achBtn = CreateHubButton(_socialPanel.transform, "AchievementsBtn", tr ? "Başarımlar" : "Badges",
				new Vector2(1f, 1f), new Vector2(-100f, -72f), new Vector2(150f, 76f), OpenAchievementsModal);
			TextMeshProUGUI achTmp = achBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			if (achTmp != null) { achTmp.enableAutoSizing = true; achTmp.fontSizeMin = 14f; achTmp.fontSizeMax = 24f; }

			GameObject myProfBtn = CreateHubButton(_socialPanel.transform, "MyProfileBtn", tr ? "Profilim" : "My Profile",
				new Vector2(1f, 1f), new Vector2(-262f, -72f), new Vector2(150f, 76f), OpenMyProfileModal);
			TextMeshProUGUI myProfTmp = myProfBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			if (myProfTmp != null) { myProfTmp.enableAutoSizing = true; myProfTmp.fontSizeMin = 14f; myProfTmp.fontSizeMax = 24f; }

			// Üst Kart: Hesap & Profil
			GameObject profCard = new GameObject("ProfileCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			profCard.transform.SetParent(_socialPanel.transform, false);
			RectTransform prt = profCard.GetComponent<RectTransform>();
			prt.anchorMin = new Vector2(0.05f, 0.63f);
			prt.anchorMax = new Vector2(0.95f, 0.87f);
			prt.offsetMin = Vector2.zero;
			prt.offsetMax = Vector2.zero;
			Color cardCol = theme.BarBg;
			cardCol.a = 0.94f;
			RoundedSpriteProvider.Apply(profCard.GetComponent<Image>(), cardCol, 22);
			Outline pol = profCard.GetComponent<Outline>();
			pol.effectColor = theme.ButtonBorder;
			pol.effectDistance = new Vector2(2.5f, 2.5f);

			_accountStatusText = CreateTextLabel(profCard.transform, "AccountStatusLabel", "", 33f,
				new Vector2(0.35f, 0.79f), new Vector2(500f, 56f), theme.ButtonText);
			_accountStatusText.alignment = TextAlignmentOptions.MidlineLeft;
			_accountStatusText.enableAutoSizing = true;
			_accountStatusText.fontSizeMin = 21f;
			_accountStatusText.fontSizeMax = 35f;

			GameObject accBtn = CreateHubButton(profCard.transform, "AccountActionBtn", "",
				new Vector2(0.82f, 0.79f), Vector2.zero, new Vector2(226f, 58f), OnAccountActionBtnClicked);
			_accountActionBtnText = accBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			if (_accountActionBtnText != null)
			{
				_accountActionBtnText.enableAutoSizing = true;
				_accountActionBtnText.fontSizeMin = 16f;
				_accountActionBtnText.fontSizeMax = 24f;
			}

			_myFriendCodeText = CreateTextLabel(profCard.transform, "MyCodeLabel", "", 33f,
				new Vector2(0.35f, 0.50f), new Vector2(500f, 56f), theme.AccentText);
			_myFriendCodeText.alignment = TextAlignmentOptions.MidlineLeft;
			_myFriendCodeText.fontStyle = FontStyles.Bold;
			_myFriendCodeText.enableAutoSizing = true;
			_myFriendCodeText.fontSizeMin = 21f;
			_myFriendCodeText.fontSizeMax = 35f;

			CreateHubButton(profCard.transform, "CopyCodeBtn", tr ? "Kodu Kopyala" : "Copy Code",
				new Vector2(0.82f, 0.50f), Vector2.zero, new Vector2(226f, 58f), () =>
				{
					GUIUtility.systemCopyBuffer = OnlineProfileService.Data.friendCode;
					if (_friendsStatusText != null)
						_friendsStatusText.text = ThemeManager.IsTurkish ? "Arkadaş kodun kopyalandı!" : "Friend code copied!";
				});

			_myNicknameText = CreateTextLabel(profCard.transform, "MyNicknameLabel", "", 33f,
				new Vector2(0.35f, 0.21f), new Vector2(500f, 56f), theme.ButtonText);
			_myNicknameText.alignment = TextAlignmentOptions.MidlineLeft;
			_myNicknameText.fontStyle = FontStyles.Bold;
			_myNicknameText.enableAutoSizing = true;
			_myNicknameText.fontSizeMin = 21f;
			_myNicknameText.fontSizeMax = 35f;

			CreateHubButton(profCard.transform, "OpenRenameBtn", tr ? "İsim Değiştir" : "Rename",
				new Vector2(0.82f, 0.21f), Vector2.zero, new Vector2(226f, 58f), () =>
				{
					if (_nicknameInput != null) _nicknameInput.text = OnlineProfileService.Data.nickname;
					if (_nicknameModalStatusText != null) _nicknameModalStatusText.text = string.Empty;
					if (_nicknameModal != null) _nicknameModal.SetActive(true);
				});

			// Alt Kart: Arkadaş Ekle & Liste
			GameObject frCard = new GameObject("FriendsCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			frCard.transform.SetParent(_socialPanel.transform, false);
			RectTransform frt = frCard.GetComponent<RectTransform>();
			frt.anchorMin = new Vector2(0.05f, 0.09f);
			frt.anchorMax = new Vector2(0.95f, 0.61f);
			frt.offsetMin = Vector2.zero;
			frt.offsetMax = Vector2.zero;
			RoundedSpriteProvider.Apply(frCard.GetComponent<Image>(), cardCol, 22);
			Outline fol = frCard.GetComponent<Outline>();
			fol.effectColor = theme.ButtonBorder;
			fol.effectDistance = new Vector2(2.5f, 2.5f);

			_addFriendCodeInput = CreateModalInputField(frCard.transform, "AddFriendInput", tr ? "Arkadaş kodu (Örn: EREN#4821)" : "Friend code (e.g. EREN#4821)",
				new Vector2(0.31f, 0.89f), new Vector2(390f, 60f));
			CreateHubButton(frCard.transform, "AddFriendBtn", tr ? "İstek At" : "Send",
				new Vector2(0.69f, 0.89f), Vector2.zero, new Vector2(166f, 60f), async () =>
				{
					if (_friendsStatusText != null)
						_friendsStatusText.text = ThemeManager.IsTurkish ? "Gönderiliyor..." : "Sending...";
					var (ok, msg) = await SupabaseOnlineService.SendFriendRequestByCodeAsync(_addFriendCodeInput.text, ThemeManager.IsTurkish);
					RefreshFriendsModalUI();
					if (_friendsStatusText != null)
						_friendsStatusText.text = msg;
					if (ok && _addFriendCodeInput != null)
						_addFriendCodeInput.text = string.Empty;
				});
			GameObject frKbBtn = CreateHubButton(frCard.transform, "FriendKbBtn", tr ? "Klavye" : "Keys",
				new Vector2(0.89f, 0.89f), Vector2.zero, new Vector2(118f, 60f), () => ToggleVirtualKeyboard(_addFriendCodeInput));
			TextMeshProUGUI frKbTxt = frKbBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			if (frKbTxt != null) { frKbTxt.enableAutoSizing = true; frKbTxt.fontSizeMin = 13f; frKbTxt.fontSizeMax = 19f; }

			// 3 Sekmeli Bar: Arkadaşlar | Gelen | Giden
			_tabFriendsObj = CreateHubButton(frCard.transform, "TabFriends", tr ? "Arkadaşlar" : "Friends",
				new Vector2(0.18f, 0.76f), Vector2.zero, new Vector2(250f, 56f), () => OnSocialTabClicked(0));
			_tabFriendsText = _tabFriendsObj.GetComponentInChildren<TextMeshProUGUI>(true);
			_tabIncomingObj = CreateHubButton(frCard.transform, "TabIncoming", tr ? "Gelen (0)" : "Incoming (0)",
				new Vector2(0.50f, 0.76f), Vector2.zero, new Vector2(250f, 56f), () => OnSocialTabClicked(1));
			_tabIncomingText = _tabIncomingObj.GetComponentInChildren<TextMeshProUGUI>(true);
			_tabOutgoingObj = CreateHubButton(frCard.transform, "TabOutgoing", tr ? "Giden (0)" : "Sent (0)",
				new Vector2(0.82f, 0.76f), Vector2.zero, new Vector2(250f, 56f), () => OnSocialTabClicked(2));
			_tabOutgoingText = _tabOutgoingObj.GetComponentInChildren<TextMeshProUGUI>(true);
			foreach (var tt in new[] { _tabFriendsText, _tabIncomingText, _tabOutgoingText })
			{
				if (tt != null) { tt.enableAutoSizing = true; tt.fontSizeMin = 17f; tt.fontSizeMax = 24f; }
			}

			_friendsStatusText = CreateTextLabel(frCard.transform, "FriendsStatus", "", 23f,
				new Vector2(0.5f, 0.655f), new Vector2(780f, 40f), theme.AccentText);

			GameObject scrollObj = new GameObject("SocialScrollView", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
			scrollObj.transform.SetParent(frCard.transform, false);
			RectTransform scRect = scrollObj.GetComponent<RectTransform>();
			scRect.anchorMin = new Vector2(0.04f, 0.04f);
			scRect.anchorMax = new Vector2(0.96f, 0.60f);
			scRect.offsetMin = Vector2.zero;
			scRect.offsetMax = Vector2.zero;
			scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

			_socialScrollRect = scrollObj.GetComponent<ScrollRect>();
			_socialScrollRect.horizontal = false;
			_socialScrollRect.vertical = true;
			_socialScrollRect.movementType = ScrollRect.MovementType.Clamped;
			_socialScrollRect.scrollSensitivity = 36f;

			GameObject listObj = new GameObject("SocialListContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			listObj.transform.SetParent(scrollObj.transform, false);
			_socialListContainer = listObj.GetComponent<RectTransform>();
			_socialListContainer.anchorMin = new Vector2(0f, 1f);
			_socialListContainer.anchorMax = new Vector2(1f, 1f);
			_socialListContainer.pivot = new Vector2(0.5f, 1f);
			_socialListContainer.anchoredPosition = Vector2.zero;
			_socialListContainer.sizeDelta = Vector2.zero;
			_socialScrollRect.content = _socialListContainer;
			_socialScrollRect.viewport = scRect;

			VerticalLayoutGroup slv = listObj.GetComponent<VerticalLayoutGroup>();
			slv.spacing = 10f;
			slv.padding = new RectOffset(4, 4, 4, 8);
			slv.childAlignment = TextAnchor.UpperCenter;
			slv.childControlWidth = true;
			slv.childControlHeight = false;
			slv.childForceExpandWidth = true;
			slv.childForceExpandHeight = false;
			listObj.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			BuildAccountModal(_socialPanel.transform);
			BuildNicknameModal(_socialPanel.transform);
			BuildAchievementsModal(_canvasRoot);
			BuildFriendProfileModal(_canvasRoot);
			BuildProfileStatsModal(_canvasRoot);
			BuildProfileBgPickerModal(_canvasRoot);
			BuildCosmeticsModal(_canvasRoot);
			BuildRemoveFriendConfirmModal(_canvasRoot);
			BuildDeleteAccountConfirmModal(_socialPanel.transform);
			BuildPrivacyModal(_socialPanel.transform);

			_deleteAccountBtnObj = CreateHubButton(_socialPanel.transform, "DeleteAccBtn", tr ? "Hesabı Sil" : "Delete Account",
				new Vector2(0.28f, 0.032f), Vector2.zero, new Vector2(260f, 52f), () => { if (_deleteAccountConfirmModal != null) _deleteAccountConfirmModal.SetActive(true); });
			_deleteAccountBtnObj.GetComponent<Image>().color = new Color(0.56f, 0.18f, 0.20f, 1f);

			CreateHubButton(_socialPanel.transform, "PrivacyBtn", tr ? "Gizlilik Politikası" : "Privacy Policy",
				new Vector2(0.72f, 0.032f), Vector2.zero, new Vector2(260f, 52f), () => { if (_privacyModal != null) _privacyModal.SetActive(true); });

			_socialPanel.SetActive(false);
		}

		private void BuildAchievementsModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_achievementsModal = new GameObject("AchievementsModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_achievementsModal.transform.SetParent(parent, false);
			StretchFull(_achievementsModal.GetComponent<RectTransform>());
			_achievementsModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
			_achievementsModal.GetComponent<Button>().onClick.AddListener(CloseAchievementsModal);

			GameObject safeHost = new GameObject("SafeHost", typeof(RectTransform), typeof(SafeAreaFitter));
			safeHost.transform.SetParent(_achievementsModal.transform, false);
			StretchFull(safeHost.GetComponent<RectTransform>());

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button));
			card.transform.SetParent(safeHost.transform, false);
			RectTransform cr = card.GetComponent<RectTransform>();
			cr.anchorMin = new Vector2(0.02f, 0.02f);
			cr.anchorMax = new Vector2(0.98f, 0.98f);
			cr.offsetMin = Vector2.zero;
			cr.offsetMax = Vector2.zero;
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 22);
			Outline co = card.GetComponent<Outline>();
			co.effectColor = theme.ButtonBorder;
			co.effectDistance = new Vector2(2.5f, 2.5f);
			card.GetComponent<Button>().transition = Selectable.Transition.None;

			TextMeshProUGUI titleTxt = CreateTextLabel(card.transform, "Title", tr ? "BAŞARIMLAR & VİTRİN" : "ACHIEVEMENTS & SHOWCASE", 32f,
				Vector2.zero, Vector2.zero, theme.ButtonText);
			RectTransform tRt = titleTxt.GetComponent<RectTransform>();
			tRt.anchorMin = new Vector2(0.04f, 0.915f);
			tRt.anchorMax = new Vector2(0.84f, 0.975f);
			tRt.offsetMin = Vector2.zero;
			tRt.offsetMax = Vector2.zero;
			titleTxt.fontStyle = FontStyles.Bold;
			titleTxt.alignment = TextAlignmentOptions.MidlineLeft;
			titleTxt.enableAutoSizing = true;
			titleTxt.fontSizeMin = 20f;
			titleTxt.fontSizeMax = 34f;

			GameObject closeBtn = CreateHubButton(card.transform, "CloseBtn", "X", Vector2.zero, Vector2.zero, Vector2.zero, CloseAchievementsModal);
			RectTransform cbRt = closeBtn.GetComponent<RectTransform>();
			cbRt.anchorMin = new Vector2(0.86f, 0.92f);
			cbRt.anchorMax = new Vector2(0.96f, 0.97f);
			cbRt.offsetMin = Vector2.zero;
			cbRt.offsetMax = Vector2.zero;

			_achievementsSubtitleText = CreateTextLabel(card.transform, "Sub", "", 22f, Vector2.zero, Vector2.zero, theme.AccentText);
			RectTransform subRt = _achievementsSubtitleText.GetComponent<RectTransform>();
			subRt.anchorMin = new Vector2(0.04f, 0.865f);
			subRt.anchorMax = new Vector2(0.96f, 0.91f);
			subRt.offsetMin = Vector2.zero;
			subRt.offsetMax = Vector2.zero;
			_achievementsSubtitleText.enableAutoSizing = true;
			_achievementsSubtitleText.fontSizeMin = 14f;
			_achievementsSubtitleText.fontSizeMax = 24f;

			GameObject scrollObj = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
			scrollObj.transform.SetParent(card.transform, false);
			RectTransform srRect = scrollObj.GetComponent<RectTransform>();
			srRect.anchorMin = new Vector2(0.04f, 0.04f);
			srRect.anchorMax = new Vector2(0.96f, 0.85f);
			srRect.offsetMin = Vector2.zero;
			srRect.offsetMax = Vector2.zero;
			scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

			GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
			viewport.transform.SetParent(scrollObj.transform, false);
			StretchFull(viewport.GetComponent<RectTransform>());
			viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
			viewport.GetComponent<Image>().raycastTarget = false;

			GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			content.transform.SetParent(viewport.transform, false);
			RectTransform cRect = content.GetComponent<RectTransform>();
			cRect.anchorMin = new Vector2(0f, 1f);
			cRect.anchorMax = new Vector2(1f, 1f);
			cRect.pivot = new Vector2(0.5f, 1f);
			cRect.offsetMin = Vector2.zero;
			cRect.offsetMax = Vector2.zero;
			VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
			vlg.spacing = 14f;
			vlg.padding = new RectOffset(8, 8, 8, 16);
			vlg.childControlWidth = true;
			vlg.childControlHeight = true;
			vlg.childForceExpandWidth = true;
			vlg.childForceExpandHeight = false;
			ContentSizeFitter csf = content.GetComponent<ContentSizeFitter>();
			csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
			sr.viewport = viewport.GetComponent<RectTransform>();
			sr.content = cRect;
			sr.horizontal = false;
			sr.vertical = true;
			sr.movementType = ScrollRect.MovementType.Elastic;
			sr.scrollSensitivity = 36f;

			_achievementsListContainer = cRect;
			_achievementsModal.SetActive(false);
		}

		private void OpenAchievementsModal()
		{
			if (_achievementsModal == null) return;
			StatsSaveService.EvaluateAchievements();
			RefreshAchievementsModalUI();
			_achievementsModal.transform.SetAsLastSibling();
			_achievementsModal.SetActive(true);
		}

		private void CloseAchievementsModal()
		{
			if (_achievementsModal != null)
				_achievementsModal.SetActive(false);
			if (_friendProfileModal != null && _friendProfileModal.activeSelf && _isViewingOwnProfile)
				OpenMyProfileModal();
		}

		private void RefreshAchievementsModalUI()
		{
			if (_achievementsListContainer == null) return;
			for (int i = _achievementsListContainer.childCount - 1; i >= 0; i--)
				Destroy(_achievementsListContainer.GetChild(i).gameObject);

			bool tr = ThemeManager.IsTurkish;
			ThemePalette theme = ThemeManager.CurrentTheme;
			var unlockedList = StatsSaveService.Data.unlockedAchievements ?? new System.Collections.Generic.List<string>();
			var showcaseList = StatsSaveService.Data.showcaseBadges ?? new System.Collections.Generic.List<string>();

			if (_achievementsSubtitleText != null)
			{
				_achievementsSubtitleText.text = tr
					? $"Kazanılan: {unlockedList.Count}/{StatsSaveService.AllAchievements.Length}   •   Vitrin: {showcaseList.Count}/3 (Profile sabitlemek için dokun)"
					: $"Unlocked: {unlockedList.Count}/{StatsSaveService.AllAchievements.Length}   •   Showcase: {showcaseList.Count}/3 (Tap to pin)";
			}

			foreach (var ach in StatsSaveService.AllAchievements)
			{
				bool unlocked = unlockedList.Contains(ach.id);
				bool pinned = showcaseList.Contains(ach.id);

				GameObject row = new GameObject($"Ach_{ach.id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(LayoutElement));
				row.transform.SetParent(_achievementsListContainer, false);
				LayoutElement le = row.GetComponent<LayoutElement>();
				le.minHeight = 152f;
				le.preferredHeight = 152f;

				Color rowCol = pinned
					? new Color(0.24f, 0.21f, 0.14f, 1f)
					: (unlocked ? theme.ButtonBg : new Color(0.11f, 0.12f, 0.17f, 0.72f));
				RoundedSpriteProvider.Apply(row.GetComponent<Image>(), rowCol, 16);
				Outline ol = row.GetComponent<Outline>();
				ol.effectColor = pinned
					? theme.AccentText
					: (unlocked ? theme.ButtonBorder : new Color(0.32f, 0.34f, 0.42f, 0.55f));
				ol.effectDistance = new Vector2(pinned ? 3f : 1.5f, pinned ? 3f : 1.5f);

				string title = tr ? ach.trTitle : ach.enTitle;
				string desc = tr ? ach.trDesc : ach.enDesc;
				Color txtCol = unlocked ? theme.ButtonText : new Color(0.65f, 0.67f, 0.74f, 0.62f);

				GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
				iconObj.transform.SetParent(row.transform, false);
				RectTransform irt = iconObj.GetComponent<RectTransform>();
				irt.anchorMin = new Vector2(0.085f, 0.5f);
				irt.anchorMax = new Vector2(0.085f, 0.5f);
				irt.sizeDelta = new Vector2(92f, 92f);
				Image iconImg = iconObj.GetComponent<Image>();
				iconImg.sprite = BadgeIconProvider.GetIcon(ach.id);
				iconImg.preserveAspect = true;
				iconImg.color = unlocked ? Color.white : new Color(0.42f, 0.44f, 0.50f, 0.42f);

				TextMeshProUGUI tTitle = CreateTextLabel(row.transform, "Title", title, 27f,
					new Vector2(0.45f, 0.69f), new Vector2(450f, 44f), txtCol);
				tTitle.fontStyle = FontStyles.Bold;
				tTitle.alignment = TextAlignmentOptions.MidlineLeft;
				tTitle.enableAutoSizing = true;
				tTitle.fontSizeMin = 19f;
				tTitle.fontSizeMax = 28f;

				TextMeshProUGUI tDesc = CreateTextLabel(row.transform, "Desc", desc, 21f,
					new Vector2(0.45f, 0.30f), new Vector2(450f, 58f),
					unlocked ? theme.AccentText : new Color(0.55f, 0.58f, 0.66f, 0.60f));
				tDesc.alignment = TextAlignmentOptions.MidlineLeft;
				tDesc.textWrappingMode = TextWrappingModes.Normal;
				tDesc.enableAutoSizing = true;
				tDesc.fontSizeMin = 15f;
				tDesc.fontSizeMax = 22f;

				if (unlocked)
				{
					string achId = ach.id;
					string btnLabel = pinned ? (tr ? "VİTRİNDE" : "PINNED") : (tr ? "VİTRİNE EKLE" : "PIN");
					GameObject pinBtn = CreateHubButton(row.transform, "PinBtn", btnLabel,
						new Vector2(0.84f, 0.5f), Vector2.zero, new Vector2(180f, 60f), () =>
						{
							StatsSaveService.ToggleShowcaseBadge(achId);
							RefreshAchievementsModalUI();
							if (OnlineConfig.IsConfigured)
								_ = SupabaseOnlineService.UpsertMyProfileAsync();
						});
					if (pinned)
						pinBtn.GetComponent<Image>().color = new Color(0.24f, 0.52f, 0.34f, 1f);
					TextMeshProUGUI pTxt = pinBtn.GetComponentInChildren<TextMeshProUGUI>(true);
					if (pTxt != null) { pTxt.enableAutoSizing = true; pTxt.fontSizeMin = 14f; pTxt.fontSizeMax = 20f; }
				}
				else
				{
					TextMeshProUGUI lockTxt = CreateTextLabel(row.transform, "Lock", tr ? "KİLİTLİ" : "LOCKED", 20f,
						new Vector2(0.84f, 0.5f), new Vector2(160f, 48f), new Color(0.65f, 0.65f, 0.70f, 0.8f));
					lockTxt.fontStyle = FontStyles.Bold;
				}
			}
		}

		private void BuildFriendProfileModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_friendProfileModal = new GameObject("FriendProfileModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_friendProfileModal.transform.SetParent(parent, false);
			StretchFull(_friendProfileModal.GetComponent<RectTransform>());
			_friendProfileModal.GetComponent<Image>().color = Color.black;
			_friendProfileModal.GetComponent<Button>().transition = Selectable.Transition.None;

			// Tercih edilen arkaplan resmi + okunabilirlik karartma katmanı (tüm ekranı boşluksuz kaplar)
			GameObject bgObj = new GameObject("ProfileBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			bgObj.transform.SetParent(_friendProfileModal.transform, false);
			StretchFull(bgObj.GetComponent<RectTransform>());
			_friendProfileBgImg = bgObj.GetComponent<Image>();
			_friendProfileBgImg.preserveAspect = false;
			_friendProfileBgImg.raycastTarget = false;
			_friendProfileBgImg.color = Color.white;

			GameObject scrimObj = new GameObject("Scrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			scrimObj.transform.SetParent(_friendProfileModal.transform, false);
			StretchFull(scrimObj.GetComponent<RectTransform>());
			Image scrimImg = scrimObj.GetComponent<Image>();
			scrimImg.color = new Color(0.05f, 0.06f, 0.11f, 0.62f);
			scrimImg.raycastTarget = false;

			GameObject safeHost = new GameObject("SafeHost", typeof(RectTransform), typeof(SafeAreaFitter));
			safeHost.transform.SetParent(_friendProfileModal.transform, false);
			StretchFull(safeHost.GetComponent<RectTransform>());

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			card.transform.SetParent(safeHost.transform, false);
			RectTransform cr = card.GetComponent<RectTransform>();
			StretchFull(cr);
			Image cardImg = card.GetComponent<Image>();
			cardImg.color = Color.clear;
			cardImg.raycastTarget = false;

			// Üst kimlik şeridi (buzlu cam)
			GameObject hdrGlass = new GameObject("HeaderGlass", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			hdrGlass.transform.SetParent(card.transform, false);
			RectTransform hgRt = hdrGlass.GetComponent<RectTransform>();
			hgRt.anchorMin = new Vector2(0.03f, 0.868f);
			hgRt.anchorMax = new Vector2(0.97f, 0.978f);
			hgRt.offsetMin = Vector2.zero;
			hgRt.offsetMax = Vector2.zero;
			RoundedSpriteProvider.Apply(hdrGlass.GetComponent<Image>(), new Color(0.05f, 0.07f, 0.14f, 0.56f), 18);
			hdrGlass.GetComponent<Image>().raycastTarget = false;

			_friendProfileTitleText = CreateTextLabel(card.transform, "Title", tr ? "PROFİL" : "PROFILE", 34f, Vector2.zero, Vector2.zero, Color.white);
			RectTransform ptRt = _friendProfileTitleText.GetComponent<RectTransform>();
			ptRt.anchorMin = new Vector2(0.04f, 0.915f);
			ptRt.anchorMax = new Vector2(0.64f, 0.97f);
			ptRt.offsetMin = Vector2.zero;
			ptRt.offsetMax = Vector2.zero;
			_friendProfileTitleText.fontStyle = FontStyles.Bold;
			_friendProfileTitleText.alignment = TextAlignmentOptions.MidlineLeft;
			_friendProfileTitleText.enableAutoSizing = true;
			_friendProfileTitleText.fontSizeMin = 20f;
			_friendProfileTitleText.fontSizeMax = 34f;

			_friendProfileChangeBgBtnObj = CreateHubButton(card.transform, "ChangeProfileBgBtn",
				tr ? "Arka Plan" : "Bg", Vector2.zero, Vector2.zero, Vector2.zero, OpenProfileBgPickerModal);
			RectTransform chBgRt = _friendProfileChangeBgBtnObj.GetComponent<RectTransform>();
			chBgRt.anchorMin = new Vector2(0.65f, 0.92f);
			chBgRt.anchorMax = new Vector2(0.85f, 0.965f);
			chBgRt.offsetMin = Vector2.zero;
			chBgRt.offsetMax = Vector2.zero;
			TextMeshProUGUI chBgTxt = _friendProfileChangeBgBtnObj.GetComponentInChildren<TextMeshProUGUI>(true);
			if (chBgTxt != null) { chBgTxt.enableAutoSizing = true; chBgTxt.fontSizeMin = 13f; chBgTxt.fontSizeMax = 20f; }

			GameObject fpCloseBtn = CreateHubButton(card.transform, "CloseBtn", "X", Vector2.zero, Vector2.zero, Vector2.zero, () => _friendProfileModal.SetActive(false));
			RectTransform fpClRt = fpCloseBtn.GetComponent<RectTransform>();
			fpClRt.anchorMin = new Vector2(0.865f, 0.92f);
			fpClRt.anchorMax = new Vector2(0.96f, 0.965f);
			fpClRt.offsetMin = Vector2.zero;
			fpClRt.offsetMax = Vector2.zero;

			_friendProfileStatusText = CreateTextLabel(card.transform, "Status", "", 22f, Vector2.zero, Vector2.zero, new Color(0.95f, 0.82f, 0.45f, 1f));
			RectTransform pstRt = _friendProfileStatusText.GetComponent<RectTransform>();
			pstRt.anchorMin = new Vector2(0.04f, 0.875f);
			pstRt.anchorMax = new Vector2(0.96f, 0.91f);
			pstRt.offsetMin = Vector2.zero;
			pstRt.offsetMax = Vector2.zero;
			_friendProfileStatusText.alignment = TextAlignmentOptions.MidlineLeft;
			_friendProfileStatusText.enableAutoSizing = true;
			_friendProfileStatusText.fontSizeMin = 14f;
			_friendProfileStatusText.fontSizeMax = 22f;

			// KPI Kartları: Günlük Seri & Toplam Galibiyet (tam responsive anchor)
			GameObject CreateKpiCard(Vector2 aMin, Vector2 aMax, string label, out TextMeshProUGUI valOut, Color accentCol)
			{
				GameObject kObj = new GameObject("Kpi", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
				kObj.transform.SetParent(card.transform, false);
				RectTransform krt = kObj.GetComponent<RectTransform>();
				krt.anchorMin = aMin;
				krt.anchorMax = aMax;
				krt.offsetMin = Vector2.zero;
				krt.offsetMax = Vector2.zero;
				RoundedSpriteProvider.Apply(kObj.GetComponent<Image>(), new Color(0.09f, 0.11f, 0.19f, 0.84f), 16);
				Outline kol = kObj.GetComponent<Outline>();
				kol.effectColor = new Color(accentCol.r, accentCol.g, accentCol.b, 0.70f);
				kol.effectDistance = new Vector2(2f, 2f);

				TextMeshProUGUI lTxt = CreateTextLabel(kObj.transform, "Lbl", label, 18f, Vector2.zero, Vector2.zero, new Color(0.78f, 0.84f, 0.94f, 1f));
				RectTransform lrt = lTxt.GetComponent<RectTransform>();
				lrt.anchorMin = new Vector2(0.06f, 0.56f);
				lrt.anchorMax = new Vector2(0.94f, 0.90f);
				lrt.offsetMin = Vector2.zero;
				lrt.offsetMax = Vector2.zero;
				lTxt.fontStyle = FontStyles.Bold;
				lTxt.enableAutoSizing = true;
				lTxt.fontSizeMin = 12f;
				lTxt.fontSizeMax = 19f;

				valOut = CreateTextLabel(kObj.transform, "Val", "0", 36f, Vector2.zero, Vector2.zero, accentCol);
				RectTransform vrt = valOut.GetComponent<RectTransform>();
				vrt.anchorMin = new Vector2(0.06f, 0.10f);
				vrt.anchorMax = new Vector2(0.94f, 0.56f);
				vrt.offsetMin = Vector2.zero;
				vrt.offsetMax = Vector2.zero;
				valOut.fontStyle = FontStyles.Bold;
				valOut.enableAutoSizing = true;
				valOut.fontSizeMin = 20f;
				valOut.fontSizeMax = 38f;
				return kObj;
			}

			CreateKpiCard(new Vector2(0.04f, 0.755f), new Vector2(0.485f, 0.865f), tr ? "GÜNLÜK SERİ" : "DAILY STREAK", out _friendProfileStreakValText, new Color(0.99f, 0.58f, 0.24f, 1f));
			CreateKpiCard(new Vector2(0.515f, 0.755f), new Vector2(0.96f, 0.865f), tr ? "TOPLAM GALİBİYET" : "TOTAL WINS", out _friendProfileWinsValText, new Color(0.36f, 0.86f, 0.52f, 1f));

			// Detaylı İstatistikler & Çerçeve/Unvan Butonları
			_friendProfileStatsBtnObj = CreateHubButton(card.transform, "DetailedStatsBtn",
				tr ? "Detaylı İstatistikler" : "Detailed Stats",
				Vector2.zero, Vector2.zero, Vector2.zero, OpenProfileStatsModal);
			RectTransform dsbRt = _friendProfileStatsBtnObj.GetComponent<RectTransform>();
			dsbRt.anchorMin = new Vector2(0.04f, 0.68f);
			dsbRt.anchorMax = new Vector2(0.96f, 0.735f);
			dsbRt.offsetMin = Vector2.zero;
			dsbRt.offsetMax = Vector2.zero;

			_friendProfileCosmeticsBtnObj = CreateHubButton(card.transform, "CosmeticsBtn",
				tr ? "Unvan & Flama" : "Title & Banner",
				Vector2.zero, Vector2.zero, Vector2.zero, OpenCosmeticsModal);
			RectTransform cosRt = _friendProfileCosmeticsBtnObj.GetComponent<RectTransform>();
			cosRt.anchorMin = new Vector2(0.54f, 0.68f);
			cosRt.anchorMax = new Vector2(0.96f, 0.735f);
			cosRt.offsetMin = Vector2.zero;
			cosRt.offsetMax = Vector2.zero;
			TextMeshProUGUI cosTxt = _friendProfileCosmeticsBtnObj.GetComponentInChildren<TextMeshProUGUI>(true);
			if (cosTxt != null) { cosTxt.enableAutoSizing = true; cosTxt.fontSizeMin = 14f; cosTxt.fontSizeMax = 21f; }

			// Vitrin Rozetleri
			TextMeshProUGUI badgeHdr = CreateTextLabel(card.transform, "BadgesHdr", tr ? "VİTRİN ROZETLERİ" : "SHOWCASE BADGES", 22f,
				Vector2.zero, Vector2.zero, new Color(0.95f, 0.82f, 0.45f, 1f));
			RectTransform bhRt = badgeHdr.GetComponent<RectTransform>();
			bhRt.anchorMin = new Vector2(0.04f, 0.62f);
			bhRt.anchorMax = new Vector2(0.62f, 0.66f);
			bhRt.offsetMin = Vector2.zero;
			bhRt.offsetMax = Vector2.zero;
			badgeHdr.fontStyle = FontStyles.Bold;
			badgeHdr.alignment = TextAlignmentOptions.MidlineLeft;
			badgeHdr.enableAutoSizing = true;
			badgeHdr.fontSizeMin = 15f;
			badgeHdr.fontSizeMax = 22f;

			_friendProfileEditBadgesBtnObj = CreateHubButton(card.transform, "EditBadgesBtn",
				tr ? "Rozetleri Düzenle" : "Edit Badges", Vector2.zero, Vector2.zero, Vector2.zero, OpenAchievementsModal);
			RectTransform ebRt = _friendProfileEditBadgesBtnObj.GetComponent<RectTransform>();
			ebRt.anchorMin = new Vector2(0.63f, 0.62f);
			ebRt.anchorMax = new Vector2(0.96f, 0.662f);
			ebRt.offsetMin = Vector2.zero;
			ebRt.offsetMax = Vector2.zero;
			TextMeshProUGUI ebTxt = _friendProfileEditBadgesBtnObj.GetComponentInChildren<TextMeshProUGUI>(true);
			if (ebTxt != null) { ebTxt.enableAutoSizing = true; ebTxt.fontSizeMin = 13f; ebTxt.fontSizeMax = 19f; }

			GameObject badgeGlass = new GameObject("BadgesGlass", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			badgeGlass.transform.SetParent(card.transform, false);
			RectTransform bgGlassRt = badgeGlass.GetComponent<RectTransform>();
			bgGlassRt.anchorMin = new Vector2(0.03f, 0.525f);
			bgGlassRt.anchorMax = new Vector2(0.97f, 0.618f);
			bgGlassRt.offsetMin = Vector2.zero;
			bgGlassRt.offsetMax = Vector2.zero;
			RoundedSpriteProvider.Apply(badgeGlass.GetComponent<Image>(), new Color(0.05f, 0.07f, 0.14f, 0.50f), 16);
			badgeGlass.GetComponent<Image>().raycastTarget = false;

			GameObject badgeRowObj = new GameObject("BadgesRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
			badgeRowObj.transform.SetParent(card.transform, false);
			RectTransform brt = badgeRowObj.GetComponent<RectTransform>();
			brt.anchorMin = new Vector2(0.045f, 0.532f);
			brt.anchorMax = new Vector2(0.955f, 0.611f);
			brt.offsetMin = Vector2.zero;
			brt.offsetMax = Vector2.zero;
			HorizontalLayoutGroup hlg = badgeRowObj.GetComponent<HorizontalLayoutGroup>();
			hlg.spacing = 10f;
			hlg.childControlWidth = true;
			hlg.childControlHeight = true;
			hlg.childForceExpandWidth = true;
			hlg.childForceExpandHeight = true;
			_friendProfileBadgesRow = badgeRowObj.transform;

			// Arkadaşlar Listesi (Tıklanabilir & Kaydırılabilir)
			_friendProfileFriendsHeaderText = CreateTextLabel(card.transform, "FriendsHdr", tr ? "ARKADAŞLAR (0)" : "FRIENDS (0)", 22f,
				Vector2.zero, Vector2.zero, new Color(0.95f, 0.82f, 0.45f, 1f));
			RectTransform fhRt = _friendProfileFriendsHeaderText.GetComponent<RectTransform>();
			fhRt.anchorMin = new Vector2(0.04f, 0.478f);
			fhRt.anchorMax = new Vector2(0.96f, 0.514f);
			fhRt.offsetMin = Vector2.zero;
			fhRt.offsetMax = Vector2.zero;
			_friendProfileFriendsHeaderText.fontStyle = FontStyles.Bold;
			_friendProfileFriendsHeaderText.alignment = TextAlignmentOptions.MidlineLeft;

			GameObject fScroll = new GameObject("FriendsScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
			fScroll.transform.SetParent(card.transform, false);
			RectTransform fsr = fScroll.GetComponent<RectTransform>();
			fsr.anchorMin = new Vector2(0.04f, 0.03f);
			fsr.anchorMax = new Vector2(0.96f, 0.468f);
			fsr.offsetMin = Vector2.zero;
			fsr.offsetMax = Vector2.zero;
			fScroll.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.14f, 0.45f);

			GameObject fView = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
			fView.transform.SetParent(fScroll.transform, false);
			StretchFull(fView.GetComponent<RectTransform>());
			fView.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
			fView.GetComponent<Image>().raycastTarget = false;

			GameObject fContent = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			fContent.transform.SetParent(fView.transform, false);
			RectTransform fct = fContent.GetComponent<RectTransform>();
			fct.anchorMin = new Vector2(0f, 1f);
			fct.anchorMax = new Vector2(1f, 1f);
			fct.pivot = new Vector2(0.5f, 1f);
			fct.offsetMin = Vector2.zero;
			fct.offsetMax = Vector2.zero;
			VerticalLayoutGroup fvlg = fContent.GetComponent<VerticalLayoutGroup>();
			fvlg.spacing = 10f;
			fvlg.padding = new RectOffset(8, 8, 8, 12);
			fvlg.childControlWidth = true;
			fvlg.childControlHeight = true;
			fvlg.childForceExpandWidth = true;
			fvlg.childForceExpandHeight = false;
			fContent.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			ScrollRect fsrComp = fScroll.GetComponent<ScrollRect>();
			fsrComp.viewport = fView.GetComponent<RectTransform>();
			fsrComp.content = fct;
			fsrComp.horizontal = false;
			fsrComp.vertical = true;
			fsrComp.movementType = ScrollRect.MovementType.Elastic;
			fsrComp.scrollSensitivity = 36f;

			_friendProfileFriendsContainer = fct;
			_friendProfileModal.SetActive(false);
		}

		private void BuildProfileBgPickerModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_profileBgPickerModal = new GameObject("ProfileBgPickerModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_profileBgPickerModal.transform.SetParent(parent, false);
			StretchFull(_profileBgPickerModal.GetComponent<RectTransform>());
			_profileBgPickerModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
			_profileBgPickerModal.GetComponent<Button>().onClick.AddListener(() => _profileBgPickerModal.SetActive(false));

			GameObject safeHost = new GameObject("SafeHost", typeof(RectTransform), typeof(SafeAreaFitter));
			safeHost.transform.SetParent(_profileBgPickerModal.transform, false);
			StretchFull(safeHost.GetComponent<RectTransform>());

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button));
			card.transform.SetParent(safeHost.transform, false);
			RectTransform cr = card.GetComponent<RectTransform>();
			cr.anchorMin = new Vector2(0.03f, 0.06f);
			cr.anchorMax = new Vector2(0.97f, 0.94f);
			cr.offsetMin = Vector2.zero;
			cr.offsetMax = Vector2.zero;
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 22);
			Outline co = card.GetComponent<Outline>();
			co.effectColor = theme.ButtonBorder;
			co.effectDistance = new Vector2(2.5f, 2.5f);
			card.GetComponent<Button>().transition = Selectable.Transition.None;

			TextMeshProUGUI titleTxt = CreateTextLabel(card.transform, "Title", tr ? "ARKA PLAN SEÇ" : "CHOOSE BACKGROUND", 30f, Vector2.zero, Vector2.zero, theme.ButtonText);
			_profileBgPickerTitleText = titleTxt;
			RectTransform tRt = titleTxt.GetComponent<RectTransform>();
			tRt.anchorMin = new Vector2(0.04f, 0.91f);
			tRt.anchorMax = new Vector2(0.84f, 0.97f);
			tRt.offsetMin = Vector2.zero;
			tRt.offsetMax = Vector2.zero;
			titleTxt.fontStyle = FontStyles.Bold;
			titleTxt.alignment = TextAlignmentOptions.MidlineLeft;
			titleTxt.enableAutoSizing = true;
			titleTxt.fontSizeMin = 18f;
			titleTxt.fontSizeMax = 30f;

			GameObject closeBtn = CreateHubButton(card.transform, "CloseBtn", "X", Vector2.zero, Vector2.zero, Vector2.zero, () => _profileBgPickerModal.SetActive(false));
			RectTransform cbRt = closeBtn.GetComponent<RectTransform>();
			cbRt.anchorMin = new Vector2(0.86f, 0.915f);
			cbRt.anchorMax = new Vector2(0.96f, 0.968f);
			cbRt.offsetMin = Vector2.zero;
			cbRt.offsetMax = Vector2.zero;

			GameObject scrollObj = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
			scrollObj.transform.SetParent(card.transform, false);
			RectTransform srRect = scrollObj.GetComponent<RectTransform>();
			srRect.anchorMin = new Vector2(0.04f, 0.03f);
			srRect.anchorMax = new Vector2(0.96f, 0.89f);
			srRect.offsetMin = Vector2.zero;
			srRect.offsetMax = Vector2.zero;
			scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

			GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
			viewport.transform.SetParent(scrollObj.transform, false);
			StretchFull(viewport.GetComponent<RectTransform>());
			viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
			viewport.GetComponent<Image>().raycastTarget = false;

			GameObject content = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
			content.transform.SetParent(viewport.transform, false);
			RectTransform cRect = content.GetComponent<RectTransform>();
			cRect.anchorMin = new Vector2(0f, 1f);
			cRect.anchorMax = new Vector2(1f, 1f);
			cRect.pivot = new Vector2(0.5f, 1f);
			cRect.offsetMin = Vector2.zero;
			cRect.offsetMax = Vector2.zero;
			GridLayoutGroup glg = content.GetComponent<GridLayoutGroup>();
			glg.cellSize = new Vector2(360f, 560f);
			glg.spacing = new Vector2(20f, 20f);
			glg.padding = new RectOffset(8, 8, 8, 16);
			glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			glg.constraintCount = 2;
			glg.childAlignment = TextAnchor.UpperCenter;
			content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
			sr.viewport = viewport.GetComponent<RectTransform>();
			sr.content = cRect;
			sr.horizontal = false;
			sr.vertical = true;
			sr.movementType = ScrollRect.MovementType.Elastic;
			sr.scrollSensitivity = 36f;

			_profileBgPickerGrid = content.transform;
			_profileBgPickerModal.SetActive(false);
		}

		private void OpenProfileBgPickerModal()
		{
			if (_profileBgPickerModal == null) return;
			_bgPickerForProfile = true;
			if (_profileBgPickerTitleText != null)
				_profileBgPickerTitleText.text = ThemeManager.IsTurkish ? "PROFİL ARKA PLANI SEÇ" : "CHOOSE PROFILE BACKGROUND";
			RefreshProfileBgPickerUI();
			_profileBgPickerModal.transform.SetAsLastSibling();
			_profileBgPickerModal.SetActive(true);
		}

		private void OpenAppBgPickerModal()
		{
			if (_profileBgPickerModal == null) return;
			_bgPickerForProfile = false;
			if (_profileBgPickerTitleText != null)
				_profileBgPickerTitleText.text = ThemeManager.IsTurkish ? "OYUN ARKA PLANI SEÇ" : "CHOOSE APP BACKGROUND";
			RefreshProfileBgPickerUI();
			_profileBgPickerModal.transform.SetAsLastSibling();
			_profileBgPickerModal.SetActive(true);
		}

		private void RefreshProfileBgPickerUI()
		{
			if (_profileBgPickerGrid == null) return;
			for (int i = _profileBgPickerGrid.childCount - 1; i >= 0; i--)
				Destroy(_profileBgPickerGrid.GetChild(i).gameObject);

			bool tr = ThemeManager.IsTurkish;
			ThemePalette theme = ThemeManager.CurrentTheme;
			string curBg = _bgPickerForProfile
				? (!string.IsNullOrEmpty(StatsSaveService.Data.selectedProfileBackgroundId)
					? StatsSaveService.Data.selectedProfileBackgroundId
					: ThemeManager.CurrentBackground.Id)
				: ThemeManager.CurrentBackground.Id;

			foreach (var bg in ThemeManager.Backgrounds)
			{
				bool selected = bg.Id == curBg;
				GameObject tile = new GameObject($"BgTile_{bg.Id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button), typeof(RectMask2D));
				tile.transform.SetParent(_profileBgPickerGrid, false);

				Image img = tile.GetComponent<Image>();
				img.sprite = ThemeManager.LoadBackgroundPreviewSprite(bg.Id);
				img.preserveAspect = false;
				img.color = Color.white;

				Outline ol = tile.GetComponent<Outline>();
				ol.effectColor = selected ? theme.AccentText : theme.ButtonBorder;
				ol.effectDistance = new Vector2(selected ? 4f : 2f, selected ? 4f : 2f);

				GameObject lblBar = new GameObject("Bar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
				lblBar.transform.SetParent(tile.transform, false);
				RectTransform lrt = lblBar.GetComponent<RectTransform>();
				lrt.anchorMin = new Vector2(0f, 0f);
				lrt.anchorMax = new Vector2(1f, 0.16f);
				lrt.offsetMin = Vector2.zero;
				lrt.offsetMax = Vector2.zero;
				lblBar.GetComponent<Image>().color = new Color(0.05f, 0.06f, 0.12f, 0.80f);

				string txt = selected ? $"{bg.GetName(tr)}  ({(tr ? "Seçili" : "Active")})" : bg.GetName(tr);
				TextMeshProUGUI lTxt = CreateTextLabel(lblBar.transform, "Name", txt, 20f, new Vector2(0.5f, 0.5f), Vector2.zero, selected ? theme.AccentText : Color.white);
				StretchFull(lTxt.GetComponent<RectTransform>());
				lTxt.fontStyle = FontStyles.Bold;
				lTxt.enableAutoSizing = true;
				lTxt.fontSizeMin = 13f;
				lTxt.fontSizeMax = 21f;

				string pickedId = bg.Id;
				tile.GetComponent<Button>().onClick.AddListener(() =>
				{
					if (_bgPickerForProfile)
					{
						StatsSaveService.Data.selectedProfileBackgroundId = pickedId;
						StatsSaveService.Save();
						if (_friendProfileBgImg != null)
							_friendProfileBgImg.sprite = ThemeManager.LoadBackgroundPreviewSprite(pickedId);
						if (OnlineConfig.IsConfigured)
							_ = SupabaseOnlineService.UpsertMyProfileAsync();
					}
					else
					{
						StatsSaveService.Data.selectedBackgroundId = pickedId;
						StatsSaveService.Save();
						ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
						RefreshSettingsUI();
					}
					_profileBgPickerModal.SetActive(false);
				});
			}
		}

		private void PopulateProfileShowcaseBadges(string[] badgeIds, bool tr, bool isOwnProfile)
		{
			if (_friendProfileBadgesRow == null) return;
			for (int i = _friendProfileBadgesRow.childCount - 1; i >= 0; i--)
				Destroy(_friendProfileBadgesRow.GetChild(i).gameObject);

			for (int i = 0; i < 3; i++)
			{
				string bId = (badgeIds != null && i < badgeIds.Length) ? badgeIds[i].Trim() : string.Empty;
				bool hasBadge = !string.IsNullOrEmpty(bId);
				Color accent = hasBadge ? BadgeIconProvider.GetBadgeColor(bId) : new Color(0.45f, 0.50f, 0.62f, 0.45f);

				GameObject slot = new GameObject($"BadgeSlot_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
				slot.transform.SetParent(_friendProfileBadgesRow, false);
				slot.GetComponent<Image>().color = Color.clear;

				if (isOwnProfile)
				{
					Button slotBtn = slot.AddComponent<Button>();
					slotBtn.transition = Selectable.Transition.None;
					slotBtn.onClick.AddListener(OpenAchievementsModal);
				}

				if (i < 2)
				{
					GameObject div = new GameObject("Div", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
					div.transform.SetParent(slot.transform, false);
					RectTransform drt = div.GetComponent<RectTransform>();
					drt.anchorMin = new Vector2(0.99f, 0.16f);
					drt.anchorMax = new Vector2(1.00f, 0.84f);
					drt.offsetMin = Vector2.zero;
					drt.offsetMax = Vector2.zero;
					div.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.16f);
					div.GetComponent<Image>().raycastTarget = false;
				}

				if (hasBadge)
				{
					GameObject ico = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
					ico.transform.SetParent(slot.transform, false);
					RectTransform irt = ico.GetComponent<RectTransform>();
					irt.anchorMin = new Vector2(0.18f, 0.5f);
					irt.anchorMax = new Vector2(0.18f, 0.5f);
					irt.sizeDelta = new Vector2(62f, 62f);
					Image iImg = ico.GetComponent<Image>();
					iImg.sprite = BadgeIconProvider.GetIcon(bId);
					iImg.preserveAspect = true;

					TextMeshProUGUI lbl = CreateTextLabel(slot.transform, "Name", StatsSaveService.GetBadgeDisplayTitle(bId, tr), 18f,
						Vector2.zero, Vector2.zero, Color.white);
					RectTransform lrt = lbl.GetComponent<RectTransform>();
					lrt.anchorMin = new Vector2(0.34f, 0.10f);
					lrt.anchorMax = new Vector2(0.94f, 0.90f);
					lrt.offsetMin = Vector2.zero;
					lrt.offsetMax = Vector2.zero;
					lbl.alignment = TextAlignmentOptions.MidlineLeft;
					lbl.fontStyle = FontStyles.Bold;
					lbl.textWrappingMode = TextWrappingModes.Normal;
					lbl.enableAutoSizing = true;
					lbl.fontSizeMin = 12f;
					lbl.fontSizeMax = 18f;
				}
				else
				{
					TextMeshProUGUI emptyLbl = CreateTextLabel(slot.transform, "Empty",
						isOwnProfile ? (tr ? "+ Rozet" : "+ Badge") : (tr ? "Boş" : "Empty"), 15f,
						new Vector2(0.5f, 0.5f), new Vector2(180f, 44f), new Color(0.68f, 0.72f, 0.82f, 0.55f));
					emptyLbl.fontStyle = FontStyles.Italic;
				}
			}
		}

		private void PopulateProfileFriendsList(SupabaseOnlineService.PlayerLookupRow[] friends, bool tr)
		{
			if (_friendProfileFriendsContainer == null) return;
			for (int i = _friendProfileFriendsContainer.childCount - 1; i >= 0; i--)
				Destroy(_friendProfileFriendsContainer.GetChild(i).gameObject);

			int count = friends != null ? friends.Length : 0;
			if (_friendProfileFriendsHeaderText != null)
				_friendProfileFriendsHeaderText.text = tr ? $"ARKADAŞLAR ({count})" : $"FRIENDS ({count})";

			if (count == 0)
			{
				GameObject emp = new GameObject("Empty", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
				emp.transform.SetParent(_friendProfileFriendsContainer, false);
				emp.GetComponent<LayoutElement>().preferredHeight = 70f;
				TextMeshProUGUI et = emp.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) et.font = _sharedFont;
				et.text = tr ? "Henüz arkadaş yok." : "No friends yet.";
				et.fontSize = 22f;
				et.alignment = TextAlignmentOptions.Center;
				et.color = new Color(0.80f, 0.84f, 0.92f, 0.85f);
				return;
			}

			string myId = OnlineProfileService.Data.playerId;
			for (int i = 0; i < count; i++)
			{
				var fr = friends[i];
				string fid = fr.id;
				string fnick = string.IsNullOrEmpty(fr.nickname) ? "Oyuncu" : fr.nickname;
				string fcode = string.IsNullOrEmpty(fr.friend_code) ? "---" : fr.friend_code;
				bool isMe = !string.IsNullOrEmpty(myId) && fid == myId;

				GameObject row = new GameObject($"ProfFriend_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button), typeof(LayoutElement));
				row.transform.SetParent(_friendProfileFriendsContainer, false);
				LayoutElement le = row.GetComponent<LayoutElement>();
				le.minHeight = 68f;
				le.preferredHeight = 68f;
				RoundedSpriteProvider.Apply(row.GetComponent<Image>(), new Color(0.11f, 0.14f, 0.24f, 0.88f), 14);
				Outline ol = row.GetComponent<Outline>();
				ol.effectColor = new Color(0.50f, 0.62f, 0.88f, 0.55f);
				ol.effectDistance = new Vector2(1.5f, 1.5f);

				TextMeshProUGUI nameTxt = CreateTextLabel(row.transform, "Name",
					isMe ? $"{fnick} ({fcode})  •  {(tr ? "Sen" : "You")}" : $"{fnick} ({fcode})", 23f,
					new Vector2(0.40f, 0.5f), new Vector2(560f, 48f), Color.white);
				nameTxt.alignment = TextAlignmentOptions.MidlineLeft;
				nameTxt.enableAutoSizing = true;
				nameTxt.fontSizeMin = 16f;
				nameTxt.fontSizeMax = 24f;

				TextMeshProUGUI arrowTxt = CreateTextLabel(row.transform, "Go", tr ? "Profil >" : "View >", 20f,
					new Vector2(0.88f, 0.5f), new Vector2(130f, 44f), new Color(0.95f, 0.82f, 0.45f, 1f));
				arrowTxt.fontStyle = FontStyles.Bold;
				arrowTxt.alignment = TextAlignmentOptions.MidlineRight;

				row.GetComponent<Button>().onClick.AddListener(() =>
				{
					if (isMe) OpenMyProfileModal();
					else OpenFriendProfileModal(fid, fnick, fcode);
				});
			}
		}

		private async void OpenFriendProfileModal(string friendPlayerId, string fallbackNickname, string fallbackCode)
		{
			if (_friendProfileModal == null) return;
			bool tr = ThemeManager.IsTurkish;
			_isViewingOwnProfile = false;
			if (_friendProfileChangeBgBtnObj != null) _friendProfileChangeBgBtnObj.SetActive(false);
			if (_friendProfileEditBadgesBtnObj != null) _friendProfileEditBadgesBtnObj.SetActive(false);
			if (_friendProfileCosmeticsBtnObj != null) _friendProfileCosmeticsBtnObj.SetActive(false);
			if (_friendProfileFrameOutline != null) _friendProfileFrameOutline.effectColor = StatsSaveService.GetFrameColor("default");
			if (_friendProfileStatsBtnObj != null)
			{
				RectTransform dsbRt = _friendProfileStatsBtnObj.GetComponent<RectTransform>();
				dsbRt.anchorMin = new Vector2(0.04f, 0.68f);
				dsbRt.anchorMax = new Vector2(0.96f, 0.735f);
				_friendProfileStatsBtnObj.SetActive(false);
			}
			_friendProfileTitleText.text = $"{fallbackNickname} ({fallbackCode})";
			if (_friendProfileStatusText != null) _friendProfileStatusText.text = tr ? "Profil yükleniyor..." : "Loading profile...";
			if (_friendProfileStreakValText != null) _friendProfileStreakValText.text = "-";
			if (_friendProfileWinsValText != null) _friendProfileWinsValText.text = "-";
			if (_friendProfileBgImg != null) _friendProfileBgImg.sprite = ThemeManager.LoadBackgroundPreviewSprite(null);
			if (_friendProfileStatsBtnObj != null) _friendProfileStatsBtnObj.SetActive(false);
			PopulateProfileShowcaseBadges(null, tr, isOwnProfile: false);
			PopulateProfileFriendsList(null, tr);
			_friendProfileModal.transform.SetAsLastSibling();
			_friendProfileModal.SetActive(true);

			var dto = await SupabaseOnlineService.FetchFriendProfileAsync(friendPlayerId);
			if (_friendProfileModal == null || !_friendProfileModal.activeSelf) return;

			if (dto == null)
			{
				if (_friendProfileStatusText != null)
					_friendProfileStatusText.text = tr
						? "Bu profil açılamadı (karşılıklı arkadaş olmalısınız)."
						: "Could not load profile (must be mutual friends).";
				return;
			}

			string nick = string.IsNullOrEmpty(dto.nickname) ? fallbackNickname : dto.nickname;
			string code = string.IsNullOrEmpty(dto.friend_code) ? fallbackCode : dto.friend_code;
			_friendProfileTitleText.text = $"{nick} ({code})";
			string fTitle = StatsSaveService.GetTitleDisplay(dto.title_id, tr);
			string baseStatus = tr ? "Karşılıklı Arkadaş" : "Mutual Friend";
			if (_friendProfileStatusText != null)
				_friendProfileStatusText.text = string.IsNullOrEmpty(fTitle) ? baseStatus : $"[{fTitle}]  •  {baseStatus}";
			if (_friendProfileFrameOutline != null)
				_friendProfileFrameOutline.effectColor = StatsSaveService.GetFrameColor(dto.frame_id);
			if (_friendProfileBgImg != null) _friendProfileBgImg.sprite = ThemeManager.LoadBackgroundPreviewSprite(dto.background_id);
			if (_friendProfileStreakValText != null) _friendProfileStreakValText.text = tr ? $"{dto.daily_streak} gün" : $"{dto.daily_streak}d";
			if (_friendProfileWinsValText != null) _friendProfileWinsValText.text = dto.total_wins.ToString();

			string[] badgeIds = !string.IsNullOrEmpty(dto.showcase_badges)
				? dto.showcase_badges.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries)
				: null;
			PopulateProfileShowcaseBadges(badgeIds, tr, isOwnProfile: false);
			PopulateProfileFriendsList(dto.friends, tr);

			_currentProfileStatsTitle = $"{nick} ({code})";
			_currentProfileDailyStreak = dto.daily_streak;
			_currentProfileTotalWins = dto.total_wins;
			_currentProfileBgId = dto.background_id;
			_currentProfileFrameId = dto.frame_id;
			_currentProfileHasDetailedStats = !string.IsNullOrEmpty(dto.stats_json);
			_currentProfileStatsSummary = _currentProfileHasDetailedStats
				? JsonUtility.FromJson<SupabaseOnlineService.ProfileStatsSummary>(dto.stats_json)
				: new SupabaseOnlineService.ProfileStatsSummary();
			if (_friendProfileStatsBtnObj != null)
				_friendProfileStatsBtnObj.SetActive(true);
		}

		private void OpenMyProfileModal()
		{
			if (_friendProfileModal == null) return;
			bool tr = ThemeManager.IsTurkish;
			_isViewingOwnProfile = true;
			if (_friendProfileChangeBgBtnObj != null) _friendProfileChangeBgBtnObj.SetActive(true);
			if (_friendProfileEditBadgesBtnObj != null) _friendProfileEditBadgesBtnObj.SetActive(true);
			if (_friendProfileCosmeticsBtnObj != null) _friendProfileCosmeticsBtnObj.SetActive(true);
			if (_friendProfileStatsBtnObj != null)
			{
				RectTransform dsbRt = _friendProfileStatsBtnObj.GetComponent<RectTransform>();
				dsbRt.anchorMin = new Vector2(0.04f, 0.68f);
				dsbRt.anchorMax = new Vector2(0.52f, 0.735f);
			}
			var p = OnlineProfileService.Data;
			string nick = string.IsNullOrEmpty(p.nickname) ? (tr ? "Oyuncu" : "Player") : p.nickname;
			string code = string.IsNullOrEmpty(p.friendCode) ? "---" : p.friendCode;
			_friendProfileTitleText.text = $"{nick} ({code})";
			string myTitle = StatsSaveService.GetTitleDisplay(StatsSaveService.Data.selectedTitleId, tr);
			string myBaseStatus = tr ? "Senin Profilin" : "Your Profile";
			if (_friendProfileStatusText != null)
				_friendProfileStatusText.text = string.IsNullOrEmpty(myTitle) ? myBaseStatus : $"[{myTitle}]  •  {myBaseStatus}";
			if (_friendProfileFrameOutline != null)
				_friendProfileFrameOutline.effectColor = StatsSaveService.GetFrameColor(StatsSaveService.Data.selectedFrameId);
			string myBgId = !string.IsNullOrEmpty(StatsSaveService.Data.selectedProfileBackgroundId)
				? StatsSaveService.Data.selectedProfileBackgroundId
				: ThemeManager.CurrentBackground.Id;
			if (_friendProfileBgImg != null) _friendProfileBgImg.sprite = ThemeManager.LoadBackgroundPreviewSprite(myBgId);

			int genStreak = DailySaveService.GetGeneralDailyStreak();
			int totalWins = StatsSaveService.GetTotalWins();
			if (_friendProfileStreakValText != null) _friendProfileStreakValText.text = tr ? $"{genStreak} gün" : $"{genStreak}d";
			if (_friendProfileWinsValText != null) _friendProfileWinsValText.text = totalWins.ToString();

			string[] myBadges = StatsSaveService.Data.showcaseBadges != null ? StatsSaveService.Data.showcaseBadges.ToArray() : null;
			PopulateProfileShowcaseBadges(myBadges, tr, isOwnProfile: true);

			var myFriends = new System.Collections.Generic.List<SupabaseOnlineService.PlayerLookupRow>();
			if (p.friends != null)
			{
				foreach (var f in p.friends)
					myFriends.Add(new SupabaseOnlineService.PlayerLookupRow { id = f.playerId, nickname = f.nickname, friend_code = f.friendCode });
			}
			PopulateProfileFriendsList(myFriends.ToArray(), tr);

			var sd = StatsSaveService.Data;
			_currentProfileStatsTitle = $"{nick} ({code})";
			_currentProfileDailyStreak = genStreak;
			_currentProfileTotalWins = totalWins;
			_currentProfileBgId = myBgId;
			_currentProfileFrameId = StatsSaveService.Data.selectedFrameId;
			_currentProfileHasDetailedStats = true;
			_currentProfileStatsSummary = new SupabaseOnlineService.ProfileStatsSummary
			{
				totalPlayTimeSeconds = Mathf.RoundToInt(sd.totalPlayTimeSeconds),
				queensWins = sd.queens6Solved + sd.queens7Solved,
				patchesWins = sd.patches6Solved + sd.patches7Solved,
				wordleWins = sd.wordleWon,
				middleWins = sd.middleWon,
				ladderWins = sd.ladderWon,
				wheelWins = sd.wheelWon,
				sudokuWins = sd.sudokuEasySolved + sd.sudokuMediumSolved + sd.sudokuHardSolved,
				flowWins = sd.flowEasySolved + sd.flowMediumSolved + sd.flowHardSolved,
				bestGeneralStreak = DailySaveService.GetBestGeneralDailyStreak(),
				achievementsCount = sd.unlockedAchievements != null ? sd.unlockedAchievements.Count : 0,
				queens6BestTime = sd.queens6BestTime,
				queens7BestTime = sd.queens7BestTime,
				patches6BestTime = sd.patches6BestTime,
				patches7BestTime = sd.patches7BestTime,
				sudokuBestTime = sd.sudokuBestTime,
				flowBestTime = sd.flowBestTime,
				wordlePlayed = sd.wordlePlayed,
				middlePlayed = sd.middlePlayed,
				ladderPlayed = sd.ladderPlayed,
				wheelPlayed = sd.wheelPlayed,
				wordleBestStreak = sd.wordleBestStreak,
				middleBestStreak = sd.middleBestStreak,
				ladderBestStreak = sd.ladderBestStreak,
				wheelBestStreak = sd.wheelBestStreak,
				wheelBestBonus = sd.wheelBestBonus
			};
			if (_friendProfileStatsBtnObj != null) _friendProfileStatsBtnObj.SetActive(true);

			_friendProfileModal.transform.SetAsLastSibling();
			_friendProfileModal.SetActive(true);
		}

		private void BuildProfileStatsModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_profileStatsModal = new GameObject("ProfileStatsModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_profileStatsModal.transform.SetParent(parent, false);
			StretchFull(_profileStatsModal.GetComponent<RectTransform>());
			_profileStatsModal.GetComponent<Image>().color = Color.black;
			_profileStatsModal.GetComponent<Button>().transition = Selectable.Transition.None;

			GameObject psBgObj = new GameObject("StatsBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			psBgObj.transform.SetParent(_profileStatsModal.transform, false);
			StretchFull(psBgObj.GetComponent<RectTransform>());
			_profileStatsBgImg = psBgObj.GetComponent<Image>();
			_profileStatsBgImg.preserveAspect = false;
			_profileStatsBgImg.raycastTarget = false;
			_profileStatsBgImg.color = Color.white;

			GameObject psScrim = new GameObject("Scrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			psScrim.transform.SetParent(_profileStatsModal.transform, false);
			StretchFull(psScrim.GetComponent<RectTransform>());
			Image psScrimImg = psScrim.GetComponent<Image>();
			psScrimImg.color = new Color(0.05f, 0.06f, 0.11f, 0.72f);
			psScrimImg.raycastTarget = false;

			GameObject safeHost = new GameObject("SafeHost", typeof(RectTransform), typeof(SafeAreaFitter));
			safeHost.transform.SetParent(_profileStatsModal.transform, false);
			StretchFull(safeHost.GetComponent<RectTransform>());

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			card.transform.SetParent(safeHost.transform, false);
			RectTransform cr = card.GetComponent<RectTransform>();
			StretchFull(cr);
			Image psCardImg = card.GetComponent<Image>();
			psCardImg.color = Color.clear;
			psCardImg.raycastTarget = false;
			card.GetComponent<Button>().transition = Selectable.Transition.None;

			_profileStatsTitleText = CreateTextLabel(card.transform, "Title", tr ? "DETAYLI İSTATİSTİKLER" : "DETAILED STATS", 32f,
				Vector2.zero, Vector2.zero, theme.ButtonText);
			RectTransform psTitleRt = _profileStatsTitleText.GetComponent<RectTransform>();
			psTitleRt.anchorMin = new Vector2(0.04f, 0.915f);
			psTitleRt.anchorMax = new Vector2(0.84f, 0.975f);
			psTitleRt.offsetMin = Vector2.zero;
			psTitleRt.offsetMax = Vector2.zero;
			_profileStatsTitleText.fontStyle = FontStyles.Bold;
			_profileStatsTitleText.alignment = TextAlignmentOptions.MidlineLeft;
			_profileStatsTitleText.enableAutoSizing = true;
			_profileStatsTitleText.fontSizeMin = 18f;
			_profileStatsTitleText.fontSizeMax = 32f;

			GameObject psClose = CreateHubButton(card.transform, "CloseBtn", "X", Vector2.zero, Vector2.zero, Vector2.zero, () => _profileStatsModal.SetActive(false));
			RectTransform psClRt = psClose.GetComponent<RectTransform>();
			psClRt.anchorMin = new Vector2(0.86f, 0.92f);
			psClRt.anchorMax = new Vector2(0.96f, 0.97f);
			psClRt.offsetMin = Vector2.zero;
			psClRt.offsetMax = Vector2.zero;

			GameObject scrollObj = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
			scrollObj.transform.SetParent(card.transform, false);
			RectTransform srRect = scrollObj.GetComponent<RectTransform>();
			srRect.anchorMin = new Vector2(0.04f, 0.03f);
			srRect.anchorMax = new Vector2(0.96f, 0.89f);
			srRect.offsetMin = Vector2.zero;
			srRect.offsetMax = Vector2.zero;
			scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

			GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
			viewport.transform.SetParent(scrollObj.transform, false);
			StretchFull(viewport.GetComponent<RectTransform>());
			viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
			viewport.GetComponent<Image>().raycastTarget = false;

			GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			content.transform.SetParent(viewport.transform, false);
			RectTransform cRect = content.GetComponent<RectTransform>();
			cRect.anchorMin = new Vector2(0f, 1f);
			cRect.anchorMax = new Vector2(1f, 1f);
			cRect.pivot = new Vector2(0.5f, 1f);
			cRect.offsetMin = Vector2.zero;
			cRect.offsetMax = Vector2.zero;
			VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
			vlg.spacing = 14f;
			vlg.padding = new RectOffset(8, 8, 8, 20);
			vlg.childControlWidth = true;
			vlg.childControlHeight = true;
			vlg.childForceExpandWidth = true;
			vlg.childForceExpandHeight = false;
			content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
			sr.viewport = viewport.GetComponent<RectTransform>();
			sr.content = cRect;
			sr.horizontal = false;
			sr.vertical = true;
			sr.movementType = ScrollRect.MovementType.Elastic;
			sr.scrollSensitivity = 36f;

			_profileStatsGridContainer = content.transform;
			_profileStatsModal.SetActive(false);
		}

		private void OpenProfileStatsModal()
		{
			if (_profileStatsModal == null || _profileStatsGridContainer == null || _currentProfileStatsSummary == null) return;
			bool tr = ThemeManager.IsTurkish;
			ThemePalette theme = ThemeManager.CurrentTheme;

			if (_profileStatsBgImg != null)
				_profileStatsBgImg.sprite = ThemeManager.LoadBackgroundPreviewSprite(_currentProfileBgId);
			if (_profileStatsFrameOutline != null)
				_profileStatsFrameOutline.effectColor = StatsSaveService.GetFrameColor(_currentProfileFrameId);
			if (_profileStatsTitleText != null)
				_profileStatsTitleText.text = $"{_currentProfileStatsTitle}  •  {(tr ? "İstatistikler" : "Stats")}";

			for (int i = _profileStatsGridContainer.childCount - 1; i >= 0; i--)
				Destroy(_profileStatsGridContainer.GetChild(i).gameObject);

			var s = _currentProfileStatsSummary;

			void AddSection(string title)
			{
				GameObject hdr = new GameObject("Hdr", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
				hdr.transform.SetParent(_profileStatsGridContainer, false);
				hdr.GetComponent<LayoutElement>().preferredHeight = 40f;
				TextMeshProUGUI ht = hdr.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) ht.font = _sharedFont;
				ht.text = title;
				ht.fontSize = 23f;
				ht.fontStyle = FontStyles.Bold;
				ht.color = theme.AccentText;
				ht.alignment = TextAlignmentOptions.MidlineLeft;
			}

			void AddRow(params (string label, string val, Color accent)[] cards)
			{
				GameObject row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
				row.transform.SetParent(_profileStatsGridContainer, false);
				row.GetComponent<LayoutElement>().preferredHeight = 128f;
				HorizontalLayoutGroup hl = row.GetComponent<HorizontalLayoutGroup>();
				hl.spacing = 14f;
				hl.childControlWidth = true;
				hl.childControlHeight = true;
				hl.childForceExpandWidth = true;
				hl.childForceExpandHeight = true;

				foreach (var item in cards)
				{
					GameObject tile = new GameObject("Tile", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
					tile.transform.SetParent(row.transform, false);
					RoundedSpriteProvider.Apply(tile.GetComponent<Image>(), theme.ButtonBg, 16);
					Outline ol = tile.GetComponent<Outline>();
					ol.effectColor = theme.ButtonBorder;
					ol.effectDistance = new Vector2(1.5f, 1.5f);

					TextMeshProUGUI lTxt = CreateTextLabel(tile.transform, "Lbl", item.label, 19f,
						new Vector2(0.5f, 0.72f), new Vector2(360f, 34f), theme.ButtonText);
					lTxt.fontStyle = FontStyles.Bold;

					TextMeshProUGUI vTxt = CreateTextLabel(tile.transform, "Val", item.val, 30f,
						new Vector2(0.5f, 0.34f), new Vector2(360f, 54f), item.accent);
					vTxt.fontStyle = FontStyles.Bold;
					vTxt.enableAutoSizing = true;
					vTxt.fontSizeMin = 18f;
					vTxt.fontSizeMax = 32f;
				}
			}

			void AddGameDetailCard(string gameTitle, int wins, int played, string extraInfo)
			{
				GameObject card = new GameObject("GameCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(LayoutElement));
				card.transform.SetParent(_profileStatsGridContainer, false);
				card.GetComponent<LayoutElement>().preferredHeight = 112f;
				RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.ButtonBg, 16);
				Outline ol = card.GetComponent<Outline>();
				ol.effectColor = theme.ButtonBorder;
				ol.effectDistance = new Vector2(1.5f, 1.5f);

				TextMeshProUGUI gt = CreateTextLabel(card.transform, "Title", gameTitle, 25f,
					new Vector2(0.32f, 0.68f), new Vector2(460f, 38f), theme.ButtonText);
				gt.fontStyle = FontStyles.Bold;
				gt.alignment = TextAlignmentOptions.MidlineLeft;

				string winRate = played > 0 ? $"  •  %{Mathf.RoundToInt(100f * wins / played)}" : "";
				string sub = played > 0
					? (tr ? $"{wins} galibiyet / {played} oyun{winRate}" : $"{wins} wins / {played} played{winRate}")
					: (tr ? $"{wins} galibiyet" : $"{wins} wins");
				TextMeshProUGUI st = CreateTextLabel(card.transform, "Sub", sub, 20f,
					new Vector2(0.32f, 0.30f), new Vector2(460f, 34f), new Color(0.36f, 0.86f, 0.52f, 1f));
				st.alignment = TextAlignmentOptions.MidlineLeft;

				TextMeshProUGUI et = CreateTextLabel(card.transform, "Extra", extraInfo, 20f,
					new Vector2(0.76f, 0.5f), new Vector2(340f, 70f), theme.AccentText);
				et.alignment = TextAlignmentOptions.MidlineRight;
				et.textWrappingMode = TextWrappingModes.Normal;
				et.enableAutoSizing = true;
				et.fontSizeMin = 14f;
				et.fontSizeMax = 21f;
			}

			AddSection(tr ? "GENEL ÖZET" : "GENERAL SUMMARY");
			if (!_isViewingOwnProfile && !_currentProfileHasDetailedStats)
			{
				AddSection(tr
					? "<size=18><color=#FBBF24>Not: Arkadaşın bu sürümle henüz giriş yapmadığı için oyun bazlı detaylar 0 görünebilir.</color></size>"
					: "<size=18><color=#FBBF24>Note: Friend has not logged in on this version yet, so per-game details may show 0.</color></size>");
			}
			AddRow(
				(tr ? "TOPLAM SÜRE" : "PLAY TIME", StatsSaveService.FormatDuration(s.totalPlayTimeSeconds), theme.AccentText),
				(tr ? "TOPLAM GALİBİYET" : "TOTAL WINS", _currentProfileTotalWins.ToString(), new Color(0.36f, 0.86f, 0.52f, 1f))
			);
			if (!_isViewingOwnProfile)
			{
				int myWins = StatsSaveService.GetTotalWins();
				int myStreak = DailySaveService.GetGeneralDailyStreak();
				AddSection(tr ? "SENİNLE KARŞILAŞTIRMA" : "YOU VS FRIEND");
				AddRow(
					(tr ? "GALİBİYET" : "WINS", tr ? $"Sen: {myWins}  |  O: {_currentProfileTotalWins}" : $"You: {myWins}  |  Them: {_currentProfileTotalWins}", new Color(0.36f, 0.86f, 0.52f, 1f)),
					(tr ? "GÜNLÜK SERİ" : "STREAK", tr ? $"Sen: {myStreak}  |  O: {_currentProfileDailyStreak}" : $"You: {myStreak}  |  Them: {_currentProfileDailyStreak}", new Color(0.98f, 0.58f, 0.24f, 1f))
				);
			}
			AddRow(
				(tr ? "GÜNLÜK SERİ" : "DAILY STREAK", tr ? $"{_currentProfileDailyStreak} gün" : $"{_currentProfileDailyStreak}d", new Color(0.98f, 0.58f, 0.24f, 1f)),
				(tr ? "EN İYİ SERİ" : "BEST STREAK", tr ? $"{s.bestGeneralStreak} gün" : $"{s.bestGeneralStreak}d", new Color(0.98f, 0.58f, 0.24f, 1f)),
				(tr ? "BAŞARIMLAR" : "ACHIEVEMENTS", $"{s.achievementsCount}/{StatsSaveService.AllAchievements.Length}", new Color(0.98f, 0.78f, 0.24f, 1f))
			);

			AddSection(tr ? "OYUN BAZLI İSTATİSTİKLER" : "PER-GAME STATS");
			AddGameDetailCard("Queens", s.queensWins, 0,
				$"6x6: {StatsSaveService.FormatDuration(s.queens6BestTime)}\n7x7: {StatsSaveService.FormatDuration(s.queens7BestTime)}");
			AddGameDetailCard("Patches", s.patchesWins, 0,
				$"6x6: {StatsSaveService.FormatDuration(s.patches6BestTime)}\n7x7: {StatsSaveService.FormatDuration(s.patches7BestTime)}");
			AddGameDetailCard("Wordle", s.wordleWins, s.wordlePlayed,
				tr ? $"En İyi Seri: {s.wordleBestStreak}" : $"Best Streak: {s.wordleBestStreak}");
			AddGameDetailCard("Middle Word", s.middleWins, s.middlePlayed,
				tr ? $"En İyi Seri: {s.middleBestStreak}" : $"Best Streak: {s.middleBestStreak}");
			AddGameDetailCard(tr ? "Kelime Merdiveni" : "Word Ladder", s.ladderWins, s.ladderPlayed,
				tr ? $"En İyi Seri: {s.ladderBestStreak}" : $"Best Streak: {s.ladderBestStreak}");
			AddGameDetailCard(tr ? "Kelime Çarkı" : "Word Wheel", s.wheelWins, s.wheelPlayed,
				tr ? $"Seri: {s.wheelBestStreak}\nRekor Bonus: {s.wheelBestBonus}" : $"Streak: {s.wheelBestStreak}\nBest Bonus: {s.wheelBestBonus}");
			AddGameDetailCard("Sudoku", s.sudokuWins, 0,
				$"{(tr ? "En İyi" : "Best")}: {StatsSaveService.FormatDuration(s.sudokuBestTime)}");
			AddGameDetailCard("Flow", s.flowWins, 0,
				$"{(tr ? "En İyi" : "Best")}: {StatsSaveService.FormatDuration(s.flowBestTime)}");

			_profileStatsModal.transform.SetAsLastSibling();
			_profileStatsModal.SetActive(true);
		}

		private void BuildCosmeticsModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_cosmeticsModal = new GameObject("CosmeticsModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_cosmeticsModal.transform.SetParent(parent, false);
			StretchFull(_cosmeticsModal.GetComponent<RectTransform>());
			_cosmeticsModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
			_cosmeticsModal.GetComponent<Button>().onClick.AddListener(CloseCosmeticsModal);

			GameObject safeHost = new GameObject("SafeHost", typeof(RectTransform), typeof(SafeAreaFitter));
			safeHost.transform.SetParent(_cosmeticsModal.transform, false);
			StretchFull(safeHost.GetComponent<RectTransform>());

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button));
			card.transform.SetParent(safeHost.transform, false);
			RectTransform cr = card.GetComponent<RectTransform>();
			cr.anchorMin = new Vector2(0.02f, 0.02f);
			cr.anchorMax = new Vector2(0.98f, 0.98f);
			cr.offsetMin = Vector2.zero;
			cr.offsetMax = Vector2.zero;
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 22);
			Outline co = card.GetComponent<Outline>();
			co.effectColor = theme.ButtonBorder;
			co.effectDistance = new Vector2(2.5f, 2.5f);
			card.GetComponent<Button>().transition = Selectable.Transition.None;

			TextMeshProUGUI titleTxt = CreateTextLabel(card.transform, "Title", tr ? "UNVAN & FLAMA" : "TITLES & BANNERS", 32f, Vector2.zero, Vector2.zero, theme.ButtonText);
			RectTransform tRt = titleTxt.GetComponent<RectTransform>();
			tRt.anchorMin = new Vector2(0.04f, 0.915f);
			tRt.anchorMax = new Vector2(0.84f, 0.975f);
			tRt.offsetMin = Vector2.zero;
			tRt.offsetMax = Vector2.zero;
			titleTxt.fontStyle = FontStyles.Bold;
			titleTxt.alignment = TextAlignmentOptions.MidlineLeft;

			GameObject closeBtn = CreateHubButton(card.transform, "CloseBtn", "X", Vector2.zero, Vector2.zero, Vector2.zero, CloseCosmeticsModal);
			RectTransform cbRt = closeBtn.GetComponent<RectTransform>();
			cbRt.anchorMin = new Vector2(0.86f, 0.92f);
			cbRt.anchorMax = new Vector2(0.96f, 0.97f);
			cbRt.offsetMin = Vector2.zero;
			cbRt.offsetMax = Vector2.zero;

			GameObject scrollObj = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
			scrollObj.transform.SetParent(card.transform, false);
			RectTransform srRect = scrollObj.GetComponent<RectTransform>();
			srRect.anchorMin = new Vector2(0.04f, 0.03f);
			srRect.anchorMax = new Vector2(0.96f, 0.89f);
			srRect.offsetMin = Vector2.zero;
			srRect.offsetMax = Vector2.zero;
			scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

			GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
			viewport.transform.SetParent(scrollObj.transform, false);
			StretchFull(viewport.GetComponent<RectTransform>());
			viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
			viewport.GetComponent<Image>().raycastTarget = false;

			GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			content.transform.SetParent(viewport.transform, false);
			RectTransform cRect = content.GetComponent<RectTransform>();
			cRect.anchorMin = new Vector2(0f, 1f);
			cRect.anchorMax = new Vector2(1f, 1f);
			cRect.pivot = new Vector2(0.5f, 1f);
			cRect.offsetMin = Vector2.zero;
			cRect.offsetMax = Vector2.zero;
			VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
			vlg.spacing = 12f;
			vlg.padding = new RectOffset(8, 8, 8, 20);
			vlg.childControlWidth = true;
			vlg.childControlHeight = true;
			vlg.childForceExpandWidth = true;
			vlg.childForceExpandHeight = false;
			content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
			sr.viewport = viewport.GetComponent<RectTransform>();
			sr.content = cRect;
			sr.horizontal = false;
			sr.vertical = true;
			sr.movementType = ScrollRect.MovementType.Elastic;
			sr.scrollSensitivity = 36f;

			_cosmeticsListContainer = cRect;
			_cosmeticsModal.SetActive(false);
		}

		private void OpenCosmeticsModal()
		{
			if (_cosmeticsModal == null) return;
			StatsSaveService.EvaluateAchievements();
			RefreshCosmeticsModalUI();
			_cosmeticsModal.transform.SetAsLastSibling();
			_cosmeticsModal.SetActive(true);
		}

		private void CloseCosmeticsModal()
		{
			if (_cosmeticsModal != null) _cosmeticsModal.SetActive(false);
			if (_friendProfileModal != null && _friendProfileModal.activeSelf && _isViewingOwnProfile)
				OpenMyProfileModal();
		}

		private void RefreshCosmeticsModalUI()
		{
			if (_cosmeticsListContainer == null) return;
			for (int i = _cosmeticsListContainer.childCount - 1; i >= 0; i--)
				Destroy(_cosmeticsListContainer.GetChild(i).gameObject);

			bool tr = ThemeManager.IsTurkish;
			ThemePalette theme = ThemeManager.CurrentTheme;

			void AddHeader(string title)
			{
				GameObject hdr = new GameObject("Hdr", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
				hdr.transform.SetParent(_cosmeticsListContainer, false);
				hdr.GetComponent<LayoutElement>().preferredHeight = 42f;
				TextMeshProUGUI ht = hdr.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) ht.font = _sharedFont;
				ht.text = title;
				ht.fontSize = 24f;
				ht.fontStyle = FontStyles.Bold;
				ht.color = theme.AccentText;
				ht.alignment = TextAlignmentOptions.MidlineLeft;
			}

			void AddCosmeticRow(StatsSaveService.CosmeticDef def, bool isFrame, bool unlocked, bool equipped)
			{
				GameObject row = new GameObject($"Cos_{def.id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(LayoutElement));
				row.transform.SetParent(_cosmeticsListContainer, false);
				row.GetComponent<LayoutElement>().preferredHeight = 96f;
				RoundedSpriteProvider.Apply(row.GetComponent<Image>(),
					equipped ? new Color(0.24f, 0.21f, 0.14f, 1f) : (unlocked ? theme.ButtonBg : new Color(0.11f, 0.12f, 0.17f, 0.72f)), 14);
				Outline ol = row.GetComponent<Outline>();
				ol.effectColor = equipped
					? theme.AccentText
					: (unlocked ? theme.ButtonBorder : new Color(0.32f, 0.34f, 0.42f, 0.55f));
				ol.effectDistance = new Vector2(equipped ? 3f : 1.5f, equipped ? 3f : 1.5f);

				TextMeshProUGUI nameTxt = CreateTextLabel(row.transform, "Name", tr ? def.trName : def.enName, 24f,
					new Vector2(0.36f, 0.66f), new Vector2(480f, 36f), unlocked ? def.color : new Color(0.65f, 0.67f, 0.74f, 0.62f));
				nameTxt.fontStyle = FontStyles.Bold;
				nameTxt.alignment = TextAlignmentOptions.MidlineLeft;

				TextMeshProUGUI reqTxt = CreateTextLabel(row.transform, "Req", tr ? def.trReq : def.enReq, 18f,
					new Vector2(0.36f, 0.30f), new Vector2(480f, 32f), unlocked ? theme.ButtonText : new Color(0.55f, 0.58f, 0.66f, 0.60f));
				reqTxt.alignment = TextAlignmentOptions.MidlineLeft;

				if (unlocked)
				{
					string cid = def.id;
					GameObject btn = CreateHubButton(row.transform, "UseBtn",
						equipped ? (tr ? "SEÇİLİ" : "EQUIPPED") : (tr ? "SEÇ" : "EQUIP"),
						new Vector2(0.84f, 0.5f), Vector2.zero, new Vector2(180f, 56f), () =>
						{
							if (isFrame) StatsSaveService.Data.selectedFrameId = cid;
							else StatsSaveService.Data.selectedTitleId = cid;
							StatsSaveService.Save();
							RefreshCosmeticsModalUI();
							if (OnlineConfig.IsConfigured)
								_ = SupabaseOnlineService.UpsertMyProfileAsync();
						});
					if (equipped) btn.GetComponent<Image>().color = new Color(0.24f, 0.52f, 0.34f, 1f);
				}
				else
				{
					CreateTextLabel(row.transform, "Lock", tr ? "KİLİTLİ" : "LOCKED", 19f,
						new Vector2(0.84f, 0.5f), new Vector2(160f, 44f), new Color(0.65f, 0.65f, 0.70f, 0.75f)).fontStyle = FontStyles.Bold;
				}
			}

			AddHeader(tr ? "PROFİL UNVANLARI" : "PROFILE TITLES");
			string curTitle = string.IsNullOrEmpty(StatsSaveService.Data.selectedTitleId) ? "none" : StatsSaveService.Data.selectedTitleId;
			foreach (var t in StatsSaveService.AllTitles)
				AddCosmeticRow(t, false, StatsSaveService.IsTitleUnlocked(t.id), curTitle == t.id);

			AddHeader(tr ? "SATIR FLAMALARI (ARKADAŞ & SIRALAMA)" : "ROW BANNERS (FRIENDS & LEADERBOARD)");
			string curBanner = string.IsNullOrEmpty(StatsSaveService.Data.selectedBannerId) ? "default" : StatsSaveService.Data.selectedBannerId;
			foreach (var b in StatsSaveService.AllBanners)
			{
				bool bUnlocked = StatsSaveService.IsBannerUnlocked(b.id);
				bool bEquipped = curBanner == b.id;
				GameObject row = new GameObject($"Ban_{b.id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(LayoutElement));
				row.transform.SetParent(_cosmeticsListContainer, false);
				row.GetComponent<LayoutElement>().preferredHeight = 96f;
				Image banImg = row.GetComponent<Image>();
				Sprite banArt = bUnlocked ? BannerArtProvider.GetBannerSprite(b.id) : null;
				if (banArt != null)
				{
					banImg.sprite = banArt;
					banImg.type = Image.Type.Simple;
					banImg.color = Color.white;
				}
				else
				{
					RoundedSpriteProvider.Apply(banImg, bUnlocked ? b.bgColor : new Color(0.11f, 0.12f, 0.17f, 0.72f), 14);
				}
				Outline ol = row.GetComponent<Outline>();
				ol.effectColor = bUnlocked ? b.borderColor : new Color(0.32f, 0.34f, 0.42f, 0.55f);
				ol.effectDistance = new Vector2(bEquipped ? 3.5f : 1.5f, bEquipped ? 3.5f : 1.5f);

				TextMeshProUGUI nameTxt = CreateTextLabel(row.transform, "Name", tr ? b.trName : b.enName, 24f,
					new Vector2(0.36f, 0.66f), new Vector2(480f, 36f), bUnlocked ? Color.white : new Color(0.65f, 0.67f, 0.74f, 0.62f));
				nameTxt.fontStyle = FontStyles.Bold;
				nameTxt.alignment = TextAlignmentOptions.MidlineLeft;

				TextMeshProUGUI reqTxt = CreateTextLabel(row.transform, "Req", tr ? b.trReq : b.enReq, 18f,
					new Vector2(0.36f, 0.30f), new Vector2(480f, 32f), bUnlocked ? b.borderColor : new Color(0.55f, 0.58f, 0.66f, 0.60f));
				reqTxt.alignment = TextAlignmentOptions.MidlineLeft;

				if (bUnlocked)
				{
					string bid = b.id;
					GameObject btn = CreateHubButton(row.transform, "UseBtn",
						bEquipped ? (tr ? "SEÇİLİ" : "EQUIPPED") : (tr ? "SEÇ" : "EQUIP"),
						new Vector2(0.84f, 0.5f), Vector2.zero, new Vector2(180f, 56f), () =>
						{
							StatsSaveService.Data.selectedBannerId = bid;
							StatsSaveService.Save();
							RefreshCosmeticsModalUI();
							if (OnlineConfig.IsConfigured)
								_ = SupabaseOnlineService.UpsertMyProfileAsync();
						});
					if (bEquipped) btn.GetComponent<Image>().color = new Color(0.24f, 0.52f, 0.34f, 1f);
				}
				else
				{
					CreateTextLabel(row.transform, "Lock", tr ? "KİLİTLİ" : "LOCKED", 19f,
						new Vector2(0.84f, 0.5f), new Vector2(160f, 44f), new Color(0.65f, 0.65f, 0.70f, 0.75f)).fontStyle = FontStyles.Bold;
				}
			}
		}

		private void EnqueueAchievementToasts(System.Collections.Generic.List<string> ids)
		{
			if (ids == null || ids.Count == 0) return;
			for (int i = 0; i < ids.Count; i++)
				_achievementToastQueue.Enqueue(ids[i]);
			if (!_achievementToastRunning && gameObject.activeInHierarchy)
				StartCoroutine(PlayAchievementToastQueue());
		}

		private void EnsureAchievementToastBuilt()
		{
			if (_achievementToastObj != null || _canvasRoot == null) return;
			_achievementToastObj = new GameObject("AchievementToast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			_achievementToastObj.transform.SetParent(_canvasRoot, false);
			_achievementToastRect = _achievementToastObj.GetComponent<RectTransform>();
			_achievementToastRect.anchorMin = new Vector2(0.5f, 1f);
			_achievementToastRect.anchorMax = new Vector2(0.5f, 1f);
			_achievementToastRect.pivot = new Vector2(0.5f, 1f);
			_achievementToastRect.sizeDelta = new Vector2(760f, 118f);
			_achievementToastRect.anchoredPosition = new Vector2(0f, 180f);

			RoundedSpriteProvider.Apply(_achievementToastObj.GetComponent<Image>(), new Color(0.10f, 0.12f, 0.20f, 0.96f), 20);
			_achievementToastOutline = _achievementToastObj.GetComponent<Outline>();
			_achievementToastOutline.effectColor = new Color(0.98f, 0.78f, 0.24f, 1f);
			_achievementToastOutline.effectDistance = new Vector2(3f, 3f);

			GameObject ico = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			ico.transform.SetParent(_achievementToastObj.transform, false);
			RectTransform irt = ico.GetComponent<RectTransform>();
			irt.anchorMin = new Vector2(0.09f, 0.5f);
			irt.anchorMax = new Vector2(0.09f, 0.5f);
			irt.sizeDelta = new Vector2(78f, 78f);
			_achievementToastIcon = ico.GetComponent<Image>();
			_achievementToastIcon.preserveAspect = true;

			_achievementToastSub = CreateTextLabel(_achievementToastObj.transform, "Sub", "", 20f,
				new Vector2(0.56f, 0.70f), new Vector2(560f, 34f), new Color(0.98f, 0.80f, 0.30f, 1f));
			_achievementToastSub.fontStyle = FontStyles.Bold;
			_achievementToastSub.alignment = TextAlignmentOptions.MidlineLeft;

			_achievementToastTitle = CreateTextLabel(_achievementToastObj.transform, "Title", "", 28f,
				new Vector2(0.56f, 0.32f), new Vector2(560f, 44f), Color.white);
			_achievementToastTitle.fontStyle = FontStyles.Bold;
			_achievementToastTitle.alignment = TextAlignmentOptions.MidlineLeft;
			_achievementToastTitle.enableAutoSizing = true;
			_achievementToastTitle.fontSizeMin = 18f;
			_achievementToastTitle.fontSizeMax = 28f;

			_achievementToastObj.SetActive(false);
		}

		private System.Collections.IEnumerator PlayAchievementToastQueue()
		{
			_achievementToastRunning = true;
			EnsureAchievementToastBuilt();
			while (_achievementToastQueue.Count > 0 && _achievementToastObj != null)
			{
				string badgeId = _achievementToastQueue.Dequeue();
				bool tr = ThemeManager.IsTurkish;
				_achievementToastIcon.sprite = BadgeIconProvider.GetIcon(badgeId);
				_achievementToastOutline.effectColor = BadgeIconProvider.GetBadgeColor(badgeId);
				_achievementToastSub.text = tr ? "YENİ BAŞARIM AÇILDI!" : "NEW ACHIEVEMENT UNLOCKED!";
				_achievementToastTitle.text = StatsSaveService.GetBadgeDisplayTitle(badgeId, tr);

				_achievementToastObj.transform.SetAsLastSibling();
				_achievementToastObj.SetActive(true);
				_achievementToastRect.anchoredPosition = new Vector2(0f, 180f);
				if (StatsSaveService.Data.soundEnabled) SoundManager.PlayWin();

				_achievementToastRect.DOKill();
				_achievementToastRect.DOAnchorPosY(-96f, 0.42f).SetEase(Ease.OutBack).SetUpdate(true);
				yield return new WaitForSecondsRealtime(2.8f);
				_achievementToastRect.DOAnchorPosY(180f, 0.32f).SetEase(Ease.InBack).SetUpdate(true);
				yield return new WaitForSecondsRealtime(0.36f);
			}
			if (_achievementToastObj != null) _achievementToastObj.SetActive(false);
			_achievementToastRunning = false;
		}

		private async void ShowSocialPanel(bool fromDaily)
		{
			_socialOpenedFromDaily = fromDaily;
			HideAllPanels();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(true);
			RefreshSocialThemeColors();
			RefreshFriendsModalUI();
			if (_socialPanelRect != null) _socialPanelRect.anchoredPosition = Vector2.zero;
			if (_accountCardRect != null) _accountCardRect.anchoredPosition = Vector2.zero;
			if (_socialPanel != null) _socialPanel.SetActive(true);

			if (OnlineConfig.IsConfigured)
			{
				if (_friendsStatusText != null)
					_friendsStatusText.text = ThemeManager.IsTurkish ? "Güncelleniyor..." : "Syncing...";
				await SupabaseOnlineService.FetchSocialStateAsync();
				RefreshFriendsModalUI();
				if (_friendsStatusText != null)
					_friendsStatusText.text = string.Empty;
			}
		}

		private void BuildAccountModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_accountModal = new GameObject("AccountModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			_accountModal.transform.SetParent(parent, false);
			RectTransform modRect = _accountModal.GetComponent<RectTransform>();
			modRect.anchorMin = Vector2.zero;
			modRect.anchorMax = Vector2.one;
			modRect.offsetMin = new Vector2(-300f, -400f);
			modRect.offsetMax = new Vector2(300f, 400f);
			_accountModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.84f);

			GameObject card = new GameObject("AccountCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			card.transform.SetParent(_accountModal.transform, false);
			RectTransform cardRect = card.GetComponent<RectTransform>();
			cardRect.anchorMin = new Vector2(0.5f, 0.5f);
			cardRect.anchorMax = new Vector2(0.5f, 0.5f);
			cardRect.sizeDelta = new Vector2(820f, 780f);
			_accountCardRect = cardRect;
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 24);
			Outline col = card.GetComponent<Outline>();
			col.effectColor = theme.ButtonBorder;
			col.effectDistance = new Vector2(3f, 3f);

			_accTitleText = CreateTextLabel(card.transform, "AccTitle", tr ? "GİRİŞ YAP" : "SIGN IN", 36f,
				new Vector2(0.50f, 0.92f), new Vector2(440f, 56f), theme.AccentText);
			GameObject accKbBtn = CreateHubButton(card.transform, "AccKbBtn", tr ? "Klavye" : "Keys",
				new Vector2(0.13f, 0.92f), Vector2.zero, new Vector2(130f, 58f), () => ToggleVirtualKeyboard(_accountEmailInput));
			TextMeshProUGUI akbTxt = accKbBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			if (akbTxt != null) { akbTxt.enableAutoSizing = true; akbTxt.fontSizeMin = 13f; akbTxt.fontSizeMax = 19f; }
			CreateHubButton(card.transform, "AccCloseBtn", "X",
				new Vector2(0.92f, 0.92f), Vector2.zero, new Vector2(68f, 68f), CloseAccountModal);

			// 0. Giriş Yap Görünümü
			_accMainGroup = new GameObject("AccMainGroup", typeof(RectTransform));
			_accMainGroup.transform.SetParent(card.transform, false);
			StretchFull(_accMainGroup.GetComponent<RectTransform>());

			CreateTextLabel(_accMainGroup.transform, "AccInfo", tr
				? "Mevcut hesabına giriş yap veya yeni hesap oluştur."
				: "Sign in to your account or create a new one.",
				21f, new Vector2(0.5f, 0.80f), new Vector2(660f, 54f), theme.ButtonText).textWrappingMode = TextWrappingModes.Normal;

			_accountEmailInput = CreateModalInputField(_accMainGroup.transform, "AccEmail", tr ? "E-posta..." : "Email...",
				new Vector2(0.5f, 0.68f), new Vector2(640f, 66f));
			_accountEmailInput.contentType = TMP_InputField.ContentType.EmailAddress;

			_accountPasswordInput = CreateModalInputField(_accMainGroup.transform, "AccPass", tr ? "Şifre..." : "Password...",
				new Vector2(0.45f, 0.56f), new Vector2(552f, 66f));
			_accountPasswordInput.contentType = TMP_InputField.ContentType.Password;
			CreatePasswordEyeButton(_accMainGroup.transform, _accountPasswordInput, new Vector2(0.84f, 0.56f), new Vector2(72f, 66f));

			CreateHubButton(_accMainGroup.transform, "AccLoginBtn", tr ? "Giriş Yap" : "Sign In",
				new Vector2(0.5f, 0.33f), Vector2.zero, new Vector2(400f, 68f), async () =>
				{
					if (_accountModalStatusText != null)
						_accountModalStatusText.text = ThemeManager.IsTurkish ? "Giriş yapılıyor..." : "Signing in...";
					var (ok, msg) = await SupabaseOnlineService.SignInWithEmailAsync(
						_accountEmailInput.text, _accountPasswordInput.text, ThemeManager.IsTurkish);
					if (_accountModalStatusText != null)
						_accountModalStatusText.text = msg;
					if (ok)
					{
						RefreshFriendsModalUI();
						CloseAccountModal();
					}
				});

			CreateHubButton(_accMainGroup.transform, "AccGoRegisterBtn", tr ? "Hesabın yok mu? Kayıt Ol" : "No account? Sign Up",
				new Vector2(0.5f, 0.21f), Vector2.zero, new Vector2(400f, 58f), () =>
				{
					if (_regEmailInput != null && _accountEmailInput != null && !string.IsNullOrEmpty(_accountEmailInput.text))
						_regEmailInput.text = _accountEmailInput.text;
					if (_accountModalStatusText != null) _accountModalStatusText.text = string.Empty;
					SwitchAccountView(1);
				});

			CreateHubButton(_accMainGroup.transform, "AccForgotBtn", tr ? "Şifremi Unuttum" : "Forgot Password",
				new Vector2(0.28f, 0.10f), Vector2.zero, new Vector2(280f, 56f), () =>
				{
					if (_accForgotEmailInput != null && _accountEmailInput != null)
						_accForgotEmailInput.text = _accountEmailInput.text;
					if (_accountModalStatusText != null) _accountModalStatusText.text = string.Empty;
					SwitchAccountView(3);
				});

			CreateHubButton(_accMainGroup.transform, "AccGuestBtn", tr ? "Anonim Devam Et" : "Continue as Guest",
				new Vector2(0.72f, 0.10f), Vector2.zero, new Vector2(280f, 56f), CloseAccountModal);

			// 1. Kayıt Ol Görünümü (Çift Şifre + Göz İkonu)
			_accRegisterGroup = new GameObject("AccRegisterGroup", typeof(RectTransform));
			_accRegisterGroup.transform.SetParent(card.transform, false);
			StretchFull(_accRegisterGroup.GetComponent<RectTransform>());

			CreateTextLabel(_accRegisterGroup.transform, "RegInfo", tr
				? "Anonim ilerlemen yeni hesabına bağlanır."
				: "Your guest progress will be linked to your new account.",
				20f, new Vector2(0.5f, 0.82f), new Vector2(660f, 44f), theme.ButtonText).textWrappingMode = TextWrappingModes.Normal;

			_regEmailInput = CreateModalInputField(_accRegisterGroup.transform, "RegEmail", tr ? "E-posta..." : "Email...",
				new Vector2(0.5f, 0.72f), new Vector2(640f, 62f));
			_regEmailInput.contentType = TMP_InputField.ContentType.EmailAddress;

			_regPasswordInput = CreateModalInputField(_accRegisterGroup.transform, "RegPass", tr ? "Şifre (min 6)..." : "Password (min 6)...",
				new Vector2(0.45f, 0.61f), new Vector2(552f, 62f));
			_regPasswordInput.contentType = TMP_InputField.ContentType.Password;
			CreatePasswordEyeButton(_accRegisterGroup.transform, _regPasswordInput, new Vector2(0.84f, 0.61f), new Vector2(72f, 62f));

			_regPasswordConfirmInput = CreateModalInputField(_accRegisterGroup.transform, "RegPassConfirm", tr ? "Şifreyi tekrar gir..." : "Repeat password...",
				new Vector2(0.45f, 0.50f), new Vector2(552f, 62f));
			_regPasswordConfirmInput.contentType = TMP_InputField.ContentType.Password;
			CreatePasswordEyeButton(_accRegisterGroup.transform, _regPasswordConfirmInput, new Vector2(0.84f, 0.50f), new Vector2(72f, 62f));

			CreateHubButton(_accRegisterGroup.transform, "AccRegisterBtn", tr ? "Kayıt Ol" : "Sign Up",
				new Vector2(0.5f, 0.30f), Vector2.zero, new Vector2(400f, 68f), async () =>
				{
					string p1 = _regPasswordInput != null ? _regPasswordInput.text : string.Empty;
					string p2 = _regPasswordConfirmInput != null ? _regPasswordConfirmInput.text : string.Empty;
					if (p1 != p2)
					{
						if (_accountModalStatusText != null)
							_accountModalStatusText.text = ThemeManager.IsTurkish ? "Şifreler eşleşmiyor!" : "Passwords do not match!";
						return;
					}

					if (_accountModalStatusText != null)
						_accountModalStatusText.text = ThemeManager.IsTurkish ? "İşleniyor..." : "Working...";
					string regEmail = _regEmailInput != null ? _regEmailInput.text : string.Empty;
					var (ok, needsOtp, isUpgrade, msg) = await SupabaseOnlineService.RegisterOrUpgradeAccountAsync(
						regEmail, p1, ThemeManager.IsTurkish);
					if (_accountModalStatusText != null)
						_accountModalStatusText.text = msg;
					if (ok && needsOtp)
					{
						_accPendingEmail = regEmail;
						_accPendingUpgrade = isUpgrade;
						SwitchAccountView(2);
					}
					else if (ok)
					{
						RefreshFriendsModalUI();
						CloseAccountModal();
					}
				});

			CreateHubButton(_accRegisterGroup.transform, "AccBackToLoginBtn", tr ? "Zaten hesabın var mı? Giriş Yap" : "Already have an account? Sign In",
				new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(440f, 58f), () =>
				{
					if (_accountModalStatusText != null) _accountModalStatusText.text = string.Empty;
					SwitchAccountView(0);
				});

			// 2. OTP Doğrulama Görünümü
			_accOtpGroup = new GameObject("AccOtpGroup", typeof(RectTransform));
			_accOtpGroup.transform.SetParent(card.transform, false);
			StretchFull(_accOtpGroup.GetComponent<RectTransform>());

			CreateTextLabel(_accOtpGroup.transform, "OtpInfo", tr
				? "E-postana gelen doğrulama kodunu aşağıya gir."
				: "Enter the verification code sent to your email.",
				22f, new Vector2(0.5f, 0.76f), new Vector2(620f, 70f), theme.ButtonText).textWrappingMode = TextWrappingModes.Normal;

			_accOtpInput = CreateModalInputField(_accOtpGroup.transform, "OtpCodeInput", tr ? "Doğrulama kodu..." : "Verification code...",
				new Vector2(0.5f, 0.60f), new Vector2(420f, 70f));
			_accOtpInput.contentType = TMP_InputField.ContentType.IntegerNumber;

			CreateHubButton(_accOtpGroup.transform, "OtpVerifyBtn", tr ? "Doğrula" : "Verify",
				new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(320f, 70f), async () =>
				{
					if (_accountModalStatusText != null)
						_accountModalStatusText.text = ThemeManager.IsTurkish ? "Doğrulanıyor..." : "Verifying...";
					string targetEmail = !string.IsNullOrEmpty(_accPendingEmail) ? _accPendingEmail : (_regEmailInput != null ? _regEmailInput.text : string.Empty);
					var (ok, msg) = await SupabaseOnlineService.VerifyEmailOtpAsync(
						targetEmail, _accOtpInput.text, _accPendingUpgrade, ThemeManager.IsTurkish);
					if (_accountModalStatusText != null)
						_accountModalStatusText.text = msg;
					if (ok)
					{
						RefreshFriendsModalUI();
						CloseAccountModal();
					}
				});

			CreateHubButton(_accOtpGroup.transform, "OtpResendBtn", tr ? "Kodu Tekrar Gönder" : "Resend Code",
				new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(320f, 58f), async () =>
				{
					string targetEmail = !string.IsNullOrEmpty(_accPendingEmail) ? _accPendingEmail : (_regEmailInput != null ? _regEmailInput.text : string.Empty);
					var (_, msg) = await SupabaseOnlineService.ResendEmailOtpAsync(
						targetEmail, _accPendingUpgrade, ThemeManager.IsTurkish);
					if (_accountModalStatusText != null)
						_accountModalStatusText.text = msg;
				});

			CreateHubButton(_accOtpGroup.transform, "OtpBackBtn", tr ? "Geri" : "Back",
				new Vector2(0.5f, 0.11f), Vector2.zero, new Vector2(240f, 58f), () => SwitchAccountView(1));

			// 3. Şifremi Unuttum (Recovery OTP) Görünümü
			_accForgotGroup = new GameObject("AccForgotGroup", typeof(RectTransform));
			_accForgotGroup.transform.SetParent(card.transform, false);
			StretchFull(_accForgotGroup.GetComponent<RectTransform>());

			_accForgotEmailInput = CreateModalInputField(_accForgotGroup.transform, "ForgotEmail", tr ? "Kayıtlı e-posta..." : "Registered email...",
				new Vector2(0.36f, 0.74f), new Vector2(400f, 62f));
			_accForgotEmailInput.contentType = TMP_InputField.ContentType.EmailAddress;
			CreateHubButton(_accForgotGroup.transform, "ForgotSendBtn", tr ? "Kod Gönder" : "Send Code",
				new Vector2(0.80f, 0.74f), Vector2.zero, new Vector2(200f, 62f), async () =>
				{
					var (_, msg) = await SupabaseOnlineService.SendPasswordRecoveryAsync(_accForgotEmailInput.text, ThemeManager.IsTurkish);
					if (_accountModalStatusText != null)
						_accountModalStatusText.text = msg;
				});

			_accForgotCodeInput = CreateModalInputField(_accForgotGroup.transform, "ForgotCode", tr ? "Doğrulama kodu..." : "Verification code...",
				new Vector2(0.5f, 0.62f), new Vector2(640f, 62f));
			_accForgotCodeInput.contentType = TMP_InputField.ContentType.IntegerNumber;

			_accForgotNewPassInput = CreateModalInputField(_accForgotGroup.transform, "ForgotNewPass", tr ? "Yeni şifre (min 6)..." : "New password (min 6)...",
				new Vector2(0.45f, 0.50f), new Vector2(552f, 62f));
			_accForgotNewPassInput.contentType = TMP_InputField.ContentType.Password;
			CreatePasswordEyeButton(_accForgotGroup.transform, _accForgotNewPassInput, new Vector2(0.84f, 0.50f), new Vector2(72f, 62f));

			CreateHubButton(_accForgotGroup.transform, "ForgotConfirmBtn", tr ? "Şifreyi Güncelle" : "Update Password",
				new Vector2(0.5f, 0.27f), Vector2.zero, new Vector2(340f, 68f), async () =>
				{
					if (_accountModalStatusText != null)
						_accountModalStatusText.text = ThemeManager.IsTurkish ? "Güncelleniyor..." : "Updating...";
					var (ok, msg) = await SupabaseOnlineService.CompletePasswordRecoveryAsync(
						_accForgotEmailInput.text, _accForgotCodeInput.text, _accForgotNewPassInput.text, ThemeManager.IsTurkish);
					if (_accountModalStatusText != null)
						_accountModalStatusText.text = msg;
					if (ok)
					{
						RefreshFriendsModalUI();
						CloseAccountModal();
					}
				});

			CreateHubButton(_accForgotGroup.transform, "ForgotBackBtn", tr ? "Geri" : "Back",
				new Vector2(0.5f, 0.13f), Vector2.zero, new Vector2(240f, 60f), () => SwitchAccountView(0));

			_accountModalStatusText = CreateTextLabel(card.transform, "AccStatus", "", 22f,
				new Vector2(0.5f, 0.44f), new Vector2(660f, 44f), theme.AccentText);

			SwitchAccountView(0);
			_accountModal.SetActive(false);
		}

		private void SwitchAccountView(int viewIndex)
		{
			if (_accMainGroup != null) _accMainGroup.SetActive(viewIndex == 0);
			if (_accRegisterGroup != null) _accRegisterGroup.SetActive(viewIndex == 1);
			if (_accOtpGroup != null) _accOtpGroup.SetActive(viewIndex == 2);
			if (_accForgotGroup != null) _accForgotGroup.SetActive(viewIndex == 3);

			if (_accTitleText != null)
			{
				bool tr = ThemeManager.IsTurkish;
				_accTitleText.text = viewIndex switch
				{
					1 => (tr ? "KAYIT OL" : "SIGN UP"),
					2 => (tr ? "E-POSTA DOĞRULAMA" : "VERIFY EMAIL"),
					3 => (tr ? "ŞİFRE YENİLE" : "RESET PASSWORD"),
					_ => (tr ? "GİRİŞ YAP" : "SIGN IN")
				};
			}
		}

		private void BuildNicknameModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_nicknameModal = new GameObject("NicknameModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_nicknameModal.transform.SetParent(parent, false);
			RectTransform modRect = _nicknameModal.GetComponent<RectTransform>();
			modRect.anchorMin = Vector2.zero;
			modRect.anchorMax = Vector2.one;
			modRect.offsetMin = new Vector2(-300f, -400f);
			modRect.offsetMax = new Vector2(300f, 400f);
			_nicknameModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.80f);
			_nicknameModal.GetComponent<Button>().onClick.AddListener(() => _nicknameModal.SetActive(false));

			GameObject card = new GameObject("NicknameCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			card.transform.SetParent(_nicknameModal.transform, false);
			RectTransform cardRect = card.GetComponent<RectTransform>();
			cardRect.anchorMin = new Vector2(0.5f, 0.5f);
			cardRect.anchorMax = new Vector2(0.5f, 0.5f);
			cardRect.sizeDelta = new Vector2(740f, 430f);
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 24);
			Outline col = card.GetComponent<Outline>();
			col.effectColor = theme.ButtonBorder;
			col.effectDistance = new Vector2(3f, 3f);

			CreateLabel(card.transform, "NickTitle", tr ? "KULLANICI ADINI DEĞİŞTİR" : "CHANGE NICKNAME", 30f,
				new Vector2(0.55f, 0.84f), new Vector2(500f, 52f), theme.AccentText);
			GameObject nickKbBtn = CreateHubButton(card.transform, "NickKbBtn", tr ? "Klavye" : "Keys",
				new Vector2(0.13f, 0.84f), Vector2.zero, new Vector2(124f, 52f), () => ToggleVirtualKeyboard(_nicknameInput));
			TextMeshProUGUI nkbTxt = nickKbBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			if (nkbTxt != null) { nkbTxt.enableAutoSizing = true; nkbTxt.fontSizeMin = 13f; nkbTxt.fontSizeMax = 19f; }

			_nicknameInput = CreateModalInputField(card.transform, "NicknameInput", tr ? "Yeni kullanıcı adı..." : "New nickname...",
				new Vector2(0.5f, 0.58f), new Vector2(580f, 68f));

			_nicknameModalStatusText = CreateTextLabel(card.transform, "NickStatus", "", 21f,
				new Vector2(0.5f, 0.40f), new Vector2(620f, 40f), theme.AccentText);

			CreateHubButton(card.transform, "SaveNickBtn", tr ? "Kaydet" : "Save",
				new Vector2(0.30f, 0.20f), Vector2.zero, new Vector2(260f, 66f), async () =>
				{
					if (OnlineProfileService.TryUpdateNickname(_nicknameInput.text, out string err, ThemeManager.IsTurkish))
					{
						RefreshFriendsModalUI();
						if (_nicknameModalStatusText != null)
							_nicknameModalStatusText.text = ThemeManager.IsTurkish ? "Kaydediliyor..." : "Saving...";
						bool synced = await SupabaseOnlineService.UpsertMyProfileAsync();
						if (_friendsStatusText != null)
							_friendsStatusText.text = synced
								? (ThemeManager.IsTurkish ? "İsim sunucuya kaydedildi!" : "Nickname synced!")
								: (ThemeManager.IsTurkish ? "İsim yerelde kaydedildi." : "Saved locally.");
						_nicknameModal.SetActive(false);
					}
					else if (_nicknameModalStatusText != null)
					{
						_nicknameModalStatusText.text = err;
					}
				});

			CreateHubButton(card.transform, "CancelNickBtn", tr ? "İptal" : "Cancel",
				new Vector2(0.70f, 0.20f), Vector2.zero, new Vector2(260f, 66f), () => _nicknameModal.SetActive(false));

			_nicknameModal.SetActive(false);
		}

		private void BuildDeleteAccountConfirmModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_deleteAccountConfirmModal = new GameObject("DeleteAccConfirmModal", typeof(RectTransform), typeof(Image), typeof(Button));
			_deleteAccountConfirmModal.transform.SetParent(parent, false);
			RectTransform mr = _deleteAccountConfirmModal.GetComponent<RectTransform>();
			mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one;
			mr.offsetMin = new Vector2(-300f, -400f); mr.offsetMax = new Vector2(300f, 400f);
			_deleteAccountConfirmModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
			_deleteAccountConfirmModal.GetComponent<Button>().onClick.AddListener(() => _deleteAccountConfirmModal.SetActive(false));

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(Outline));
			card.transform.SetParent(_deleteAccountConfirmModal.transform, false);
			RectTransform cr = card.GetComponent<RectTransform>();
			cr.anchorMin = new Vector2(0.5f, 0.5f); cr.anchorMax = new Vector2(0.5f, 0.5f);
			cr.sizeDelta = new Vector2(680f, 420f);
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 22);
			card.GetComponent<Outline>().effectColor = theme.ButtonBorder;
			card.GetComponent<Outline>().effectDistance = new Vector2(3f, 3f);

			CreateLabel(card.transform, "Title", tr ? "HESABI SİL?" : "DELETE ACCOUNT?", 34f,
				new Vector2(0.5f, 0.80f), new Vector2(580f, 56f), new Color(0.95f, 0.45f, 0.45f, 1f));
			CreateTextLabel(card.transform, "Body", tr
				? "Hesabın, arkadaşların ve sunucudaki tüm günlük skorların kalıcı olarak silinecek."
				: "Your account, friends, and server daily scores will be permanently deleted.",
				22f, new Vector2(0.5f, 0.50f), new Vector2(580f, 120f), theme.ButtonText).textWrappingMode = TextWrappingModes.Normal;

			GameObject yesBtn = CreateHubButton(card.transform, "ConfirmDelBtn", tr ? "Evet, Sil" : "Yes, Delete",
				new Vector2(0.30f, 0.18f), Vector2.zero, new Vector2(230f, 68f), async () =>
				{
					var (_, msg) = await SupabaseOnlineService.DeleteMyAccountAsync(ThemeManager.IsTurkish);
					_deleteAccountConfirmModal.SetActive(false);
					RefreshFriendsModalUI();
					if (_friendsStatusText != null) _friendsStatusText.text = msg;
				});
			yesBtn.GetComponent<Image>().color = new Color(0.62f, 0.18f, 0.20f, 1f);

			CreateHubButton(card.transform, "CancelDelBtn", tr ? "Vazgeç" : "Cancel",
				new Vector2(0.70f, 0.18f), Vector2.zero, new Vector2(230f, 68f), () => _deleteAccountConfirmModal.SetActive(false));

			_deleteAccountConfirmModal.SetActive(false);
		}

		private void BuildPrivacyModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_privacyModal = new GameObject("PrivacyModal", typeof(RectTransform), typeof(Image), typeof(Button));
			_privacyModal.transform.SetParent(parent, false);
			RectTransform mr = _privacyModal.GetComponent<RectTransform>();
			mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one;
			mr.offsetMin = new Vector2(-300f, -400f); mr.offsetMax = new Vector2(300f, 400f);
			_privacyModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
			_privacyModal.GetComponent<Button>().onClick.AddListener(() => _privacyModal.SetActive(false));

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(Outline));
			card.transform.SetParent(_privacyModal.transform, false);
			RectTransform cr = card.GetComponent<RectTransform>();
			cr.anchorMin = new Vector2(0.5f, 0.5f); cr.anchorMax = new Vector2(0.5f, 0.5f);
			cr.sizeDelta = new Vector2(720f, 560f);
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 22);
			card.GetComponent<Outline>().effectColor = theme.ButtonBorder;
			card.GetComponent<Outline>().effectDistance = new Vector2(3f, 3f);

			CreateLabel(card.transform, "Title", tr ? "GİZLİLİK POLİTİKASI" : "PRIVACY POLICY", 34f,
				new Vector2(0.5f, 0.86f), new Vector2(620f, 56f), theme.AccentText);
			CreateTextLabel(card.transform, "Body", tr
				? "• Yalnızca takma adın, arkadaş kodun, isteğe bağlı e-postan ve günlük bulmaca skorların saklanır.\n\n• Konum, rehber veya üçüncü parti takip verisi toplanmaz.\n\n• Skorlarını yalnızca kabul ettiğin arkadaşların görebilir.\n\n• İstediğin an 'Hesabı Sil' ile tüm verilerini kalıcı olarak silebilirsin."
				: "• Only your nickname, friend code, optional email, and daily puzzle scores are stored.\n\n• No location, contacts, or third-party tracking data is collected.\n\n• Only accepted friends can view your daily scores.\n\n• You can permanently delete all your data anytime via 'Delete Account'.",
				22f, new Vector2(0.5f, 0.48f), new Vector2(620f, 320f), theme.ButtonText).textWrappingMode = TextWrappingModes.Normal;

			CreateHubButton(card.transform, "ClosePrivBtn", tr ? "Kapat" : "Close",
				new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(240f, 68f), () => _privacyModal.SetActive(false));

			_privacyModal.SetActive(false);
		}

		private void OnAccountActionBtnClicked()
		{
			if (OnlineProfileService.Data.isRegistered)
			{
				SupabaseOnlineService.SignOutToGuest();
				ClearSocialTransientInputs();
				RefreshFriendsModalUI();
				if (_friendsStatusText != null)
					_friendsStatusText.text = ThemeManager.IsTurkish ? "Misafir moduna geçildi." : "Switched to guest.";
			}
			else if (_accountModal != null)
			{
				ClearAccountModalInputs();
				SwitchAccountView(0);
				_accountModal.SetActive(true);
			}
		}

		private void CloseAccountModal()
		{
			ClearAccountModalInputs();
			if (OnlineProfileService.Data.isRegistered && _friendsStatusText != null)
				_friendsStatusText.text = string.Empty;
			if (_accountModal != null) _accountModal.SetActive(false);
		}

		private void ClearAccountModalInputs()
		{
			if (_accountEmailInput != null) _accountEmailInput.text = string.Empty;
			if (_accountPasswordInput != null) _accountPasswordInput.text = string.Empty;
			if (_regEmailInput != null) _regEmailInput.text = string.Empty;
			if (_regPasswordInput != null) _regPasswordInput.text = string.Empty;
			if (_regPasswordConfirmInput != null) _regPasswordConfirmInput.text = string.Empty;
			if (_accOtpInput != null) _accOtpInput.text = string.Empty;
			if (_accForgotEmailInput != null) _accForgotEmailInput.text = string.Empty;
			if (_accForgotCodeInput != null) _accForgotCodeInput.text = string.Empty;
			if (_accForgotNewPassInput != null) _accForgotNewPassInput.text = string.Empty;
			if (_accountModalStatusText != null) _accountModalStatusText.text = string.Empty;
			_accPendingEmail = string.Empty;
		}

		private void ClearSocialTransientInputs()
		{
			if (_addFriendCodeInput != null) _addFriendCodeInput.text = string.Empty;
			if (_friendsStatusText != null) _friendsStatusText.text = string.Empty;
			ClearAccountModalInputs();
		}

		private async void OnSocialTabClicked(int tabIndex)
		{
			_socialTabIndex = tabIndex;
			RefreshFriendsModalUI();
			if (OnlineConfig.IsConfigured)
			{
				await SupabaseOnlineService.FetchSocialStateAsync();
				RefreshFriendsModalUI();
			}
		}

		private TMP_InputField CreateModalInputField(Transform parent, string name, string placeholder, Vector2 anchor, Vector2 size)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(TMP_InputField));
			obj.transform.SetParent(parent, false);
			RectTransform rt = obj.GetComponent<RectTransform>();
			rt.anchorMin = anchor;
			rt.anchorMax = anchor;
			rt.sizeDelta = size;
			RoundedSpriteProvider.Apply(obj.GetComponent<Image>(), theme.ButtonBg, 14);
			Outline ol = obj.GetComponent<Outline>();
			ol.effectColor = theme.ButtonBorder;
			ol.effectDistance = new Vector2(2f, 2f);

			GameObject textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
			textArea.transform.SetParent(obj.transform, false);
			RectTransform tart = textArea.GetComponent<RectTransform>();
			tart.anchorMin = Vector2.zero;
			tart.anchorMax = Vector2.one;
			tart.offsetMin = new Vector2(14f, 6f);
			tart.offsetMax = new Vector2(-14f, -6f);

			GameObject phObj = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
			phObj.transform.SetParent(textArea.transform, false);
			StretchFull(phObj.GetComponent<RectTransform>());
			TextMeshProUGUI phTmp = phObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) phTmp.font = _sharedFont;
			phTmp.text = placeholder;
			phTmp.fontSize = 22f;
			phTmp.alignment = TextAlignmentOptions.MidlineLeft;
			phTmp.color = Color.Lerp(theme.ButtonText, Color.gray, 0.45f);

			GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
			txtObj.transform.SetParent(textArea.transform, false);
			StretchFull(txtObj.GetComponent<RectTransform>());
			TextMeshProUGUI txtTmp = txtObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) txtTmp.font = _sharedFont;
			txtTmp.fontSize = 24f;
			txtTmp.alignment = TextAlignmentOptions.MidlineLeft;
			txtTmp.color = theme.ButtonText;

			TMP_InputField input = obj.GetComponent<TMP_InputField>();
			input.textViewport = tart;
			input.textComponent = txtTmp;
			input.onSelect.AddListener(_ => _activeVirtualInput = input);
			input.placeholder = phTmp;
			// Oppo/ColorOS dahil Android cihazlarda native input bar odak çalıp klavyeyi kapatmasın
			input.shouldHideMobileInput = true;
			input.onFocusSelectAll = false;
			input.restoreOriginalTextOnEscape = false;
			input.resetOnDeActivation = false;
			return input;
		}

		private void CreatePasswordEyeButton(Transform parent, TMP_InputField targetInput, Vector2 anchor, Vector2 size)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject btnObj = new GameObject("EyeBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			btnObj.transform.SetParent(parent, false);
			RectTransform rt = btnObj.GetComponent<RectTransform>();
			rt.anchorMin = anchor;
			rt.anchorMax = anchor;
			rt.sizeDelta = size;

			RoundedSpriteProvider.Apply(btnObj.GetComponent<Image>(), theme.ButtonBg, 14);
			Outline ol = btnObj.GetComponent<Outline>();
			ol.effectColor = theme.ButtonBorder;
			ol.effectDistance = new Vector2(2f, 2f);

			WordGameUIHelper.ApplyEyeIcon(btnObj, 42f);

			var trigger = btnObj.AddComponent<UnityEngine.EventSystems.EventTrigger>();
			void SetReveal(bool show)
			{
				if (targetInput == null) return;
				targetInput.contentType = show ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
				targetInput.ForceLabelUpdate();
			}

			var downEntry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown };
			downEntry.callback.AddListener(_ => SetReveal(true));
			var upEntry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp };
			upEntry.callback.AddListener(_ => SetReveal(false));
			var exitEntry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit };
			exitEntry.callback.AddListener(_ => SetReveal(false));

			trigger.triggers.Add(downEntry);
			trigger.triggers.Add(upEntry);
			trigger.triggers.Add(exitEntry);
		}

		private TextMeshProUGUI CreateTextLabel(Transform parent, string name, string text, float fontSize, Vector2 anchor, Vector2 size, Color color)
		{
			CreateLabel(parent, name, text, fontSize, anchor, size, color);
			return parent.Find(name).GetComponent<TextMeshProUGUI>();
		}

		private async void OpenFriendsModal()
		{
			if (_friendsModal == null) return;
			RefreshFriendsModalUI();
			_friendsModal.SetActive(true);

			if (OnlineConfig.IsConfigured)
			{
				if (_friendsStatusText != null)
					_friendsStatusText.text = ThemeManager.IsTurkish ? "Sunucuya bağlanılıyor..." : "Connecting...";
				bool ok = await SupabaseOnlineService.EnsureSignedInAsync();
				RefreshFriendsModalUI();
				if (_friendsStatusText != null && !ok)
					_friendsStatusText.text = ThemeManager.IsTurkish ? "Çevrimdışı mod" : "Offline mode";
			}
		}

		private void BuildLeaderboardModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_leaderboardModal = new GameObject("LeaderboardModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			_leaderboardModal.transform.SetParent(parent, false);
			RectTransform modRect = _leaderboardModal.GetComponent<RectTransform>();
			modRect.anchorMin = Vector2.zero;
			modRect.anchorMax = Vector2.one;
			modRect.offsetMin = new Vector2(-300f, -400f);
			modRect.offsetMax = new Vector2(300f, 400f);
			_leaderboardModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.80f);

			GameObject safeBox = new GameObject("SafeAreaBox", typeof(RectTransform));
			safeBox.transform.SetParent(_leaderboardModal.transform, false);
			RectTransform safeRect = safeBox.GetComponent<RectTransform>();
			safeRect.anchorMin = Vector2.zero;
			safeRect.anchorMax = Vector2.one;
			safeRect.offsetMin = new Vector2(300f, 400f);
			safeRect.offsetMax = new Vector2(-300f, -400f);

			GameObject card = new GameObject("LeaderboardCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			card.transform.SetParent(safeBox.transform, false);
			RectTransform cardRect = card.GetComponent<RectTransform>();
			cardRect.anchorMin = new Vector2(0.02f, 0.03f);
			cardRect.anchorMax = new Vector2(0.98f, 0.97f);
			cardRect.offsetMin = Vector2.zero;
			cardRect.offsetMax = Vector2.zero;
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 24);
			Outline col = card.GetComponent<Outline>();
			col.effectColor = theme.ButtonBorder;
			col.effectDistance = new Vector2(3f, 3f);

			CreateHubButton(card.transform, "LbCloseXBtn", "X",
				new Vector2(0.91f, 0.94f), Vector2.zero, new Vector2(72f, 72f), () => _leaderboardModal.SetActive(false));

			// Görünüm A: 10 Günlük Oyun Kartları + İlk 3 Önizlemesi
			_lbGamesView = new GameObject("LbGamesView", typeof(RectTransform));
			_lbGamesView.transform.SetParent(card.transform, false);
			StretchFull(_lbGamesView.GetComponent<RectTransform>());

			CreateLabel(_lbGamesView.transform, "LbTitle", tr ? "GÜNLÜK ARKADAŞ SIRALAMASI" : "DAILY FRIEND LEADERBOARD", 34f,
				new Vector2(0.45f, 0.945f), new Vector2(620f, 56f), theme.AccentText);

			_lbPrevDayBtn = CreateHubButton(_lbGamesView.transform, "LbPrevDayBtn", "<",
				new Vector2(0.16f, 0.875f), Vector2.zero, new Vector2(96f, 56f), () => ChangeLeaderboardDay(-1));
			_lbDateText = CreateTextLabel(_lbGamesView.transform, "LbDateText", "", 24f,
				new Vector2(0.50f, 0.875f), new Vector2(400f, 52f), theme.ButtonText);
			_lbDateText.fontStyle = FontStyles.Bold;
			_lbNextDayBtn = CreateHubButton(_lbGamesView.transform, "LbNextDayBtn", ">",
				new Vector2(0.84f, 0.875f), Vector2.zero, new Vector2(96f, 56f), () => ChangeLeaderboardDay(1));

			GameObject gamesScrollObj = new GameObject("LbGamesScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
			gamesScrollObj.transform.SetParent(_lbGamesView.transform, false);
			RectTransform gscRect = gamesScrollObj.GetComponent<RectTransform>();
			gscRect.anchorMin = new Vector2(0.04f, 0.13f);
			gscRect.anchorMax = new Vector2(0.96f, 0.82f);
			gscRect.offsetMin = Vector2.zero;
			gscRect.offsetMax = Vector2.zero;
			gamesScrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

			_lbGamesScrollRect = gamesScrollObj.GetComponent<ScrollRect>();
			_lbGamesScrollRect.horizontal = false;
			_lbGamesScrollRect.vertical = true;
			_lbGamesScrollRect.movementType = ScrollRect.MovementType.Clamped;
			_lbGamesScrollRect.scrollSensitivity = 36f;

			GameObject gamesListObj = new GameObject("LbGamesContainer", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
			gamesListObj.transform.SetParent(gamesScrollObj.transform, false);
			_lbGamesContainer = gamesListObj.GetComponent<RectTransform>();
			_lbGamesContainer.anchorMin = new Vector2(0f, 1f);
			_lbGamesContainer.anchorMax = new Vector2(1f, 1f);
			_lbGamesContainer.pivot = new Vector2(0.5f, 1f);
			_lbGamesContainer.anchoredPosition = Vector2.zero;
			_lbGamesContainer.sizeDelta = Vector2.zero;
			_lbGamesScrollRect.content = _lbGamesContainer;
			_lbGamesScrollRect.viewport = gscRect;

			GridLayoutGroup glg = gamesListObj.GetComponent<GridLayoutGroup>();
			glg.cellSize = new Vector2(368f, 276f);
			glg.spacing = new Vector2(18f, 18f);
			glg.padding = new RectOffset(10, 10, 10, 16);
			glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			glg.constraintCount = 2;
			glg.childAlignment = TextAnchor.UpperCenter;
			gamesListObj.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_lbGamePreviewTexts.Clear();
			_lbCachedEntries.Clear();
			var modes = GetDailyLeaderboardModes();
			for (int i = 0; i < modes.Length; i++)
			{
				int modeIdx = i;
				var m = modes[i];
				GameObject gCard = new GameObject($"LbGameCard_{m.key}", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
				gCard.transform.SetParent(_lbGamesContainer, false);
				RoundedSpriteProvider.Apply(gCard.GetComponent<Image>(), theme.ButtonBg, 18);
				Outline gol = gCard.GetComponent<Outline>();
				gol.effectColor = theme.ButtonBorder;
				gol.effectDistance = new Vector2(2f, 2f);
				gCard.GetComponent<Button>().onClick.AddListener(() => OpenLeaderboardDetail(modeIdx));

				BuildGameCardIcon(gCard.transform, m.iconName, new Vector2(0.32f, 0.60f), new Vector2(0.68f, 0.94f));

				TextMeshProUGUI nameTxt = CreateTextLabel(gCard.transform, "ModeName", tr ? m.trName : m.enName, 24f,
					new Vector2(0.5f, 0.49f), new Vector2(340f, 38f), theme.AccentText);
				nameTxt.alignment = TextAlignmentOptions.Center;
				nameTxt.fontStyle = FontStyles.Bold;
				nameTxt.enableAutoSizing = true;
				nameTxt.fontSizeMin = 18f;
				nameTxt.fontSizeMax = 25f;

				TextMeshProUGUI previewTxt = CreateTextLabel(gCard.transform, "Top3Preview", tr ? "Yükleniyor..." : "Loading...", 23f,
					new Vector2(0.5f, 0.22f), new Vector2(340f, 112f), theme.ButtonText);
				previewTxt.alignment = TextAlignmentOptions.Top;
				previewTxt.textWrappingMode = TextWrappingModes.Normal;
				previewTxt.enableAutoSizing = true;
				previewTxt.fontSizeMin = 18f;
				previewTxt.fontSizeMax = 25f;

				_lbGamePreviewTexts.Add(previewTxt);
				_lbCachedEntries.Add(null);
			}

			// Görünüm B: Seçilen Oyunun Tam Sıralaması
			_lbDetailView = new GameObject("LbDetailView", typeof(RectTransform));
			_lbDetailView.transform.SetParent(card.transform, false);
			StretchFull(_lbDetailView.GetComponent<RectTransform>());

			GameObject backGamesBtn = CreateHubButton(_lbDetailView.transform, "LbBackGamesBtn", tr ? "< Oyunlar" : "< Games",
				new Vector2(0.15f, 0.94f), Vector2.zero, new Vector2(168f, 66f), ShowLeaderboardGamesView);
			TextMeshProUGUI bgTxt = backGamesBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			if (bgTxt != null) { bgTxt.enableAutoSizing = true; bgTxt.fontSizeMin = 17f; bgTxt.fontSizeMax = 23f; bgTxt.fontStyle = FontStyles.Bold; }

			GameObject iconHolder = new GameObject("LbDetailIconRoot", typeof(RectTransform));
			iconHolder.transform.SetParent(_lbDetailView.transform, false);
			_lbDetailIconRoot = iconHolder.GetComponent<RectTransform>();
			_lbDetailIconRoot.anchorMin = new Vector2(0.32f, 0.905f);
			_lbDetailIconRoot.anchorMax = new Vector2(0.41f, 0.975f);
			_lbDetailIconRoot.offsetMin = Vector2.zero;
			_lbDetailIconRoot.offsetMax = Vector2.zero;

			_lbModeTitleText = CreateTextLabel(_lbDetailView.transform, "LbModeTitle", "", 27f,
				new Vector2(0.63f, 0.94f), new Vector2(360f, 64f), theme.AccentText);
			_lbModeTitleText.alignment = TextAlignmentOptions.MidlineLeft;
			_lbModeTitleText.fontStyle = FontStyles.Bold;
			_lbModeTitleText.enableAutoSizing = true;
			_lbModeTitleText.fontSizeMin = 19f;
			_lbModeTitleText.fontSizeMax = 28f;

			GameObject bannerObj = new GameObject("LbMyStatusBanner", typeof(RectTransform), typeof(Image), typeof(Outline));
			bannerObj.transform.SetParent(_lbDetailView.transform, false);
			RectTransform bRect = bannerObj.GetComponent<RectTransform>();
			bRect.anchorMin = new Vector2(0.05f, 0.80f);
			bRect.anchorMax = new Vector2(0.95f, 0.88f);
			bRect.offsetMin = Vector2.zero;
			bRect.offsetMax = Vector2.zero;
			RoundedSpriteProvider.Apply(bannerObj.GetComponent<Image>(), Color.Lerp(theme.ButtonBg, theme.AccentText, 0.16f), 14);
			Outline bol = bannerObj.GetComponent<Outline>();
			bol.effectColor = theme.AccentText;
			bol.effectDistance = new Vector2(2f, 2f);
			_lbMyStatusBannerText = CreateTextLabel(bannerObj.transform, "BannerTxt", "", 23f,
				new Vector2(0.5f, 0.5f), new Vector2(680f, 56f), theme.AccentText);
			_lbMyStatusBannerText.fontStyle = FontStyles.Bold;
			_lbMyStatusBannerText.enableAutoSizing = true;
			_lbMyStatusBannerText.fontSizeMin = 17f;
			_lbMyStatusBannerText.fontSizeMax = 24f;

			GameObject detailScrollObj = new GameObject("LbDetailScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
			detailScrollObj.transform.SetParent(_lbDetailView.transform, false);
			RectTransform dscRect = detailScrollObj.GetComponent<RectTransform>();
			dscRect.anchorMin = new Vector2(0.04f, 0.13f);
			dscRect.anchorMax = new Vector2(0.96f, 0.78f);
			dscRect.offsetMin = Vector2.zero;
			dscRect.offsetMax = Vector2.zero;
			detailScrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

			_lbDetailScrollRect = detailScrollObj.GetComponent<ScrollRect>();
			_lbDetailScrollRect.horizontal = false;
			_lbDetailScrollRect.vertical = true;
			_lbDetailScrollRect.movementType = ScrollRect.MovementType.Clamped;
			_lbDetailScrollRect.scrollSensitivity = 36f;

			GameObject lbListObj = new GameObject("LbListContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			lbListObj.transform.SetParent(detailScrollObj.transform, false);
			_lbListContainer = lbListObj.GetComponent<RectTransform>();
			_lbListContainer.anchorMin = new Vector2(0f, 1f);
			_lbListContainer.anchorMax = new Vector2(1f, 1f);
			_lbListContainer.pivot = new Vector2(0.5f, 1f);
			_lbListContainer.anchoredPosition = Vector2.zero;
			_lbListContainer.sizeDelta = Vector2.zero;
			_lbDetailScrollRect.content = _lbListContainer;
			_lbDetailScrollRect.viewport = dscRect;

			VerticalLayoutGroup llv = lbListObj.GetComponent<VerticalLayoutGroup>();
			llv.spacing = 12f;
			llv.padding = new RectOffset(8, 8, 8, 12);
			llv.childAlignment = TextAnchor.UpperCenter;
			llv.childControlWidth = true;
			llv.childControlHeight = false;
			llv.childForceExpandWidth = true;
			llv.childForceExpandHeight = false;
			lbListObj.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_lbBodyText = CreateTextLabel(_lbDetailView.transform, "LbBody", "", 28f,
				new Vector2(0.5f, 0.5f), new Vector2(700f, 240f), theme.ButtonText);
			RectTransform lbBodyRect = _lbBodyText.GetComponent<RectTransform>();
			lbBodyRect.anchorMin = new Vector2(0.06f, 0.14f);
			lbBodyRect.anchorMax = new Vector2(0.94f, 0.74f);
			lbBodyRect.offsetMin = Vector2.zero;
			lbBodyRect.offsetMax = Vector2.zero;
			_lbBodyText.alignment = TextAlignmentOptions.Top;
			_lbBodyText.textWrappingMode = TextWrappingModes.Normal;

			_lbPlayNowBtn = CreateHubButton(_lbDetailView.transform, "LbPlayNowBtn", tr ? "Şimdi Oyna" : "Play Now",
				new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(320f, 66f), () =>
				{
					var allModes = GetDailyLeaderboardModes();
					int mIdx = Mathf.Clamp(_lbModeIndex, 0, allModes.Length - 1);
					_leaderboardModal.SetActive(false);
					LaunchDailyModeByKey(allModes[mIdx].key);
				});
			_lbPlayNowBtn.GetComponent<Image>().color = new Color(0.20f, 0.54f, 0.34f, 1f);
			_lbPlayNowBtn.SetActive(false);

			CreateHubButton(card.transform, "CloseLbBtn", tr ? "Kapat" : "Close",
				new Vector2(0.5f, 0.06f), Vector2.zero, new Vector2(300f, 76f), () => _leaderboardModal.SetActive(false));

			ShowLeaderboardGamesView();
			_leaderboardModal.SetActive(false);
		}

		private static (string key, string trName, string enName, string iconName)[] GetDailyLeaderboardModes()
		{
			return new (string, string, string, string)[]
			{
				("queens_daily", "Günlük Queens", "Daily Queens", "QueensGameCard"),
				("patches_daily", "Günlük Patches", "Daily Patches", "PatchesGameCard"),
				("wordle_tr", "Wordle (TR)", "Wordle (TR)", "WordleGameCard"),
				("wordle_en", "Wordle (EN)", "Wordle (EN)", "WordleGameCard"),
				("middle_tr", "Middle Word (TR)", "Middle Word (TR)", "MiddleGameCard"),
				("middle_en", "Middle Word (EN)", "Middle Word (EN)", "MiddleGameCard"),
				("ladder_tr", "Merdiven (TR)", "Word Ladder (TR)", "LadderGameCard"),
				("ladder_en", "Merdiven (EN)", "Word Ladder (EN)", "LadderGameCard"),
				("wheel_tr", "Kelime Çarkı (TR)", "Word Wheel (TR)", "WheelGameCard"),
				("wheel_en", "Kelime Çarkı (EN)", "Word Wheel (EN)", "WheelGameCard"),
				("sudoku_daily", "Günlük Sudoku", "Daily Sudoku", "SudokuGameCard"),
				("flow_daily", "Günlük Flow", "Daily Flow", "FlowGameCard")
			};
		}

		private void ShowLeaderboardGamesView()
		{
			if (_lbGamesView != null) _lbGamesView.SetActive(true);
			if (_lbDetailView != null) _lbDetailView.SetActive(false);
		}

		private void OpenLeaderboardDetail(int modeIdx)
		{
			_lbModeIndex = modeIdx;
			if (_lbGamesView != null) _lbGamesView.SetActive(false);
			if (_lbDetailView != null) _lbDetailView.SetActive(true);
			RefreshLeaderboardModalAsync();
		}

		private void OpenLeaderboardModal()
		{
			if (_leaderboardModal == null) return;
			_lbDayOffset = 0;
			RefreshSocialThemeColors();
			ShowLeaderboardGamesView();
			UpdateLeaderboardDateHeader();
			if (_lbGamesScrollRect != null) _lbGamesScrollRect.verticalNormalizedPosition = 1f;
			_leaderboardModal.SetActive(true);
			RefreshAllLeaderboardPreviewsAsync();
		}

		private string GetSelectedLeaderboardDateKey() =>
			System.DateTime.Now.AddDays(_lbDayOffset).ToString("yyyy-MM-dd");

		private void ChangeLeaderboardDay(int delta)
		{
			int next = Mathf.Clamp(_lbDayOffset + delta, -29, 0);
			if (next == _lbDayOffset) return;
			_lbDayOffset = next;
			for (int i = 0; i < _lbCachedEntries.Count; i++)
				_lbCachedEntries[i] = null;
			UpdateLeaderboardDateHeader();
			RefreshAllLeaderboardPreviewsAsync();
		}

		private void UpdateLeaderboardDateHeader()
		{
			bool tr = ThemeManager.IsTurkish;
			System.DateTime dt = System.DateTime.Now.AddDays(_lbDayOffset);
			string dateStr = dt.ToString("dd.MM.yyyy");
			if (_lbDayOffset == 0) dateStr += tr ? " (Bugün)" : " (Today)";
			else if (_lbDayOffset == -1) dateStr += tr ? " (Dün)" : " (Yesterday)";
			if (_lbDateText != null) _lbDateText.text = dateStr;
			if (_lbPrevDayBtn != null) _lbPrevDayBtn.GetComponent<Button>().interactable = _lbDayOffset > -29;
			if (_lbNextDayBtn != null) _lbNextDayBtn.GetComponent<Button>().interactable = _lbDayOffset < 0;
		}

		private void LaunchDailyModeByKey(string modeKey)
		{
			string todayKey = DailySaveService.GetTodayKey();
			switch (modeKey)
			{
				case "queens_daily":
					int qSizeSeed = DailySaveService.GetDeterministicSeed(todayKey, "queens_daily_size");
					int qSize = (qSizeSeed % 2 == 0) ? 6 : 7;
					QueensDifficulty[] qDiffs = { QueensDifficulty.Easy, QueensDifficulty.Medium, QueensDifficulty.Hard };
					QueensDifficulty qDiff = qDiffs[Mathf.Abs(qSizeSeed / 7) % 3];
					HideAllPanels();
					gameController?.StartDailyMode(qSize, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "queens_daily"), qDiff);
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					break;
				case "patches_daily":
					int pCfgSeed = DailySaveService.GetDeterministicSeed(todayKey, "patches_daily_cfg");
					int pSize = (pCfgSeed % 2 == 0) ? 6 : 7;
					PatchesDifficulty[] pDiffs = { PatchesDifficulty.Easy, PatchesDifficulty.Medium, PatchesDifficulty.Hard };
					PatchesDifficulty pDiff = pDiffs[Mathf.Abs(pCfgSeed / 7) % 3];
					HideAllPanels();
					_patchesController?.OpenDailyPatches(pSize, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "patches_daily"), pDiff);
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					break;
				case "wordle_tr":
					HideAllPanels();
					_wordleController?.OpenDailyWordle(WordleLanguage.TR, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "wordle_tr"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					break;
				case "wordle_en":
					HideAllPanels();
					_wordleController?.OpenDailyWordle(WordleLanguage.EN, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "wordle_en"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					break;
				case "middle_tr":
					HideAllPanels();
					_middleWordController?.OpenDailyMiddleWord(WordleLanguage.TR, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "middle_tr"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					break;
				case "middle_en":
					HideAllPanels();
					_middleWordController?.OpenDailyMiddleWord(WordleLanguage.EN, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "middle_en"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					break;
				case "ladder_tr":
					HideAllPanels();
					_wordLadderController?.OpenDailyWordLadder(WordleLanguage.TR, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "ladder_tr"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					break;
				case "ladder_en":
					HideAllPanels();
					_wordLadderController?.OpenDailyWordLadder(WordleLanguage.EN, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "ladder_en"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					break;
				case "wheel_tr":
					HideAllPanels();
					_wordWheelController?.OpenDailyWordWheel(WordleLanguage.TR, todayKey);
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					break;
				case "wheel_en":
					HideAllPanels();
					_wordWheelController?.OpenDailyWordWheel(WordleLanguage.EN, todayKey);
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					break;
				case "sudoku_daily":
					int sCfgSeed = DailySaveService.GetDeterministicSeed(todayKey, "sudoku_daily_cfg");
					SudokuDifficulty[] sDiffs = { SudokuDifficulty.Easy, SudokuDifficulty.Medium, SudokuDifficulty.Hard };
					SudokuDifficulty sDiff = sDiffs[Mathf.Abs(sCfgSeed) % 3];
					HideAllPanels();
					_sudokuController?.OpenDailySudoku(sDiff, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "sudoku_daily"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					_sudokuController?.RefreshThemeColors();
					break;
				case "flow_daily":
					int fCfgSeed = DailySaveService.GetDeterministicSeed(todayKey, "flow_daily_cfg");
					FlowDifficulty[] fDiffs = { FlowDifficulty.Easy, FlowDifficulty.Medium, FlowDifficulty.Hard };
					FlowDifficulty fDiff = fDiffs[Mathf.Abs(fCfgSeed) % 3];
					HideAllPanels();
					_flowController?.OpenDailyFlow(fDiff, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "flow_daily"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					_flowController?.RefreshThemeColors();
					break;
			}
		}

		private async void RefreshAllLeaderboardPreviewsAsync()
		{
			bool tr = ThemeManager.IsTurkish;
			var modes = GetDailyLeaderboardModes();
			string dateKey = GetSelectedLeaderboardDateKey();

			for (int i = 0; i < _lbGamePreviewTexts.Count; i++)
			{
				if (_lbGamePreviewTexts[i] != null)
					_lbGamePreviewTexts[i].text = tr ? "Yükleniyor..." : "Loading...";
			}

			var tasks = new System.Threading.Tasks.Task<List<DailyLeaderboardEntry>>[modes.Length];
			for (int i = 0; i < modes.Length; i++)
				tasks[i] = SupabaseOnlineService.FetchDailyLeaderboardAsync(dateKey, modes[i].key);

			List<DailyLeaderboardEntry>[] allResults = await System.Threading.Tasks.Task.WhenAll(tasks);
			if (_leaderboardModal == null || dateKey != GetSelectedLeaderboardDateKey()) return;

			for (int i = 0; i < allResults.Length && i < _lbGamePreviewTexts.Count; i++)
			{
				List<DailyLeaderboardEntry> list = allResults[i];
				_lbCachedEntries[i] = list;
				TextMeshProUGUI txt = _lbGamePreviewTexts[i];
				if (txt == null) continue;

				if (list == null || list.Count == 0)
				{
					txt.text = tr ? "Bugün henüz skor yok" : "No scores today yet";
					continue;
				}

				StringBuilder sb = new StringBuilder();
				int maxTop = Mathf.Min(3, list.Count);
				for (int j = 0; j < maxTop; j++)
				{
					var e = list[j];
					string sc = e.won ? (!string.IsNullOrEmpty(e.scoreSummary) ? e.scoreSummary : $"{e.scoreValue}") : "DNF";
					if (j > 0) sb.Append('\n');
					sb.Append($"#{j + 1}  {e.nickname}  ({sc})");
				}
				txt.text = sb.ToString();
			}
		}

		private void RefreshSocialThemeColors()
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			Color cardCol = theme.BarBg;
			cardCol.a = 0.95f;

			void StyleCard(Transform cardTr)
			{
				if (cardTr == null) return;
				Image img = cardTr.GetComponent<Image>();
				if (img != null) img.color = cardCol;
				Outline ol = cardTr.GetComponent<Outline>();
				if (ol != null) ol.effectColor = theme.ButtonBorder;
			}

			void StyleInput(TMP_InputField inp)
			{
				if (inp == null) return;
				Image img = inp.GetComponent<Image>();
				if (img != null) img.color = theme.ButtonBg;
				Outline ol = inp.GetComponent<Outline>();
				if (ol != null) ol.effectColor = theme.ButtonBorder;
				if (inp.textComponent != null) inp.textComponent.color = theme.ButtonText;
				if (inp.placeholder is TextMeshProUGUI ph) ph.color = Color.Lerp(theme.ButtonText, Color.gray, 0.45f);
			}

			if (_socialPanel != null)
			{
				SetChildTextColor(_socialPanel, "SocialTitle", theme.AccentText);
				StyleCard(_socialPanel.transform.Find("ProfileCard"));
				StyleCard(_socialPanel.transform.Find("FriendsCard"));
			}
			if (_accountModal != null)
			{
				Transform ac = _accountModal.transform.Find("AccountCard");
				StyleCard(ac);
				if (ac != null)
				{
					TextMeshProUGUI t = ac.Find("AccTitle")?.GetComponent<TextMeshProUGUI>();
					if (t != null) t.color = theme.AccentText;
					TextMeshProUGUI info = ac.Find("AccInfo")?.GetComponent<TextMeshProUGUI>();
					if (info != null) info.color = theme.ButtonText;
				}
			}
			if (_leaderboardModal != null)
			{
				Transform lc = _leaderboardModal.transform.Find("SafeAreaBox/LeaderboardCard") ?? _leaderboardModal.transform.Find("LeaderboardCard");
				StyleCard(lc);
				if (lc != null)
				{
					TextMeshProUGUI t = lc.Find("LbTitle")?.GetComponent<TextMeshProUGUI>();
					if (t != null) t.color = theme.AccentText;
				}
			}

			StyleInput(_nicknameInput);
			StyleInput(_addFriendCodeInput);
			StyleInput(_accountEmailInput);
			StyleInput(_accountPasswordInput);
			StyleInput(_regEmailInput);
			StyleInput(_regPasswordInput);
			StyleInput(_regPasswordConfirmInput);
			StyleInput(_accOtpInput);
			StyleInput(_accForgotEmailInput);
			StyleInput(_accForgotCodeInput);
			StyleInput(_accForgotNewPassInput);

			if (_accountStatusText != null) _accountStatusText.color = theme.ButtonText;
			if (_myFriendCodeText != null) _myFriendCodeText.color = theme.AccentText;
			if (_friendsStatusText != null) _friendsStatusText.color = theme.AccentText;
			if (_friendsListText != null) _friendsListText.color = theme.ButtonText;
			if (_accountModalStatusText != null) _accountModalStatusText.color = theme.AccentText;
			if (_lbModeTitleText != null) _lbModeTitleText.color = theme.ButtonText;
			if (_lbBodyText != null) _lbBodyText.color = theme.ButtonText;

			UpdateSocialTabVisuals();
		}

		private static void SetChildTextColor(GameObject root, string childName, Color col)
		{
			if (root == null) return;
			Transform tr = root.transform.Find(childName);
			if (tr == null) return;
			TextMeshProUGUI tmp = tr.GetComponent<TextMeshProUGUI>();
			if (tmp != null) tmp.color = col;
		}

		private async void RefreshLeaderboardModalAsync()
		{
			bool tr = ThemeManager.IsTurkish;
			var modes = GetDailyLeaderboardModes();
			int idx = Mathf.Clamp(_lbModeIndex, 0, modes.Length - 1);
			var m = modes[idx];
			string dateKey = GetSelectedLeaderboardDateKey();
			string displayDate = System.DateTime.Now.AddDays(_lbDayOffset).ToString("dd.MM.yyyy");
			if (_lbModeTitleText != null)
				_lbModeTitleText.text = _lbDayOffset == 0 ? (tr ? m.trName : m.enName) : $"{(tr ? m.trName : m.enName)} • {displayDate}";

			bool canPlayNow = _lbDayOffset == 0;
			if (canPlayNow)
			{
				var myRes = DailySaveService.GetResult(dateKey, m.key);
				canPlayNow = myRes == null || !myRes.completed;
			}
			if (_lbPlayNowBtn != null) _lbPlayNowBtn.SetActive(canPlayNow);
			if (_lbDetailScrollRect != null)
			{
				RectTransform dscRt = _lbDetailScrollRect.GetComponent<RectTransform>();
				dscRt.anchorMin = new Vector2(0.04f, canPlayNow ? 0.20f : 0.13f);
				_lbDetailScrollRect.verticalNormalizedPosition = 1f;
			}

			if (_lbDetailIconRoot != null)
			{
				for (int i = _lbDetailIconRoot.childCount - 1; i >= 0; i--)
					Destroy(_lbDetailIconRoot.GetChild(i).gameObject);
				BuildGameCardIcon(_lbDetailIconRoot, m.iconName, Vector2.zero, Vector2.one);
			}
			if (_lbListContainer != null)
			{
				for (int i = _lbListContainer.childCount - 1; i >= 0; i--)
					Destroy(_lbListContainer.GetChild(i).gameObject);
			}

			List<DailyLeaderboardEntry> list = idx < _lbCachedEntries.Count ? _lbCachedEntries[idx] : null;
			if (list == null)
			{
				if (_lbBodyText != null)
				{
					_lbBodyText.gameObject.SetActive(true);
					_lbBodyText.text = tr ? "Yükleniyor..." : "Loading...";
				}
				list = await SupabaseOnlineService.FetchDailyLeaderboardAsync(dateKey, m.key);
				if (idx < _lbCachedEntries.Count && dateKey == GetSelectedLeaderboardDateKey())
					_lbCachedEntries[idx] = list;
			}
			if (_lbBodyText == null || dateKey != GetSelectedLeaderboardDateKey()) return;

			if (list.Count == 0)
			{
				if (_lbMyStatusBannerText != null)
					_lbMyStatusBannerText.text = _lbDayOffset == 0
						? (tr ? "Bugün henüz tamamlanmadı" : "Not completed today yet")
						: (tr ? $"{displayDate} tarihinde skor yok" : $"No scores on {displayDate}");
				_lbBodyText.gameObject.SetActive(true);
				_lbBodyText.text = _lbDayOffset == 0
					? (tr ? "Bugün için henüz kayıtlı skor yok.\nBu bulmacayı çözüp arkadaşlarınla yarışabilirsin!" : "No scores recorded today yet.\nSolve today's puzzle to appear here!")
					: (tr ? $"{displayDate} için kayıtlı skor bulunamadı." : $"No scores recorded for {displayDate}.");
				return;
			}

			int myRank = -1;
			DailyLeaderboardEntry myEntry = null;
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].isMe) { myRank = i + 1; myEntry = list[i]; break; }
			}
			if (_lbMyStatusBannerText != null)
			{
				if (myEntry != null)
				{
					string myScore = myEntry.won ? (!string.IsNullOrEmpty(myEntry.scoreSummary) ? myEntry.scoreSummary : $"{myEntry.scoreValue}") : (tr ? "Tamamlanamadı" : "DNF");
					_lbMyStatusBannerText.text = tr
						? $"Senin Sıran: #{myRank} / {list.Count}   •   Skorun: {myScore}"
						: $"Your Rank: #{myRank} / {list.Count}   •   Score: {myScore}";
				}
				else
				{
					_lbMyStatusBannerText.text = tr
						? $"Toplam {list.Count} skor var  •  Sen henüz çözmedin"
						: $"{list.Count} scores today  •  You haven't played yet";
				}
			}

			_lbBodyText.gameObject.SetActive(false);
			if (_lbListContainer == null) return;

			ThemePalette theme = ThemeManager.CurrentTheme;
			Color[] medalBorders = {
				new Color(0.95f, 0.78f, 0.25f, 1f),
				new Color(0.78f, 0.82f, 0.88f, 1f),
				new Color(0.80f, 0.52f, 0.28f, 1f)
			};
			for (int i = 0; i < list.Count; i++)
			{
				var item = list[i];
				string meTag = item.isMe ? (tr ? " (Sen)" : " (You)") : string.Empty;
				string status = item.won
					? (!string.IsNullOrEmpty(item.scoreSummary) ? item.scoreSummary : $"{item.scoreValue}")
					: (tr ? "Tamamlanamadı" : "DNF");
				string hintTag = item.usedHint ? (tr ? " · İpucu" : " · Hint") : string.Empty;

				GameObject row = new GameObject($"LbRow_{i}", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(LayoutElement));
				row.transform.SetParent(_lbListContainer, false);
				row.GetComponent<LayoutElement>().preferredHeight = 76f;

				Color rowBg = item.isMe ? Color.Lerp(theme.ButtonBg, theme.AccentText, 0.20f) : theme.ButtonBg;
				Color rowOl = item.isMe ? theme.AccentText : (i < 3 ? medalBorders[i] : theme.ButtonBorder);
				string useBanner = item.isMe
					? (!string.IsNullOrEmpty(StatsSaveService.Data.selectedBannerId) ? StatsSaveService.Data.selectedBannerId : item.bannerId)
					: item.bannerId;
				Sprite lbBanArt = BannerArtProvider.GetBannerSprite(useBanner);
				if (StatsSaveService.TryGetBannerColors(useBanner, out Color bBg, out Color bOl))
				{
					rowBg = bBg;
					rowOl = bOl;
				}
				Image lbRowImg = row.GetComponent<Image>();
				if (lbBanArt != null)
				{
					lbRowImg.sprite = lbBanArt;
					lbRowImg.type = Image.Type.Simple;
					lbRowImg.color = Color.white;
				}
				else
				{
					RoundedSpriteProvider.Apply(lbRowImg, rowBg, 14);
				}
				Outline ol = row.GetComponent<Outline>();
				ol.effectColor = rowOl;
				ol.effectDistance = (item.isMe || i < 3 || useBanner != "default") ? new Vector2(2.5f, 2.5f) : new Vector2(1.5f, 1.5f);

				TextMeshProUGUI leftTxt = CreateTextLabel(row.transform, "LeftInfo", $"#{i + 1}   {item.nickname}{meTag}", 27f,
					new Vector2(0.32f, 0.5f), new Vector2(440f, 60f), item.isMe ? theme.AccentText : theme.ButtonText);
				leftTxt.alignment = TextAlignmentOptions.MidlineLeft;
				leftTxt.fontStyle = item.isMe ? FontStyles.Bold : FontStyles.Normal;
				leftTxt.enableAutoSizing = true;
				leftTxt.fontSizeMin = 18f;
				leftTxt.fontSizeMax = 28f;

				GameObject scorePill = new GameObject("ScorePill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
				scorePill.transform.SetParent(row.transform, false);
				RectTransform spRt = scorePill.GetComponent<RectTransform>();
				spRt.anchorMin = new Vector2(0.975f, 0.5f);
				spRt.anchorMax = new Vector2(0.975f, 0.5f);
				spRt.pivot = new Vector2(1f, 0.5f);
				spRt.anchoredPosition = Vector2.zero;
				HorizontalLayoutGroup spHlg = scorePill.GetComponent<HorizontalLayoutGroup>();
				spHlg.padding = new RectOffset(18, 18, 8, 8);
				spHlg.childControlWidth = true;
				spHlg.childControlHeight = true;
				spHlg.childForceExpandWidth = false;
				spHlg.childForceExpandHeight = false;
				ContentSizeFitter spCsf = scorePill.GetComponent<ContentSizeFitter>();
				spCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
				spCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
				RoundedSpriteProvider.Apply(scorePill.GetComponent<Image>(), new Color(0.05f, 0.06f, 0.12f, 0.86f), 10);

				TextMeshProUGUI rightTxt = CreateTextLabel(scorePill.transform, "RightScore", $"{status}{hintTag}", 23f,
					Vector2.zero, Vector2.zero, theme.AccentText);
				rightTxt.alignment = TextAlignmentOptions.Center;
				rightTxt.fontStyle = FontStyles.Bold;
			}
		}

		private void RefreshFriendsModalUI()
		{
			bool tr = ThemeManager.IsTurkish;
			var p = OnlineProfileService.Data;
			if (_accountStatusText != null)
			{
				_accountStatusText.text = p.isRegistered
					? (tr ? $"Hesap: {p.email}" : $"Account: {p.email}")
					: (tr ? "Durum: Misafir (Anonim)" : "Status: Guest (Anonymous)");
			}
			if (_accountActionBtnText != null)
			{
				_accountActionBtnText.text = p.isRegistered
					? (tr ? "Çıkış Yap" : "Sign Out")
					: (tr ? "Giriş / Kayıt" : "Sign In / Up");
			}
			if (_deleteAccountBtnObj != null)
				_deleteAccountBtnObj.SetActive(p.isRegistered);
			if (_myFriendCodeText != null)
				_myFriendCodeText.text = tr ? $"Kodun: {p.friendCode}" : $"Your Code: {p.friendCode}";
			if (_myNicknameText != null)
				_myNicknameText.text = tr ? $"Adın: {p.nickname}" : $"Name: {p.nickname}";
			if (_nicknameInput != null)
				_nicknameInput.text = p.nickname;
			if (p.isRegistered && _friendsStatusText != null &&
				(_friendsStatusText.text.Contains("Misafir") || _friendsStatusText.text.Contains("guest")))
				_friendsStatusText.text = string.Empty;

			if (_tabFriendsText != null)
				_tabFriendsText.text = tr ? $"Arkadaşlar ({p.friends.Count})" : $"Friends ({p.friends.Count})";
			if (_tabIncomingText != null)
				_tabIncomingText.text = tr ? $"Gelen ({SupabaseOnlineService.IncomingRequests.Count})" : $"Incoming ({SupabaseOnlineService.IncomingRequests.Count})";
			if (_tabOutgoingText != null)
				_tabOutgoingText.text = tr ? $"Giden ({SupabaseOnlineService.OutgoingRequests.Count})" : $"Sent ({SupabaseOnlineService.OutgoingRequests.Count})";

			UpdateSocialTabVisuals();
			RebuildSocialListUI();
		}

		private void UpdateSocialTabVisuals()
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject[] tabs = { _tabFriendsObj, _tabIncomingObj, _tabOutgoingObj };
			TextMeshProUGUI[] texts = { _tabFriendsText, _tabIncomingText, _tabOutgoingText };

			Color activeBg = Color.Lerp(theme.ButtonBg, theme.AccentText, 0.32f);
			Color inactiveBg = Color.Lerp(theme.ButtonBg, Color.black, 0.30f);
			inactiveBg.a = 0.72f;
			Color inactiveText = Color.Lerp(theme.ButtonText, Color.gray, 0.45f);

			for (int i = 0; i < tabs.Length; i++)
			{
				if (tabs[i] == null) continue;
				bool active = (i == _socialTabIndex);
				Image img = tabs[i].GetComponent<Image>();
				if (img != null) img.color = active ? activeBg : inactiveBg;

				Outline ol = tabs[i].GetComponent<Outline>();
				if (ol != null)
				{
					ol.effectColor = active ? theme.AccentText : theme.ButtonBorder;
					ol.effectDistance = active ? new Vector2(3f, 3f) : new Vector2(1.5f, 1.5f);
				}

				if (texts[i] != null)
				{
					texts[i].color = active ? theme.AccentText : inactiveText;
					texts[i].fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
				}

				tabs[i].transform.localScale = active ? new Vector3(1.04f, 1.07f, 1f) : Vector3.one;
			}
		}

		private void RebuildSocialListUI()
		{
			if (_socialListContainer == null) return;
			if (_socialScrollRect != null) _socialScrollRect.verticalNormalizedPosition = 1f;
			for (int i = _socialListContainer.childCount - 1; i >= 0; i--)
				Destroy(_socialListContainer.GetChild(i).gameObject);

			bool tr = ThemeManager.IsTurkish;
			ThemePalette theme = ThemeManager.CurrentTheme;
			var p = OnlineProfileService.Data;

			void AddEmptyLabel(string msg)
			{
				GameObject lbl = new GameObject("Empty", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
				lbl.transform.SetParent(_socialListContainer, false);
				lbl.GetComponent<LayoutElement>().preferredHeight = 90f;
				TextMeshProUGUI tmp = lbl.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) tmp.font = _sharedFont;
				tmp.text = msg;
				tmp.fontSize = 22f;
				tmp.alignment = TextAlignmentOptions.Center;
				tmp.textWrappingMode = TextWrappingModes.Normal;
				tmp.color = theme.ButtonText;
			}

			if (_socialTabIndex == 0)
			{
				if (p.friends == null || p.friends.Count == 0)
				{
					AddEmptyLabel(tr ? "Henüz ekli arkadaş yok." : "No friends yet.");
					return;
				}
				foreach (var f in p.friends)
				{
					string fid = f.playerId;
					string fname = f.nickname;
					string fcode = f.friendCode;
					GameObject row = CreateSocialRow(f.nickname, f.friendCode);
					Sprite banArt = BannerArtProvider.GetBannerSprite(f.bannerId);
					if (banArt != null)
					{
						Image rImg = row.GetComponent<Image>();
						rImg.sprite = banArt;
						rImg.type = Image.Type.Simple;
						rImg.color = Color.white;
					}
					if (StatsSaveService.TryGetBannerColors(f.bannerId, out Color fBg, out Color fOl))
					{
						if (banArt == null) RoundedSpriteProvider.Apply(row.GetComponent<Image>(), fBg, 12);
						Outline rOl = row.GetComponent<Outline>();
						if (rOl != null) { rOl.effectColor = fOl; rOl.effectDistance = new Vector2(2f, 2f); }
					}
					Button rowBtn = row.AddComponent<Button>();
					rowBtn.onClick.AddListener(() => OpenFriendProfileModal(fid, fname, fcode));

					GameObject profBtn = CreateHubButton(row.transform, "ProfileBtn", tr ? "Profil" : "Profile",
						new Vector2(0.69f, 0.5f), Vector2.zero, new Vector2(118f, 48f), () => OpenFriendProfileModal(fid, fname, fcode));
					TextMeshProUGUI profTxt = profBtn.GetComponentInChildren<TextMeshProUGUI>(true);
					if (profTxt != null) { profTxt.enableAutoSizing = true; profTxt.fontSizeMin = 14f; profTxt.fontSizeMax = 20f; }

					GameObject remBtn = CreateHubButton(row.transform, "RemoveBtn", tr ? "Sil" : "Remove",
						new Vector2(0.89f, 0.5f), Vector2.zero, new Vector2(96f, 48f), () => OpenRemoveFriendConfirmModal(fid, fname));
					remBtn.GetComponent<Image>().color = new Color(0.48f, 0.20f, 0.22f, 1f);
					TextMeshProUGUI remTxt = remBtn.GetComponentInChildren<TextMeshProUGUI>(true);
					if (remTxt != null) { remTxt.enableAutoSizing = true; remTxt.fontSizeMin = 14f; remTxt.fontSizeMax = 20f; }
				}
			}
			else if (_socialTabIndex == 1)
			{
				var list = SupabaseOnlineService.IncomingRequests;
				if (list.Count == 0)
				{
					AddEmptyLabel(tr ? "Gelen arkadaşlık isteği yok." : "No incoming requests.");
					return;
				}
				foreach (var req in list)
				{
					long reqId = req.id;
					GameObject row = CreateSocialRow(req.otherNickname, req.otherFriendCode);
					GameObject acceptBtn = CreateHubButton(row.transform, "AcceptBtn", tr ? "Kabul" : "Accept",
						new Vector2(0.73f, 0.5f), Vector2.zero, new Vector2(106f, 48f), async () =>
						{
							var (_, msg) = await SupabaseOnlineService.AcceptFriendRequestAsync(reqId, ThemeManager.IsTurkish);
							RefreshFriendsModalUI();
							if (_friendsStatusText != null) _friendsStatusText.text = msg;
						});
					acceptBtn.GetComponent<Image>().color = new Color(0.20f, 0.56f, 0.34f, 1f);
					TextMeshProUGUI accTxt = acceptBtn.GetComponentInChildren<TextMeshProUGUI>(true);
					if (accTxt != null) { accTxt.enableAutoSizing = true; accTxt.fontSizeMin = 14f; accTxt.fontSizeMax = 20f; }

					GameObject rejectBtn = CreateHubButton(row.transform, "RejectBtn", tr ? "Red" : "Deny",
						new Vector2(0.90f, 0.5f), Vector2.zero, new Vector2(96f, 48f), async () =>
						{
							await SupabaseOnlineService.RejectOrCancelFriendRequestAsync(reqId);
							RefreshFriendsModalUI();
						});
					rejectBtn.GetComponent<Image>().color = new Color(0.56f, 0.22f, 0.24f, 1f);
					TextMeshProUGUI rejTxt = rejectBtn.GetComponentInChildren<TextMeshProUGUI>(true);
					if (rejTxt != null) { rejTxt.enableAutoSizing = true; rejTxt.fontSizeMin = 14f; rejTxt.fontSizeMax = 20f; }
				}
			}
			else
			{
				var list = SupabaseOnlineService.OutgoingRequests;
				if (list.Count == 0)
				{
					AddEmptyLabel(tr ? "Giden bekleyen istek yok." : "No pending sent requests.");
					return;
				}
				foreach (var req in list)
				{
					long reqId = req.id;
					GameObject row = CreateSocialRow(req.otherNickname, req.otherFriendCode);
					CreateHubButton(row.transform, "CancelBtn", tr ? "İptal" : "Cancel",
						new Vector2(0.84f, 0.5f), Vector2.zero, new Vector2(140f, 46f), async () =>
						{
							await SupabaseOnlineService.RejectOrCancelFriendRequestAsync(reqId);
							RefreshFriendsModalUI();
						});
				}
			}
		}

		private GameObject CreateSocialRow(string nickname, string code)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject row = new GameObject("SocialRow", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(LayoutElement));
			row.transform.SetParent(_socialListContainer, false);
			row.GetComponent<LayoutElement>().preferredHeight = 72f;
			RoundedSpriteProvider.Apply(row.GetComponent<Image>(), theme.ButtonBg, 12);
			Outline ol = row.GetComponent<Outline>();
			ol.effectColor = theme.ButtonBorder;
			ol.effectDistance = new Vector2(1.5f, 1.5f);

			TextMeshProUGUI t = CreateTextLabel(row.transform, "Info", $"{nickname}  ({code})", 25f,
				new Vector2(0.28f, 0.5f), new Vector2(315f, 56f), theme.ButtonText);
			t.alignment = TextAlignmentOptions.MidlineLeft;
			t.enableAutoSizing = true;
			t.fontSizeMin = 18f;
			t.fontSizeMax = 27f;
			return row;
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

			if (_dailyStreakBadgeText != null)
			{
				int genStreak = DailySaveService.GetGeneralDailyStreak();
				int bestGen = DailySaveService.GetBestGeneralDailyStreak();
				int todayDone = DailySaveService.GetTodayCompletedCount();
				if (genStreak <= 0)
				{
					_dailyStreakBadgeText.text = tr
						? $"<color=#FBBF24><b>SERİ BAŞLAT!</b></color> Bugün 1 günlük çöz  •  {todayDone}/12"
						: $"<color=#FBBF24><b>START A STREAK!</b></color> Solve 1 today  •  {todayDone}/12";
				}
				else
				{
					_dailyStreakBadgeText.text = tr
						? $"<color=#FB923C><b>{genStreak} GÜNLÜK SERİ!</b></color> (Rekor: {bestGen})  •  Bugün: {todayDone}/12"
						: $"<color=#FB923C><b>{genStreak} DAY STREAK!</b></color> (Best: {bestGen})  •  Today: {todayDone}/12";
				}
			}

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

			SudokuDifficulty[] sudokuDiffs = { SudokuDifficulty.Easy, SudokuDifficulty.Medium, SudokuDifficulty.Hard };
			int sCfgSeed = DailySaveService.GetDeterministicSeed(todayKey, "sudoku_daily_cfg");
			SudokuDifficulty sDiff = sudokuDiffs[Mathf.Abs(sCfgSeed) % sudokuDiffs.Length];
			string sDiffTr = sDiff == SudokuDifficulty.Easy ? "Kolay" : (sDiff == SudokuDifficulty.Hard ? "Zor" : "Orta");
			string sDiffEn = sDiff == SudokuDifficulty.Easy ? "Easy" : (sDiff == SudokuDifficulty.Hard ? "Hard" : "Medium");

			FlowDifficulty[] flowDiffs = { FlowDifficulty.Easy, FlowDifficulty.Medium, FlowDifficulty.Hard };
			int fCfgSeed = DailySaveService.GetDeterministicSeed(todayKey, "flow_daily_cfg");
			FlowDifficulty fDiff = flowDiffs[Mathf.Abs(fCfgSeed) % flowDiffs.Length];
			int fSize = fDiff == FlowDifficulty.Easy ? 5 : (fDiff == FlowDifficulty.Hard ? 7 : 6);
			string fDiffTr = fDiff == FlowDifficulty.Easy ? "Kolay" : (fDiff == FlowDifficulty.Hard ? "Zor" : "Orta");
			string fDiffEn = fDiff == FlowDifficulty.Easy ? "Easy" : (fDiff == FlowDifficulty.Hard ? "Hard" : "Medium");

			(string modeKey, string trName, string enName, string cardName, System.Action launch)[] entries =
			{
				("queens_daily", $"Günlük Queens ({qSize}x{qSize} {qDiffTr})", $"Daily Queens ({qSize}x{qSize} {qDiffEn})", "QueensGameCard", () =>
				{
					HideAllPanels();
					gameController?.StartDailyMode(qSize, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "queens_daily"), qDiff);
				}),
				("patches_daily", $"Günlük Patches ({pSize}x{pSize} {pDiffTr})", $"Daily Patches ({pSize}x{pSize} {pDiffEn})", "PatchesGameCard", () =>
				{
					HideAllPanels();
					_patchesController?.OpenDailyPatches(pSize, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "patches_daily"), pDiff);
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("wordle_tr", "Günlük Wordle (TR)", "Daily Wordle (TR)", "WordleGameCard", () =>
				{
					HideAllPanels();
					_wordleController?.OpenDailyWordle(WordleLanguage.TR, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "wordle_tr"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("wordle_en", "Günlük Wordle (EN)", "Daily Wordle (EN)", "WordleGameCard", () =>
				{
					HideAllPanels();
					_wordleController?.OpenDailyWordle(WordleLanguage.EN, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "wordle_en"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("middle_tr", "Günlük Middle Word (TR)", "Daily Middle Word (TR)", "MiddleGameCard", () =>
				{
					HideAllPanels();
					_middleWordController?.OpenDailyMiddleWord(WordleLanguage.TR, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "middle_tr"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("middle_en", "Günlük Middle Word (EN)", "Daily Middle Word (EN)", "MiddleGameCard", () =>
				{
					HideAllPanels();
					_middleWordController?.OpenDailyMiddleWord(WordleLanguage.EN, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "middle_en"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("ladder_tr", "Günlük Merdiven (TR)", "Daily Word Ladder (TR)", "LadderGameCard", () =>
				{
					HideAllPanels();
					_wordLadderController?.OpenDailyWordLadder(WordleLanguage.TR, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "ladder_tr"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("ladder_en", "Günlük Merdiven (EN)", "Daily Word Ladder (EN)", "LadderGameCard", () =>
				{
					HideAllPanels();
					_wordLadderController?.OpenDailyWordLadder(WordleLanguage.EN, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "ladder_en"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("wheel_tr", "Günlük Çark (TR)", "Daily Word Wheel (TR)", "WheelGameCard", () =>
				{
					HideAllPanels();
					_wordWheelController?.OpenDailyWordWheel(WordleLanguage.TR, todayKey);
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("wheel_en", "Günlük Çark (EN)", "Daily Word Wheel (EN)", "WheelGameCard", () =>
				{
					HideAllPanels();
					_wordWheelController?.OpenDailyWordWheel(WordleLanguage.EN, todayKey);
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				}),
				("sudoku_daily", $"Günlük Sudoku (9x9 {sDiffTr})", $"Daily Sudoku (9x9 {sDiffEn})", "SudokuGameCard", () =>
				{
					HideAllPanels();
					_sudokuController?.OpenDailySudoku(sDiff, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "sudoku_daily"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					_sudokuController?.RefreshThemeColors();
				}),
				("flow_daily", $"Günlük Flow ({fSize}x{fSize} {fDiffTr})", $"Daily Flow ({fSize}x{fSize} {fDiffEn})", "FlowGameCard", () =>
				{
					HideAllPanels();
					_flowController?.OpenDailyFlow(fDiff, todayKey, DailySaveService.GetDeterministicSeed(todayKey, "flow_daily"));
					ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
					_flowController?.RefreshThemeColors();
				})
			};

			foreach (var e in entries)
			{
				DailyPuzzleResult res = DailySaveService.GetResult(todayKey, e.modeKey);
				bool inProgress = (res == null || !res.completed) && IsDailySessionInProgress(e.modeKey, todayKey);
				string baseTitle = tr ? e.trName : e.enName;
				string statusBadge;
				if (res == null || !res.completed)
				{
					statusBadge = inProgress ? (tr ? "Devam Et" : "In Progress") : (tr ? "Oyna" : "Play");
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

				int gStreak = DailySaveService.GetGameDailyStreak(e.modeKey);
				string streakPart = gStreak > 0 ? (tr ? $"  <color=#FBBF24><b>({gStreak} Gün Seri)</b></color>" : $"  <color=#FBBF24><b>({gStreak}d Streak)</b></color>") : "";
				string btnText = $"{baseTitle}{streakPart}   —   {statusBadge}";
				var capturedEntry = e;
				DailyPuzzleResult capturedRes = res;

				GameObject btn = CreateHubButton(_dailyContentRoot, $"Daily_{e.modeKey}", btnText, Vector2.zero, Vector2.zero, new Vector2(0f, 92f), () =>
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
						else if (capturedEntry.modeKey == "wheel_tr" || capturedEntry.modeKey == "wheel_en" ||
							(capturedRes.detailLines != null && capturedRes.detailLines.Count > 0))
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
				LayoutElement dle = btn.AddComponent<LayoutElement>();
				dle.preferredHeight = 124f;
				dle.minHeight = 118f;

				GameObject iconHolder = new GameObject("IconHolder", typeof(RectTransform));
				iconHolder.transform.SetParent(btn.transform, false);
				RectTransform ihrt = iconHolder.GetComponent<RectTransform>();
				ihrt.anchorMin = new Vector2(0.025f, 0.14f);
				ihrt.anchorMax = new Vector2(0.145f, 0.86f);
				ihrt.offsetMin = Vector2.zero; ihrt.offsetMax = Vector2.zero;

				GameObject iconSlot = new GameObject("IconSlot", typeof(RectTransform), typeof(AspectRatioFitter), typeof(RectMask2D));
				iconSlot.transform.SetParent(iconHolder.transform, false);
				RectTransform isrt = iconSlot.GetComponent<RectTransform>();
				isrt.anchorMin = Vector2.zero;
				isrt.anchorMax = Vector2.one;
				isrt.offsetMin = Vector2.zero; isrt.offsetMax = Vector2.zero;
				AspectRatioFitter iar = iconSlot.GetComponent<AspectRatioFitter>();
				iar.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
				iar.aspectRatio = 1f;
				BuildGameCardIcon(iconSlot.transform, e.cardName, Vector2.zero, Vector2.one);

				TextMeshProUGUI btnTmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
				if (btnTmp != null)
				{
					btnTmp.alignment = TextAlignmentOptions.MidlineLeft;
					btnTmp.enableAutoSizing = true;
					btnTmp.fontSizeMin = 17f;
					btnTmp.fontSizeMax = 27f;
					RectTransform br = btnTmp.GetComponent<RectTransform>();
					br.anchorMin = new Vector2(0.165f, 0f);
					br.anchorMax = new Vector2(0.97f, 1f);
					br.offsetMin = new Vector2(0f, 8f);
					br.offsetMax = new Vector2(0f, -8f);
				}

				if (res != null && res.completed)
				{
					Image img = btn.GetComponent<Image>();
					if (img != null)
						img.color = res.won ? new Color(0.18f, 0.36f, 0.27f, 1f) : new Color(0.32f, 0.19f, 0.22f, 1f);
				}
				else if (inProgress)
				{
					Image img = btn.GetComponent<Image>();
					if (img != null)
					{
						bool isLight = ThemeManager.CurrentTheme.Id == "daylight";
						img.color = isLight ? new Color(0.95f, 0.84f, 0.54f, 1f) : new Color(0.42f, 0.31f, 0.14f, 1f);
					}
					Outline ol = btn.GetComponent<Outline>();
					if (ol != null)
						ol.effectColor = new Color(0.90f, 0.66f, 0.22f, 1f);
				}
			}
		}

		private static bool IsDailySessionInProgress(string modeKey, string todayKey)
		{
			switch (modeKey)
			{
				case "queens_daily":
					var q6 = SessionSaveService.GetQueensSession(6, isDaily: true);
					var q7 = SessionSaveService.GetQueensSession(7, isDaily: true);
					return (q6 != null && q6.hasActiveGame && q6.dateKey == todayKey) ||
					       (q7 != null && q7.hasActiveGame && q7.dateKey == todayKey);
				case "patches_daily":
					var p = SessionSaveService.GetDailyPatchesSession();
					return p != null && p.hasActiveGame && p.dateKey == todayKey;
				case "wordle_tr":
					var wt = SessionSaveService.GetWordleSession(WordleLanguage.TR, isDaily: true);
					return wt != null && wt.hasActiveGame && wt.dateKey == todayKey && wt.submittedGuesses != null && wt.submittedGuesses.Count > 0;
				case "wordle_en":
					var we = SessionSaveService.GetWordleSession(WordleLanguage.EN, isDaily: true);
					return we != null && we.hasActiveGame && we.dateKey == todayKey && we.submittedGuesses != null && we.submittedGuesses.Count > 0;
				case "middle_tr":
					var mt = SessionSaveService.GetMiddleWordSession(WordleLanguage.TR, isDaily: true);
					return mt != null && mt.hasActiveGame && mt.dateKey == todayKey && mt.guessCount > 0;
				case "middle_en":
					var me = SessionSaveService.GetMiddleWordSession(WordleLanguage.EN, isDaily: true);
					return me != null && me.hasActiveGame && me.dateKey == todayKey && me.guessCount > 0;
				case "ladder_tr":
					var lt = SessionSaveService.GetWordLadderSession(WordleLanguage.TR, isDaily: true);
					return lt != null && lt.hasActiveGame && lt.dateKey == todayKey && lt.steps != null && lt.steps.Count > 1;
				case "ladder_en":
					var le = SessionSaveService.GetWordLadderSession(WordleLanguage.EN, isDaily: true);
					return le != null && le.hasActiveGame && le.dateKey == todayKey && le.steps != null && le.steps.Count > 1;
				case "wheel_tr":
					var wht = SessionSaveService.GetWordWheelSession(WordleLanguage.TR, isDaily: true);
					return wht != null && wht.hasActiveGame && wht.dateKey == todayKey;
				case "wheel_en":
					var whe = SessionSaveService.GetWordWheelSession(WordleLanguage.EN, isDaily: true);
					return whe != null && whe.hasActiveGame && whe.dateKey == todayKey;
				case "sudoku_daily":
					var su = SessionSaveService.GetSudokuSession(isDaily: true);
					return su != null && su.hasActiveGame && su.dateKey == todayKey;
				case "flow_daily":
					var fl = SessionSaveService.GetFlowSession(isDaily: true);
					return fl != null && fl.hasActiveGame && fl.dateKey == todayKey;
				default:
					return false;
			}
		}

		private async void ShowDailyResultModal(string modeTitle, DailyPuzzleResult res)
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
			if (res.modeKey == "queens_daily" || res.modeKey == "queens_6" || res.modeKey == "queens_7" ||
				res.modeKey == "patches_daily" || res.modeKey == "patches_6" || res.modeKey == "patches_7" ||
				res.modeKey == "sudoku_daily" || res.modeKey == "sudoku")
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

			string baseText = sb.ToString().TrimEnd();
			_dailyResultBody.text = baseText;
			_currentDailyShareText = DailySaveService.BuildShareText(res.dateKey, modeTitle, res.won, res.scoreSummary, res.usedHint, tr, res.usedCheck);
			if (_dailyResultShareBtnText != null)
				_dailyResultShareBtnText.text = tr ? "Paylaş" : "Share";
			_dailyResultModal.SetActive(true);

			if (OnlineConfig.IsConfigured)
			{
				var lb = await SupabaseOnlineService.FetchDailyLeaderboardAsync(res.dateKey, res.modeKey);
				if (lb != null && lb.Count > 0 && _dailyResultBody != null && _dailyResultModal.activeSelf)
				{
					int myRank = lb.FindIndex(x => x.isMe) + 1;
					if (myRank > 0)
					{
						_dailyResultBody.text = baseText + (tr
							? $"\n\nArkadaş Sıralaman: #{myRank} / {lb.Count}"
							: $"\n\nFriend Rank: #{myRank} / {lb.Count}");
					}
				}
			}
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

		private RectTransform _settingsContentRect;
		private TextMeshProUGUI _settingsCatAppearanceText;
		private TextMeshProUGUI _settingsCatAudioText;
		private TextMeshProUGUI _settingsCatGameplayText;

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

			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			CreateLabel(_settingsPanel.transform, "SettingsTitle", tr ? "AYARLAR" : "SETTINGS", 46f, new Vector2(0.5f, 0.92f), new Vector2(600f, 80f), theme.AccentText);
			CreateHubButton(_settingsPanel.transform, "SettingsBackBtn", tr ? "Geri" : "Back", new Vector2(0f, 1f), new Vector2(110f, -76f), new Vector2(150f, 78f), OnSettingsBackClicked);

			GameObject scrollObj = new GameObject("SettingsScrollView", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
			scrollObj.transform.SetParent(_settingsPanel.transform, false);
			RectTransform scRect = scrollObj.GetComponent<RectTransform>();
			scRect.anchorMin = new Vector2(0.05f, 0.04f);
			scRect.anchorMax = new Vector2(0.95f, 0.86f);
			scRect.offsetMin = Vector2.zero;
			scRect.offsetMax = Vector2.zero;
			scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

			ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
			sr.horizontal = false;
			sr.vertical = true;
			sr.movementType = ScrollRect.MovementType.Clamped;
			sr.scrollSensitivity = 36f;

			GameObject contentObj = new GameObject("SettingsContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			contentObj.transform.SetParent(scrollObj.transform, false);
			RectTransform contentRt = contentObj.GetComponent<RectTransform>();
			_settingsContentRect = contentRt;
			contentRt.anchorMin = new Vector2(0f, 1f);
			contentRt.anchorMax = new Vector2(1f, 1f);
			contentRt.pivot = new Vector2(0.5f, 1f);
			contentRt.anchoredPosition = Vector2.zero;
			contentRt.sizeDelta = Vector2.zero;
			sr.content = contentRt;
			sr.viewport = scRect;

			VerticalLayoutGroup rootVlg = contentObj.GetComponent<VerticalLayoutGroup>();
			rootVlg.spacing = 20f;
			rootVlg.padding = new RectOffset(6, 6, 8, 24);
			rootVlg.childAlignment = TextAnchor.UpperCenter;
			rootVlg.childControlWidth = true;
			rootVlg.childControlHeight = false;
			rootVlg.childForceExpandWidth = true;
			rootVlg.childForceExpandHeight = false;
			contentObj.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			Transform CreateCategoryCard(string objName, string title, out TextMeshProUGUI headerTxt)
			{
				GameObject card = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
				card.transform.SetParent(contentRt, false);
				Color cardBg = theme.BarBg;
				cardBg.a = 0.94f;
				RoundedSpriteProvider.Apply(card.GetComponent<Image>(), cardBg, 20);
				Outline ol = card.GetComponent<Outline>();
				ol.effectColor = theme.ButtonBorder;
				ol.effectDistance = new Vector2(2f, 2f);

				VerticalLayoutGroup cv = card.GetComponent<VerticalLayoutGroup>();
				cv.spacing = 14f;
				cv.padding = new RectOffset(22, 22, 18, 22);
				cv.childAlignment = TextAnchor.UpperCenter;
				cv.childControlWidth = true;
				cv.childControlHeight = false;
				cv.childForceExpandWidth = true;
				cv.childForceExpandHeight = false;
				card.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

				GameObject hdrObj = new GameObject("Header", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
				hdrObj.transform.SetParent(card.transform, false);
				hdrObj.GetComponent<LayoutElement>().preferredHeight = 40f;
				headerTxt = hdrObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) headerTxt.font = _sharedFont;
				headerTxt.text = title;
				headerTxt.fontSize = 24f;
				headerTxt.fontStyle = FontStyles.Bold;
				headerTxt.alignment = TextAlignmentOptions.MidlineLeft;
				headerTxt.color = theme.AccentText;

				return card.transform;
			}

			void AttachRowLayout(GameObject rowObj, float height = 64f)
			{
				if (rowObj == null) return;
				LayoutElement le = rowObj.GetComponent<LayoutElement>();
				if (le == null) le = rowObj.AddComponent<LayoutElement>();
				le.preferredHeight = height;

				TextMeshProUGUI rowTmp = rowObj.GetComponentInChildren<TextMeshProUGUI>(true);
				if (rowTmp != null)
				{
					rowTmp.alignment = TextAlignmentOptions.MidlineLeft;
					if (rowObj != _soundVolumeRowObj)
					{
						RectTransform trt = rowTmp.GetComponent<RectTransform>();
						trt.offsetMin = new Vector2(24f, 6f);
						trt.offsetMax = new Vector2(-24f, -6f);
					}
				}
			}

			// 1. Görünüm & Tema
			Transform appCat = CreateCategoryCard("AppearanceCard", tr ? "GÖRÜNÜM & TEMA" : "APPEARANCE & THEME", out _settingsCatAppearanceText);
			GameObject themeBtn = CreateHubButton(appCat, "ThemeBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), CycleTheme);
			AttachRowLayout(themeBtn);
			_themeBtnText = themeBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject bgBtn = CreateHubButton(appCat, "BackgroundBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), OpenAppBgPickerModal);
			AttachRowLayout(bgBtn);
			_bgBtnText = bgBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject queensPalBtn = CreateHubButton(appCat, "QueensPaletteBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), CycleQueensPalette);
			AttachRowLayout(queensPalBtn);
			_queensPaletteBtnText = queensPalBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject patchesPalBtn = CreateHubButton(appCat, "PatchesPaletteBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), CyclePatchesPalette);
			AttachRowLayout(patchesPalBtn);
			_patchesPaletteBtnText = patchesPalBtn.GetComponentInChildren<TextMeshProUGUI>();

			// 2. Ses & Titreşim
			Transform audioCat = CreateCategoryCard("AudioCard", tr ? "SES & TİTREŞİM" : "AUDIO & HAPTICS", out _settingsCatAudioText);
			GameObject soundBtn = CreateHubButton(audioCat, "SoundBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), ToggleSound);
			AttachRowLayout(soundBtn);
			_soundBtnText = soundBtn.GetComponentInChildren<TextMeshProUGUI>();

			CreateSoundVolumeSliderRow(audioCat, Vector2.zero, new Vector2(580f, 64f));
			AttachRowLayout(_soundVolumeRowObj);

			GameObject vibBtn = CreateHubButton(audioCat, "VibrationBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), ToggleVibration);
			AttachRowLayout(vibBtn);
			_vibrationBtnText = vibBtn.GetComponentInChildren<TextMeshProUGUI>();

			// 3. Oynanış & Sistem
			Transform gpCat = CreateCategoryCard("GameplayCard", tr ? "OYNANIŞ & SİSTEM" : "GAMEPLAY & SYSTEM", out _settingsCatGameplayText);
			GameObject autoCrossBtn = CreateHubButton(gpCat, "AutoCrossBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), ToggleAutoCross);
			AttachRowLayout(autoCrossBtn);
			_autoCrossBtnText = autoCrossBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject fpsBtn = CreateHubButton(gpCat, "FpsBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), CycleTargetFps);
			AttachRowLayout(fpsBtn);
			_fpsBtnText = fpsBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject langBtn = CreateHubButton(gpCat, "AppLangBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), ToggleAppLanguage);
			AttachRowLayout(langBtn);
			_appLangBtnText = langBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject notifBtn = CreateHubButton(gpCat, "NotificationsBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), ToggleNotifications);
			AttachRowLayout(notifBtn);
			_notificationsBtnText = notifBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject zenBtn = CreateHubButton(gpCat, "ZenModeBtn", "", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), ToggleZenMode);
			AttachRowLayout(zenBtn);
			_zenModeBtnText = zenBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject bugBtn = CreateHubButton(gpCat, "BugReportBtn", tr ? "! Hata Bildir" : "! Report a Bug", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), OpenBugReportModal);
			AttachRowLayout(bugBtn);
			bugBtn.GetComponent<Image>().color = new Color(0.56f, 0.34f, 0.14f, 1f);
			_bugReportBtnText = bugBtn.GetComponentInChildren<TextMeshProUGUI>();

			GameObject unlockTestBtn = CreateHubButton(gpCat, "UnlockTestBtn", tr ? "Test: Tüm Kozmetikleri Aç" : "Test: Unlock All Cosmetics", Vector2.zero, Vector2.zero, new Vector2(580f, 64f), () =>
			{
				StatsSaveService.UnlockAllCosmeticsForTesting();
				if (OnlineConfig.IsConfigured) _ = SupabaseOnlineService.UpsertMyProfileAsync();
				ShowToastMessage();
			});
			AttachRowLayout(unlockTestBtn);

			BuildBugReportModal(_canvasRoot);
			BuildResetConfirmModal();
			RefreshSettingsUI();

			_settingsPanel.SetActive(false);
		}

		private void BuildBugReportModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_bugReportModal = new GameObject("BugReportModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_bugReportModal.transform.SetParent(parent, false);
			StretchFull(_bugReportModal.GetComponent<RectTransform>());
			_bugReportModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
			_bugReportModal.GetComponent<Button>().onClick.AddListener(() => _bugReportModal.SetActive(false));

			GameObject safeHost = new GameObject("SafeHost", typeof(RectTransform), typeof(SafeAreaFitter));
			safeHost.transform.SetParent(_bugReportModal.transform, false);
			StretchFull(safeHost.GetComponent<RectTransform>());

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button));
			card.transform.SetParent(safeHost.transform, false);
			RectTransform cr = card.GetComponent<RectTransform>();
			cr.anchorMin = new Vector2(0.04f, 0.14f);
			cr.anchorMax = new Vector2(0.96f, 0.86f);
			cr.offsetMin = Vector2.zero;
			cr.offsetMax = Vector2.zero;
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 22);
			Outline co = card.GetComponent<Outline>();
			co.effectColor = theme.ButtonBorder;
			co.effectDistance = new Vector2(2.5f, 2.5f);
			card.GetComponent<Button>().transition = Selectable.Transition.None;

			TextMeshProUGUI titleTxt = CreateTextLabel(card.transform, "Title", tr ? "HATA BİLDİR" : "REPORT A BUG", 36f,
				Vector2.zero, Vector2.zero, theme.ButtonText);
			RectTransform btRt = titleTxt.GetComponent<RectTransform>();
			btRt.anchorMin = new Vector2(0.24f, 0.87f);
			btRt.anchorMax = new Vector2(0.84f, 0.96f);
			btRt.offsetMin = Vector2.zero;
			btRt.offsetMax = Vector2.zero;
			titleTxt.fontStyle = FontStyles.Bold;
			titleTxt.alignment = TextAlignmentOptions.Center;

			GameObject bugKbBtn = CreateHubButton(card.transform, "BugKbBtn", tr ? "Klavye" : "Keys", Vector2.zero, Vector2.zero, Vector2.zero, () => ToggleVirtualKeyboard(_bugReportInput));
			RectTransform bkRt = bugKbBtn.GetComponent<RectTransform>();
			bkRt.anchorMin = new Vector2(0.04f, 0.88f);
			bkRt.anchorMax = new Vector2(0.22f, 0.95f);
			bkRt.offsetMin = Vector2.zero;
			bkRt.offsetMax = Vector2.zero;
			TextMeshProUGUI bkbTxt = bugKbBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			if (bkbTxt != null) { bkbTxt.enableAutoSizing = true; bkbTxt.fontSizeMin = 14f; bkbTxt.fontSizeMax = 21f; }

			GameObject bugCloseBtn = CreateHubButton(card.transform, "CloseBtn", "X", Vector2.zero, Vector2.zero, Vector2.zero,
				() => { HideVirtualKeyboard(); _bugReportModal.SetActive(false); });
			RectTransform bcRt = bugCloseBtn.GetComponent<RectTransform>();
			bcRt.anchorMin = new Vector2(0.86f, 0.88f);
			bcRt.anchorMax = new Vector2(0.96f, 0.95f);
			bcRt.offsetMin = Vector2.zero;
			bcRt.offsetMax = Vector2.zero;

			TextMeshProUGUI hintTxt = CreateTextLabel(card.transform, "Hint",
				tr ? "Karşılaştığın hatayı kısaca açıkla (Saatte maks 10, günde maks 20 bildirim)." : "Briefly describe the bug (Max 10/hour, 20/day).", 23f,
				Vector2.zero, Vector2.zero, theme.AccentText);
			RectTransform hRt = hintTxt.GetComponent<RectTransform>();
			hRt.anchorMin = new Vector2(0.05f, 0.77f);
			hRt.anchorMax = new Vector2(0.95f, 0.85f);
			hRt.offsetMin = Vector2.zero;
			hRt.offsetMax = Vector2.zero;
			hintTxt.alignment = TextAlignmentOptions.MidlineLeft;
			hintTxt.textWrappingMode = TextWrappingModes.Normal;
			hintTxt.enableAutoSizing = true;
			hintTxt.fontSizeMin = 16f;
			hintTxt.fontSizeMax = 24f;

			_bugReportInput = CreateModalInputField(card.transform, "BugInput",
				tr ? "Örn: Günlük Çarkta ..." : "E.g. In Daily Wheel ...",
				Vector2.zero, Vector2.zero);
			RectTransform biRt = _bugReportInput.GetComponent<RectTransform>();
			biRt.anchorMin = new Vector2(0.05f, 0.25f);
			biRt.anchorMax = new Vector2(0.95f, 0.75f);
			biRt.offsetMin = Vector2.zero;
			biRt.offsetMax = Vector2.zero;
			_bugReportInput.lineType = TMP_InputField.LineType.MultiLineNewline;
			_bugReportInput.characterLimit = 400;
			if (_bugReportInput.textComponent != null)
			{
				_bugReportInput.textComponent.alignment = TextAlignmentOptions.TopLeft;
				_bugReportInput.textComponent.fontSize = 30f;
			}
			if (_bugReportInput.placeholder is TextMeshProUGUI ph)
			{
				ph.alignment = TextAlignmentOptions.TopLeft;
				ph.fontSize = 27f;
			}

			_bugReportStatusText = CreateTextLabel(card.transform, "Status", "", 22f, Vector2.zero, Vector2.zero, theme.AccentText);
			RectTransform bsRt = _bugReportStatusText.GetComponent<RectTransform>();
			bsRt.anchorMin = new Vector2(0.05f, 0.16f);
			bsRt.anchorMax = new Vector2(0.95f, 0.23f);
			bsRt.offsetMin = Vector2.zero;
			bsRt.offsetMax = Vector2.zero;
			_bugReportStatusText.textWrappingMode = TextWrappingModes.Normal;
			_bugReportStatusText.enableAutoSizing = true;
			_bugReportStatusText.fontSizeMin = 16f;
			_bugReportStatusText.fontSizeMax = 24f;

			GameObject sendBtn = CreateHubButton(card.transform, "SendBugBtn", tr ? "Gönder" : "Submit",
				Vector2.zero, Vector2.zero, Vector2.zero, async () =>
				{
					string msg = _bugReportInput != null ? _bugReportInput.text : string.Empty;
					if (_bugReportStatusText != null)
						_bugReportStatusText.text = ThemeManager.IsTurkish ? "Gönderiliyor..." : "Sending...";
					var (ok, statusMsg) = await SupabaseOnlineService.SubmitBugReportAsync(msg, ThemeManager.IsTurkish);
					if (_bugReportStatusText != null)
						_bugReportStatusText.text = statusMsg;
					if (ok && _bugReportInput != null)
						_bugReportInput.text = string.Empty;
				});
			RectTransform sbRt = sendBtn.GetComponent<RectTransform>();
			sbRt.anchorMin = new Vector2(0.22f, 0.04f);
			sbRt.anchorMax = new Vector2(0.78f, 0.14f);
			sbRt.offsetMin = Vector2.zero;
			sbRt.offsetMax = Vector2.zero;
			sendBtn.GetComponent<Image>().color = new Color(0.22f, 0.48f, 0.34f, 1f);

			_bugReportModal.SetActive(false);
		}

		private void BuildRemoveFriendConfirmModal(Transform parent)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_removeFriendConfirmModal = new GameObject("RemoveFriendConfirmModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_removeFriendConfirmModal.transform.SetParent(parent, false);
			StretchFull(_removeFriendConfirmModal.GetComponent<RectTransform>());
			_removeFriendConfirmModal.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
			_removeFriendConfirmModal.GetComponent<Button>().onClick.AddListener(() => _removeFriendConfirmModal.SetActive(false));

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button));
			card.transform.SetParent(_removeFriendConfirmModal.transform, false);
			RectTransform cr = card.GetComponent<RectTransform>();
			cr.anchorMin = new Vector2(0.5f, 0.5f);
			cr.anchorMax = new Vector2(0.5f, 0.5f);
			cr.sizeDelta = new Vector2(720f, 360f);
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), theme.BarBg, 20);
			Outline co = card.GetComponent<Outline>();
			co.effectColor = theme.ButtonBorder;
			co.effectDistance = new Vector2(2.5f, 2.5f);
			card.GetComponent<Button>().transition = Selectable.Transition.None;

			_removeFriendConfirmText = CreateTextLabel(card.transform, "Body", "", 26f,
				new Vector2(0.5f, 0.64f), new Vector2(640f, 140f), theme.ButtonText);
			_removeFriendConfirmText.fontStyle = FontStyles.Bold;
			_removeFriendConfirmText.textWrappingMode = TextWrappingModes.Normal;
			_removeFriendConfirmText.enableAutoSizing = true;
			_removeFriendConfirmText.fontSizeMin = 18f;
			_removeFriendConfirmText.fontSizeMax = 28f;

			CreateHubButton(card.transform, "CancelBtn", tr ? "İptal" : "Cancel",
				new Vector2(0.28f, 0.22f), Vector2.zero, new Vector2(240f, 76f), () => _removeFriendConfirmModal.SetActive(false));

			GameObject yesBtn = CreateHubButton(card.transform, "ConfirmBtn", tr ? "Evet, Çıkar" : "Yes, Remove",
				new Vector2(0.72f, 0.22f), Vector2.zero, new Vector2(240f, 76f), async () =>
				{
					string fid = _pendingRemoveFriendId;
					_removeFriendConfirmModal.SetActive(false);
					if (!string.IsNullOrEmpty(fid))
					{
						await SupabaseOnlineService.RemoveFriendAsync(fid);
						RefreshFriendsModalUI();
					}
				});
			yesBtn.GetComponent<Image>().color = new Color(0.64f, 0.22f, 0.24f, 1f);

			_removeFriendConfirmModal.SetActive(false);
		}

		private void OpenRemoveFriendConfirmModal(string friendId, string friendName)
		{
			if (_removeFriendConfirmModal == null) return;
			bool tr = ThemeManager.IsTurkish;
			_pendingRemoveFriendId = friendId;
			if (_removeFriendConfirmText != null)
			{
				_removeFriendConfirmText.text = tr
					? $"'{friendName}' adlı kişiyi arkadaşlıktan çıkarmak istediğine emin misin?"
					: $"Are you sure you want to remove '{friendName}' from friends?";
			}
			_removeFriendConfirmModal.transform.SetAsLastSibling();
			_removeFriendConfirmModal.SetActive(true);
		}

		private void OpenBugReportModal()
		{
			if (_bugReportModal == null) return;
			if (_bugReportInput != null) _bugReportInput.text = string.Empty;
			if (_bugReportStatusText != null) _bugReportStatusText.text = string.Empty;
			_bugReportModal.transform.SetAsLastSibling();
			_bugReportModal.SetActive(true);
		}

		private void ToggleVirtualKeyboard(TMP_InputField fallbackInput = null)
		{
			if (_activeVirtualInput == null || !_activeVirtualInput.gameObject.activeInHierarchy)
				_activeVirtualInput = fallbackInput;

			EnsureVirtualKeyboardBuilt();
			if (_virtualKeyboardObj == null) return;

			bool next = !_virtualKeyboardObj.activeSelf;
			_virtualKeyboardObj.SetActive(next);
			if (next)
				_virtualKeyboardObj.transform.SetAsLastSibling();
		}

		private void HideVirtualKeyboard()
		{
			if (_virtualKeyboardObj != null && _virtualKeyboardObj.activeSelf)
				_virtualKeyboardObj.SetActive(false);
		}

		private void EnsureVirtualKeyboardBuilt()
		{
			if (_virtualKeyboardObj != null || _canvasRoot == null) return;
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			_virtualKeyboardObj = new GameObject("VirtualKeyboardPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			_virtualKeyboardObj.transform.SetParent(_canvasRoot, false);
			RectTransform krt = _virtualKeyboardObj.GetComponent<RectTransform>();
			krt.anchorMin = new Vector2(0f, 0f);
			krt.anchorMax = new Vector2(1f, 0.36f);
			krt.offsetMin = Vector2.zero;
			krt.offsetMax = Vector2.zero;
			_virtualKeyboardObj.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.14f, 0.97f);
			Outline ol = _virtualKeyboardObj.GetComponent<Outline>();
			ol.effectColor = theme.ButtonBorder;
			ol.effectDistance = new Vector2(0f, 3f);

			GameObject safeHost = new GameObject("SafeHost", typeof(RectTransform), typeof(SafeAreaFitter));
			safeHost.transform.SetParent(_virtualKeyboardObj.transform, false);
			StretchFull(safeHost.GetComponent<RectTransform>());

			GameObject vBox = new GameObject("Rows", typeof(RectTransform), typeof(VerticalLayoutGroup));
			vBox.transform.SetParent(safeHost.transform, false);
			RectTransform vrt = vBox.GetComponent<RectTransform>();
			vrt.anchorMin = new Vector2(0.015f, 0.03f);
			vrt.anchorMax = new Vector2(0.985f, 0.96f);
			vrt.offsetMin = Vector2.zero;
			vrt.offsetMax = Vector2.zero;
			VerticalLayoutGroup vlg = vBox.GetComponent<VerticalLayoutGroup>();
			vlg.spacing = 8f;
			vlg.childControlWidth = true;
			vlg.childControlHeight = true;
			vlg.childForceExpandWidth = true;
			vlg.childForceExpandHeight = true;

			_vkKeyLabels.Clear();
			for (int r = 0; r < 4; r++)
			{
				GameObject rowObj = new GameObject($"Row_{r}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
				rowObj.transform.SetParent(vBox.transform, false);
				HorizontalLayoutGroup hlg = rowObj.GetComponent<HorizontalLayoutGroup>();
				hlg.spacing = 6f;
				hlg.childControlWidth = true;
				hlg.childControlHeight = true;
				hlg.childForceExpandWidth = true;
				hlg.childForceExpandHeight = true;
			}

			RebuildVirtualKeyboardKeys(vBox.transform, tr);
			_virtualKeyboardObj.SetActive(false);
		}

		private void RebuildVirtualKeyboardKeys(Transform vBox, bool tr)
		{
			for (int r = 0; r < vBox.childCount; r++)
			{
				Transform rowTr = vBox.GetChild(r);
				for (int c = rowTr.childCount - 1; c >= 0; c--)
					Destroy(rowTr.GetChild(c).gameObject);
			}

			string[][] rows = _vkSymbols
				? new[]
				{
					new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" },
					new[] { "@", "#", ".", "_", "-", "+", "*", "/", "!", "?" },
					new[] { "ABC", ",", ";", ":", "(", ")", "'", "\"", "DEL" },
					new[] { "CLR", "SPACE", "HIDE" }
				}
				: new[]
				{
					new[] { "q", "w", "e", "r", "t", "y", "u", "ı", "o", "p", "ğ", "ü" },
					new[] { "a", "s", "d", "f", "g", "h", "j", "k", "l", "ş", "i" },
					new[] { "SHIFT", "z", "x", "c", "v", "b", "n", "m", "ö", "ç", "DEL" },
					new[] { "123", "@", "SPACE", ".", "HIDE" }
				};

			ThemePalette theme = ThemeManager.CurrentTheme;
			for (int r = 0; r < rows.Length && r < vBox.childCount; r++)
			{
				Transform rowTr = vBox.GetChild(r);
				foreach (string rawKey in rows[r])
				{
					string key = rawKey;
					bool isSpecial = key == "SHIFT" || key == "DEL" || key == "123" || key == "ABC" || key == "SPACE" || key == "CLR" || key == "HIDE";
					string label = key;
					if (!isSpecial && _vkShift) label = key.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
					if (key == "SHIFT") label = _vkShift ? "AA" : "aa";
					else if (key == "DEL") label = tr ? "SIL" : "DEL";
					else if (key == "SPACE") label = tr ? "Boşluk" : "Space";
					else if (key == "CLR") label = tr ? "Temizle" : "Clear";
					else if (key == "HIDE") label = tr ? "Gizle" : "Hide";

					GameObject btnObj = new GameObject($"Key_{key}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
					btnObj.transform.SetParent(rowTr, false);
					LayoutElement le = btnObj.GetComponent<LayoutElement>();
					le.flexibleWidth = key == "SPACE" ? 3.2f : (key == "HIDE" || key == "CLR" ? 1.5f : 1f);

					Color bg = isSpecial ? new Color(0.22f, 0.25f, 0.38f, 1f) : theme.ButtonBg;
					if (key == "HIDE") bg = new Color(0.42f, 0.22f, 0.24f, 1f);
					RoundedSpriteProvider.Apply(btnObj.GetComponent<Image>(), bg, 10);

					TextMeshProUGUI kt = CreateTextLabel(btnObj.transform, "Txt", label, 24f, new Vector2(0.5f, 0.5f), Vector2.zero, Color.white);
					StretchFull(kt.GetComponent<RectTransform>());
					kt.fontStyle = FontStyles.Bold;
					kt.enableAutoSizing = true;
					kt.fontSizeMin = 15f;
					kt.fontSizeMax = 26f;

					string captured = key;
					string capturedChar = label;
					btnObj.GetComponent<Button>().onClick.AddListener(() =>
					{
						if (captured == "HIDE") { HideVirtualKeyboard(); return; }
						if (captured == "SHIFT") { _vkShift = !_vkShift; RebuildVirtualKeyboardKeys(vBox, ThemeManager.IsTurkish); return; }
						if (captured == "123") { _vkSymbols = true; RebuildVirtualKeyboardKeys(vBox, ThemeManager.IsTurkish); return; }
						if (captured == "ABC") { _vkSymbols = false; RebuildVirtualKeyboardKeys(vBox, ThemeManager.IsTurkish); return; }

						if (_activeVirtualInput == null) return;
						if (captured == "CLR")
						{
							_activeVirtualInput.text = string.Empty;
						}
						else if (captured == "DEL")
						{
							string t = _activeVirtualInput.text ?? string.Empty;
							if (t.Length > 0) _activeVirtualInput.text = t.Substring(0, t.Length - 1);
						}
						else if (captured == "SPACE")
						{
							_activeVirtualInput.text += " ";
						}
						else
						{
							_activeVirtualInput.text += capturedChar;
						}
					});
				}
			}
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
			_wordWheelController?.RefreshThemeColors();
			RefreshSocialThemeColors();
			RefreshSettingsUI();
		}

		private void CycleBackground()
		{
			ThemeManager.CycleBackground();
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
			RefreshSettingsUI();
			if (OnlineConfig.IsConfigured)
				_ = SupabaseOnlineService.UpsertMyProfileAsync();
		}

		private void ToggleSound()
		{
			StatsSaveService.Data.soundEnabled = !StatsSaveService.Data.soundEnabled;
			StatsSaveService.Save();
			RefreshSettingsUI();
			if (StatsSaveService.Data.soundEnabled) SoundManager.PlayTap();
		}

		private void CreateSoundVolumeSliderRow(Transform parent, Vector2 anchor, Vector2 size)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject row = new GameObject("SoundVolumeRow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			_soundVolumeRowObj = row;
			row.transform.SetParent(parent, false);
			RectTransform rrt = row.GetComponent<RectTransform>();
			rrt.anchorMin = anchor;
			rrt.anchorMax = anchor;
			rrt.pivot = new Vector2(0.5f, 0.5f);
			rrt.sizeDelta = size;
			RoundedSpriteProvider.Apply(row.GetComponent<Image>(), theme.ButtonBg, 14);
			Outline ol = row.GetComponent<Outline>();
			ol.effectColor = theme.ButtonBorder;
			ol.effectDistance = new Vector2(2f, 2f);

			CreateLabel(row.transform, "VolLabel", "", 22f, new Vector2(0.24f, 0.5f), new Vector2(220f, 44f), theme.ButtonText);
			_soundVolumeBtnText = row.transform.Find("VolLabel").GetComponent<TextMeshProUGUI>();
			_soundVolumeBtnText.alignment = TextAlignmentOptions.Left;

			GameObject sliderObj = new GameObject("VolumeSlider", typeof(RectTransform), typeof(Slider));
			sliderObj.transform.SetParent(row.transform, false);
			RectTransform srt = sliderObj.GetComponent<RectTransform>();
			srt.anchorMin = new Vector2(0.45f, 0.5f);
			srt.anchorMax = new Vector2(0.95f, 0.5f);
			srt.pivot = new Vector2(0.5f, 0.5f);
			srt.sizeDelta = new Vector2(0f, 36f);

			// Track BG
			GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
			bgObj.transform.SetParent(sliderObj.transform, false);
			RectTransform bgrt = bgObj.GetComponent<RectTransform>();
			bgrt.anchorMin = new Vector2(0f, 0.35f);
			bgrt.anchorMax = new Vector2(1f, 0.65f);
			bgrt.offsetMin = Vector2.zero;
			bgrt.offsetMax = Vector2.zero;
			_soundVolumeTrackImg = bgObj.GetComponent<Image>();
			RoundedSpriteProvider.Apply(_soundVolumeTrackImg, new Color(0.18f, 0.16f, 0.24f, 1f), 6);

			// Fill Area
			GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
			fillArea.transform.SetParent(sliderObj.transform, false);
			RectTransform fart = fillArea.GetComponent<RectTransform>();
			fart.anchorMin = new Vector2(0f, 0.35f);
			fart.anchorMax = new Vector2(1f, 0.65f);
			fart.offsetMin = Vector2.zero;
			fart.offsetMax = Vector2.zero;

			GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
			fill.transform.SetParent(fillArea.transform, false);
			RectTransform flrt = fill.GetComponent<RectTransform>();
			flrt.anchorMin = Vector2.zero;
			flrt.anchorMax = Vector2.one;
			flrt.offsetMin = Vector2.zero;
			flrt.offsetMax = Vector2.zero;
			_soundVolumeFillImg = fill.GetComponent<Image>();
			RoundedSpriteProvider.Apply(_soundVolumeFillImg, theme.AccentText, 6);

			// Handle Slide Area
			GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
			handleArea.transform.SetParent(sliderObj.transform, false);
			RectTransform hart = handleArea.GetComponent<RectTransform>();
			hart.anchorMin = Vector2.zero;
			hart.anchorMax = Vector2.one;
			hart.offsetMin = new Vector2(10f, 0f);
			hart.offsetMax = new Vector2(-10f, 0f);

			GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
			handle.transform.SetParent(handleArea.transform, false);
			RectTransform hrt = handle.GetComponent<RectTransform>();
			hrt.sizeDelta = new Vector2(28f, 28f);
			_soundVolumeHandleImg = handle.GetComponent<Image>();
			RoundedSpriteProvider.Apply(_soundVolumeHandleImg, Color.white, 14);

			_soundVolumeSlider = sliderObj.GetComponent<Slider>();
			_soundVolumeSlider.fillRect = flrt;
			_soundVolumeSlider.handleRect = hrt;
			_soundVolumeSlider.minValue = 0f;
			_soundVolumeSlider.maxValue = 1f;
			_soundVolumeSlider.value = Mathf.Clamp01(StatsSaveService.Data.soundVolume);
			_soundVolumeSlider.onValueChanged.AddListener(OnSoundVolumeChanged);
		}

		private void OnSoundVolumeChanged(float val)
		{
			StatsSaveService.Data.soundVolume = Mathf.Clamp01(val);
			StatsSaveService.Save();
			if (_soundVolumeBtnText != null)
			{
				int volPct = Mathf.RoundToInt(StatsSaveService.Data.soundVolume * 100f);
				_soundVolumeBtnText.text = ThemeManager.IsTurkish ? $"Ses Düzeyi: %{volPct}" : $"Volume: {volPct}%";
			}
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

		private void ToggleNotifications()
		{
			StatsSaveService.Data.notificationsEnabled = !StatsSaveService.Data.notificationsEnabled;
			StatsSaveService.Save();
			Queens.Managers.DailyNotificationService.RefreshSchedule();
			RefreshSettingsUI();
		}

		private void ToggleZenMode()
		{
			StatsSaveService.Data.zenModeEnabled = !StatsSaveService.Data.zenModeEnabled;
			StatsSaveService.Save();
			RefreshSettingsUI();
		}

		private void RefreshSettingsUI()
		{
			bool tr = ThemeManager.IsTurkish;
			ThemePalette theme = ThemeManager.CurrentTheme;
			if (_settingsCatAppearanceText != null)
			{
				_settingsCatAppearanceText.text = tr ? "GÖRÜNÜM & TEMA" : "APPEARANCE & THEME";
				_settingsCatAppearanceText.color = theme.AccentText;
			}
			if (_settingsCatAudioText != null)
			{
				_settingsCatAudioText.text = tr ? "SES & TİTREŞİM" : "AUDIO & HAPTICS";
				_settingsCatAudioText.color = theme.AccentText;
			}
			if (_settingsCatGameplayText != null)
			{
				_settingsCatGameplayText.text = tr ? "OYNANIŞ & SİSTEM" : "GAMEPLAY & SYSTEM";
				_settingsCatGameplayText.color = theme.AccentText;
			}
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
			if (_soundBtnText != null)
			{
				string sndText = StatsSaveService.Data.soundEnabled ? (tr ? "AÇIK" : "ON") : (tr ? "KAPALI" : "OFF");
				_soundBtnText.text = tr ? $"Ses Efektleri: {sndText}" : $"Sound Effects: {sndText}";
			}
			if (_soundVolumeBtnText != null)
			{
				int volPct = Mathf.RoundToInt(Mathf.Clamp01(StatsSaveService.Data.soundVolume) * 100f);
				_soundVolumeBtnText.text = tr ? $"Ses Düzeyi: %{volPct}" : $"Volume: {volPct}%";
			}
			if (_soundVolumeSlider != null)
				_soundVolumeSlider.SetValueWithoutNotify(Mathf.Clamp01(StatsSaveService.Data.soundVolume));
			if (_soundVolumeRowObj != null)
			{
				ThemePalette t = ThemeManager.CurrentTheme;
				Image rImg = _soundVolumeRowObj.GetComponent<Image>();
				if (rImg != null) rImg.color = t.ButtonBg;
				Outline rOl = _soundVolumeRowObj.GetComponent<Outline>();
				if (rOl != null) rOl.effectColor = t.ButtonBorder;
				if (_soundVolumeBtnText != null) _soundVolumeBtnText.color = t.ButtonText;
				if (_soundVolumeTrackImg != null)
					_soundVolumeTrackImg.color = t.Id == "daylight" ? new Color(0.82f, 0.78f, 0.72f, 1f) : new Color(0.18f, 0.16f, 0.24f, 1f);
				if (_soundVolumeFillImg != null) _soundVolumeFillImg.color = t.AccentText;
				if (_soundVolumeHandleImg != null) _soundVolumeHandleImg.color = t.Id == "daylight" ? t.AccentText : Color.white;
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
			if (_notificationsBtnText != null)
			{
				string nState = StatsSaveService.Data.notificationsEnabled ? (tr ? "AÇIK" : "ON") : (tr ? "KAPALI" : "OFF");
				_notificationsBtnText.text = tr ? $"Günlük Hatırlatma (18:00): {nState}" : $"Daily Reminder (18:00): {nState}";
			}
			if (_zenModeBtnText != null)
			{
				string zState = StatsSaveService.Data.zenModeEnabled ? (tr ? "AÇIK" : "ON") : (tr ? "KAPALI" : "OFF");
				_zenModeBtnText.text = tr ? $"Zen Modu (Süre Gizli): {zState}" : $"Zen Mode (Hide Timer): {zState}";
			}
			if (_bugReportBtnText != null)
				_bugReportBtnText.text = tr ? "! Hata Bildir" : "! Report a Bug";
		}

		private static void SyncOnlineProfileIfConfigured()
		{
			if (!OnlineConfig.IsConfigured) return;
			if (string.IsNullOrEmpty(OnlineProfileService.Data.accessToken)) return;
			_ = SupabaseOnlineService.UpsertMyProfileAsync();
		}

		private void ApplyLocalization()
		{
			bool tr = ThemeManager.IsTurkish;

			SetChildText(_homeMenuPanel, "PlayBtn", tr ? "OYNA" : "PLAY");
			SetChildText(_homeMenuPanel, "DailyBtn", tr ? "GÜNLÜK BULMACALAR" : "DAILY PUZZLES");
			SetChildText(_homeMenuPanel, "SocialBtn", tr ? "SOSYAL" : "SOCIAL");
			SetChildText(_homeMenuPanel, "StatsBtn", tr ? "İSTATİSTİKLER" : "STATS");
			SetChildText(_homeMenuPanel, "SettingsBtn", tr ? "AYARLAR" : "SETTINGS");

			SetChildText(_socialPanel, "SocialTitle", tr ? "SOSYAL & HESAP" : "SOCIAL & ACCOUNT");
			SetChildText(_socialPanel, "SocialBackBtn", tr ? "Geri" : "Back");
			SetChildText(_dailyMenuPanel, "DailyRankBtn", tr ? "Sıralama" : "Ranking");

			SetChildText(_dailyMenuPanel, "DailyTitle", tr ? "GÜNLÜK BULMACALAR" : "DAILY PUZZLES");
			SetChildText(_dailyMenuPanel, "DailyBackBtn", tr ? "Geri" : "Back");
			_wordleController?.RefreshLocalizedUI();
			_sudokuController?.RefreshHeaderAndButtons();
			_flowController?.RefreshHeader();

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
			int totalWins = d.queens6Solved + d.queens7Solved + d.patches6Solved + d.patches7Solved + d.wordleWon + d.middleWon + d.ladderWon + d.wheelWon + d.sudokuEasySolved + d.sudokuMediumSolved + d.sudokuHardSolved + d.flowEasySolved + d.flowMediumSolved + d.flowHardSolved;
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

			int genStreak = DailySaveService.GetGeneralDailyStreak();
			int bestGenStreak = DailySaveService.GetBestGeneralDailyStreak();
			int achUnlocked = d.unlockedAchievements != null ? d.unlockedAchievements.Count : 0;
			AddStatsKpiRow(new (string label, string val, Color accent)[]
			{
				(tr ? "GÜNLÜK SERİ" : "DAILY STREAK", $"{genStreak} ({(tr ? "Rekor" : "Best")}: {bestGenStreak})", new Color(0.98f, 0.58f, 0.24f, 1f)),
				(tr ? "BAŞARIMLAR" : "ACHIEVEMENTS", $"{achUnlocked}/{StatsSaveService.AllAchievements.Length}", greenAccent)
			});

			AddStatsSectionHeader(tr ? "OYUN GÜNLÜK SERİLERİ" : "GAME DAILY STREAKS");
			AddStatsKpiRow(new (string label, string val, Color accent)[]
			{
				("QUEENS", DailySaveService.GetGameDailyStreak("queens_daily").ToString(), theme.AccentText),
				("PATCHES", DailySaveService.GetGameDailyStreak("patches_daily").ToString(), theme.AccentText),
				("WORDLE", Mathf.Max(DailySaveService.GetGameDailyStreak("wordle_tr"), DailySaveService.GetGameDailyStreak("wordle_en")).ToString(), theme.AccentText)
			});
			AddStatsKpiRow(new (string label, string val, Color accent)[]
			{
				("MIDDLE", Mathf.Max(DailySaveService.GetGameDailyStreak("middle_tr"), DailySaveService.GetGameDailyStreak("middle_en")).ToString(), theme.AccentText),
				(tr ? "MERDİVEN" : "LADDER", Mathf.Max(DailySaveService.GetGameDailyStreak("ladder_tr"), DailySaveService.GetGameDailyStreak("ladder_en")).ToString(), theme.AccentText),
				(tr ? "ÇARK" : "WHEEL", Mathf.Max(DailySaveService.GetGameDailyStreak("wheel_tr"), DailySaveService.GetGameDailyStreak("wheel_en")).ToString(), theme.AccentText),
				("SUDOKU", DailySaveService.GetGameDailyStreak("sudoku_daily").ToString(), theme.AccentText),
				("FLOW", DailySaveService.GetGameDailyStreak("flow_daily").ToString(), theme.AccentText)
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

			AddStatsSectionHeader("SUDOKU (9x9)");
			AddStatsKpiRow(new (string label, string val, Color accent)[]
			{
				(tr ? "KOLAY" : "EASY", d.sudokuEasySolved.ToString(), greenAccent),
				(tr ? "ORTA" : "MEDIUM", d.sudokuMediumSolved.ToString(), theme.AccentText),
				(tr ? "ZOR" : "HARD", d.sudokuHardSolved.ToString(), queensAccent),
				(tr ? "EN İYİ" : "BEST", StatsSaveService.FormatDuration(d.sudokuBestTime), blueAccent)
			});

			AddStatsSectionHeader("FLOW");
			AddStatsKpiRow(new (string label, string val, Color accent)[]
			{
				(tr ? "KOLAY" : "EASY", d.flowEasySolved.ToString(), greenAccent),
				(tr ? "ORTA" : "MEDIUM", d.flowMediumSolved.ToString(), theme.AccentText),
				(tr ? "ZOR" : "HARD", d.flowHardSolved.ToString(), queensAccent),
				(tr ? "EN İYİ" : "BEST", StatsSaveService.FormatDuration(d.flowBestTime), blueAccent)
			});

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

			// 5b. KELİME ÇARKI KARTI
			AddStatsSectionHeader(tr ? "KELİME ÇARKI" : "WORD WHEEL");
			int wheelWinRate = d.wheelPlayed > 0 ? Mathf.RoundToInt((d.wheelWon * 100f) / d.wheelPlayed) : 0;
			AddStatsKpiRow(new (string label, string val, Color accent)[]
			{
				(tr ? "OYNANAN" : "PLAYED", d.wheelPlayed.ToString(), primaryText),
				(tr ? "KAZANMA" : "WIN %", $"%{wheelWinRate}", greenAccent),
				(tr ? "KELİME" : "WORDS", d.wheelWordsFound.ToString(), queensAccent),
				("BONUS", d.wheelBonusWords.ToString(), blueAccent),
				(tr ? "SERİ" : "STREAK", d.wheelCurrentStreak.ToString(), theme.AccentText)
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

			// 7. SON BONUS KELİMELER (Çip Grid)
			AddStatsSectionHeader(tr ? "BULUNAN BONUS KELİMELER" : "DISCOVERED BONUS WORDS");
			if (d.recentBonusWords == null || d.recentBonusWords.Count == 0)
			{
				AddStatsTextBlock(tr ? "• Henüz bonus kelime bulunamadı." : "• No bonus words found yet.");
			}
			else
			{
				AddSolvedWordsChipGrid(d.recentBonusWords);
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
			bool tr = ThemeManager.IsTurkish;
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool isLight = theme.Id == "daylight";
			Color greenAccent = isLight ? new Color(0.10f, 0.50f, 0.26f, 1f) : new Color(0.42f, 0.86f, 0.58f, 1f);

			// Kompakt tıklanabilir özet kartı (tıklayınca tahmin dağılımını açar/kapatır)
			GameObject card = new GameObject($"CollapseCard_{title}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button), typeof(LayoutElement));
			card.transform.SetParent(_statsContentRoot, false);
			LayoutElement cLe = card.GetComponent<LayoutElement>();
			cLe.minHeight = 92f;
			cLe.preferredHeight = 92f;
			Color cardBg = isLight ? new Color(0.95f, 0.92f, 0.87f, 0.98f) : Color.Lerp(theme.BarBg, theme.ButtonBg, 0.55f);
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), cardBg, 16);
			Outline ol = card.GetComponent<Outline>();
			ol.effectColor = theme.ButtonBorder;
			ol.effectDistance = new Vector2(2f, 2f);

			// Sol dekoratif vurgu çubuğu
			GameObject strip = new GameObject("Strip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			strip.transform.SetParent(card.transform, false);
			RectTransform stRt = strip.GetComponent<RectTransform>();
			stRt.anchorMin = new Vector2(0f, 0.16f);
			stRt.anchorMax = new Vector2(0f, 0.84f);
			stRt.pivot = new Vector2(0f, 0.5f);
			stRt.anchoredPosition = new Vector2(12f, 0f);
			stRt.sizeDelta = new Vector2(7f, 0f);
			RoundedSpriteProvider.Apply(strip.GetComponent<Image>(), theme.AccentText, 4);

			// Başlık
			GameObject tObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			tObj.transform.SetParent(card.transform, false);
			RectTransform tRt = tObj.GetComponent<RectTransform>();
			tRt.anchorMin = new Vector2(0f, 0.50f);
			tRt.anchorMax = new Vector2(0.86f, 0.94f);
			tRt.offsetMin = new Vector2(30f, 0f);
			tRt.offsetMax = new Vector2(0f, -4f);
			TextMeshProUGUI tTmp = tObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) tTmp.font = _sharedFont;
			tTmp.text = title;
			tTmp.fontSize = 24f;
			tTmp.fontStyle = FontStyles.Bold;
			tTmp.alignment = TextAlignmentOptions.MidlineLeft;
			tTmp.color = theme.AccentText;
			tTmp.raycastTarget = false;

			// Kompakt alt özet
			GameObject sObj = new GameObject("Summary", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			sObj.transform.SetParent(card.transform, false);
			RectTransform sRt = sObj.GetComponent<RectTransform>();
			sRt.anchorMin = new Vector2(0f, 0.06f);
			sRt.anchorMax = new Vector2(0.86f, 0.50f);
			sRt.offsetMin = new Vector2(30f, 4f);
			sRt.offsetMax = Vector2.zero;
			TextMeshProUGUI sTmp = sObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) sTmp.font = _sharedFont;
			sTmp.text = tr
				? $"{played} Oyun   •   %{winRate} Başarı   •   Seri: {streak}   •   Rekor: {bestStreak}"
				: $"{played} Played   •   {winRate}% Win   •   Streak: {streak}   •   Best: {bestStreak}";
			sTmp.fontSize = 20f;
			sTmp.fontStyle = FontStyles.Bold;
			sTmp.alignment = TextAlignmentOptions.MidlineLeft;
			sTmp.color = played > 0 ? theme.ButtonText : Color.Lerp(theme.ButtonText, Color.gray, 0.4f);
			sTmp.enableAutoSizing = true;
			sTmp.fontSizeMin = 14f;
			sTmp.fontSizeMax = 20f;
			sTmp.raycastTarget = false;

			// Sağ ok ikonu (▼ / ▲)
			GameObject chevObj = new GameObject("Chevron", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			chevObj.transform.SetParent(card.transform, false);
			RectTransform cRt = chevObj.GetComponent<RectTransform>();
			cRt.anchorMin = new Vector2(0.86f, 0f);
			cRt.anchorMax = new Vector2(1f, 1f);
			cRt.offsetMin = Vector2.zero;
			cRt.offsetMax = new Vector2(-14f, 0f);
			TextMeshProUGUI chevTmp = chevObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) chevTmp.font = _sharedFont;
			chevTmp.text = "+";
			chevTmp.fontSize = 32f;
			chevTmp.fontStyle = FontStyles.Bold;
			chevTmp.alignment = TextAlignmentOptions.Center;
			chevTmp.color = greenAccent;
			chevTmp.raycastTarget = false;

			// Açılır detay konteyneri (varsayılan kapalı — üstüne basınca açılır)
			GameObject detailsObj = new GameObject($"Details_{title}", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement));
			detailsObj.transform.SetParent(_statsContentRoot, false);
			VerticalLayoutGroup dv = detailsObj.GetComponent<VerticalLayoutGroup>();
			dv.spacing = 8f;
			dv.padding = new RectOffset(8, 8, 4, 8);
			dv.childControlWidth = true;
			dv.childControlHeight = true;
			dv.childForceExpandWidth = true;
			dv.childForceExpandHeight = false;
			detailsObj.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			if (dist != null && dist.Length > 0)
			{
				int maxVal = 1;
				for (int i = 0; i < dist.Length; i++)
				{
					if (dist[i] > maxVal) maxVal = dist[i];
				}
				for (int i = 0; i < dist.Length; i++)
				{
					AddDistributionBarRow(i + 1, dist[i], maxVal, detailsObj.transform);
				}
			}

			detailsObj.SetActive(false);

			card.GetComponent<Button>().onClick.AddListener(() =>
			{
				SoundManager.PlayTap();
				bool next = !detailsObj.activeSelf;
				detailsObj.SetActive(next);
				chevTmp.text = next ? "−" : "+";
				LayoutRebuilder.ForceRebuildLayoutImmediate(_statsContentRoot);
			});
		}

		private void AddDistributionBarRow(int guessNum, int count, int maxVal, Transform targetParent = null)
		{
			GameObject rowObj = new GameObject($"BarRow_{guessNum}", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
			rowObj.transform.SetParent(targetParent != null ? targetParent : _statsContentRoot, false);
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
			Color emptyBarCol = Color.Lerp(theme.ButtonBg, theme.BarBg, 0.45f);
			Color fillBarCol = Color.Lerp(theme.AccentText, theme.ButtonBorder, 0.28f);
			RoundedSpriteProvider.Apply(
				barObj.GetComponent<Image>(),
				count > 0 ? fillBarCol : emptyBarCol,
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
			float lum = fillBarCol.r * 0.299f + fillBarCol.g * 0.587f + fillBarCol.b * 0.114f;
			countTmp.color = count > 0 ? (lum > 0.58f ? new Color(0.08f, 0.08f, 0.10f, 1f) : Color.white) : theme.ButtonText;
		}

		private void AddStatsSectionHeader(string title)
		{
			GameObject row = new GameObject("HeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
			row.transform.SetParent(_statsContentRoot, false);
			row.GetComponent<LayoutElement>().minHeight = 46f;
			row.GetComponent<LayoutElement>().preferredHeight = 46f;
			HorizontalLayoutGroup hl = row.GetComponent<HorizontalLayoutGroup>();
			hl.spacing = 12f;
			hl.childAlignment = TextAnchor.MiddleLeft;
			hl.childControlWidth = true;
			hl.childControlHeight = false;
			hl.childForceExpandWidth = false;
			hl.childForceExpandHeight = false;

			GameObject badge = new GameObject("AccentDot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
			badge.transform.SetParent(row.transform, false);
			badge.GetComponent<RectTransform>().sizeDelta = new Vector2(8f, 28f);
			LayoutElement ble = badge.GetComponent<LayoutElement>();
			ble.minWidth = 8f;
			ble.preferredWidth = 8f;
			ble.minHeight = 28f;
			ble.preferredHeight = 28f;
			RoundedSpriteProvider.Apply(badge.GetComponent<Image>(), ThemeManager.CurrentTheme.AccentText, 4);

			GameObject obj = new GameObject("Header", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
			obj.transform.SetParent(row.transform, false);
			obj.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 42f);
			LayoutElement tle = obj.GetComponent<LayoutElement>();
			tle.minWidth = 400f;
			tle.preferredWidth = 760f;
			tle.flexibleWidth = 1f;
			tle.minHeight = 42f;
			tle.preferredHeight = 42f;

			TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) tmp.font = _sharedFont;
			tmp.text = title;
			tmp.fontSize = 26f;
			tmp.fontStyle = FontStyles.Bold;
			tmp.textWrappingMode = TextWrappingModes.NoWrap;
			tmp.enableAutoSizing = true;
			tmp.fontSizeMin = 18f;
			tmp.fontSizeMax = 26f;
			tmp.alignment = TextAlignmentOptions.MidlineLeft;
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
			GameObject btnObj = CreateHubButton(parent, name, label, new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(270f, 270f), onClick);
			TextMeshProUGUI tmp = btnObj.GetComponentInChildren<TextMeshProUGUI>(true);
			if (tmp != null)
			{
				RectTransform lrt = tmp.GetComponent<RectTransform>();
				lrt.anchorMin = new Vector2(0.06f, 0.05f);
				lrt.anchorMax = new Vector2(0.94f, 0.31f);
				lrt.offsetMin = Vector2.zero;
				lrt.offsetMax = Vector2.zero;
				tmp.enableAutoSizing = true;
				tmp.fontSizeMin = 15f;
				tmp.fontSizeMax = 24f;
			}

			BuildGameCardIcon(btnObj.transform, name);
		}

		private void BuildGameCardIcon(Transform cardParent, string cardName, Vector2? customAnchorMin = null, Vector2? customAnchorMax = null)
		{
			GameObject iconRoot = new GameObject("GameCardIcon", typeof(RectTransform));
			iconRoot.transform.SetParent(cardParent, false);
			RectTransform rt = iconRoot.GetComponent<RectTransform>();
			rt.anchorMin = customAnchorMin ?? new Vector2(0.16f, 0.34f);
			rt.anchorMax = customAnchorMax ?? new Vector2(0.84f, 0.90f);
			rt.offsetMin = Vector2.zero;
			rt.offsetMax = Vector2.zero;

			ThemePalette theme = ThemeManager.CurrentTheme;
			Color accent = theme.AccentText;

			if (cardName == "QueensGameCard")
			{
				// 2x2 renkli mini Queens tahtası + ortada taç sembolü
				Color[] pal = ThemeManager.CurrentQueensPalette.Colors;
				Color[] cellCols = {
					(pal != null && pal.Length > 0) ? pal[0] : new Color(0.86f, 0.52f, 0.48f, 1f),
					(pal != null && pal.Length > 1) ? pal[1] : new Color(0.46f, 0.72f, 0.86f, 1f),
					(pal != null && pal.Length > 2) ? pal[2] : new Color(0.56f, 0.80f, 0.56f, 1f),
					(pal != null && pal.Length > 3) ? pal[3] : new Color(0.90f, 0.76f, 0.46f, 1f)
				};
				Vector4[] cellAnchors = {
					new Vector4(0.10f, 0.52f, 0.48f, 0.90f),
					new Vector4(0.52f, 0.52f, 0.90f, 0.90f),
					new Vector4(0.10f, 0.10f, 0.48f, 0.48f),
					new Vector4(0.52f, 0.10f, 0.90f, 0.48f)
				};
				for (int i = 0; i < 4; i++)
				{
					GameObject c = new GameObject($"QCell_{i}", typeof(RectTransform), typeof(Image));
					c.transform.SetParent(rt, false);
					RectTransform crt = c.GetComponent<RectTransform>();
					crt.anchorMin = new Vector2(cellAnchors[i].x, cellAnchors[i].y);
					crt.anchorMax = new Vector2(cellAnchors[i].z, cellAnchors[i].w);
					crt.offsetMin = Vector2.zero;
					crt.offsetMax = Vector2.zero;
					Image ci = c.GetComponent<Image>();
					ci.raycastTarget = false;
					RoundedSpriteProvider.Apply(ci, cellCols[i], 8);
				}

				Sprite queenSp = gameController != null ? gameController.GetQueenSprite() : null;
				if (queenSp != null)
				{
					GameObject imgObj = new GameObject("QueenIcon", typeof(RectTransform), typeof(Image), typeof(Outline));
					imgObj.transform.SetParent(rt, false);
					RectTransform irt = imgObj.GetComponent<RectTransform>();
					irt.anchorMin = new Vector2(0.22f, 0.22f);
					irt.anchorMax = new Vector2(0.78f, 0.78f);
					irt.offsetMin = Vector2.zero;
					irt.offsetMax = Vector2.zero;
					Image qi = imgObj.GetComponent<Image>();
					qi.sprite = queenSp;
					qi.preserveAspect = true;
					qi.color = Color.white;
					qi.raycastTarget = false;
					Outline qol = imgObj.GetComponent<Outline>();
					qol.effectColor = new Color(0.08f, 0.06f, 0.10f, 0.75f);
					qol.effectDistance = new Vector2(2f, 2f);
					return;
				}
			}
			else if (cardName == "PatchesGameCard")
			{
				Color[] cols = {
					new Color(0.88f, 0.44f, 0.44f, 1f),
					new Color(0.36f, 0.72f, 0.56f, 1f),
					new Color(0.42f, 0.62f, 0.90f, 1f)
				};
				Vector4[] rects = {
					new Vector4(0.08f, 0.52f, 0.48f, 0.92f),
					new Vector4(0.52f, 0.52f, 0.92f, 0.92f),
					new Vector4(0.08f, 0.08f, 0.92f, 0.46f)
				};
				for (int i = 0; i < 3; i++)
				{
					GameObject b = new GameObject($"P_{i}", typeof(RectTransform), typeof(Image));
					b.transform.SetParent(rt, false);
					RectTransform brt = b.GetComponent<RectTransform>();
					brt.anchorMin = new Vector2(rects[i].x, rects[i].y);
					brt.anchorMax = new Vector2(rects[i].z, rects[i].w);
					brt.offsetMin = Vector2.zero;
					brt.offsetMax = Vector2.zero;
					Image img = b.GetComponent<Image>();
					img.raycastTarget = false;
					RoundedSpriteProvider.Apply(img, cols[i], 8);
				}
				return;
			}
			else if (cardName == "WordleGameCard")
			{
				Color green = new Color(0.24f, 0.62f, 0.40f, 1f);
				Color yellow = new Color(0.82f, 0.62f, 0.20f, 1f);
				Color gray = new Color(0.36f, 0.35f, 0.42f, 1f);
				Color[] cols = { green, yellow, gray, green, green, green };
				for (int r = 0; r < 2; r++)
				{
					for (int c = 0; c < 3; c++)
					{
						GameObject t = new GameObject($"W_{r}_{c}", typeof(RectTransform), typeof(Image));
						t.transform.SetParent(rt, false);
						RectTransform trt = t.GetComponent<RectTransform>();
						float x0 = 0.08f + c * 0.29f;
						float y0 = r == 0 ? 0.52f : 0.12f;
						trt.anchorMin = new Vector2(x0, y0);
						trt.anchorMax = new Vector2(x0 + 0.25f, y0 + 0.36f);
						trt.offsetMin = Vector2.zero;
						trt.offsetMax = Vector2.zero;
						Image img = t.GetComponent<Image>();
						img.raycastTarget = false;
						RoundedSpriteProvider.Apply(img, cols[r * 3 + c], 6);
					}
				}
				return;
			}
			else if (cardName == "MiddleGameCard")
			{
				Color[] cols = {
					new Color(0.36f, 0.56f, 0.82f, 0.90f),
					accent,
					new Color(0.36f, 0.56f, 0.82f, 0.90f)
				};
				string[] glyphs = { "▼", "?", "▲" };
				float[] ys = { 0.68f, 0.38f, 0.08f };
				for (int i = 0; i < 3; i++)
				{
					GameObject bar = new GameObject($"M_{i}", typeof(RectTransform), typeof(Image));
					bar.transform.SetParent(rt, false);
					RectTransform brt = bar.GetComponent<RectTransform>();
					float pad = i == 1 ? 0.16f : 0.08f;
					brt.anchorMin = new Vector2(pad, ys[i]);
					brt.anchorMax = new Vector2(1f - pad, ys[i] + 0.24f);
					brt.offsetMin = Vector2.zero;
					brt.offsetMax = Vector2.zero;
					Image img = bar.GetComponent<Image>();
					img.raycastTarget = false;
					RoundedSpriteProvider.Apply(img, cols[i], 8);

					GameObject gObj = new GameObject("G", typeof(RectTransform), typeof(TextMeshProUGUI));
					gObj.transform.SetParent(bar.transform, false);
					StretchFull(gObj.GetComponent<RectTransform>());
					TextMeshProUGUI gtmp = gObj.GetComponent<TextMeshProUGUI>();
					if (_sharedFont != null) gtmp.font = _sharedFont;
					gtmp.text = glyphs[i];
					gtmp.fontSize = 20f;
					gtmp.fontStyle = FontStyles.Bold;
					gtmp.alignment = TextAlignmentOptions.Center;
					gtmp.color = i == 1 ? theme.BarBg : Color.white;
					gtmp.raycastTarget = false;
				}
				return;
			}
			else if (cardName == "LadderGameCard")
			{
				Color[] cols = {
					new Color(0.54f, 0.50f, 0.64f, 1f),
					new Color(0.84f, 0.58f, 0.24f, 1f),
					new Color(0.24f, 0.62f, 0.40f, 1f)
				};
				for (int i = 0; i < 3; i++)
				{
					GameObject step = new GameObject($"L_{i}", typeof(RectTransform), typeof(Image));
					step.transform.SetParent(rt, false);
					RectTransform srt = step.GetComponent<RectTransform>();
					float x0 = 0.06f + i * 0.15f;
					float y0 = 0.08f + i * 0.28f;
					srt.anchorMin = new Vector2(x0, y0);
					srt.anchorMax = new Vector2(x0 + 0.56f, y0 + 0.22f);
					srt.offsetMin = Vector2.zero;
					srt.offsetMax = Vector2.zero;
					Image img = step.GetComponent<Image>();
					img.raycastTarget = false;
					RoundedSpriteProvider.Apply(img, cols[i], 7);
				}
				return;
			}
			else if (cardName == "WheelGameCard")
			{
				// Dış çark diski + halka + bağlama çizgileri + harf düğümleri
				GameObject disc = new GameObject("Disc", typeof(RectTransform), typeof(Image));
				disc.transform.SetParent(rt, false);
				RectTransform drtDisc = disc.GetComponent<RectTransform>();
				drtDisc.anchorMin = new Vector2(0.10f, 0.04f);
				drtDisc.anchorMax = new Vector2(0.90f, 0.94f);
				drtDisc.offsetMin = Vector2.zero;
				drtDisc.offsetMax = Vector2.zero;
				Image discImg = disc.GetComponent<Image>();
				discImg.raycastTarget = false;
				Color discCol = theme.BarBg;
				discCol.a = 0.85f;
				RoundedSpriteProvider.ApplyCircle(discImg, discCol);

				GameObject ring = new GameObject("Ring", typeof(RectTransform), typeof(Image));
				ring.transform.SetParent(disc.transform, false);
				StretchFull(ring.GetComponent<RectTransform>());
				Image rimg = ring.GetComponent<Image>();
				rimg.raycastTarget = false;
				RoundedSpriteProvider.ApplyCircleBorder(rimg, accent, 8);

				Vector2[] nodePos = {
					new Vector2(0f, 40f),
					new Vector2(40f, 0f),
					new Vector2(0f, -40f),
					new Vector2(-40f, 0f)
				};
				for (int s = 0; s < 2; s++)
				{
					Vector2 a = nodePos[s];
					Vector2 b = nodePos[s + 1];
					Vector2 dir = b - a;
					GameObject line = new GameObject($"Line_{s}", typeof(RectTransform), typeof(Image));
					line.transform.SetParent(disc.transform, false);
					RectTransform lrt = line.GetComponent<RectTransform>();
					lrt.anchorMin = new Vector2(0.5f, 0.5f);
					lrt.anchorMax = new Vector2(0.5f, 0.5f);
					lrt.anchoredPosition = (a + b) * 0.5f;
					lrt.sizeDelta = new Vector2(dir.magnitude, 7f);
					lrt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
					Image limg = line.GetComponent<Image>();
					limg.color = accent;
					limg.raycastTarget = false;
				}

				for (int i = 0; i < 4; i++)
				{
					GameObject dot = new GameObject($"Dot_{i}", typeof(RectTransform), typeof(Image));
					dot.transform.SetParent(disc.transform, false);
					RectTransform drt = dot.GetComponent<RectTransform>();
					drt.anchorMin = new Vector2(0.5f, 0.5f);
					drt.anchorMax = new Vector2(0.5f, 0.5f);
					drt.anchoredPosition = nodePos[i];
					drt.sizeDelta = new Vector2(28f, 28f);
					Image dimg = dot.GetComponent<Image>();
					dimg.raycastTarget = false;
					RoundedSpriteProvider.ApplyCircle(dimg, i < 3 ? accent : theme.ButtonBg);
				}

				// Merkez karıştır ikonu
				GameObject hub = new GameObject("ShuffleDot", typeof(RectTransform), typeof(Image));
				hub.transform.SetParent(disc.transform, false);
				RectTransform hrt = hub.GetComponent<RectTransform>();
				hrt.anchorMin = new Vector2(0.5f, 0.5f);
				hrt.anchorMax = new Vector2(0.5f, 0.5f);
				hrt.sizeDelta = new Vector2(22f, 22f);
				Image himg = hub.GetComponent<Image>();
				himg.sprite = WordGameUIHelper.GetShuffleSprite();
				himg.color = theme.ButtonText;
				himg.raycastTarget = false;
			}
			else if (cardName == "SudokuGameCard")
			{
				string[] nums = { "9", "", "3", "", "5", "", "2", "", "7" };
				bool isLight = theme.Id == "daylight";
				Color cellCol = isLight
					? Color.Lerp(theme.ButtonBg, Color.black, 0.14f)
					: Color.Lerp(theme.ButtonBg, Color.white, 0.18f);
				for (int r = 0; r < 3; r++)
				{
					for (int c = 0; c < 3; c++)
					{
						int idx = r * 3 + c;
						GameObject cell = new GameObject($"S_{r}_{c}", typeof(RectTransform), typeof(Image));
						cell.transform.SetParent(rt, false);
						RectTransform crt = cell.GetComponent<RectTransform>();
						float x0 = 0.08f + c * 0.29f;
						float y0 = 0.68f - r * 0.29f;
						crt.anchorMin = new Vector2(x0, y0);
						crt.anchorMax = new Vector2(x0 + 0.26f, y0 + 0.26f);
						crt.offsetMin = Vector2.zero;
						crt.offsetMax = Vector2.zero;
						Image cimg = cell.GetComponent<Image>();
						cimg.raycastTarget = false;
						bool isAccent = idx == 4 || idx == 0 || idx == 8;
						RoundedSpriteProvider.Apply(cimg, isAccent ? accent : cellCol, 4);

						if (!string.IsNullOrEmpty(nums[idx]))
						{
							GameObject tObj = new GameObject("N", typeof(RectTransform), typeof(TextMeshProUGUI));
							tObj.transform.SetParent(cell.transform, false);
							StretchFull(tObj.GetComponent<RectTransform>());
							TextMeshProUGUI tmp = tObj.GetComponent<TextMeshProUGUI>();
							if (_sharedFont != null) tmp.font = _sharedFont;
							tmp.text = nums[idx];
							tmp.fontSize = 18f;
							tmp.fontStyle = FontStyles.Bold;
							tmp.alignment = TextAlignmentOptions.Center;
							tmp.color = isAccent ? theme.BarBg : theme.ButtonText;
							tmp.raycastTarget = false;
						}
					}
				}
			}
			else if (cardName == "FlowGameCard")
			{
				Color c1 = new Color(0.94f, 0.32f, 0.34f, 1f);
				Color c2 = new Color(0.24f, 0.68f, 0.96f, 1f);
				Color c3 = new Color(0.26f, 0.82f, 0.46f, 1f);

				void MakeBar(Vector2 aMin, Vector2 aMax, Color col)
				{
					GameObject bar = new GameObject("Pipe", typeof(RectTransform), typeof(Image));
					bar.transform.SetParent(rt, false);
					RectTransform brt = bar.GetComponent<RectTransform>();
					brt.anchorMin = aMin; brt.anchorMax = aMax;
					brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
					Image img = bar.GetComponent<Image>();
					img.color = col; img.raycastTarget = false;
				}
				void MakeDot(Vector2 center, Color col)
				{
					GameObject dot = new GameObject("Dot", typeof(RectTransform), typeof(Image));
					dot.transform.SetParent(rt, false);
					RectTransform drt = dot.GetComponent<RectTransform>();
					drt.anchorMin = center - new Vector2(0.11f, 0.11f);
					drt.anchorMax = center + new Vector2(0.11f, 0.11f);
					drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
					Image img = dot.GetComponent<Image>();
					img.raycastTarget = false;
					RoundedSpriteProvider.ApplyCircle(img, col);
				}

				MakeBar(new Vector2(0.18f, 0.72f), new Vector2(0.82f, 0.84f), c1);
				MakeDot(new Vector2(0.20f, 0.78f), c1);
				MakeDot(new Vector2(0.80f, 0.78f), c1);

				MakeBar(new Vector2(0.18f, 0.44f), new Vector2(0.56f, 0.56f), c2);
				MakeBar(new Vector2(0.44f, 0.18f), new Vector2(0.56f, 0.56f), c2);
				MakeDot(new Vector2(0.20f, 0.50f), c2);
				MakeDot(new Vector2(0.50f, 0.22f), c2);

				MakeBar(new Vector2(0.74f, 0.18f), new Vector2(0.86f, 0.56f), c3);
				MakeDot(new Vector2(0.80f, 0.50f), c3);
				MakeDot(new Vector2(0.80f, 0.22f), c3);
			}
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

			btnObj.GetComponent<Button>().onClick.AddListener(() =>
			{
				SoundManager.PlayTap();
				onClick?.Invoke();
			});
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

			GameObject card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button));
			card.transform.SetParent(_modeSelectModal.transform, false);
			card.GetComponent<Button>().transition = Selectable.Transition.None;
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

			float btnH = options.Length >= 5 ? 96f : 122f;
			float spacing = options.Length >= 5 ? 16f : 22f;
			float cardH = Mathf.Max(520f, 176f + options.Length * btnH + Mathf.Max(0, options.Length - 1) * spacing);
			ThemePalette theme = ThemeManager.CurrentTheme;
			Transform cardTr = _modeSelectModal.transform.Find("Card");
			if (cardTr != null)
			{
				RectTransform cardRt = cardTr.GetComponent<RectTransform>();
				if (cardRt != null) cardRt.sizeDelta = new Vector2(780f, cardH);
				Image cImg = cardTr.GetComponent<Image>();
				if (cImg != null) cImg.color = theme.BarBg;
				Outline cOl = cardTr.GetComponent<Outline>();
				if (cOl != null) cOl.effectColor = theme.ButtonBorder;
			}
			VerticalLayoutGroup listVlg = _modeSelectListRoot.GetComponent<VerticalLayoutGroup>();
			if (listVlg != null) listVlg.spacing = spacing;

			if (_modeSelectTitle != null)
			{
				_modeSelectTitle.text = title;
				_modeSelectTitle.color = theme.AccentText;
			}
			_modeSelectBackAction = onBack;
			if (_modeSelectBackBtn != null) _modeSelectBackBtn.SetActive(onBack != null);

			foreach (var opt in options)
			{
				GameObject btnObj = CreateHubButton(_modeSelectListRoot, "ModeOptBtn", opt.label, Vector2.zero, Vector2.zero, new Vector2(0f, btnH), () =>
				{
					opt.onClick?.Invoke();
				});
				TextMeshProUGUI bTmp = btnObj.GetComponentInChildren<TextMeshProUGUI>(true);
				if (bTmp != null) bTmp.fontSize = options.Length >= 5 ? 32f : 36f;
				LayoutElement le = btnObj.AddComponent<LayoutElement>();
				le.preferredHeight = btnH;
				le.minHeight = btnH - 8f;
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
					("5 x 5", () => OpenQueensDifficultyModal(5)),
					("6 x 6", () => OpenQueensDifficultyModal(6)),
					("7 x 7", () => OpenQueensDifficultyModal(7)),
					("8 x 8", () => OpenQueensDifficultyModal(8)),
					(tr ? "Rastgele (5x5–8x8)" : "Random (5x5–8x8)", () =>
					{
						_modeSelectModal.SetActive(false);
						gameController?.StartRandomGame();
					})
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
					("5 x 5", () => OpenPatchesDifficultyModal(5)),
					("6 x 6", () => OpenPatchesDifficultyModal(6)),
					("7 x 7", () => OpenPatchesDifficultyModal(7)),
					("8 x 8", () => OpenPatchesDifficultyModal(8)),
					(tr ? "Rastgele (5x5–8x8)" : "Random (5x5–8x8)", () =>
					{
						_modeSelectModal.SetActive(false);
						OpenRandomPatchesMode();
					})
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

		private void OpenWordWheelModal()
		{
			bool tr = ThemeManager.IsTurkish;
			ShowModeSelectModal(
				tr ? "KELİME ÇARKI - Dil Seç" : "WORD WHEEL - Language",
				new (string, System.Action)[]
				{
					("Türkçe (TR)", () => { _modeSelectModal.SetActive(false); OpenWordWheelMode(WordleLanguage.TR); }),
					("English (EN)", () => { _modeSelectModal.SetActive(false); OpenWordWheelMode(WordleLanguage.EN); })
				});
		}

		private void OpenPatchesMode(int boardSize, PatchesDifficulty difficulty = PatchesDifficulty.Medium)
		{
			HideAllPanels();
			_patchesController?.OpenPatches(boardSize, difficulty);
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
		}

		private void OpenRandomPatchesMode()
		{
			HideAllPanels();
			_patchesController?.OpenRandomPatches();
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

		private void OpenWordWheelMode(WordleLanguage language)
		{
			HideAllPanels();
			_wordWheelController?.OpenWordWheel(language);
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
		}

		private void OpenSudokuDiffModal()
		{
			bool tr = ThemeManager.IsTurkish;
			ShowModeSelectModal(
				"SUDOKU (9x9) - " + (tr ? "Zorluk Seç" : "Difficulty"),
				new (string, System.Action)[]
				{
					(tr ? "Kolay" : "Easy", () => { _modeSelectModal.SetActive(false); OpenSudokuMode(SudokuDifficulty.Easy); }),
					(tr ? "Orta" : "Medium", () => { _modeSelectModal.SetActive(false); OpenSudokuMode(SudokuDifficulty.Medium); }),
					(tr ? "Zor" : "Hard", () => { _modeSelectModal.SetActive(false); OpenSudokuMode(SudokuDifficulty.Hard); })
				});
		}

		private void OpenSudokuMode(SudokuDifficulty difficulty)
		{
			HideAllPanels();
			_sudokuController?.OpenSudoku(difficulty);
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
			_sudokuController?.RefreshThemeColors();
		}

		private void OpenFlowDiffModal()
		{
			bool tr = ThemeManager.IsTurkish;
			ShowModeSelectModal(
				"FLOW - " + (tr ? "Zorluk Seç" : "Difficulty"),
				new (string, System.Action)[]
				{
					(tr ? "Kolay (5x5)" : "Easy (5x5)", () => { _modeSelectModal.SetActive(false); OpenFlowMode(FlowDifficulty.Easy); }),
					(tr ? "Orta (6x6)" : "Medium (6x6)", () => { _modeSelectModal.SetActive(false); OpenFlowMode(FlowDifficulty.Medium); }),
					(tr ? "Zor (7x7)" : "Hard (7x7)", () => { _modeSelectModal.SetActive(false); OpenFlowMode(FlowDifficulty.Hard); }),
					(tr ? "Rastgele (5x5–7x7)" : "Random (5x5–7x7)", () => { _modeSelectModal.SetActive(false); OpenRandomFlowMode(); })
				});
		}

		private void OpenFlowMode(FlowDifficulty difficulty)
		{
			HideAllPanels();
			_flowController?.OpenFlow(difficulty);
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
			_flowController?.RefreshThemeColors();
		}

		private void OpenRandomFlowMode()
		{
			HideAllPanels();
			_flowController?.OpenRandomFlow();
			ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
			_flowController?.RefreshThemeColors();
		}

		public void ShowMainMenu()
		{
			HideAllPanels();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(true);
			if (_homePlaySubText != null)
				_homePlaySubText.text = ThemeManager.IsTurkish ? "8 Farklı Bulmaca Modu" : "8 Puzzle Modes";
			if (_homeDailySubText != null)
			{
				bool tr = ThemeManager.IsTurkish;
				int done = DailySaveService.GetTodayCompletedCount();
				int streak = DailySaveService.GetGeneralDailyStreak();
				_homeDailySubText.text = tr
					? $"Bugün: {done}/12  •  Seri: {streak} gün"
					: $"Today: {done}/12  •  Streak: {streak}d";
			}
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
			SyncDailyMenuFromCloudAsync();
		}

		private async void SyncDailyMenuFromCloudAsync()
		{
			if (!OnlineConfig.IsConfigured) return;
			bool changed = await SupabaseOnlineService.SyncMyTodayDailyScoresAsync();
			if (changed && _dailyMenuPanel != null && _dailyMenuPanel.activeSelf)
				RefreshDailyMenuUI();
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
			RebuildSettingsLayout();
		}

		public void ShowSettingsOverlayFromGame()
		{
			_settingsOpenedFromGame = true;
			RefreshSettingsUI();
			if (_settingsPanel != null)
			{
				_settingsPanel.SetActive(true);
				_settingsPanel.transform.SetAsLastSibling();
				RebuildSettingsLayout();
			}
		}

		private void RebuildSettingsLayout()
		{
			if (_settingsContentRect == null) return;
			Canvas.ForceUpdateCanvases();
			foreach (RectTransform child in _settingsContentRect)
				LayoutRebuilder.ForceRebuildLayoutImmediate(child);
			LayoutRebuilder.ForceRebuildLayoutImmediate(_settingsContentRect);
			ScrollRect sr = _settingsContentRect.GetComponentInParent<ScrollRect>();
			if (sr != null) sr.verticalNormalizedPosition = 1f;
		}

		private void OnSettingsBackClicked()
		{
			if (_settingsOpenedFromGame)
			{
				_settingsOpenedFromGame = false;
				if (_settingsPanel != null) _settingsPanel.SetActive(false);
				ThemeManager.ApplyToScene(_canvasRoot, _menuBackdrop);
				_patchesController?.RefreshThemeColors();
				_sudokuController?.RefreshThemeColors();
				_flowController?.RefreshThemeColors();
				ApplyLocalization();
				return;
			}
			ShowMainMenu();
		}

		private void Update()
		{
			// Dinamik FPS (OnDemandRendering): Dokunma veya tween animasyonu yokken render aralığını düşürerek pil/ısı tasarrufu sağlar
			bool pointerActive = UnityEngine.InputSystem.Pointer.current != null &&
				(UnityEngine.InputSystem.Pointer.current.press.isPressed ||
				 UnityEngine.InputSystem.Pointer.current.press.wasPressedThisFrame ||
				 UnityEngine.InputSystem.Pointer.current.press.wasReleasedThisFrame);
			bool keyActive = UnityEngine.InputSystem.Keyboard.current != null &&
				UnityEngine.InputSystem.Keyboard.current.anyKey.wasPressedThisFrame;
			bool hasActivity = pointerActive || keyActive || DOTween.TotalPlayingTweens() > 0;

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
				bool showTimer = !StatsSaveService.Data.zenModeEnabled;
				if (_queensTimerText.gameObject.activeSelf != showTimer)
					_queensTimerText.gameObject.SetActive(showTimer);
				int totalSec = Mathf.FloorToInt(gameController.CurrentElapsedSeconds);
				if (totalSec != _lastQueensTimerSec)
				{
					_lastQueensTimerSec = totalSec;
					int mins = totalSec / 60;
					int rem = totalSec % 60;
					_queensTimerText.text = $"{mins:00}:{rem:00}";
					_lastActiveInputOrTweenTime = Time.unscaledTime;
					if (OnDemandRendering.renderFrameInterval != 1)
						OnDemandRendering.renderFrameInterval = 1;
				}
			}

			UpdateSocialKeyboardOffset();
			HandleDeviceBackButton();
		}

		private void HandleDeviceBackButton()
		{
			if (UnityEngine.InputSystem.Keyboard.current == null ||
				!UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
				return;

			// 1. Önce açık modalları/pencereleri kapat
			if (_achievementsModal != null && _achievementsModal.activeSelf)
			{
				CloseAchievementsModal();
				return;
			}
			if (_virtualKeyboardObj != null && _virtualKeyboardObj.activeSelf)
			{
				HideVirtualKeyboard();
				return;
			}
			if (_profileBgPickerModal != null && _profileBgPickerModal.activeSelf)
			{
				_profileBgPickerModal.SetActive(false);
				return;
			}
			if (_cosmeticsModal != null && _cosmeticsModal.activeSelf)
			{
				CloseCosmeticsModal();
				return;
			}
			if (_removeFriendConfirmModal != null && _removeFriendConfirmModal.activeSelf)
			{
				_removeFriendConfirmModal.SetActive(false);
				return;
			}
			if (_bugReportModal != null && _bugReportModal.activeSelf)
			{
				_bugReportModal.SetActive(false);
				return;
			}
			if (_profileStatsModal != null && _profileStatsModal.activeSelf)
			{
				_profileStatsModal.SetActive(false);
				return;
			}
			if (_friendProfileModal != null && _friendProfileModal.activeSelf)
			{
				_friendProfileModal.SetActive(false);
				return;
			}
			if (_deleteAccountConfirmModal != null && _deleteAccountConfirmModal.activeSelf)
			{
				_deleteAccountConfirmModal.SetActive(false);
				return;
			}
			if (_privacyModal != null && _privacyModal.activeSelf)
			{
				_privacyModal.SetActive(false);
				return;
			}
			if (_nicknameModal != null && _nicknameModal.activeSelf)
			{
				_nicknameModal.SetActive(false);
				return;
			}
			if (_accountModal != null && _accountModal.activeSelf)
			{
				if (_accMainGroup != null && !_accMainGroup.activeSelf)
					SwitchAccountView(0);
				else
					CloseAccountModal();
				return;
			}
			if (_dailyResultModal != null && _dailyResultModal.activeSelf)
			{
				_dailyResultModal.SetActive(false);
				return;
			}
			if (_leaderboardModal != null && _leaderboardModal.activeSelf)
			{
				if (_lbDetailView != null && _lbDetailView.activeSelf)
					ShowLeaderboardGamesView();
				else
					_leaderboardModal.SetActive(false);
				return;
			}
			if (_resetConfirmModal != null && _resetConfirmModal.activeSelf)
			{
				_resetConfirmModal.SetActive(false);
				return;
			}
			if (_modeSelectModal != null && _modeSelectModal.activeSelf)
			{
				_modeSelectModal.SetActive(false);
				return;
			}

			// 2. Oyun içi HowToPlay / Dictionary modalı açıksa kapat
			if (TryCloseActiveGameModal(inGamePanel != null ? inGamePanel.transform : null) ||
				TryCloseActiveGameModal(_patchesController != null ? _patchesController.transform : null) ||
				TryCloseActiveGameModal(_wordleController != null ? _wordleController.transform : null) ||
				TryCloseActiveGameModal(_middleWordController != null ? _middleWordController.transform : null) ||
				TryCloseActiveGameModal(_wordLadderController != null ? _wordLadderController.transform : null) ||
				TryCloseActiveGameModal(_wordWheelController != null ? _wordWheelController.transform : null) ||
				TryCloseActiveGameModal(_sudokuController != null ? _sudokuController.transform : null) ||
				TryCloseActiveGameModal(_flowController != null ? _flowController.transform : null))
			{
				return;
			}

			// 3. Açık üst menüleri bir önceki menüye döndür
			if (_settingsPanel != null && _settingsPanel.activeSelf)
			{
				OnSettingsBackClicked();
				return;
			}
			if (_socialPanel != null && _socialPanel.activeSelf)
			{
				ClearSocialTransientInputs();
				if (_socialOpenedFromDaily) ShowDailyMenu();
				else ShowMainMenu();
				return;
			}
			if (_statsPanel != null && _statsPanel.activeSelf)
			{
				ShowMainMenu();
				return;
			}
			if (_dailyMenuPanel != null && _dailyMenuPanel.activeSelf)
			{
				ShowMainMenu();
				return;
			}
			if (mainMenuPanel != null && mainMenuPanel.activeSelf)
			{
				ShowMainMenu();
				return;
			}

			// 4. Aktif oyun içindeyken oyunun kendi geri dönüş butonunu tetikle
			if (inGamePanel != null && inGamePanel.activeSelf)
			{
				Button backBtn = inGamePanel.GetComponentInChildren<Button>(false);
				Transform rtm = inGamePanel.transform.Find("TopBar/ReturnToMenuButton");
				if (rtm != null && rtm.TryGetComponent<Button>(out var rb)) { rb.onClick.Invoke(); return; }
				if (backBtn != null) { backBtn.onClick.Invoke(); return; }
			}
			if (TryInvokeGameBackButton(_patchesController != null ? _patchesController.gameObject : null, "BackBtn") ||
				TryInvokeGameBackButton(_wordleController != null ? _wordleController.gameObject : null, "BackBtn") ||
				TryInvokeGameBackButton(_middleWordController != null ? _middleWordController.gameObject : null, "BackBtn") ||
				TryInvokeGameBackButton(_wordLadderController != null ? _wordLadderController.gameObject : null, "BackBtn") ||
				TryInvokeGameBackButton(_wordWheelController != null ? _wordWheelController.gameObject : null, "BackBtn") ||
				TryInvokeGameBackButton(_sudokuController != null ? _sudokuController.gameObject : null, "CloseBtn") ||
				TryInvokeGameBackButton(_flowController != null ? _flowController.gameObject : null, "CloseBtn"))
			{
				return;
			}
			if (victoryPanel != null && victoryPanel.activeSelf)
			{
				if (gameController != null && gameController.IsDailyMode) ShowDailyMenu();
				else ShowGameSelectMenu();
				return;
			}

			// 5. Ana menüdeyken uygulamadan çık
			if (_homeMenuPanel != null && _homeMenuPanel.activeSelf)
			{
				Application.Quit();
			}
		}

		private static bool TryCloseActiveGameModal(Transform gameRoot)
		{
			if (gameRoot == null || !gameRoot.gameObject.activeInHierarchy) return false;
			string[] modalNames = { "HowToPlayModal", "DictionaryModal", "MiddleDictModal", "BonusModal" };
			for (int i = 0; i < modalNames.Length; i++)
			{
				Transform m = gameRoot.Find(modalNames[i]);
				if (m != null && m.gameObject.activeSelf)
				{
					m.gameObject.SetActive(false);
					return true;
				}
			}
			return false;
		}

		private static bool TryInvokeGameBackButton(GameObject gameRoot, string btnName)
		{
			if (gameRoot == null || !gameRoot.activeInHierarchy) return false;
			foreach (Button b in gameRoot.GetComponentsInChildren<Button>(true))
			{
				if (b.gameObject.name == btnName && b.gameObject.activeInHierarchy)
				{
					b.onClick.Invoke();
					return true;
				}
			}
			return false;
		}

		private void UpdateSocialKeyboardOffset()
		{
			if (_socialPanel == null || !_socialPanel.activeInHierarchy)
			{
				if (_socialPanelRect != null && _socialPanelRect.anchoredPosition != Vector2.zero)
					_socialPanelRect.anchoredPosition = Vector2.zero;
				if (_accountCardRect != null && _accountCardRect.anchoredPosition != Vector2.zero)
					_accountCardRect.anchoredPosition = Vector2.zero;
				return;
			}

			bool accOpen = _accountModal != null && _accountModal.activeSelf;
			RectTransform activeRect = accOpen ? _accountCardRect : _socialPanelRect;
			RectTransform otherRect = accOpen ? _socialPanelRect : _accountCardRect;

			if (otherRect != null && otherRect.anchoredPosition != Vector2.zero)
				otherRect.anchoredPosition = Vector2.zero;
			if (activeRect == null) return;

			float targetY = 0f;
			if (TouchScreenKeyboard.visible)
			{
				var selected = UnityEngine.EventSystems.EventSystem.current != null
					? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject
					: null;
				TMP_InputField focusedInput = selected != null ? selected.GetComponent<TMP_InputField>() : null;
				if (focusedInput != null && focusedInput.isFocused)
				{
					float kbHeight = TouchScreenKeyboard.area.height > 10f
						? TouchScreenKeyboard.area.height
						: Screen.height * 0.44f;
					float kbTopY = kbHeight + Screen.height * 0.05f;

					Canvas rootCanvas = activeRect.GetComponentInParent<Canvas>();
					float scale = rootCanvas != null && rootCanvas.scaleFactor > 0.01f ? rootCanvas.scaleFactor : 1f;
					Camera cam = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;

					Vector3[] corners = new Vector3[4];
					focusedInput.GetComponent<RectTransform>().GetWorldCorners(corners);
					float currentBottomY = RectTransformUtility.WorldToScreenPoint(cam, corners[0]).y;
					float baseBottomY = currentBottomY - activeRect.anchoredPosition.y * scale;
					float neededShiftPx = Mathf.Max(0f, kbTopY - baseBottomY);
					targetY = neededShiftPx / scale;
				}
			}

			float currentY = activeRect.anchoredPosition.y;
			if (Mathf.Abs(currentY - targetY) > 0.5f)
			{
				float nextY = Mathf.Lerp(currentY, targetY, Mathf.Clamp01(Time.unscaledDeltaTime * 14f));
				activeRect.anchoredPosition = new Vector2(0f, nextY);
				_lastActiveInputOrTweenTime = Time.unscaledTime;
				if (OnDemandRendering.renderFrameInterval != 1)
					OnDemandRendering.renderFrameInterval = 1;
			}
			else if (currentY != targetY)
			{
				activeRect.anchoredPosition = new Vector2(0f, targetY);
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
			if (_queensGiveUpBtn != null) _queensGiveUpBtn.SetActive(gameController == null || !gameController.IsGameWon);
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
			if (gameController != null && !gameController.IsGameWon && !StatsSaveService.HasSeenHowTo("queens"))
			{
				StatsSaveService.MarkHowToSeen("queens");
				WordGameUIHelper.ShowHowToPlay(inGamePanel.transform, GameHowToType.Queens, _sharedFont, gameController.GetQueenSprite());
			}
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
					int bSize = gameController.CurrentBoardSize;
					string modeTitle = bSize == 7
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
			_wordWheelController?.CloseWordWheel();
			_sudokuController?.CloseSudoku();
			_flowController?.CloseFlow();
			if (_menuBackdrop != null) _menuBackdrop.SetActive(false);
			if (_homeMenuPanel != null) _homeMenuPanel.SetActive(false);
			if (_dailyMenuPanel != null) _dailyMenuPanel.SetActive(false);
			if (_socialPanel != null) _socialPanel.SetActive(false);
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
			StatsSaveService.OnAchievementsUnlocked -= EnqueueAchievementToasts;
			_popupSequence?.Kill();
			_queensHintSequence?.Kill();
		}
	}
}
