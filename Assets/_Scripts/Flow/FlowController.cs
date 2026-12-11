using System;
using System.Collections.Generic;
using Queens.Data;
using Queens.Managers;
using Queens.UI;
using Queens.Wordle.Model;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Queens.Flow
{
	/// <summary>
	/// Flow (Numberlink) oyun kontrolcüsü: sürükleyerek renkli yolları birleştirme, İpucu, Geri Al, Temizle ve Günlük Mod.
	/// </summary>
	public class FlowController : MonoBehaviour
	{
		private UIManager _ui;
		private TMP_FontAsset _font;
		private bool _built;

		private int _size = 5;
		private int _colorCount;
		private FlowDifficulty _difficulty = FlowDifficulty.Easy;
		private int[] _endpoints;
		private List<int>[] _solutionPaths;
		private List<int>[] _playerPaths;
		private readonly Stack<List<int>[]> _undoStack = new Stack<List<int>[]>();

		private int _activeColor = 0; // 1.._colorCount while dragging
		private bool _isRandomMode;
		private bool _isDailyMode;
		private string _dailyDateKey;
		private bool _isGameOver;
		private bool _isInspectingCompleted;
		private bool _usedHint;
		private float _elapsedSeconds;
		private int _lastDisplayedSec = -1;
		private string _lastShareText;

		private TextMeshProUGUI _timerText;
		private TextMeshProUGUI _headerText;
		private TextMeshProUGUI _statusText;
		private TextMeshProUGUI _giveUpBtnText;
		private GameObject _giveUpBtnObj;
		private GameObject _victoryBarObj;
		private TextMeshProUGUI _victoryTitleText;
		private GameObject _newOrShareBtnObj;
		private TextMeshProUGUI _newOrShareBtnText;
		private GameObject _actionBarObj;
		private GameObject _postGameBarObj;
		private TextMeshProUGUI _postGameBtnText;
		private Image _boardOuterBg;
		private Outline _boardOuterOutline;

		private RectTransform _boardContainer;
		private GridLayoutGroup _gridLayout;
		private FlowGridSizer _gridSizer;
		private readonly List<Image> _cellBgs = new List<Image>();
		private readonly List<Image> _armUp = new List<Image>();
		private readonly List<Image> _armDown = new List<Image>();
		private readonly List<Image> _armLeft = new List<Image>();
		private readonly List<Image> _armRight = new List<Image>();
		private readonly List<Image> _centerDots = new List<Image>();
		private readonly List<Image> _innerDots = new List<Image>();

		private static readonly Color[] FlowColors =
		{
			new Color(0.94f, 0.30f, 0.32f, 1f), // 1 Kırmızı
			new Color(0.24f, 0.64f, 0.96f, 1f), // 2 Mavi
			new Color(0.22f, 0.80f, 0.45f, 1f), // 3 Yeşil
			new Color(0.96f, 0.78f, 0.22f, 1f), // 4 Sarı
			new Color(0.96f, 0.50f, 0.18f, 1f), // 5 Turuncu
			new Color(0.72f, 0.42f, 0.95f, 1f), // 6 Mor
			new Color(0.22f, 0.84f, 0.86f, 1f), // 7 Turkuaz
			new Color(0.95f, 0.44f, 0.74f, 1f), // 8 Pembe
			new Color(0.68f, 0.88f, 0.26f, 1f)  // 9 Limon
		};

		public void Initialize(UIManager ui, TMP_FontAsset font)
		{
			_ui = ui;
			_font = font;
		}

		public void OpenFlow(FlowDifficulty difficulty)
		{
			EnsureBuilt();
			_isRandomMode = false;
			_isDailyMode = false;
			_dailyDateKey = string.Empty;
			_isInspectingCompleted = false;
			gameObject.SetActive(true);

			var saved = SessionSaveService.GetFlowSession(isDaily: false);
			if (saved != null && saved.hasActiveGame && saved.difficulty == (int)difficulty &&
				saved.endpoints != null && saved.endpoints.Length == saved.size * saved.size && saved.size >= 5)
			{
				RestoreFromSession(saved);
				return;
			}

			StartNewGame(difficulty, null);
			if (!StatsSaveService.HasSeenHowTo("flow"))
			{
				StatsSaveService.MarkHowToSeen("flow");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Flow, _font);
			}
		}

		public void OpenRandomFlow()
		{
			EnsureBuilt();
			_isRandomMode = true;
			_isDailyMode = false;
			_dailyDateKey = string.Empty;
			_isInspectingCompleted = false;
			gameObject.SetActive(true);

			FlowDifficulty[] diffs = { FlowDifficulty.Easy, FlowDifficulty.Medium, FlowDifficulty.Hard };
			FlowDifficulty rDiff = diffs[UnityEngine.Random.Range(0, diffs.Length)];
			StartNewGame(rDiff, null);
			if (!StatsSaveService.HasSeenHowTo("flow"))
			{
				StatsSaveService.MarkHowToSeen("flow");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Flow, _font);
			}
		}

		public void OpenDailyFlow(FlowDifficulty difficulty, string dateKey, int seed)
		{
			EnsureBuilt();
			_isRandomMode = false;
			_isDailyMode = true;
			_dailyDateKey = dateKey;
			gameObject.SetActive(true);

			DailyPuzzleResult res = DailySaveService.GetResult(dateKey, "flow_daily");
			if (res != null && res.completed)
			{
				_isInspectingCompleted = true;
				_difficulty = difficulty;
				FlowPuzzle p = FlowGenerator.Generate(difficulty, seed);
				LoadPuzzle(p);
				for (int c = 0; c < _colorCount; c++)
					_playerPaths[c] = new List<int>(_solutionPaths[c]);
				_isGameOver = true;
				_usedHint = res.usedHint;
				bool tr = ThemeManager.IsTurkish;
				_lastShareText = DailySaveService.BuildShareText(dateKey, tr ? "Günlük Flow" : "Daily Flow", res.won, res.scoreSummary, res.usedHint, tr, false);
				if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(false);
				if (_actionBarObj != null) _actionBarObj.SetActive(false);
				if (_postGameBarObj != null) _postGameBarObj.SetActive(true);
				if (_postGameBtnText != null) _postGameBtnText.text = tr ? "Paylaş" : "Share";
				if (_victoryBarObj != null) _victoryBarObj.SetActive(false);
				if (_victoryTitleText != null)
					_victoryTitleText.text = res.won ? (tr ? $"Çözüldü ({res.scoreSummary})" : $"Solved ({res.scoreSummary})") : (tr ? "Tamamlanamadı" : "Not Solved");
				if (_newOrShareBtnText != null) _newOrShareBtnText.text = tr ? "Paylaş" : "Share";
				RefreshHeader();
				RefreshBoardVisuals();
				return;
			}

			_isInspectingCompleted = false;
			var saved = SessionSaveService.GetFlowSession(isDaily: true);
			if (saved != null && saved.hasActiveGame && saved.dateKey == dateKey &&
				saved.endpoints != null && saved.endpoints.Length == saved.size * saved.size)
			{
				RestoreFromSession(saved);
				return;
			}

			StartNewGame(difficulty, seed);
			if (!StatsSaveService.HasSeenHowTo("flow"))
			{
				StatsSaveService.MarkHowToSeen("flow");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Flow, _font);
			}
		}

		public void CloseFlow()
		{
			if (gameObject.activeSelf && !_isGameOver && !_isInspectingCompleted)
				SaveActiveSession();
			gameObject.SetActive(false);
		}

		private void StartNewGame(FlowDifficulty difficulty, int? seed)
		{
			_difficulty = difficulty;
			_isGameOver = false;
			_isInspectingCompleted = false;
			_usedHint = false;
			_elapsedSeconds = 0f;
			_lastDisplayedSec = -1;
			_activeColor = 0;
			_undoStack.Clear();

			FlowPuzzle puzzle = FlowGenerator.Generate(difficulty, seed);
			LoadPuzzle(puzzle);

			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(true);
			if (_actionBarObj != null) _actionBarObj.SetActive(true);
			if (_postGameBarObj != null) _postGameBarObj.SetActive(false);
			if (_victoryBarObj != null) _victoryBarObj.SetActive(false);
			if (_timerText != null) _timerText.text = "00:00";

			SetStatus(string.Empty);
			RefreshHeader();
			RefreshBoardVisuals();
			SaveActiveSession();
		}

		private void LoadPuzzle(FlowPuzzle puzzle)
		{
			_size = puzzle.Size;
			_colorCount = puzzle.ColorCount;
			_endpoints = (int[])puzzle.Endpoints.Clone();
			_solutionPaths = new List<int>[_colorCount];
			_playerPaths = new List<int>[_colorCount];
			for (int c = 0; c < _colorCount; c++)
			{
				_solutionPaths[c] = new List<int>(puzzle.SolutionPaths[c]);
				_playerPaths[c] = new List<int>();
			}
			RebuildBoardCells();
		}

		private void RestoreFromSession(ActiveFlowSession s)
		{
			_difficulty = (FlowDifficulty)Mathf.Clamp(s.difficulty, 0, 2);
			_size = s.size;
			_colorCount = s.colorCount;
			_endpoints = (int[])s.endpoints.Clone();
			_solutionPaths = new List<int>[_colorCount];
			_playerPaths = new List<int>[_colorCount];

			for (int c = 0; c < _colorCount; c++)
			{
				_solutionPaths[c] = (s.solutionPaths != null && c < s.solutionPaths.Count && s.solutionPaths[c].cells != null)
					? new List<int>(s.solutionPaths[c].cells)
					: new List<int>();
				_playerPaths[c] = (s.playerPaths != null && c < s.playerPaths.Count && s.playerPaths[c].cells != null)
					? new List<int>(s.playerPaths[c].cells)
					: new List<int>();
			}

			_elapsedSeconds = Mathf.Max(0f, s.elapsedSeconds);
			_usedHint = s.usedHint;
			_isGameOver = false;
			_activeColor = 0;
			_undoStack.Clear();

			RebuildBoardCells();
			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(true);
			if (_actionBarObj != null) _actionBarObj.SetActive(true);
			if (_postGameBarObj != null) _postGameBarObj.SetActive(false);
			if (_victoryBarObj != null) _victoryBarObj.SetActive(false);
			int sec = Mathf.FloorToInt(_elapsedSeconds);
			_lastDisplayedSec = sec;
			if (_timerText != null) _timerText.text = $"{sec / 60:00}:{sec % 60:00}";
			SetStatus(string.Empty);
			RefreshHeader();
			RefreshBoardVisuals();
		}

		private void Update()
		{
			if (!gameObject.activeInHierarchy || _isGameOver) return;
			_elapsedSeconds += Time.deltaTime;
			int sec = Mathf.FloorToInt(_elapsedSeconds);
			if (sec != _lastDisplayedSec)
			{
				_lastDisplayedSec = sec;
				if (_timerText != null)
					_timerText.text = $"{sec / 60:00}:{sec % 60:00}";
			}
			if (_timerText != null)
			{
				bool showTimer = !StatsSaveService.Data.zenModeEnabled;
				if (_timerText.gameObject.activeSelf != showTimer)
					_timerText.gameObject.SetActive(showTimer);
			}
		}

		private void OnApplicationPause(bool pauseStatus)
		{
			if (pauseStatus && gameObject.activeSelf && !_isGameOver)
				SaveActiveSession();
		}

		private void SaveActiveSession()
		{
			if (_isGameOver || _isInspectingCompleted || _endpoints == null) return;
			var s = SessionSaveService.GetFlowSession(_isDailyMode);
			s.hasActiveGame = true;
			s.dateKey = _dailyDateKey ?? string.Empty;
			s.difficulty = (int)_difficulty;
			s.size = _size;
			s.colorCount = _colorCount;
			s.endpoints = (int[])_endpoints.Clone();
			s.solutionPaths = new List<FlowPathEntry>(_colorCount);
			s.playerPaths = new List<FlowPathEntry>(_colorCount);
			for (int c = 0; c < _colorCount; c++)
			{
				s.solutionPaths.Add(new FlowPathEntry { cells = new List<int>(_solutionPaths[c]) });
				s.playerPaths.Add(new FlowPathEntry { cells = new List<int>(_playerPaths[c]) });
			}
			s.elapsedSeconds = _elapsedSeconds;
			s.usedHint = _usedHint;
			SessionSaveService.Save();
		}

		private void EnsureBuilt()
		{
			if (_built) return;
			_built = true;

			ThemePalette theme = ThemeManager.CurrentTheme;
			bool tr = ThemeManager.IsTurkish;

			GameObject safeHost = new GameObject("SafeHost", typeof(RectTransform));
			safeHost.transform.SetParent(transform, false);
			RectTransform shRt = safeHost.GetComponent<RectTransform>();
			shRt.anchorMin = Vector2.zero; shRt.anchorMax = Vector2.one;
			shRt.offsetMin = Vector2.zero; shRt.offsetMax = Vector2.zero;

			CreateTopButton(safeHost.transform, "CloseBtn", "X", new Vector2(0.07f, 0.945f), new Vector2(84f, 72f), () =>
			{
				SaveActiveSession();
				gameObject.SetActive(false);
				if (_isDailyMode) _ui?.ShowDailyMenu();
				else _ui?.ShowGameSelectMenu();
			});

			_giveUpBtnObj = CreateTopButton(safeHost.transform, "GiveUpBtn", tr ? "Pes Et" : "Give Up", new Vector2(0.22f, 0.945f), new Vector2(138f, 72f), GiveUpGame);
			_giveUpBtnText = _giveUpBtnObj.GetComponentInChildren<TextMeshProUGUI>(true);

			_timerText = CreateLabel(safeHost.transform, "Timer", "00:00", 34f, new Vector2(0.50f, 0.945f), new Vector2(200f, 60f), theme.ButtonText);
			_timerText.fontStyle = FontStyles.Bold;

			CreateTopButton(safeHost.transform, "HowToBtn", "?", new Vector2(0.79f, 0.945f), new Vector2(80f, 72f),
				() => WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Flow, _font));

			GameObject gearBtn = CreateTopButton(safeHost.transform, "SettingsBtn", "", new Vector2(0.92f, 0.945f), new Vector2(84f, 72f),
				() => _ui?.ShowSettingsOverlayFromGame());
			GameObject gearIco = new GameObject("GearIcon", typeof(RectTransform), typeof(Image));
			gearIco.transform.SetParent(gearBtn.transform, false);
			gearIco.GetComponent<RectTransform>().sizeDelta = new Vector2(44f, 44f);
			Image gImg = gearIco.GetComponent<Image>();
			gImg.sprite = WordGameUIHelper.GetGearSprite();
			gImg.color = theme.ButtonText;

			_headerText = CreateLabel(safeHost.transform, "Header", "", 28f, new Vector2(0.50f, 0.875f), new Vector2(860f, 52f), theme.AccentText);
			_headerText.fontStyle = FontStyles.Bold;

			_statusText = CreateLabel(safeHost.transform, "Status", "", 22f, new Vector2(0.50f, 0.832f), new Vector2(860f, 40f), theme.ButtonText);

			// Tahta Konteyneri (kare oranlı)
			GameObject boardOuter = new GameObject("BoardOuter", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(AspectRatioFitter));
			boardOuter.transform.SetParent(safeHost.transform, false);
			RectTransform bort = boardOuter.GetComponent<RectTransform>();
			bort.anchorMin = new Vector2(0.05f, 0.18f);
			bort.anchorMax = new Vector2(0.95f, 0.80f);
			bort.offsetMin = Vector2.zero; bort.offsetMax = Vector2.zero;
			AspectRatioFitter arf = boardOuter.GetComponent<AspectRatioFitter>();
			arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
			arf.aspectRatio = 1f;
			_boardOuterBg = boardOuter.GetComponent<Image>();
			RoundedSpriteProvider.Apply(_boardOuterBg, Color.Lerp(theme.BarBg, Color.black, 0.55f), 14);
			Outline bol = boardOuter.GetComponent<Outline>();
			_boardOuterOutline = bol;
			bol.effectColor = theme.ButtonBorder;
			bol.effectDistance = new Vector2(3f, 3f);

			GameObject gridObj = new GameObject("FlowGrid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(Image), typeof(FlowBoardInput));
			gridObj.transform.SetParent(boardOuter.transform, false);
			_boardContainer = gridObj.GetComponent<RectTransform>();
			_boardContainer.anchorMin = new Vector2(0.02f, 0.02f);
			_boardContainer.anchorMax = new Vector2(0.98f, 0.98f);
			_boardContainer.offsetMin = Vector2.zero; _boardContainer.offsetMax = Vector2.zero;
			gridObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f); // raycast yakalamak için
			_gridLayout = gridObj.GetComponent<GridLayoutGroup>();
			_gridLayout.spacing = new Vector2(6f, 6f);
			_gridLayout.childAlignment = TextAnchor.MiddleCenter;
			_gridSizer = gridObj.AddComponent<FlowGridSizer>();
			gridObj.GetComponent<FlowBoardInput>().Init(this, _boardContainer);

			// Alt Aksiyon Çubuğu (İpucu, Geri Al, Temizle)
			GameObject actBar = new GameObject("ActionBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
			_actionBarObj = actBar;
			actBar.transform.SetParent(safeHost.transform, false);
			RectTransform abrt = actBar.GetComponent<RectTransform>();
			abrt.anchorMin = new Vector2(0.05f, 0.04f);
			abrt.anchorMax = new Vector2(0.95f, 0.13f);
			abrt.offsetMin = Vector2.zero; abrt.offsetMax = Vector2.zero;
			HorizontalLayoutGroup abh = actBar.GetComponent<HorizontalLayoutGroup>();
			abh.spacing = 14f;
			abh.childControlWidth = true; abh.childControlHeight = true;
			abh.childForceExpandWidth = true; abh.childForceExpandHeight = true;

			CreateActionButton(actBar.transform, "HintBtn", tr ? "İpucu" : "Hint", UseHint);
			CreateActionButton(actBar.transform, "UndoBtn", tr ? "Geri Al" : "Undo", UndoLast);
			CreateActionButton(actBar.transform, "ClearBtn", tr ? "Temizle" : "Clear", ClearBoard);

			// Oyun bittikten sonra "Tahtayı Gör" denirse altta çıkacak Yeni Oyun / Paylaş butonu
			_postGameBarObj = CreateTopButton(safeHost.transform, "PostGameActionBtn", tr ? "Yeni Oyun" : "New Game", new Vector2(0.5f, 0.085f), new Vector2(420f, 88f), OnEndActionClicked);
			_postGameBtnText = _postGameBarObj.GetComponentInChildren<TextMeshProUGUI>(true);
			if (_postGameBtnText != null) _postGameBtnText.fontSize = 30f;
			_postGameBarObj.SetActive(false);

			// Queens Tarzı Ortalanmış Oyun Sonu Penceresi
			_victoryBarObj = new GameObject("VictoryOverlay", typeof(RectTransform), typeof(Image));
			_victoryBarObj.transform.SetParent(safeHost.transform, false);
			RectTransform vbrt = _victoryBarObj.GetComponent<RectTransform>();
			vbrt.anchorMin = Vector2.zero; vbrt.anchorMax = Vector2.one;
			vbrt.offsetMin = new Vector2(-300f, -400f); vbrt.offsetMax = new Vector2(300f, 400f);
			_victoryBarObj.GetComponent<Image>().color = theme.BackdropOverlay;

			GameObject safeOverlay = new GameObject("SafeOverlay", typeof(RectTransform));
			safeOverlay.transform.SetParent(_victoryBarObj.transform, false);
			RectTransform sort = safeOverlay.GetComponent<RectTransform>();
			sort.anchorMin = Vector2.zero; sort.anchorMax = Vector2.one;
			sort.offsetMin = new Vector2(300f, 400f); sort.offsetMax = new Vector2(-300f, -400f);

			GameObject titleCard = new GameObject("VictoryTitleCard", typeof(RectTransform), typeof(Image), typeof(Outline));
			titleCard.transform.SetParent(safeOverlay.transform, false);
			RectTransform tcrt = titleCard.GetComponent<RectTransform>();
			tcrt.anchorMin = new Vector2(0.5f, 0.62f); tcrt.anchorMax = new Vector2(0.5f, 0.62f);
			tcrt.sizeDelta = new Vector2(760f, 180f);
			RoundedSpriteProvider.Apply(titleCard.GetComponent<Image>(), theme.BarBg, 22);
			Outline tcol = titleCard.GetComponent<Outline>();
			tcol.effectColor = theme.ButtonBorder;
			tcol.effectDistance = new Vector2(3f, 3f);

			_victoryTitleText = CreateLabel(titleCard.transform, "VTitle", "", 52f, Vector2.zero, Vector2.zero, theme.AccentText);
			RectTransform vtrt = _victoryTitleText.GetComponent<RectTransform>();
			vtrt.anchorMin = new Vector2(0.05f, 0.08f); vtrt.anchorMax = new Vector2(0.95f, 0.92f);
			vtrt.offsetMin = Vector2.zero; vtrt.offsetMax = Vector2.zero;
			_victoryTitleText.alignment = TextAlignmentOptions.Center;
			_victoryTitleText.fontStyle = FontStyles.Bold;
			_victoryTitleText.enableAutoSizing = true;
			_victoryTitleText.fontSizeMin = 28f; _victoryTitleText.fontSizeMax = 64f;

			_newOrShareBtnObj = CreateTopButton(safeOverlay.transform, "EndActionBtn", tr ? "Yeni Oyun" : "New Game", new Vector2(0.5f, 0.37f), new Vector2(400f, 104f), OnEndActionClicked);
			_newOrShareBtnText = _newOrShareBtnObj.GetComponentInChildren<TextMeshProUGUI>(true);
			if (_newOrShareBtnText != null) _newOrShareBtnText.fontSize = 32f;

			CreateTopButton(safeOverlay.transform, "OverlayCloseBtn", "X", new Vector2(0.07f, 0.945f), new Vector2(84f, 72f), () =>
			{
				gameObject.SetActive(false);
				if (_isDailyMode) _ui?.ShowDailyMenu();
				else _ui?.ShowGameSelectMenu();
			});

			CreateTopButton(safeOverlay.transform, "ViewBoardBtn", tr ? "Tahtayı Gör" : "View Board", new Vector2(0.5f, 0.23f), new Vector2(320f, 78f), () =>
			{
				_victoryBarObj.SetActive(false);
				if (_postGameBarObj != null) _postGameBarObj.SetActive(true);
			});

			_victoryBarObj.SetActive(false);
		}

		private void RebuildBoardCells()
		{
			for (int i = _boardContainer.childCount - 1; i >= 0; i--)
				Destroy(_boardContainer.GetChild(i).gameObject);

			_cellBgs.Clear();
			_armUp.Clear();
			_armDown.Clear();
			_armLeft.Clear();
			_armRight.Clear();
			_centerDots.Clear();
			_innerDots.Clear();

			_gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			_gridLayout.constraintCount = _size;
			_gridSizer.Init(_gridLayout, _boardContainer, _size);

			int total = _size * _size;
			for (int i = 0; i < total; i++)
			{
				GameObject cell = new GameObject($"FC_{i}", typeof(RectTransform), typeof(Image));
				cell.transform.SetParent(_boardContainer, false);
				Image bg = cell.GetComponent<Image>();
				bg.raycastTarget = false;
				_cellBgs.Add(bg);

				Image CreateArm(string n, Vector2 aMin, Vector2 aMax)
				{
					GameObject a = new GameObject(n, typeof(RectTransform), typeof(Image));
					a.transform.SetParent(cell.transform, false);
					RectTransform art = a.GetComponent<RectTransform>();
					art.anchorMin = aMin; art.anchorMax = aMax;
					art.offsetMin = Vector2.zero; art.offsetMax = Vector2.zero;
					Image img = a.GetComponent<Image>();
					img.raycastTarget = false;
					img.enabled = false;
					return img;
				}

				_armUp.Add(CreateArm("Up", new Vector2(0.36f, 0.50f), new Vector2(0.64f, 1.05f)));
				_armDown.Add(CreateArm("Down", new Vector2(0.36f, -0.05f), new Vector2(0.64f, 0.50f)));
				_armLeft.Add(CreateArm("Left", new Vector2(-0.05f, 0.36f), new Vector2(0.50f, 0.64f)));
				_armRight.Add(CreateArm("Right", new Vector2(0.50f, 0.36f), new Vector2(1.05f, 0.64f)));

				GameObject cDot = new GameObject("Dot", typeof(RectTransform), typeof(Image));
				cDot.transform.SetParent(cell.transform, false);
				RectTransform cdrt = cDot.GetComponent<RectTransform>();
				cdrt.anchorMin = new Vector2(0.18f, 0.18f);
				cdrt.anchorMax = new Vector2(0.82f, 0.82f);
				cdrt.offsetMin = Vector2.zero; cdrt.offsetMax = Vector2.zero;
				Image cImg = cDot.GetComponent<Image>();
				cImg.raycastTarget = false;
				RoundedSpriteProvider.ApplyCircle(cImg, Color.white);
				cImg.enabled = false;
				_centerDots.Add(cImg);

				GameObject iDot = new GameObject("InnerDot", typeof(RectTransform), typeof(Image));
				iDot.transform.SetParent(cDot.transform, false);
				RectTransform idrt = iDot.GetComponent<RectTransform>();
				idrt.anchorMin = new Vector2(0.30f, 0.30f);
				idrt.anchorMax = new Vector2(0.70f, 0.70f);
				idrt.offsetMin = Vector2.zero; idrt.offsetMax = Vector2.zero;
				Image iImg = iDot.GetComponent<Image>();
				iImg.raycastTarget = false;
				RoundedSpriteProvider.ApplyCircle(iImg, new Color(1f, 1f, 1f, 0.45f));
				iImg.enabled = false;
				_innerDots.Add(iImg);
			}
		}

		internal void OnBoardPointerDown(Vector2 screenPos, Camera eventCam)
		{
			if (_isGameOver || !TryGetCellAtScreenPos(screenPos, eventCam, out int idx)) return;

			int ep = _endpoints[idx];
			if (ep > 0)
			{
				PushUndoSnapshot();
				_activeColor = ep;
				_playerPaths[ep - 1].Clear();
				_playerPaths[ep - 1].Add(idx);
				if (StatsSaveService.Data.soundEnabled) SoundManager.PlayTap();
				RefreshBoardVisuals();
				return;
			}

			int owner = FindPathOwner(idx);
			if (owner > 0)
			{
				PushUndoSnapshot();
				_activeColor = owner;
				List<int> path = _playerPaths[owner - 1];
				int pos = path.IndexOf(idx);
				if (pos >= 0 && pos < path.Count - 1)
					path.RemoveRange(pos + 1, path.Count - pos - 1);
				if (StatsSaveService.Data.soundEnabled) SoundManager.PlayTap();
				RefreshBoardVisuals();
			}
		}

		internal void OnBoardPointerDrag(Vector2 screenPos, Camera eventCam)
		{
			if (_isGameOver || _activeColor <= 0) return;
			if (!TryGetCellAtScreenPos(screenPos, eventCam, out int idx)) return;

			List<int> path = _playerPaths[_activeColor - 1];
			if (path.Count == 0) return;
			int last = path[path.Count - 1];
			if (idx == last) return;

			int r1 = last / _size, c1 = last % _size;
			int r2 = idx / _size, c2 = idx % _size;
			if (Mathf.Abs(r1 - r2) + Mathf.Abs(c1 - c2) != 1) return;

			// Kendi yolunda geri dönme
			int selfPos = path.IndexOf(idx);
			if (selfPos >= 0)
			{
				path.RemoveRange(selfPos + 1, path.Count - selfPos - 1);
				RefreshBoardVisuals();
				return;
			}

			// Zaten diğer uç noktaya ulaştıysa devam etme
			if (path.Count >= 2 && _endpoints[last] == _activeColor) return;

			// Başka bir rengin uç noktasına girme
			int ep = _endpoints[idx];
			if (ep > 0 && ep != _activeColor) return;

			// Başka bir rengin yolunu kesme
			int otherOwner = FindPathOwner(idx);
			if (otherOwner > 0 && otherOwner != _activeColor)
			{
				List<int> otherPath = _playerPaths[otherOwner - 1];
				int cutIdx = otherPath.IndexOf(idx);
				if (cutIdx >= 0)
					otherPath.RemoveRange(cutIdx, otherPath.Count - cutIdx);
			}

			path.Add(idx);
			if (StatsSaveService.Data.soundEnabled) SoundManager.PlayTap();
			RefreshBoardVisuals();
		}

		internal void OnBoardPointerUp()
		{
			if (_activeColor <= 0) return;
			_activeColor = 0;
			SaveActiveSession();
			CheckVictory();
		}

		private bool TryGetCellAtScreenPos(Vector2 screenPos, Camera eventCam, out int idx)
		{
			idx = -1;
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_boardContainer, screenPos, eventCam, out Vector2 local))
				return false;
			Rect rect = _boardContainer.rect;
			float nx = (local.x - rect.xMin) / rect.width;
			float ny = (rect.yMax - local.y) / rect.height; // top-to-bottom row
			if (nx < 0f || nx >= 1f || ny < 0f || ny >= 1f) return false;
			int col = Mathf.Clamp(Mathf.FloorToInt(nx * _size), 0, _size - 1);
			int row = Mathf.Clamp(Mathf.FloorToInt(ny * _size), 0, _size - 1);
			idx = row * _size + col;
			return true;
		}

		private int FindPathOwner(int idx)
		{
			for (int c = 0; c < _colorCount; c++)
			{
				if (_playerPaths[c].Contains(idx))
					return c + 1;
			}
			return 0;
		}

		private void PushUndoSnapshot()
		{
			List<int>[] snap = new List<int>[_colorCount];
			for (int c = 0; c < _colorCount; c++)
				snap[c] = new List<int>(_playerPaths[c]);
			_undoStack.Push(snap);
		}

		private void UndoLast()
		{
			if (_isGameOver || _undoStack.Count == 0) return;
			_playerPaths = _undoStack.Pop();
			RefreshBoardVisuals();
			SaveActiveSession();
		}

		private void ClearBoard()
		{
			if (_isGameOver) return;
			PushUndoSnapshot();
			for (int c = 0; c < _colorCount; c++)
				_playerPaths[c].Clear();
			RefreshBoardVisuals();
			SaveActiveSession();
		}

		private void UseHint()
		{
			if (_isGameOver) return;
			for (int c = 0; c < _colorCount; c++)
			{
				if (!IsColorComplete(c))
				{
					PushUndoSnapshot();
					_usedHint = true;
					List<int> sol = _solutionPaths[c];
					// Çakışan diğer yolları temizle
					foreach (int cellIdx in sol)
					{
						int owner = FindPathOwner(cellIdx);
						if (owner > 0 && owner != c + 1)
						{
							List<int> op = _playerPaths[owner - 1];
							int pos = op.IndexOf(cellIdx);
							if (pos >= 0) op.RemoveRange(pos, op.Count - pos);
						}
					}
					_playerPaths[c] = new List<int>(sol);
					RefreshBoardVisuals();
					SaveActiveSession();
					CheckVictory();
					return;
				}
			}
		}

		private void GiveUpGame()
		{
			if (_isGameOver) return;
			FinishGame(won: false);
		}

		private bool IsColorComplete(int cIdx)
		{
			List<int> p = _playerPaths[cIdx];
			if (p == null || p.Count < 2) return false;
			int c = cIdx + 1;
			return _endpoints[p[0]] == c && _endpoints[p[p.Count - 1]] == c && p[0] != p[p.Count - 1];
		}

		private void CheckVictory()
		{
			int filled = 0;
			for (int c = 0; c < _colorCount; c++)
			{
				if (!IsColorComplete(c)) return;
				filled += _playerPaths[c].Count;
			}
			if (filled == _size * _size)
				FinishGame(won: true);
		}

		private void FinishGame(bool won)
		{
			_isGameOver = true;
			if (!won)
			{
				for (int c = 0; c < _colorCount; c++)
					_playerPaths[c] = new List<int>(_solutionPaths[c]);
			}
			else if (StatsSaveService.Data.soundEnabled)
			{
				SoundManager.PlayWin();
			}

			SessionSaveService.ClearFlowSession(_isDailyMode);
			if (_elapsedSeconds > 0f)
				StatsSaveService.AddPlayTime(_elapsedSeconds);
			if (won)
				StatsSaveService.RecordFlowWin((int)_difficulty, _elapsedSeconds);

			string timeStr = StatsSaveService.FormatDuration(_elapsedSeconds);
			bool tr = ThemeManager.IsTurkish;

			if (_isDailyMode)
			{
				List<string> lines = new List<string> { $"Flow:{_size}x{_size}" };
				DailySaveService.SaveResult(_dailyDateKey, "flow_daily", won, string.Empty, timeStr, lines, _usedHint, false);
				string modeTitle = tr ? $"Günlük Flow ({_size}x{_size})" : $"Daily Flow ({_size}x{_size})";
				_lastShareText = DailySaveService.BuildShareText(_dailyDateKey, modeTitle, won, timeStr, _usedHint, tr, false);
				if (_newOrShareBtnText != null) _newOrShareBtnText.text = tr ? "Paylaş" : "Share";
			}
			else
			{
				if (_newOrShareBtnText != null) _newOrShareBtnText.text = tr ? "Yeni Oyun" : "New Game";
			}

			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(false);
			if (_actionBarObj != null) _actionBarObj.SetActive(false);
			if (_postGameBarObj != null) _postGameBarObj.SetActive(false);
			if (_postGameBtnText != null) _postGameBtnText.text = _isDailyMode ? (tr ? "Paylaş" : "Share") : (tr ? "Yeni Oyun" : "New Game");
			if (_victoryBarObj != null) _victoryBarObj.SetActive(true);
			if (_victoryTitleText != null)
			{
				_victoryTitleText.text = won
					? (tr ? $"TEBRİKLER!\n<size=65%>Süre: {timeStr}</size>" : $"YOU WIN!\n<size=65%>Time: {timeStr}</size>")
					: (tr ? "Çözüm Gösterildi" : "Solution Revealed");
			}
			RefreshBoardVisuals();
		}

		private void OnEndActionClicked()
		{
			if (_isDailyMode)
			{
				GUIUtility.systemCopyBuffer = _lastShareText ?? string.Empty;
				SetStatus(ThemeManager.IsTurkish ? "Sonuç panoya kopyalandı!" : "Result copied to clipboard!");
			}
			else if (_isRandomMode)
			{
				FlowDifficulty[] diffs = { FlowDifficulty.Easy, FlowDifficulty.Medium, FlowDifficulty.Hard };
				FlowDifficulty rDiff = diffs[UnityEngine.Random.Range(0, diffs.Length)];
				StartNewGame(rDiff, null);
			}
			else
			{
				StartNewGame(_difficulty, null);
			}
		}

		private void RefreshBoardVisuals()
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool isLight = theme.Id == "daylight";
			if (_boardOuterBg != null)
				_boardOuterBg.color = isLight ? Color.Lerp(theme.BarBg, Color.black, 0.22f) : Color.Lerp(theme.BarBg, Color.black, 0.58f);
			if (_boardOuterOutline != null)
				_boardOuterOutline.effectColor = theme.ButtonBorder;

			int total = _size * _size;
			int[] owner = new int[total];
			bool[] up = new bool[total];
			bool[] down = new bool[total];
			bool[] left = new bool[total];
			bool[] right = new bool[total];

			for (int c = 0; c < _colorCount; c++)
			{
				List<int> path = _playerPaths[c];
				if (path == null) continue;
				for (int i = 0; i < path.Count; i++)
				{
					int cell = path[i];
					owner[cell] = c + 1;
					if (i > 0)
					{
						int prev = path[i - 1];
						MarkDir(cell, prev, up, down, left, right);
					}
					if (i + 1 < path.Count)
					{
						int next = path[i + 1];
						MarkDir(cell, next, up, down, left, right);
					}
				}
			}

			for (int i = 0; i < total; i++)
			{
				int ep = _endpoints[i];
				int colId = ep > 0 ? ep : owner[i];
				Color cCol = colId > 0 ? FlowColors[(colId - 1) % FlowColors.Length] : Color.clear;

				Color baseCell = isLight
					? Color.white
					: Color.Lerp(theme.ButtonBg, Color.white, 0.14f);
				_cellBgs[i].color = colId > 0 && owner[i] > 0
					? Color.Lerp(baseCell, cCol, 0.22f)
					: baseCell;

				_armUp[i].enabled = up[i]; if (up[i]) _armUp[i].color = cCol;
				_armDown[i].enabled = down[i]; if (down[i]) _armDown[i].color = cCol;
				_armLeft[i].enabled = left[i]; if (left[i]) _armLeft[i].color = cCol;
				_armRight[i].enabled = right[i]; if (right[i]) _armRight[i].color = cCol;

				if (ep > 0)
				{
					_centerDots[i].enabled = true;
					_centerDots[i].color = cCol;
					_centerDots[i].rectTransform.anchorMin = new Vector2(0.15f, 0.15f);
					_centerDots[i].rectTransform.anchorMax = new Vector2(0.85f, 0.85f);
					_innerDots[i].enabled = true;
				}
				else if (owner[i] > 0)
				{
					_centerDots[i].enabled = true;
					_centerDots[i].color = cCol;
					_centerDots[i].rectTransform.anchorMin = new Vector2(0.35f, 0.35f);
					_centerDots[i].rectTransform.anchorMax = new Vector2(0.65f, 0.65f);
					_innerDots[i].enabled = false;
				}
				else
				{
					_centerDots[i].enabled = false;
					_innerDots[i].enabled = false;
				}
			}
		}

		private void MarkDir(int from, int to, bool[] up, bool[] down, bool[] left, bool[] right)
		{
			int diff = to - from;
			if (diff == -_size) up[from] = true;
			else if (diff == _size) down[from] = true;
			else if (diff == -1) left[from] = true;
			else if (diff == 1) right[from] = true;
		}

		public void RefreshThemeColors()
		{
			if (!_built) return;
			RefreshBoardVisuals();
			RefreshHeader();
		}

		public void RefreshHeader()
		{
			if (!_built) return;
			bool tr = ThemeManager.IsTurkish;
			string diffName = _difficulty == FlowDifficulty.Easy
				? (tr ? "Kolay" : "Easy")
				: (_difficulty == FlowDifficulty.Hard ? (tr ? "Zor" : "Hard") : (tr ? "Orta" : "Medium"));
			if (_headerText != null)
			{
				_headerText.text = _isDailyMode
					? (tr ? $"Günlük Flow • {_size}x{_size} {diffName}" : $"Daily Flow • {_size}x{_size} {diffName}")
					: $"Flow • {_size}x{_size} {diffName}";
			}
			if (_giveUpBtnText != null) _giveUpBtnText.text = tr ? "Pes Et" : "Give Up";
		}

		private void SetStatus(string msg)
		{
			if (_statusText != null) _statusText.text = msg ?? string.Empty;
		}

		private GameObject CreateTopButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size, Action onClick)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
			obj.transform.SetParent(parent, false);
			RectTransform rt = obj.GetComponent<RectTransform>();
			rt.anchorMin = anchor; rt.anchorMax = anchor;
			rt.sizeDelta = size;
			RoundedSpriteProvider.Apply(obj.GetComponent<Image>(), theme.ButtonBg, 14);
			obj.GetComponent<Outline>().effectColor = theme.ButtonBorder;
			obj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
			if (!string.IsNullOrEmpty(label))
			{
				TextMeshProUGUI t = CreateLabel(obj.transform, "T", label, 24f, Vector2.zero, Vector2.zero, theme.ButtonText);
				RectTransform trt = t.GetComponent<RectTransform>();
				trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
				trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
				t.fontStyle = FontStyles.Bold;
			}
			return obj;
		}

		private GameObject CreateActionButton(Transform parent, string name, string label, Action onClick)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
			obj.transform.SetParent(parent, false);
			RoundedSpriteProvider.Apply(obj.GetComponent<Image>(), theme.ButtonBg, 14);
			obj.GetComponent<Outline>().effectColor = theme.ButtonBorder;
			obj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
			TextMeshProUGUI t = CreateLabel(obj.transform, "T", label, 22f, Vector2.zero, Vector2.zero, theme.ButtonText);
			RectTransform trt = t.GetComponent<RectTransform>();
			trt.anchorMin = new Vector2(0.04f, 0.04f); trt.anchorMax = new Vector2(0.96f, 0.96f);
			trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
			t.fontStyle = FontStyles.Bold;
			return obj;
		}

		private TextMeshProUGUI CreateLabel(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 sizeDelta, Color col)
		{
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
			obj.transform.SetParent(parent, false);
			RectTransform rt = obj.GetComponent<RectTransform>();
			rt.anchorMin = anchor; rt.anchorMax = anchor;
			rt.sizeDelta = sizeDelta;
			TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
			if (_font != null) tmp.font = _font;
			tmp.text = text;
			tmp.fontSize = size;
			tmp.color = col;
			tmp.alignment = TextAlignmentOptions.Center;
			tmp.raycastTarget = false;
			return tmp;
		}
	}

	internal sealed class FlowBoardInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
	{
		private FlowController _ctrl;
		private RectTransform _rt;

		public void Init(FlowController ctrl, RectTransform rt)
		{
			_ctrl = ctrl;
			_rt = rt;
		}

		public void OnPointerDown(PointerEventData eventData) => _ctrl?.OnBoardPointerDown(eventData.position, eventData.pressEventCamera);
		public void OnDrag(PointerEventData eventData) => _ctrl?.OnBoardPointerDrag(eventData.position, eventData.pressEventCamera);
		public void OnPointerUp(PointerEventData eventData) => _ctrl?.OnBoardPointerUp();
	}

	internal sealed class FlowGridSizer : MonoBehaviour
	{
		private GridLayoutGroup _glg;
		private RectTransform _rt;
		private int _size = 5;
		private float _lastW = -1f;

		public void Init(GridLayoutGroup glg, RectTransform rt, int size)
		{
			_glg = glg;
			_rt = rt;
			_size = Mathf.Max(2, size);
			_lastW = -1f;
		}

		private void Update()
		{
			if (_glg == null || _rt == null) return;
			float w = _rt.rect.width;
			if (w <= 10f || Mathf.Abs(w - _lastW) < 1f) return;
			_lastW = w;
			float spacing = _glg.spacing.x * (_size - 1);
			float cell = Mathf.Floor((w - spacing) / _size);
			_glg.cellSize = new Vector2(cell, cell);
		}
	}
}
