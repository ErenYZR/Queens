using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
using Queens.Data;
using Queens.Managers;
using Queens.Patches.Model;
using Queens.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Queens.Patches.Controller
{
	public class PatchesCellHandler : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler
	{
		public int X { get; private set; }
		public int Y { get; private set; }
		private Action<int, int> _onDown;
		private Action<int, int> _onEnter;
		private Action _onUp;

		public void Init(int x, int y, Action<int, int> onDown, Action<int, int> onEnter, Action onUp)
		{
			X = x;
			Y = y;
			_onDown = onDown;
			_onEnter = onEnter;
			_onUp = onUp;
		}

		public void OnPointerDown(PointerEventData eventData) => _onDown?.Invoke(X, Y);
		public void OnPointerEnter(PointerEventData eventData) => _onEnter?.Invoke(X, Y);
		public void OnPointerUp(PointerEventData eventData) => _onUp?.Invoke();
	}

	/// <summary>
	/// LinkedIn Patches (Shikaku) oyun modunun UI'ını, sürükleyerek dikdörtgen çizimini,
	/// ipucu/kontrol/geri al/temizle mekaniklerini, süreyi ve günlük/istatistik kaydını yönetir.
	/// </summary>
	public class PatchesController : MonoBehaviour
	{
		public event Action OnBackToMenuRequested;
		public event Action OnBackToDailyMenuRequested;
		public event Action OnSettingsRequested;

		private static readonly Color[] ExtraWarmColors =
		{
			new Color(0.92f, 0.72f, 0.30f, 1f),
			new Color(0.84f, 0.42f, 0.54f, 1f)
		};

		private static Color GetPatchColor(int colorIndex)
		{
			Color[] patchCols = ThemeManager.CurrentPatchesPalette.Colors;
			if (patchCols != null && patchCols.Length > 0)
			{
				int idx = ((colorIndex % patchCols.Length) + patchCols.Length) % patchCols.Length;
				return patchCols[idx];
			}
			return ExtraWarmColors[Mathf.Abs(colorIndex) % ExtraWarmColors.Length];
		}

		private PatchesDifficulty _difficulty = PatchesDifficulty.Medium;
		private readonly Dictionary<(int size, PatchesDifficulty diff), PatchesLevel> _prewarmedLevels =
			new Dictionary<(int size, PatchesDifficulty diff), PatchesLevel>();
		private readonly object _prewarmLock = new object();

		private bool _isBuilt;
		private TMP_FontAsset _sharedFont;
		private Sprite _roundedSprite;

		private int _boardSize = 6;
		private PatchesLevel _level;
		private readonly List<PatchesRect> _placedPatches = new List<PatchesRect>();
		private readonly Stack<List<PatchesRect>> _undoStack = new Stack<List<PatchesRect>>();

		private bool _isGameWon;
		private bool _isDailyMode;
		private bool _usedHint;
		private bool _usedCheck;
		private string _dailyDateKey;
		private string _dailyModeKey;

		private float _startTime;
		private float _accumulatedElapsed;
		private float _finalElapsed;
		private int _lastTimerSec = -1;

		private bool _isDragging;
		private Vector2Int _dragStart;
		private Vector2Int _dragEnd;
		private int _dragMinX;
		private int _dragMaxX;
		private int _dragMinY;
		private int _dragMaxY;
		private int _resizingPatchIndex = -1;
		private Vector2Int _resizeAnchor;

		// UI Referansları
		private RectTransform _boardFrameRect;
		private RectTransform _gridContainerRect;
		private GridLayoutGroup _gridLayout;
		private Image[,] _cellBgs;
		private TextMeshProUGUI[,] _cellTexts;
		private RectTransform _patchesOverlayRect;
		private RectTransform _previewOverlayRect;
		private RectTransform _cluesOverlayRect;
		private RectTransform _previewTextOverlayRect;
		private RectTransform _previewRectTr;
		private RectTransform _previewTextRectTr;
		private Image _previewImg;
		private TextMeshProUGUI _previewText;

		private TextMeshProUGUI _timerText;
		private TextMeshProUGUI _modeSubtitleText;
		private GameObject _sizeBtnObj;
		private TextMeshProUGUI _sizeBtnText;
		private GameObject _giveUpBtnObj;
		private GameObject _bottomBarObj;
		private GameObject _newGameBtnObj;
		private GameObject _dailyShareBtnObj;
		private TextMeshProUGUI _dailyShareBtnText;
		private string _lastShareText;

		private GameObject _hintBoxObj;
		private GameObject _hintDismissOverlay;
		private TextMeshProUGUI _hintBoxText;
		private Sequence _hintSeq;

		private GameObject _victoryBannerObj;
		private TextMeshProUGUI _victoryBannerText;

		private bool _isRandomMode;

		public void OpenPatches(int boardSize = 6, PatchesDifficulty difficulty = PatchesDifficulty.Medium)
		{
			_isRandomMode = false;
			_isDailyMode = false;
			_boardSize = Mathf.Clamp(boardSize, 5, 8);
			_difficulty = difficulty;
			gameObject.SetActive(true);
			EnsureBuilt();
			if (_sizeBtnObj != null) _sizeBtnObj.SetActive(true);
			StartNewGame(_boardSize, null, _difficulty);
			if (!StatsSaveService.HasSeenHowTo("patches"))
			{
				StatsSaveService.MarkHowToSeen("patches");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Patches, _sharedFont);
			}
		}

		public void OpenRandomPatches()
		{
			_isRandomMode = true;
			_isDailyMode = false;
			_boardSize = UnityEngine.Random.Range(5, 9);
			PatchesDifficulty[] diffs = { PatchesDifficulty.Easy, PatchesDifficulty.Medium, PatchesDifficulty.Hard };
			_difficulty = diffs[UnityEngine.Random.Range(0, diffs.Length)];
			gameObject.SetActive(true);
			EnsureBuilt();
			if (_sizeBtnObj != null) _sizeBtnObj.SetActive(true);
			StartNewGame(_boardSize, null, _difficulty);
			if (!StatsSaveService.HasSeenHowTo("patches"))
			{
				StatsSaveService.MarkHowToSeen("patches");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Patches, _sharedFont);
			}
		}

		public void RefreshThemeColors()
		{
			if (!_isBuilt || !gameObject.activeInHierarchy || _level == null) return;
			RebuildBoardCells();
			RedrawPlacedPatches();
		}

		public void OpenDailyPatches(int boardSize, string dateKey, int seed, PatchesDifficulty difficulty = PatchesDifficulty.Medium)
		{
			_isRandomMode = false;
			_isDailyMode = true;
			_boardSize = boardSize == 7 ? 7 : 6;
			_difficulty = difficulty;
			_dailyDateKey = dateKey;
			_dailyModeKey = "patches_daily";
			gameObject.SetActive(true);
			EnsureBuilt();
			if (_sizeBtnObj != null) _sizeBtnObj.SetActive(false);

			DailyPuzzleResult completed = DailySaveService.GetResult(dateKey, _dailyModeKey);
			if (completed != null && completed.completed)
			{
				OpenCompletedDailyPatches(completed, seed);
				return;
			}

			StartNewGame(_boardSize, seed, _difficulty);
			if (!StatsSaveService.HasSeenHowTo("patches"))
			{
				StatsSaveService.MarkHowToSeen("patches");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Patches, _sharedFont);
			}

			ActivePatchesSession saved = SessionSaveService.GetDailyPatchesSession();
			if (saved != null && saved.hasActiveGame && saved.dateKey == dateKey &&
				saved.boardSize == _boardSize && saved.difficulty == (int)_difficulty)
			{
				_placedPatches.Clear();
				if (saved.placedPatches != null)
					_placedPatches.AddRange(saved.placedPatches);
				_accumulatedElapsed = Mathf.Max(0f, saved.elapsedSeconds);
				_startTime = Time.realtimeSinceStartup;
				_usedHint = saved.usedHint;
				_usedCheck = saved.usedCheck;
				_lastTimerSec = -1;
				RedrawPlacedPatches();
			}
		}

		private void SaveActiveDailyPatchesSession()
		{
			if (!_isBuilt || !_isDailyMode || _isGameWon) return;
			float delta = _startTime > 0f ? Mathf.Max(0f, Time.realtimeSinceStartup - _startTime) : 0f;
			float totalElapsed = _accumulatedElapsed + delta;

			var session = SessionSaveService.GetDailyPatchesSession();
			session.hasActiveGame = true;
			session.dateKey = _dailyDateKey;
			session.boardSize = _boardSize;
			session.difficulty = (int)_difficulty;
			session.placedPatches = new List<PatchesRect>(_placedPatches);
			session.elapsedSeconds = totalElapsed;
			session.usedHint = _usedHint;
			session.usedCheck = _usedCheck;
			SessionSaveService.Save();
		}

		public void ClosePatches()
		{
			if (_isBuilt && !_isGameWon && _startTime > 0f)
			{
				float delta = Mathf.Max(0f, Time.realtimeSinceStartup - _startTime);
				_accumulatedElapsed += delta;
				StatsSaveService.AddPlayTime(delta);
				StatsSaveService.Save();
				_startTime = 0f;
			}
			SaveActiveDailyPatchesSession();
			gameObject.SetActive(false);
		}

		private void OnApplicationPause(bool pauseStatus) => HandleBackgroundState(pauseStatus);
		private void OnApplicationFocus(bool hasFocus) => HandleBackgroundState(!hasFocus);
		private void OnApplicationQuit() => SaveActiveDailyPatchesSession();

		private void HandleBackgroundState(bool paused)
		{
			if (!_isBuilt || _isGameWon || !gameObject.activeInHierarchy) return;
			if (paused)
			{
				if (_startTime > 0f)
				{
					float delta = Mathf.Max(0f, Time.realtimeSinceStartup - _startTime);
					_accumulatedElapsed += delta;
					StatsSaveService.AddPlayTime(delta);
					StatsSaveService.Save();
					_startTime = 0f;
				}
				SaveActiveDailyPatchesSession();
			}
			else
			{
				_startTime = Time.realtimeSinceStartup;
			}
		}

		private void Update()
		{
			if (!_isBuilt || !gameObject.activeInHierarchy || _timerText == null) return;
			bool showTimer = !StatsSaveService.Data.zenModeEnabled;
			if (_timerText.gameObject.activeSelf != showTimer)
				_timerText.gameObject.SetActive(showTimer);
			float elapsed = _isGameWon
				? _finalElapsed
				: (_accumulatedElapsed + (_startTime > 0f ? Mathf.Max(0f, Time.realtimeSinceStartup - _startTime) : 0f));
			int sec = Mathf.FloorToInt(elapsed);
			if (sec != _lastTimerSec)
			{
				_lastTimerSec = sec;
				_timerText.text = $"{sec / 60:00}:{sec % 60:00}";
			}
		}

		private void EnsureBuilt()
		{
			if (_isBuilt) return;
			_isBuilt = true;

			if (GetComponent<SafeAreaFitter>() == null)
				gameObject.AddComponent<SafeAreaFitter>();

			_roundedSprite = RoundedSpriteProvider.Get(16);
			var existingTmp = FindAnyObjectByType<TextMeshProUGUI>(FindObjectsInactive.Include);
			_sharedFont = WordGameUIHelper.GetSharedBoldFont(existingTmp != null ? existingTmp.font : null);

			BuildUI();
			ThemeManager.ApplyToScene(transform.parent, null);
		}

		private void BuildUI()
		{
			// 1. Standart Üst Bar (X, Pes, Sayaç, 6x6/7x7, ?, Ayar)
			GameObject topBar = new GameObject("PatchesTopPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			topBar.transform.SetParent(transform, false);
			RectTransform topRect = topBar.GetComponent<RectTransform>();
			topRect.anchorMin = new Vector2(0f, 1f);
			topRect.anchorMax = new Vector2(1f, 1f);
			topRect.pivot = new Vector2(0.5f, 1f);
			topRect.anchoredPosition = Vector2.zero;
			topRect.sizeDelta = new Vector2(0f, 150f);
			topBar.GetComponent<Image>().color = Color.clear;
			topBar.GetComponent<Image>().raycastTarget = false;

			GameObject topFullBg = new GameObject("TopFullBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			topFullBg.transform.SetParent(topBar.transform, false);
			topFullBg.transform.SetAsFirstSibling();
			RectTransform bleedRect = topFullBg.GetComponent<RectTransform>();
			bleedRect.anchorMin = Vector2.zero;
			bleedRect.anchorMax = Vector2.one;
			bleedRect.offsetMin = new Vector2(-300f, 0f);
			bleedRect.offsetMax = new Vector2(300f, 400f);
			Image bleedImg = topFullBg.GetComponent<Image>();
			bleedImg.color = new Color(0.10f, 0.08f, 0.12f, 0.90f);
			bleedImg.raycastTarget = false;

			WordGameUIHelper.CreateStyledButton(topBar.transform, "BackBtn", "X", _sharedFont, new Vector2(0f, 0.5f), new Vector2(76f, 0f), new Vector2(100f, 100f), () =>
			{
				ClosePatches();
				if (_isDailyMode) OnBackToDailyMenuRequested?.Invoke();
				else OnBackToMenuRequested?.Invoke();
			}, 36f);

			_giveUpBtnObj = WordGameUIHelper.CreateStyledButton(topBar.transform, "GiveUpBtn", "Pes", _sharedFont, new Vector2(0f, 0.5f), new Vector2(184f, 0f), new Vector2(100f, 96f), GiveUpLevel, 26f);

			GameObject timerObj = new GameObject("PatchesTimer", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			timerObj.transform.SetParent(topBar.transform, false);
			RectTransform tRect = timerObj.GetComponent<RectTransform>();
			tRect.anchorMin = new Vector2(0.5f, 0.5f);
			tRect.anchorMax = new Vector2(0.5f, 0.5f);
			tRect.anchoredPosition = Vector2.zero;
			tRect.sizeDelta = new Vector2(260f, 80f);
			_timerText = timerObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _timerText.font = _sharedFont;
			_timerText.fontSize = 36f;
			_timerText.fontStyle = FontStyles.Bold;
			_timerText.alignment = TextAlignmentOptions.Center;
			_timerText.color = new Color(0.95f, 0.80f, 0.48f, 1f);
			_timerText.text = "00:00";
			_timerText.raycastTarget = false;

			_sizeBtnObj = WordGameUIHelper.CreateStyledButton(topBar.transform, "SizeBtn", "6x6", _sharedFont, new Vector2(1f, 0.5f), new Vector2(-280f, 0f), new Vector2(92f, 92f), ToggleBoardSize, 26f);
			_sizeBtnText = _sizeBtnObj.GetComponentInChildren<TextMeshProUGUI>(true);

			WordGameUIHelper.CreateStyledButton(topBar.transform, "HowToBtn", "?", _sharedFont, new Vector2(1f, 0.5f), new Vector2(-178f, 0f), new Vector2(88f, 92f), () =>
			{
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Patches, _sharedFont);
			}, 34f);

			GameObject pSetBtn = WordGameUIHelper.CreateStyledButton(topBar.transform, "InGameSettingsBtn", "", _sharedFont, new Vector2(1f, 0.5f), new Vector2(-76f, 0f), new Vector2(104f, 92f), () => OnSettingsRequested?.Invoke(), 26f);
			WordGameUIHelper.ApplyGearIcon(pSetBtn, 46f);

			// 1b. Mod Alt Başlığı (Patches • 6x6 Zor)
			GameObject subObj = new GameObject("ModeSubtitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(Shadow));
			subObj.transform.SetParent(transform, false);
			RectTransform subRt = subObj.GetComponent<RectTransform>();
			subRt.anchorMin = new Vector2(0.5f, 0.875f);
			subRt.anchorMax = new Vector2(0.5f, 0.875f);
			subRt.sizeDelta = new Vector2(780f, 64f);
			_modeSubtitleText = subObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _modeSubtitleText.font = _sharedFont;
			_modeSubtitleText.fontSize = 42f;
			_modeSubtitleText.fontStyle = FontStyles.Bold;
			_modeSubtitleText.alignment = TextAlignmentOptions.Center;
			_modeSubtitleText.color = ThemeManager.CurrentTheme.AccentText;
			_modeSubtitleText.outlineWidth = 0.28f;
			_modeSubtitleText.outlineColor = new Color32(10, 8, 16, 255);
			_modeSubtitleText.raycastTarget = false;
			Shadow subSh = subObj.GetComponent<Shadow>();
			subSh.effectColor = new Color(0f, 0f, 0f, 0.75f);
			subSh.effectDistance = new Vector2(0f, -3f);

			// 2. Tahta Çerçevesi + Grid + Yama Overlay + Sayı Katmanı + Önizleme Metin Katmanı (en üstte)
			GameObject frameObj = new GameObject("BoardFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Shadow));
			frameObj.transform.SetParent(transform, false);
			_boardFrameRect = frameObj.GetComponent<RectTransform>();
			_boardFrameRect.anchorMin = new Vector2(0.5f, 0.50f);
			_boardFrameRect.anchorMax = new Vector2(0.5f, 0.50f);
			RoundedSpriteProvider.Apply(frameObj.GetComponent<Image>(), new Color(0.10f, 0.08f, 0.12f, 0.90f), 20);
			Outline fOl = frameObj.GetComponent<Outline>();
			fOl.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.90f);
			fOl.effectDistance = new Vector2(6f, 6f);
			Shadow fSh = frameObj.GetComponent<Shadow>();
			fSh.effectColor = new Color(0f, 0f, 0f, 0.55f);
			fSh.effectDistance = new Vector2(0f, -10f);

			GameObject gridObj = new GameObject("PatchesGrid", typeof(RectTransform), typeof(GridLayoutGroup));
			gridObj.transform.SetParent(frameObj.transform, false);
			_gridContainerRect = gridObj.GetComponent<RectTransform>();
			_gridContainerRect.anchorMin = new Vector2(0.5f, 0.5f);
			_gridContainerRect.anchorMax = new Vector2(0.5f, 0.5f);
			_gridLayout = gridObj.GetComponent<GridLayoutGroup>();
			_gridLayout.spacing = new Vector2(4f, 4f);
			_gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;

			GameObject overlayObj = new GameObject("PatchesOverlay", typeof(RectTransform));
			overlayObj.transform.SetParent(frameObj.transform, false);
			_patchesOverlayRect = overlayObj.GetComponent<RectTransform>();
			_patchesOverlayRect.anchorMin = new Vector2(0.5f, 0.5f);
			_patchesOverlayRect.anchorMax = new Vector2(0.5f, 0.5f);

			GameObject prevLayerObj = new GameObject("PreviewOverlay", typeof(RectTransform));
			prevLayerObj.transform.SetParent(frameObj.transform, false);
			_previewOverlayRect = prevLayerObj.GetComponent<RectTransform>();
			_previewOverlayRect.anchorMin = new Vector2(0.5f, 0.5f);
			_previewOverlayRect.anchorMax = new Vector2(0.5f, 0.5f);

			GameObject cluesLayerObj = new GameObject("CluesOverlay", typeof(RectTransform));
			cluesLayerObj.transform.SetParent(frameObj.transform, false);
			_cluesOverlayRect = cluesLayerObj.GetComponent<RectTransform>();
			_cluesOverlayRect.anchorMin = new Vector2(0.5f, 0.5f);
			_cluesOverlayRect.anchorMax = new Vector2(0.5f, 0.5f);

			GameObject prevTxtLayerObj = new GameObject("PreviewTextOverlay", typeof(RectTransform));
			prevTxtLayerObj.transform.SetParent(frameObj.transform, false);
			_previewTextOverlayRect = prevTxtLayerObj.GetComponent<RectTransform>();
			_previewTextOverlayRect.anchorMin = new Vector2(0.5f, 0.5f);
			_previewTextOverlayRect.anchorMax = new Vector2(0.5f, 0.5f);

			GameObject prevObj = new GameObject("DragPreview", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			prevObj.transform.SetParent(prevLayerObj.transform, false);
			_previewRectTr = prevObj.GetComponent<RectTransform>();
			_previewImg = prevObj.GetComponent<Image>();
			RoundedSpriteProvider.Apply(_previewImg, new Color(0.95f, 0.80f, 0.48f, 0.22f), 14);
			_previewImg.raycastTarget = false;
			CreateBorderFrame(prevObj.transform, Color.white, 4f);
			prevObj.SetActive(false);

			GameObject pTxtObj = new GameObject("PreviewArea", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			pTxtObj.transform.SetParent(prevTxtLayerObj.transform, false);
			_previewTextRectTr = pTxtObj.GetComponent<RectTransform>();
			_previewText = pTxtObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _previewText.font = _sharedFont;
			_previewText.fontSize = 36f;
			_previewText.fontStyle = FontStyles.Bold;
			_previewText.alignment = TextAlignmentOptions.Center;
			_previewText.color = Color.white;
			_previewText.raycastTarget = false;
			pTxtObj.SetActive(false);

			// 4. Alt Bar (4 Eşit Buton: İpucu, Kontrol, Geri Al, Temizle)
			GameObject bottomBar = new GameObject("PatchesBottomPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup));
			bottomBar.transform.SetParent(transform, false);
			_bottomBarObj = bottomBar;
			RectTransform botRect = bottomBar.GetComponent<RectTransform>();
			botRect.anchorMin = new Vector2(0f, 0f);
			botRect.anchorMax = new Vector2(1f, 0f);
			botRect.pivot = new Vector2(0.5f, 0f);
			botRect.anchoredPosition = Vector2.zero;
			botRect.sizeDelta = new Vector2(0f, 140f);
			bottomBar.GetComponent<Image>().color = Color.clear;
			bottomBar.GetComponent<Image>().raycastTarget = false;

			GameObject botFullBg = new GameObject("BottomFullBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
			botFullBg.GetComponent<LayoutElement>().ignoreLayout = true;
			botFullBg.transform.SetParent(bottomBar.transform, false);
			botFullBg.transform.SetAsFirstSibling();
			RectTransform bBleed = botFullBg.GetComponent<RectTransform>();
			bBleed.anchorMin = Vector2.zero;
			bBleed.anchorMax = Vector2.one;
			bBleed.offsetMin = new Vector2(-300f, -400f);
			bBleed.offsetMax = new Vector2(300f, 0f);
			Image bImg = botFullBg.GetComponent<Image>();
			bImg.color = new Color(0.10f, 0.08f, 0.12f, 0.90f);
			bImg.raycastTarget = false;

			HorizontalLayoutGroup hlg = bottomBar.GetComponent<HorizontalLayoutGroup>();
			hlg.spacing = 14f;
			hlg.padding = new RectOffset(24, 24, 16, 16);
			hlg.childAlignment = TextAnchor.MiddleCenter;
			hlg.childControlWidth = true;
			hlg.childControlHeight = true;
			hlg.childForceExpandWidth = true;
			hlg.childForceExpandHeight = true;

			WordGameUIHelper.CreateStyledButton(bottomBar.transform, "HintBtn", "İpucu", _sharedFont, Vector2.zero, Vector2.zero, Vector2.zero, UseHint, 26f);
			WordGameUIHelper.CreateStyledButton(bottomBar.transform, "CheckBtn", "Kontrol", _sharedFont, Vector2.zero, Vector2.zero, Vector2.zero, CheckErrors, 26f);
			WordGameUIHelper.CreateStyledButton(bottomBar.transform, "UndoBtn", "Geri Al", _sharedFont, Vector2.zero, Vector2.zero, Vector2.zero, UndoLastMove, 26f);
			WordGameUIHelper.CreateStyledButton(bottomBar.transform, "ClearBtn", "Temizle", _sharedFont, Vector2.zero, Vector2.zero, Vector2.zero, ClearBoard, 26f);

			foreach (TextMeshProUGUI bt in bottomBar.GetComponentsInChildren<TextMeshProUGUI>(true))
			{
				bt.enableAutoSizing = true;
				bt.fontSizeMin = 18f;
				bt.fontSizeMax = 28f;
			}

			// 5. İpucu / Uyarı Kutusu + Boşluğa Dokununca Kapatma
			_hintDismissOverlay = new GameObject("PatchesHintDismissOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_hintDismissOverlay.transform.SetParent(transform, false);
			RectTransform ovr = _hintDismissOverlay.GetComponent<RectTransform>();
			ovr.anchorMin = Vector2.zero;
			ovr.anchorMax = Vector2.one;
			ovr.offsetMin = new Vector2(-300f, -400f);
			ovr.offsetMax = new Vector2(300f, 400f);
			_hintDismissOverlay.GetComponent<Image>().color = Color.clear;
			Button ovBtn = _hintDismissOverlay.GetComponent<Button>();
			ovBtn.transition = Selectable.Transition.None;
			ovBtn.onClick.AddListener(HideHintBox);
			_hintDismissOverlay.SetActive(false);

			_hintBoxObj = new GameObject("QueensHintBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button));
			_hintBoxObj.transform.SetParent(transform, false);
			Button hbBtn = _hintBoxObj.GetComponent<Button>();
			hbBtn.transition = Selectable.Transition.None;
			hbBtn.onClick.AddListener(HideHintBox);
			RectTransform hbRect = _hintBoxObj.GetComponent<RectTransform>();
			hbRect.anchorMin = new Vector2(0.5f, 0.165f);
			hbRect.anchorMax = new Vector2(0.5f, 0.165f);
			hbRect.sizeDelta = new Vector2(880f, 92f);
			ThemePalette theme = ThemeManager.CurrentTheme;
			RoundedSpriteProvider.Apply(_hintBoxObj.GetComponent<Image>(), theme.BarBg, 16);
			Outline hOl = _hintBoxObj.GetComponent<Outline>();
			hOl.effectColor = theme.ButtonBorder;
			hOl.effectDistance = new Vector2(2.5f, 2.5f);

			GameObject htObj = new GameObject("HintText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			htObj.transform.SetParent(_hintBoxObj.transform, false);
			RectTransform htrt = htObj.GetComponent<RectTransform>();
			htrt.anchorMin = Vector2.zero;
			htrt.anchorMax = Vector2.one;
			htrt.offsetMin = new Vector2(24f, 8f);
			htrt.offsetMax = new Vector2(-24f, -8f);
			_hintBoxText = htObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _hintBoxText.font = _sharedFont;
			_hintBoxText.fontSize = 26f;
			_hintBoxText.fontStyle = FontStyles.Bold;
			_hintBoxText.alignment = TextAlignmentOptions.Center;
			_hintBoxText.textWrappingMode = TextWrappingModes.Normal;
			_hintBoxText.color = Color.white;
			_hintBoxText.raycastTarget = false;
			_hintBoxObj.SetActive(false);

			// 6. Oyun Sonu Banner + Yeni Bölüm / Paylaş Butonları
			_victoryBannerObj = new GameObject("PatchesVictoryBanner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			_victoryBannerObj.transform.SetParent(transform, false);
			RectTransform vbRect = _victoryBannerObj.GetComponent<RectTransform>();
			vbRect.anchorMin = new Vector2(0.5f, 0.835f);
			vbRect.anchorMax = new Vector2(0.5f, 0.835f);
			vbRect.sizeDelta = new Vector2(680f, 82f);
			RoundedSpriteProvider.Apply(_victoryBannerObj.GetComponent<Image>(), new Color(0.18f, 0.48f, 0.34f, 0.96f), 18);
			Outline vbOl = _victoryBannerObj.GetComponent<Outline>();
			vbOl.effectColor = new Color(0.95f, 0.80f, 0.48f, 0.9f);
			vbOl.effectDistance = new Vector2(2.5f, 2.5f);
			GameObject vtObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			vtObj.transform.SetParent(_victoryBannerObj.transform, false);
			RectTransform vtrt = vtObj.GetComponent<RectTransform>();
			vtrt.anchorMin = Vector2.zero;
			vtrt.anchorMax = Vector2.one;
			vtrt.offsetMin = new Vector2(16f, 4f);
			vtrt.offsetMax = new Vector2(-16f, -4f);
			_victoryBannerText = vtObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _victoryBannerText.font = _sharedFont;
			_victoryBannerText.fontSize = 30f;
			_victoryBannerText.fontStyle = FontStyles.Bold;
			_victoryBannerText.alignment = TextAlignmentOptions.Center;
			_victoryBannerText.color = Color.white;
			_victoryBannerText.raycastTarget = false;
			_victoryBannerObj.SetActive(false);

			_newGameBtnObj = WordGameUIHelper.CreateStyledButton(transform, "NewPatchesBtn", "Sonraki Bölüm", _sharedFont, new Vector2(0.5f, 0.145f), Vector2.zero, new Vector2(440f, 92f), () =>
			{
				SoundManager.PlayNewPuzzle();
				if (_isRandomMode)
				{
					int rSize = UnityEngine.Random.Range(5, 9);
					PatchesDifficulty[] diffs = { PatchesDifficulty.Easy, PatchesDifficulty.Medium, PatchesDifficulty.Hard };
					StartNewGame(rSize, null, diffs[UnityEngine.Random.Range(0, diffs.Length)]);
				}
				else
				{
					StartNewGame(_boardSize);
				}
			}, 30f);
			_newGameBtnObj.SetActive(false);

			_dailyShareBtnObj = WordGameUIHelper.CreateStyledButton(transform, "DailySharePatchesBtn", "Paylaş", _sharedFont, new Vector2(0.5f, 0.145f), Vector2.zero, new Vector2(400f, 92f), () =>
			{
				if (!string.IsNullOrEmpty(_lastShareText))
				{
					GUIUtility.systemCopyBuffer = _lastShareText;
					if (_dailyShareBtnText != null)
						_dailyShareBtnText.text = ThemeManager.IsTurkish ? "Kopyalandı!" : "Copied!";
				}
			}, 30f);
			_dailyShareBtnText = _dailyShareBtnObj.GetComponentInChildren<TextMeshProUGUI>(true);
			_dailyShareBtnObj.SetActive(false);
		}

		private void PrewarmInBackground(int size, PatchesDifficulty diff)
		{
			lock (_prewarmLock)
			{
				if (_prewarmedLevels.ContainsKey((size, diff))) return;
			}
			Task.Run(() =>
			{
				PatchesLevel lvl = PatchesGenerator.GenerateValidLevel(size, null, diff);
				if (lvl == null) return;
				lock (_prewarmLock)
				{
					_prewarmedLevels[(size, diff)] = lvl;
				}
			});
		}

		private void ToggleBoardSize()
		{
			if (_isDailyMode) return;
			StartNewGame(_boardSize == 6 ? 7 : 6);
		}

		public void StartNewGame(int boardSize, int? deterministicSeed = null, PatchesDifficulty? difficulty = null)
		{
			_boardSize = boardSize == 7 ? 7 : 6;
			if (difficulty.HasValue) _difficulty = difficulty.Value;

			PatchesLevel cached = null;
			if (!deterministicSeed.HasValue)
			{
				lock (_prewarmLock)
				{
					if (_prewarmedLevels.TryGetValue((_boardSize, _difficulty), out cached))
						_prewarmedLevels.Remove((_boardSize, _difficulty));
				}
			}

			_level = cached ?? PatchesGenerator.GenerateValidLevel(_boardSize, deterministicSeed, _difficulty);
			if (!deterministicSeed.HasValue)
				PrewarmInBackground(_boardSize, _difficulty);
			_placedPatches.Clear();
			_undoStack.Clear();

			_isGameWon = false;
			_usedHint = false;
			_usedCheck = false;
			_isDragging = false;
			_accumulatedElapsed = 0f;
			_finalElapsed = 0f;
			_lastTimerSec = -1;
			_startTime = Time.realtimeSinceStartup;

			if (_sizeBtnText != null) _sizeBtnText.text = $"{_boardSize}x{_boardSize}";
			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(true);
			if (_bottomBarObj != null) _bottomBarObj.SetActive(true);
			if (_newGameBtnObj != null) _newGameBtnObj.SetActive(false);
			if (_dailyShareBtnObj != null) _dailyShareBtnObj.SetActive(false);
			if (_victoryBannerObj != null) _victoryBannerObj.SetActive(false);
			if (_previewRectTr != null) _previewRectTr.gameObject.SetActive(false);
			if (_previewTextRectTr != null) _previewTextRectTr.gameObject.SetActive(false);
			HideHintBox();

			RefreshLocalizedButtons();
			UpdateModeSubtitle();
			RebuildBoardCells();
			RedrawPlacedPatches();
		}

		private void UpdateModeSubtitle()
		{
			if (_modeSubtitleText == null) return;
			bool tr = ThemeManager.IsTurkish;
			string diffStr = _difficulty == PatchesDifficulty.Easy
				? (tr ? "Kolay" : "Easy")
				: (_difficulty == PatchesDifficulty.Hard ? (tr ? "Zor" : "Hard") : (tr ? "Orta" : "Medium"));
			string prefix = _isDailyMode ? (tr ? "Günlük Patches" : "Daily Patches") : "Patches";
			_modeSubtitleText.text = $"{prefix} • {_boardSize}x{_boardSize} {diffStr}";
			_modeSubtitleText.color = ThemeManager.CurrentTheme.AccentText;
		}

		private void OpenCompletedDailyPatches(DailyPuzzleResult res, int seed)
		{
			StartNewGame(_boardSize, seed);
			_placedPatches.Clear();
			if (res.detailLines != null)
			{
				foreach (string line in res.detailLines)
				{
					string[] parts = line.Split(',');
					if (parts.Length == 5 &&
						int.TryParse(parts[0], out int cid) &&
						int.TryParse(parts[1], out int x) &&
						int.TryParse(parts[2], out int y) &&
						int.TryParse(parts[3], out int w) &&
						int.TryParse(parts[4], out int h))
					{
						_placedPatches.Add(new PatchesRect { ClueId = cid, X = x, Y = y, Width = w, Height = h });
					}
				}
			}
			else if (_level != null)
			{
				_placedPatches.AddRange(_level.Solution);
			}

			_isGameWon = true;
			_usedHint = res.usedHint;
			_usedCheck = res.usedCheck;
			if (_timerText != null) _timerText.text = !string.IsNullOrEmpty(res.scoreSummary) ? res.scoreSummary : "00:00";
			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(false);
			if (_bottomBarObj != null) _bottomBarObj.SetActive(false);

			RedrawPlacedPatches();
			ShowDailyEndUI(res.scoreSummary);
		}

		private void RefreshLocalizedButtons()
		{
			bool tr = ThemeManager.IsTurkish;
			if (_giveUpBtnObj != null)
			{
				var t = _giveUpBtnObj.GetComponentInChildren<TextMeshProUGUI>(true);
				if (t != null) t.text = tr ? "Pes" : "Give Up";
			}
			if (_newGameBtnObj != null)
			{
				var t = _newGameBtnObj.GetComponentInChildren<TextMeshProUGUI>(true);
				if (t != null) t.text = tr ? "Sonraki Bölüm" : "Next Level";
			}
			if (_bottomBarObj != null)
			{
				foreach (Button b in _bottomBarObj.GetComponentsInChildren<Button>(true))
				{
					string n = b.gameObject.name;
					var t = b.GetComponentInChildren<TextMeshProUGUI>(true);
					if (t == null) continue;
					if (n == "HintBtn") t.text = tr ? "İpucu" : "Hint";
					else if (n == "CheckBtn") t.text = tr ? "Kontrol" : "Check";
					else if (n == "UndoBtn") t.text = tr ? "Geri Al" : "Undo";
					else if (n == "ClearBtn") t.text = tr ? "Temizle" : "Clear";
				}
			}
		}

		private void RebuildBoardCells()
		{
			for (int i = _gridContainerRect.childCount - 1; i >= 0; i--)
				Destroy(_gridContainerRect.GetChild(i).gameObject);

			if (_cluesOverlayRect != null)
			{
				for (int i = _cluesOverlayRect.childCount - 1; i >= 0; i--)
					Destroy(_cluesOverlayRect.GetChild(i).gameObject);
			}

			RectTransform canvasRect = transform.parent as RectTransform;
			float totalW = (canvasRect != null && canvasRect.rect.width > 100f) ? canvasRect.rect.width : 1080f;
			float totalH = (canvasRect != null && canvasRect.rect.height > 100f) ? canvasRect.rect.height : 1920f;
			float targetBoard = Mathf.Min(totalW * 0.86f, Mathf.Max(300f, totalH - 560f));

			float spacing = _gridLayout.spacing.x;
			float cellDim = Mathf.Floor((targetBoard - (_boardSize - 1) * spacing) / _boardSize);
			_gridLayout.cellSize = new Vector2(cellDim, cellDim);
			_gridLayout.constraintCount = _boardSize;

			float gridDim = _boardSize * cellDim + (_boardSize - 1) * spacing;
			_gridContainerRect.sizeDelta = new Vector2(gridDim, gridDim);
			_patchesOverlayRect.sizeDelta = new Vector2(gridDim, gridDim);
			_previewOverlayRect.sizeDelta = new Vector2(gridDim, gridDim);
			if (_cluesOverlayRect != null) _cluesOverlayRect.sizeDelta = new Vector2(gridDim, gridDim);
			if (_previewTextOverlayRect != null) _previewTextOverlayRect.sizeDelta = new Vector2(gridDim, gridDim);
			_boardFrameRect.sizeDelta = new Vector2(gridDim + 36f, gridDim + 36f);

			_cellBgs = new Image[_boardSize, _boardSize];
			_cellTexts = new TextMeshProUGUI[_boardSize, _boardSize];

			for (int y = 0; y < _boardSize; y++)
			{
				for (int x = 0; x < _boardSize; x++)
				{
					GameObject cell = new GameObject($"PCell_{x}_{y}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(PatchesCellHandler));
					cell.transform.SetParent(_gridContainerRect, false);
					Image bg = cell.GetComponent<Image>();
					RoundedSpriteProvider.Apply(bg, new Color(0.20f, 0.17f, 0.24f, 1f), 8);
					_cellBgs[x, y] = bg;

					cell.GetComponent<PatchesCellHandler>().Init(x, y, OnCellDown, OnCellEnter, OnCellUp);
				}
			}

			if (_level != null)
			{
				foreach (PatchesClue clue in _level.Clues)
				{
					if (clue.X >= 0 && clue.X < _boardSize && clue.Y >= 0 && clue.Y < _boardSize)
					{
						Color c = GetPatchColor(clue.ColorIndex);
						_cellBgs[clue.X, clue.Y].color = Color.Lerp(new Color(0.20f, 0.17f, 0.24f, 1f), c, 0.24f);

						Transform clueParent = _cluesOverlayRect != null ? _cluesOverlayRect : _cellBgs[clue.X, clue.Y].transform;
						GameObject holder = new GameObject($"ClueHolder_{clue.X}_{clue.Y}", typeof(RectTransform));
						holder.transform.SetParent(clueParent, false);
						PositionOverlayRect(holder.GetComponent<RectTransform>(), clue.X, clue.Y, 1, 1);

						CreateShapeBadge(holder.transform, clue.Shape, cellDim, c);

						GameObject txtObj = new GameObject("Clue", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
						txtObj.transform.SetParent(holder.transform, false);
						RectTransform trt = txtObj.GetComponent<RectTransform>();
						trt.anchorMin = Vector2.zero;
						trt.anchorMax = Vector2.one;
						trt.offsetMin = Vector2.zero;
						trt.offsetMax = Vector2.zero;
						TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
						if (_sharedFont != null) tmp.font = _sharedFont;
						tmp.fontSize = _boardSize == 6 ? 42f : 36f;
						tmp.fontStyle = FontStyles.Bold;
						tmp.alignment = TextAlignmentOptions.Center;
						tmp.color = Color.white;
						tmp.raycastTarget = false;
						tmp.text = clue.Area.ToString();
						_cellTexts[clue.X, clue.Y] = tmp;
					}
				}
			}

			_patchesOverlayRect.SetAsLastSibling();
			_previewOverlayRect.SetAsLastSibling();
			if (_cluesOverlayRect != null) _cluesOverlayRect.SetAsLastSibling();
			if (_previewTextOverlayRect != null) _previewTextOverlayRect.SetAsLastSibling();
		}

		private static void CreateShapeBadge(Transform cellParent, PatchesShapeType shape, float cellDim, Color clueColor)
		{
			GameObject badge = new GameObject("ShapeBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			badge.transform.SetParent(cellParent, false);
			badge.transform.SetAsFirstSibling();
			RectTransform rt = badge.GetComponent<RectTransform>();
			rt.anchorMin = new Vector2(0.5f, 0.5f);
			rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = Vector2.zero;

			Image img = badge.GetComponent<Image>();
			img.color = Color.Lerp(new Color(1f, 1f, 1f, 0.12f), new Color(clueColor.r, clueColor.g, clueColor.b, 0.22f), 0.5f);
			img.raycastTarget = false;
			Outline ol = badge.GetComponent<Outline>();
			ol.effectColor = new Color(0.96f, 0.94f, 0.90f, 0.55f);
			ol.effectDistance = new Vector2(2.5f, 2.5f);

			if (shape == PatchesShapeType.Square)
			{
				rt.sizeDelta = new Vector2(cellDim * 0.72f, cellDim * 0.72f);
			}
			else if (shape == PatchesShapeType.Horizontal)
			{
				rt.sizeDelta = new Vector2(cellDim * 0.84f, cellDim * 0.48f);
			}
			else if (shape == PatchesShapeType.Vertical)
			{
				rt.sizeDelta = new Vector2(cellDim * 0.48f, cellDim * 0.84f);
			}
			else
			{
				rt.sizeDelta = new Vector2(cellDim * 0.56f, cellDim * 0.56f);
				rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
			}
		}

		private static void CreateBorderFrame(Transform parent, Color color, float thickness)
		{
			GameObject borderObj = new GameObject("BorderFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			borderObj.transform.SetParent(parent, false);
			RectTransform rt = borderObj.GetComponent<RectTransform>();
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = Vector2.zero;
			rt.offsetMax = Vector2.zero;
			Image img = borderObj.GetComponent<Image>();
			RoundedSpriteProvider.ApplyBorder(img, color, 14, Mathf.RoundToInt(thickness));
			img.raycastTarget = false;
		}

		private static void SetBorderFrameColor(Transform parent, Color color)
		{
			Transform ch = parent.Find("BorderFrame");
			if (ch != null)
			{
				Image img = ch.GetComponent<Image>();
				if (img != null) img.color = color;
			}
		}

		private void OnCellDown(int x, int y)
		{
			if (_isGameWon) return;
			HideHintBox();
			_isDragging = true;
			_dragStart = new Vector2Int(x, y);
			_dragEnd = _dragStart;
			_dragMinX = x;
			_dragMaxX = x;
			_dragMinY = y;
			_dragMaxY = y;
			_resizingPatchIndex = -1;
			_resizeAnchor = _dragStart;

			for (int i = _placedPatches.Count - 1; i >= 0; i--)
			{
				PatchesRect p = _placedPatches[i];
				if (p.Contains(x, y))
				{
					_resizingPatchIndex = i;
					int ax = p.Width <= 1 ? p.X : ((x - p.X) < (p.X + p.Width - 1 - x) ? p.X + p.Width - 1 : p.X);
					int ay = p.Height <= 1 ? p.Y : ((y - p.Y) < (p.Y + p.Height - 1 - y) ? p.Y + p.Height - 1 : p.Y);
					_resizeAnchor = new Vector2Int(ax, ay);
					break;
				}
			}

			UpdateDragPreview();
		}

		private void OnCellEnter(int x, int y)
		{
			if (_isGameWon || !_isDragging) return;
			_dragEnd = new Vector2Int(x, y);
			if (_resizingPatchIndex < 0)
			{
				_dragMinX = Mathf.Min(_dragMinX, x);
				_dragMaxX = Mathf.Max(_dragMaxX, x);
				_dragMinY = Mathf.Min(_dragMinY, y);
				_dragMaxY = Mathf.Max(_dragMaxY, y);
			}
			UpdateDragPreview();
		}

		private void GetCurrentDragBounds(out int minX, out int maxX, out int minY, out int maxY)
		{
			if (_resizingPatchIndex >= 0)
			{
				minX = Mathf.Min(_resizeAnchor.x, _dragEnd.x);
				maxX = Mathf.Max(_resizeAnchor.x, _dragEnd.x);
				minY = Mathf.Min(_resizeAnchor.y, _dragEnd.y);
				maxY = Mathf.Max(_resizeAnchor.y, _dragEnd.y);
			}
			else
			{
				minX = _dragMinX;
				maxX = _dragMaxX;
				minY = _dragMinY;
				maxY = _dragMaxY;
			}
		}

		private void OnCellUp()
		{
			if (!_isDragging) return;
			_isDragging = false;
			if (_previewRectTr != null) _previewRectTr.gameObject.SetActive(false);
			if (_previewTextRectTr != null) _previewTextRectTr.gameObject.SetActive(false);
			if (_isGameWon) return;

			GetCurrentDragBounds(out int minX, out int maxX, out int minY, out int maxY);

			// Tek kareye tıklama (sürükleme yok) -> mevcut yamayı sil
			if (_dragStart == _dragEnd)
			{
				if (_resizingPatchIndex >= 0 && _resizingPatchIndex < _placedPatches.Count)
				{
					PushUndoSnapshot();
					_placedPatches.RemoveAt(_resizingPatchIndex);
					_resizingPatchIndex = -1;
					RedrawPlacedPatches();
					Queens.Managers.SoundManager.PlayErase();
				}
				return;
			}

			PatchesRect newRect = new PatchesRect
			{
				ClueId = -1,
				X = minX,
				Y = minY,
				Width = maxX - minX + 1,
				Height = maxY - minY + 1
			};

			// İçinde tam olarak 1 sayı bulunmalı (sayısız veya 2+ sayılı alan oluşturulamaz)
			int clueCount = CountCluesInRect(newRect, out int foundClueId, out int foundClueArea, out _);
			if (clueCount != 1)
			{
				_resizingPatchIndex = -1;
				return;
			}
			newRect.ClueId = foundClueId;

			PushUndoSnapshot();
			if (_resizingPatchIndex >= 0 && _resizingPatchIndex < _placedPatches.Count)
				_placedPatches.RemoveAt(_resizingPatchIndex);
			_resizingPatchIndex = -1;

			for (int i = _placedPatches.Count - 1; i >= 0; i--)
			{
				if (_placedPatches[i].Overlaps(newRect))
					_placedPatches.RemoveAt(i);
			}
			_placedPatches.Add(newRect);

			RedrawPlacedPatches();
			if (newRect.Area > foundClueArea)
			{
				Queens.Managers.SoundManager.PlayError();
				ShowHintBox(
					$"Alan sayı değerini aştı! ({newRect.Area} > {foundClueArea})",
					$"Area exceeded clue value! ({newRect.Area} > {foundClueArea})",
					false);
			}
			else
			{
				Queens.Managers.SoundManager.PlayPlace();
			}
			CheckWinCondition();
			if (!_isGameWon) SaveActiveDailyPatchesSession();
		}

		private int CountCluesInRect(PatchesRect rect, out int singleClueId, out int singleClueArea, out Color singleColor)
		{
			int clueCount = 0;
			singleClueId = -1;
			singleClueArea = 0;
			singleColor = new Color(0.95f, 0.80f, 0.48f, 1f);
			if (_level == null) return 0;

			foreach (PatchesClue clue in _level.Clues)
			{
				if (rect.Contains(clue.X, clue.Y))
				{
					clueCount++;
					singleClueId = clue.Id;
					singleClueArea = clue.Area;
					singleColor = GetPatchColor(clue.ColorIndex);
				}
			}
			return clueCount;
		}

		private void UpdateDragPreview()
		{
			if (_previewRectTr == null) return;
			GetCurrentDragBounds(out int minX, out int maxX, out int minY, out int maxY);

			int w = maxX - minX + 1;
			int h = maxY - minY + 1;
			PositionOverlayRect(_previewRectTr, minX, minY, w, h);

			PatchesRect previewRect = new PatchesRect { X = minX, Y = minY, Width = w, Height = h };
			int clues = CountCluesInRect(previewRect, out _, out int clueArea, out Color clueCol);
			bool validClueCount = clues == 1;
			int area = w * h;
			bool exceedsArea = validClueCount && area > clueArea;

			if (_previewImg != null)
			{
				Color fill = !validClueCount
					? new Color(0.95f, 0.25f, 0.25f, 1f)
					: (exceedsArea ? new Color(0.95f, 0.45f, 0.20f, 1f) : clueCol);
				fill.a = exceedsArea ? 0.32f : 0.30f;
				_previewImg.color = fill;
			}
			Color oc = !validClueCount
				? new Color(0.95f, 0.28f, 0.28f, 1f)
				: (exceedsArea ? new Color(0.98f, 0.42f, 0.20f, 1f) : clueCol);
			oc.a = 0.96f;
			SetBorderFrameColor(_previewRectTr, oc);

			if (_previewText != null && _previewTextRectTr != null)
			{
				PositionOverlayRect(_previewTextRectTr, minX, minY, w, h);
				if (exceedsArea)
				{
					_previewText.text = $"{area} (>{clueArea}!)";
					_previewText.color = new Color(1f, 0.86f, 0.72f, 1f);
				}
				else
				{
					_previewText.text = area.ToString();
					_previewText.color = validClueCount ? Color.white : new Color(1f, 0.84f, 0.84f, 1f);
				}
				_previewTextRectTr.gameObject.SetActive(true);
			}
			_previewRectTr.gameObject.SetActive(true);
		}

		private void PositionOverlayRect(RectTransform rt, int gx, int gy, int w, int h)
		{
			float cell = _gridLayout.cellSize.x;
			float sp = _gridLayout.spacing.x;

			float left = gx * (cell + sp);
			float top = gy * (cell + sp);
			float width = w * cell + (w - 1) * sp;
			float height = h * cell + (h - 1) * sp;

			rt.anchorMin = new Vector2(0f, 1f);
			rt.anchorMax = new Vector2(0f, 1f);
			rt.pivot = new Vector2(0f, 1f);
			rt.anchoredPosition = new Vector2(left, -top);
			rt.sizeDelta = new Vector2(width, height);
		}

		private void RedrawPlacedPatches()
		{
			for (int i = _patchesOverlayRect.childCount - 1; i >= 0; i--)
				Destroy(_patchesOverlayRect.GetChild(i).gameObject);

			for (int i = 0; i < _placedPatches.Count; i++)
			{
				PatchesRect r = _placedPatches[i];
				bool withinRules = IsPatchWithinRules(r, out Color patchCol);

				GameObject pObj = new GameObject($"Patch_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
				pObj.transform.SetParent(_patchesOverlayRect, false);
				PositionOverlayRect(pObj.GetComponent<RectTransform>(), r.X, r.Y, r.Width, r.Height);

				Image pImg = pObj.GetComponent<Image>();
				Color fill = patchCol;
				fill.a = 0.36f;
				RoundedSpriteProvider.Apply(pImg, fill, 14);
				pImg.raycastTarget = false;

				Color borderCol = withinRules ? patchCol : new Color(0.95f, 0.25f, 0.25f, 1f);
				borderCol.a = 0.98f;
				CreateBorderFrame(pObj.transform, borderCol, 4.5f);
			}
		}

		private bool IsPatchWithinRules(PatchesRect r, out Color col)
		{
			col = new Color(0.60f, 0.58f, 0.65f, 1f);
			if (_level == null) return false;

			int cluesInside = 0;
			PatchesClue matched = default;
			foreach (PatchesClue clue in _level.Clues)
			{
				if (r.Contains(clue.X, clue.Y))
				{
					cluesInside++;
					matched = clue;
				}
			}

			if (cluesInside != 1) return false;
			col = GetPatchColor(matched.ColorIndex);

			if (r.Area > matched.Area) return false;
			if (r.Area == matched.Area) return matched.MatchesShape(r.Width, r.Height);

			// Henüz tamamlanmamışsa, hedef alana ulaşırken şekil kuralı hâlâ sağlanabilir mi?
			switch (matched.Shape)
			{
				case PatchesShapeType.Square:
					return r.Width * r.Width <= matched.Area && r.Height * r.Height <= matched.Area;
				case PatchesShapeType.Horizontal:
					return r.Height == 1 || (r.Height * r.Height < matched.Area);
				case PatchesShapeType.Vertical:
					return r.Width == 1 || (r.Width * r.Width < matched.Area);
				default:
					return true;
			}
		}

		private bool IsPatchLocallyValid(PatchesRect r, out Color col)
		{
			col = new Color(0.60f, 0.58f, 0.65f, 1f);
			if (_level == null) return false;

			int cluesInside = 0;
			PatchesClue matched = default;
			foreach (PatchesClue clue in _level.Clues)
			{
				if (r.Contains(clue.X, clue.Y))
				{
					cluesInside++;
					matched = clue;
				}
			}

			if (cluesInside == 1)
			{
				col = GetPatchColor(matched.ColorIndex);
				return r.Area == matched.Area && matched.MatchesShape(r.Width, r.Height);
			}
			return false;
		}

		private void PushUndoSnapshot()
		{
			_undoStack.Push(new List<PatchesRect>(_placedPatches));
		}

		private void UndoLastMove()
		{
			if (_isGameWon || _undoStack.Count == 0) return;
			HideHintBox();
			_placedPatches.Clear();
			_placedPatches.AddRange(_undoStack.Pop());
			RedrawPlacedPatches();
		}

		private void ClearBoard()
		{
			if (_isGameWon || _placedPatches.Count == 0) return;
			HideHintBox();
			PushUndoSnapshot();
			_placedPatches.Clear();
			RedrawPlacedPatches();
		}

		private void CheckErrors()
		{
			if (_isGameWon || _level == null) return;
			_usedCheck = true;

			List<int> badIndices = new List<int>();
			for (int i = 0; i < _placedPatches.Count; i++)
			{
				if (!IsMatchingSolution(_placedPatches[i]))
					badIndices.Add(i);
			}

			if (badIndices.Count > 0)
			{
				HighlightAndShakeErrorPatches(badIndices);
				ShowHintBox(
					$"{badIndices.Count} parsel çözümle uyuşmuyor (üzerine dokunarak kaldırabilirsin).",
					$"{badIndices.Count} patch(es) don't match the solution (tap to remove).");
			}
			else
			{
				ShowHintBox(
					"Harika, hiç hata yok!",
					"You made 0 mistakes!",
					false);
			}
		}

		private void UseHint()
		{
			if (_isGameWon || _level == null) return;
			_usedHint = true;

			List<int> badIndices = new List<int>();
			for (int i = 0; i < _placedPatches.Count; i++)
			{
				if (!IsMatchingSolution(_placedPatches[i]))
					badIndices.Add(i);
			}
			if (badIndices.Count > 0)
			{
				HighlightAndShakeErrorPatches(badIndices);
				ShowHintBox(
					"Hatalı parsel(ler) kırmızıyla işaretlendi! Üzerine dokunarak kaldırabilirsin.",
					"Misplaced patch(es) highlighted in red! Tap to remove them.");
				return;
			}

			PatchesHint hint = PatchesGenerator.GetNextLogicalHint(_level, _placedPatches);
			if (hint.Found)
			{
				PushUndoSnapshot();
				_placedPatches.Add(hint.Rect);
				RedrawPlacedPatches();
				ShowHintBox(hint.ReasonTR, hint.ReasonEN);
				CheckWinCondition();
				return;
			}

			// Fallback: çözümden eksik ilk parçayı koy
			foreach (PatchesRect sol in _level.Solution)
			{
				bool already = false;
				for (int i = 0; i < _placedPatches.Count; i++)
				{
					if (_placedPatches[i].X == sol.X && _placedPatches[i].Y == sol.Y &&
						_placedPatches[i].Width == sol.Width && _placedPatches[i].Height == sol.Height)
					{ already = true; break; }
				}
				if (!already)
				{
					PushUndoSnapshot();
					_placedPatches.Add(sol);
					RedrawPlacedPatches();
					ShowHintBox("Kalan boşluklara yalnızca bu parsel uyuyor.", "Only this patch fits the remaining space.");
					CheckWinCondition();
					break;
				}
			}
		}

		private void HighlightAndShakeErrorPatches(List<int> badIndices)
		{
			if (_patchesOverlayRect == null) return;
			Color errFill = new Color(0.95f, 0.24f, 0.24f, 0.42f);
			Color errBorder = new Color(1f, 0.28f, 0.28f, 1f);
			for (int k = 0; k < badIndices.Count; k++)
			{
				int idx = badIndices[k];
				if (idx < 0 || idx >= _patchesOverlayRect.childCount) continue;
				Transform pt = _patchesOverlayRect.GetChild(idx);
				Image img = pt.GetComponent<Image>();
				if (img != null) img.color = errFill;
				SetBorderFrameColor(pt, errBorder);
				pt.DOKill(true);
				pt.DOShakePosition(0.35f, 9f, 18, 90f, false, true);
			}
		}

		private bool IsMatchingSolution(PatchesRect r)
		{
			if (_level == null) return false;
			for (int i = 0; i < _level.Solution.Count; i++)
			{
				var s = _level.Solution[i];
				if (s.X == r.X && s.Y == r.Y && s.Width == r.Width && s.Height == r.Height)
					return true;
			}
			return false;
		}

		private void GiveUpLevel()
		{
			if (_isGameWon || _level == null) return;
			HideHintBox();
			_isGameWon = true;
			float delta = _startTime > 0f ? Mathf.Max(0f, Time.realtimeSinceStartup - _startTime) : 0f;
			_finalElapsed = _accumulatedElapsed + delta;
			_startTime = 0f;
			if (delta > 0f) StatsSaveService.AddPlayTime(delta);

			_placedPatches.Clear();
			_placedPatches.AddRange(_level.Solution);
			RedrawPlacedPatches();
			if (_isDailyMode)
			{
				SessionSaveService.ClearDailyPatchesSession();
				DailySaveService.SaveResult(_dailyDateKey, _dailyModeKey, false, string.Empty,
					ThemeManager.IsTurkish ? "Pes Edildi" : "Gave Up", null, _usedHint, _usedCheck, _boardSize);
			}

			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(false);
			if (_bottomBarObj != null) _bottomBarObj.SetActive(false);
			if (_newGameBtnObj != null) _newGameBtnObj.SetActive(!_isDailyMode);

			if (_victoryBannerObj != null && _victoryBannerText != null)
			{
				_victoryBannerText.text = ThemeManager.IsTurkish ? "Çözüm Gösterildi" : "Solution Shown";
				_victoryBannerObj.SetActive(true);
			}
		}

		private void CheckWinCondition()
		{
			if (_isGameWon || _level == null) return;

			int coveredCells = 0;
			for (int i = 0; i < _placedPatches.Count; i++)
			{
				if (!IsPatchLocallyValid(_placedPatches[i], out _))
					return;
				coveredCells += _placedPatches[i].Area;
			}

			if (coveredCells != _boardSize * _boardSize)
				return;

			_isGameWon = true;
			float delta = _startTime > 0f ? Mathf.Max(0f, Time.realtimeSinceStartup - _startTime) : 0f;
			_finalElapsed = _accumulatedElapsed + delta;
			_startTime = 0f;

			StatsSaveService.AddPlayTime(delta);
			StatsSaveService.RecordPatchesWin(_boardSize, _finalElapsed);
			string timeStr = StatsSaveService.FormatDuration(_finalElapsed);

			if (_isDailyMode)
			{
				SessionSaveService.ClearDailyPatchesSession();
				List<string> details = new List<string>(_placedPatches.Count);
				for (int i = 0; i < _placedPatches.Count; i++)
				{
					var r = _placedPatches[i];
					details.Add($"{r.ClueId},{r.X},{r.Y},{r.Width},{r.Height}");
				}
				DailySaveService.SaveResult(_dailyDateKey, _dailyModeKey, true, string.Empty, timeStr, details, _usedHint, _usedCheck, _boardSize);
			}

			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(false);
			if (_bottomBarObj != null) _bottomBarObj.SetActive(false);
			if (_newGameBtnObj != null) _newGameBtnObj.SetActive(!_isDailyMode);

			HideHintBox();
			Queens.Managers.SoundManager.PlayWin();
			SpawnConfettiBurst();
			for (int i = 0; i < _patchesOverlayRect.childCount; i++)
			{
				Transform pt = _patchesOverlayRect.GetChild(i);
				Image img = pt.GetComponent<Image>();
				if (img != null)
				{
					Color baseCol = img.color;
					Color flashCol = new Color(baseCol.r, baseCol.g, baseCol.b, 0.48f);
					Color settleCol = new Color(baseCol.r, baseCol.g, baseCol.b, 0.28f);
					img.DOKill();
					DOTween.Sequence()
						.SetDelay(i * 0.02f)
						.Append(img.DOColor(flashCol, 0.12f).SetEase(Ease.OutQuad))
						.Append(img.DOColor(settleCol, 0.26f).SetEase(Ease.InOutSine));
				}
				Color origBorder = img != null ? new Color(img.color.r, img.color.g, img.color.b, 0.96f) : Color.white;
				DOTween.Sequence()
					.SetLink(pt.gameObject)
					.SetDelay(i * 0.02f)
					.AppendCallback(() => { if (pt != null) SetBorderFrameColor(pt, new Color(1f, 0.94f, 0.72f, 1f)); })
					.AppendInterval(0.14f)
					.AppendCallback(() => { if (pt != null) SetBorderFrameColor(pt, origBorder); });
			}
			_boardFrameRect.DOKill(true);
			_boardFrameRect.DOPunchScale(new Vector3(0.025f, 0.025f, 0f), 0.30f, 4, 0.4f);

			ShowDailyEndUI(timeStr);
		}

		private void ShowDailyEndUI(string timeStr)
		{
			bool tr = ThemeManager.IsTurkish;
			if (_victoryBannerObj != null && _victoryBannerText != null)
			{
				ThemePalette theme = ThemeManager.CurrentTheme;
				Image vbImg = _victoryBannerObj.GetComponent<Image>();
				if (vbImg != null) vbImg.color = theme.BarBg;
				Outline vbOl = _victoryBannerObj.GetComponent<Outline>();
				if (vbOl != null) vbOl.effectColor = theme.ButtonBorder;

				_victoryBannerText.text = tr ? "TEBRİKLER!" : "YOU WIN!";
				_victoryBannerObj.SetActive(true);
			}
			if (_newGameBtnObj != null)
			{
				var nt = _newGameBtnObj.GetComponentInChildren<TextMeshProUGUI>(true);
				if (nt != null) nt.text = tr ? "Sonraki Bölüm" : "Next Level";
			}
			if (_dailyShareBtnObj != null)
			{
				if (_isDailyMode)
				{
					string modeTitle = _boardSize == 7
						? (tr ? "Günlük Patches 7x7" : "Daily Patches 7x7")
						: (tr ? "Günlük Patches 6x6" : "Daily Patches 6x6");
					_lastShareText = DailySaveService.BuildShareText(_dailyDateKey, modeTitle, true, timeStr, _usedHint, tr, _usedCheck);
					if (_dailyShareBtnText != null) _dailyShareBtnText.text = tr ? "Paylaş" : "Share";
					_dailyShareBtnObj.SetActive(true);
				}
				else
				{
					_dailyShareBtnObj.SetActive(false);
				}
			}
		}

		private void ShowHintBox(string trMsg, string enMsg, bool dismissOnTapOverlay = true)
		{
			if (_hintBoxObj == null || _hintBoxText == null) return;
			_hintSeq?.Kill();
			ThemePalette theme = ThemeManager.CurrentTheme;
			Image hbImg = _hintBoxObj.GetComponent<Image>();
			if (hbImg != null) hbImg.color = theme.BarBg;
			Outline hOl = _hintBoxObj.GetComponent<Outline>();
			if (hOl != null) hOl.effectColor = theme.ButtonBorder;
			if (_hintDismissOverlay != null)
			{
				_hintDismissOverlay.SetActive(dismissOnTapOverlay);
				if (dismissOnTapOverlay) _hintDismissOverlay.transform.SetAsLastSibling();
			}
			_hintBoxObj.transform.SetAsLastSibling();
			_hintBoxText.text = ThemeManager.IsTurkish ? trMsg : enMsg;
			_hintBoxObj.SetActive(true);
			_hintBoxObj.transform.localScale = Vector3.one * 0.95f;
			_hintSeq = DOTween.Sequence().Append(_hintBoxObj.transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack));
		}

		private void HideHintBox()
		{
			_hintSeq?.Kill();
			if (_hintDismissOverlay != null) _hintDismissOverlay.SetActive(false);
			if (_hintBoxObj != null) _hintBoxObj.SetActive(false);
		}

		private void SpawnConfettiBurst()
		{
			for (int i = 0; i < 32; i++)
			{
				GameObject piece = new GameObject("PatchesConfetti", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
				piece.transform.SetParent(transform, false);
				RectTransform rt = piece.GetComponent<RectTransform>();
				rt.anchorMin = new Vector2(0.5f, 0.55f);
				rt.anchorMax = new Vector2(0.5f, 0.55f);
				rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-180f, 180f), UnityEngine.Random.Range(-20f, 20f));
				rt.sizeDelta = new Vector2(UnityEngine.Random.Range(14f, 24f), UnityEngine.Random.Range(10f, 18f));
				rt.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

				Image img = piece.GetComponent<Image>();
				if (_roundedSprite != null)
				{
					img.sprite = _roundedSprite;
					img.type = Image.Type.Sliced;
				}
				img.color = GetPatchColor(i);
				img.raycastTarget = false;

				float dx = UnityEngine.Random.Range(-420f, 420f);
				float peakY = UnityEngine.Random.Range(160f, 440f);
				float endY = UnityEngine.Random.Range(-380f, -120f);
				float dur = UnityEngine.Random.Range(1.05f, 1.65f);
				float spin = UnityEngine.Random.Range(-540f, 540f);

				Sequence seq = DOTween.Sequence();
				seq.Join(rt.DOAnchorPosX(rt.anchoredPosition.x + dx, dur).SetEase(Ease.OutQuad));
				seq.Join(DOTween.Sequence()
					.Append(rt.DOAnchorPosY(rt.anchoredPosition.y + peakY, dur * 0.42f).SetEase(Ease.OutCubic))
					.Append(rt.DOAnchorPosY(rt.anchoredPosition.y + endY, dur * 0.58f).SetEase(Ease.InQuad)));
				seq.Join(rt.DORotate(new Vector3(0f, 0f, spin), dur, RotateMode.FastBeyond360));
				seq.Join(img.DOFade(0f, dur * 0.35f).SetDelay(dur * 0.65f));
				seq.OnComplete(() => { if (piece != null) Destroy(piece); });
			}
		}
	}
}
