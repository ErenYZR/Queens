using System;
using System.Collections.Generic;
using Queens.Data;
using Queens.Managers;
using Queens.UI;
using Queens.Wordle.Model;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Queens.Sudoku
{
	/// <summary>
	/// Klasik 9x9 Sudoku oyun kontrolcüsü (Kolay/Orta/Zor, Not Modu, İpucu, Kontrol, Geri Al ve Günlük Mod).
	/// </summary>
	public class SudokuController : MonoBehaviour
	{
		private UIManager _ui;
		private TMP_FontAsset _font;
		private bool _built;

		private int[] _givens = new int[81];
		private int[] _solution = new int[81];
		private int[] _board = new int[81];
		private int[] _notesMask = new int[81];
		private readonly Stack<(int idx, int prevVal, int prevMask)> _undoStack = new Stack<(int, int, int)>();

		private SudokuDifficulty _difficulty = SudokuDifficulty.Medium;
		private bool _isDailyMode;
		private string _dailyDateKey;
		private bool _isGameOver;
		private bool _isInspectingCompleted;
		private bool _notesMode;
		private bool _usedHint;
		private bool _usedCheck;
		private float _elapsedSeconds;
		private int _selectedIdx = -1;
		private int _lastDisplayedSec = -1;

		private TextMeshProUGUI _timerText;
		private TextMeshProUGUI _headerText;
		private TextMeshProUGUI _statusText;
		private TextMeshProUGUI _notesBtnText;
		private TextMeshProUGUI _giveUpBtnText;
		private GameObject _giveUpBtnObj;
		private GameObject _victoryBarObj;
		private TextMeshProUGUI _victoryTitleText;
		private GameObject _newOrShareBtnObj;
		private TextMeshProUGUI _newOrShareBtnText;
		private GameObject _numPadObj;
		private GameObject _actionBarObj;
		private GameObject _postGameBarObj;
		private TextMeshProUGUI _postGameBtnText;
		private Image _boardOuterBg;
		private Outline _boardOuterOutline;
		private readonly List<Image> _boxLineImages = new List<Image>();

		private Image[] _cellBgs = new Image[81];
		private TextMeshProUGUI[] _cellDigits = new TextMeshProUGUI[81];
		private TextMeshProUGUI[] _cellNotes = new TextMeshProUGUI[81];
		private bool[] _wrongCells = new bool[81];
		private string _lastShareText;

		public void Initialize(UIManager ui, TMP_FontAsset font)
		{
			_ui = ui;
			_font = font;
		}

		public void OpenSudoku(SudokuDifficulty difficulty)
		{
			_isDailyMode = false;
			_dailyDateKey = string.Empty;
			_isInspectingCompleted = false;
			gameObject.SetActive(true);
			EnsureBuilt();

			var saved = SessionSaveService.GetSudokuSession(isDaily: false);
			if (saved != null && saved.hasActiveGame && saved.difficulty == (int)difficulty &&
				saved.givens != null && saved.givens.Length == 81 &&
				saved.solution != null && saved.solution.Length == 81 &&
				saved.board != null && saved.board.Length == 81)
			{
				RestoreSession(saved);
			}
			else
			{
				StartNewGame(difficulty, null);
			}

			if (!StatsSaveService.HasSeenHowTo("sudoku"))
			{
				StatsSaveService.MarkHowToSeen("sudoku");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Sudoku, _font);
			}
		}

		public void OpenDailySudoku(SudokuDifficulty difficulty, string dateKey, int seed)
		{
			_isDailyMode = true;
			_dailyDateKey = dateKey;
			gameObject.SetActive(true);
			EnsureBuilt();

			DailyPuzzleResult completed = DailySaveService.GetResult(dateKey, "sudoku_daily");
			if (completed != null && completed.completed)
			{
				StartNewGame(difficulty, seed);
				ApplyCompletedInspection(completed);
				return;
			}

			_isInspectingCompleted = false;
			var saved = SessionSaveService.GetSudokuSession(isDaily: true);
			if (saved != null && saved.hasActiveGame && saved.dateKey == dateKey &&
				saved.givens != null && saved.givens.Length == 81 &&
				saved.solution != null && saved.solution.Length == 81 &&
				saved.board != null && saved.board.Length == 81)
			{
				RestoreSession(saved);
			}
			else
			{
				StartNewGame(difficulty, seed);
			}

			if (!_isInspectingCompleted && !StatsSaveService.HasSeenHowTo("sudoku"))
			{
				StatsSaveService.MarkHowToSeen("sudoku");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Sudoku, _font);
			}
		}

		public void CloseSudoku()
		{
			if (gameObject.activeSelf)
			{
				SaveActiveSession();
				gameObject.SetActive(false);
			}
		}

		private void StartNewGame(SudokuDifficulty difficulty, int? seed)
		{
			_difficulty = difficulty;
			SudokuPuzzle puz = SudokuGenerator.Generate(difficulty, seed);
			_givens = (int[])puz.Givens.Clone();
			_solution = (int[])puz.Solution.Clone();
			_board = (int[])puz.Givens.Clone();
			_notesMask = new int[81];
			_wrongCells = new bool[81];
			_undoStack.Clear();

			_isGameOver = false;
			_isInspectingCompleted = false;
			_usedHint = false;
			_usedCheck = false;
			_notesMode = false;
			_elapsedSeconds = 0f;
			_lastDisplayedSec = -1;
			_selectedIdx = -1;

			if (_victoryBarObj != null) _victoryBarObj.SetActive(false);
			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(true);
			if (_numPadObj != null) _numPadObj.SetActive(true);
			if (_actionBarObj != null) _actionBarObj.SetActive(true);
			if (_postGameBarObj != null) _postGameBarObj.SetActive(false);
			SetStatus(string.Empty);
			RefreshAllCells();
			RefreshHeaderAndButtons();
			SaveActiveSession();
		}

		private void RestoreSession(ActiveSudokuSession s)
		{
			_difficulty = (SudokuDifficulty)Mathf.Clamp(s.difficulty, 0, 2);
			_givens = (int[])s.givens.Clone();
			_solution = (int[])s.solution.Clone();
			_board = (int[])s.board.Clone();
			_notesMask = (s.notesMask != null && s.notesMask.Length == 81) ? (int[])s.notesMask.Clone() : new int[81];
			_wrongCells = new bool[81];
			_undoStack.Clear();

			_isGameOver = false;
			_isInspectingCompleted = false;
			_usedHint = s.usedHint;
			_usedCheck = s.usedCheck;
			_notesMode = false;
			_elapsedSeconds = s.elapsedSeconds;
			_lastDisplayedSec = -1;
			_selectedIdx = -1;

			if (_victoryBarObj != null) _victoryBarObj.SetActive(false);
			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(true);
			if (_numPadObj != null) _numPadObj.SetActive(true);
			if (_actionBarObj != null) _actionBarObj.SetActive(true);
			if (_postGameBarObj != null) _postGameBarObj.SetActive(false);
			SetStatus(string.Empty);
			RefreshAllCells();
			RefreshHeaderAndButtons();
		}

		private void ApplyCompletedInspection(DailyPuzzleResult res)
		{
			_isGameOver = true;
			_isInspectingCompleted = true;
			for (int i = 0; i < 81; i++)
			{
				_board[i] = _solution[i];
				_notesMask[i] = 0;
				_wrongCells[i] = false;
			}
			bool tr = ThemeManager.IsTurkish;
			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(false);
			if (_numPadObj != null) _numPadObj.SetActive(false);
			if (_actionBarObj != null) _actionBarObj.SetActive(false);
			if (_postGameBarObj != null) _postGameBarObj.SetActive(false);
			if (_postGameBtnText != null) _postGameBtnText.text = _isDailyMode ? (tr ? "Paylaş" : "Share") : (tr ? "Yeni Oyun" : "New Game");
			if (_victoryBarObj != null) _victoryBarObj.SetActive(true);
			if (_victoryTitleText != null)
				_victoryTitleText.text = res.won
					? (tr ? $"Günlük Sudoku Tamamlandı! ({res.scoreSummary})" : $"Daily Sudoku Solved! ({res.scoreSummary})")
					: (tr ? "Günlük Sudoku Tamamlandı" : "Daily Sudoku Finished");

			string modeTitle = tr ? "Günlük Sudoku (9x9)" : "Daily Sudoku (9x9)";
			_lastShareText = DailySaveService.BuildShareText(_dailyDateKey, modeTitle, res.won, res.scoreSummary, res.usedHint, tr, res.usedCheck);
			if (_newOrShareBtnText != null) _newOrShareBtnText.text = tr ? "Paylaş" : "Share";
			RefreshAllCells();
			RefreshHeaderAndButtons();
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
			if (_isGameOver || _isInspectingCompleted) return;
			var s = SessionSaveService.GetSudokuSession(_isDailyMode);
			s.hasActiveGame = true;
			s.dateKey = _dailyDateKey ?? string.Empty;
			s.difficulty = (int)_difficulty;
			s.givens = (int[])_givens.Clone();
			s.solution = (int[])_solution.Clone();
			s.board = (int[])_board.Clone();
			s.notesMask = (int[])_notesMask.Clone();
			s.elapsedSeconds = _elapsedSeconds;
			s.usedHint = _usedHint;
			s.usedCheck = _usedCheck;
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

			// Üst Bar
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
				() => WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.Sudoku, _font));

			GameObject gearBtn = CreateTopButton(safeHost.transform, "SettingsBtn", "", new Vector2(0.92f, 0.945f), new Vector2(84f, 72f),
				() => _ui?.ShowSettingsOverlayFromGame());
			GameObject gearIco = new GameObject("GearIcon", typeof(RectTransform), typeof(Image));
			gearIco.transform.SetParent(gearBtn.transform, false);
			RectTransform grt = gearIco.GetComponent<RectTransform>();
			grt.sizeDelta = new Vector2(44f, 44f);
			Image gImg = gearIco.GetComponent<Image>();
			gImg.sprite = WordGameUIHelper.GetGearSprite();
			gImg.color = theme.ButtonText;

			_headerText = CreateLabel(safeHost.transform, "Header", "", 28f, new Vector2(0.50f, 0.892f), new Vector2(860f, 50f), theme.AccentText);
			_headerText.fontStyle = FontStyles.Bold;

			_statusText = CreateLabel(safeHost.transform, "Status", "", 22f, new Vector2(0.50f, 0.854f), new Vector2(860f, 38f), theme.ButtonText);

			// 9x9 Tahta Konteyneri (kare oranlı)
			GameObject boardOuter = new GameObject("BoardOuter", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(AspectRatioFitter));
			boardOuter.transform.SetParent(safeHost.transform, false);
			RectTransform bort = boardOuter.GetComponent<RectTransform>();
			bort.anchorMin = new Vector2(0.04f, 0.335f);
			bort.anchorMax = new Vector2(0.96f, 0.832f);
			bort.offsetMin = Vector2.zero;
			bort.offsetMax = Vector2.zero;
			AspectRatioFitter arf = boardOuter.GetComponent<AspectRatioFitter>();
			arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
			arf.aspectRatio = 1f;
			_boardOuterBg = boardOuter.GetComponent<Image>();
			RoundedSpriteProvider.Apply(_boardOuterBg, Color.Lerp(theme.BarBg, Color.black, 0.38f), 12);
			Outline bol = boardOuter.GetComponent<Outline>();
			_boardOuterOutline = bol;
			bol.effectColor = theme.ButtonBorder;
			bol.effectDistance = new Vector2(3f, 3f);

			GameObject gridObj = new GameObject("CellsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
			gridObj.transform.SetParent(boardOuter.transform, false);
			RectTransform grdRt = gridObj.GetComponent<RectTransform>();
			grdRt.anchorMin = new Vector2(0.015f, 0.015f);
			grdRt.anchorMax = new Vector2(0.985f, 0.985f);
			grdRt.offsetMin = Vector2.zero;
			grdRt.offsetMax = Vector2.zero;
			GridLayoutGroup glg = gridObj.GetComponent<GridLayoutGroup>();
			glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			glg.constraintCount = 9;
			glg.spacing = new Vector2(3f, 3f);
			glg.cellSize = new Vector2(92f, 92f);
			glg.childAlignment = TextAnchor.MiddleCenter;

			// Ekran boyutuna göre cellSize'ı LayoutRebuilder/Rect hesabıyla dinamik ayarlamak için yardımcı
			for (int i = 0; i < 81; i++)
			{
				int idx = i;
				GameObject cell = new GameObject($"C_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
				cell.transform.SetParent(gridObj.transform, false);
				Image bg = cell.GetComponent<Image>();
				_cellBgs[i] = bg;

				TextMeshProUGUI dig = CreateLabel(cell.transform, "D", "", 42f, Vector2.zero, Vector2.zero, Color.white);
				RectTransform drt = dig.GetComponent<RectTransform>();
				drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
				drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
				dig.fontStyle = FontStyles.Bold;
				dig.enableAutoSizing = true;
				dig.fontSizeMin = 22f;
				dig.fontSizeMax = 44f;
				_cellDigits[i] = dig;

				TextMeshProUGUI notes = CreateLabel(cell.transform, "N", "", 21f, Vector2.zero, Vector2.zero, new Color(0.78f, 0.86f, 1f, 0.94f));
				RectTransform nrt = notes.GetComponent<RectTransform>();
				nrt.anchorMin = new Vector2(0.02f, 0.02f); nrt.anchorMax = new Vector2(0.98f, 0.98f);
				nrt.offsetMin = Vector2.zero; nrt.offsetMax = Vector2.zero;
				notes.fontStyle = FontStyles.Bold;
				notes.enableAutoSizing = true;
				notes.fontSizeMin = 13f;
				notes.fontSizeMax = 24f;
				notes.lineSpacing = -8f;
				_cellNotes[i] = notes;

				cell.GetComponent<Button>().onClick.AddListener(() => OnCellClicked(idx));
			}

			// 3x3 Kalın Bölge Ayırıcı Çizgiler
			void AddBoxLine(Vector2 aMin, Vector2 aMax)
			{
				GameObject line = new GameObject("BoxLine", typeof(RectTransform), typeof(Image));
				line.transform.SetParent(boardOuter.transform, false);
				RectTransform lrt = line.GetComponent<RectTransform>();
				lrt.anchorMin = aMin; lrt.anchorMax = aMax;
				lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
				Image li = line.GetComponent<Image>();
				li.color = theme.ButtonBorder;
				li.raycastTarget = false;
				_boxLineImages.Add(li);
			}
			AddBoxLine(new Vector2(0.334f, 0.015f), new Vector2(0.341f, 0.985f));
			AddBoxLine(new Vector2(0.660f, 0.015f), new Vector2(0.667f, 0.985f));
			AddBoxLine(new Vector2(0.015f, 0.334f), new Vector2(0.985f, 0.341f));
			AddBoxLine(new Vector2(0.015f, 0.660f), new Vector2(0.985f, 0.667f));

			// Tahta Hücre Boyutunu Responsive Yap
			gridObj.AddComponent<SudokuGridSizer>().Init(glg, grdRt);

			// Rakam Tuş Takımı (1-9 + Sil)
			GameObject numPad = new GameObject("NumberPad", typeof(RectTransform), typeof(GridLayoutGroup));
			_numPadObj = numPad;
			numPad.transform.SetParent(safeHost.transform, false);
			RectTransform nprt = numPad.GetComponent<RectTransform>();
			nprt.anchorMin = new Vector2(0.04f, 0.140f);
			nprt.anchorMax = new Vector2(0.96f, 0.280f);
			nprt.offsetMin = Vector2.zero; nprt.offsetMax = Vector2.zero;
			GridLayoutGroup npg = numPad.GetComponent<GridLayoutGroup>();
			npg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			npg.constraintCount = 5;
			npg.spacing = new Vector2(12f, 12f);
			npg.cellSize = new Vector2(170f, 84f);
			npg.childAlignment = TextAnchor.MiddleCenter;

			for (int d = 1; d <= 9; d++)
			{
				int digit = d;
				CreatePadButton(numPad.transform, $"Num_{d}", d.ToString(), () => OnNumberClicked(digit));
			}
			CreatePadButton(numPad.transform, "EraseBtn", tr ? "Sil" : "Erase", () => OnNumberClicked(0));

			// Alt Aksiyon Çubuğu (Not, İpucu, Kontrol, Geri Al, Temizle)
			GameObject actBar = new GameObject("ActionBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
			_actionBarObj = actBar;
			actBar.transform.SetParent(safeHost.transform, false);
			RectTransform abrt = actBar.GetComponent<RectTransform>();
			abrt.anchorMin = new Vector2(0.04f, 0.03f);
			abrt.anchorMax = new Vector2(0.96f, 0.12f);
			abrt.offsetMin = Vector2.zero; abrt.offsetMax = Vector2.zero;
			HorizontalLayoutGroup abh = actBar.GetComponent<HorizontalLayoutGroup>();
			abh.spacing = 10f;
			abh.childControlWidth = true; abh.childControlHeight = true;
			abh.childForceExpandWidth = true; abh.childForceExpandHeight = true;

			GameObject notesBtn = CreateActionButton(actBar.transform, "NotesBtn", tr ? "Not: KAPALI" : "Notes: OFF", ToggleNotesMode);
			_notesBtnText = notesBtn.GetComponentInChildren<TextMeshProUGUI>(true);
			CreateActionButton(actBar.transform, "HintBtn", tr ? "İpucu" : "Hint", UseHint);
			CreateActionButton(actBar.transform, "CheckBtn", tr ? "Kontrol" : "Check", CheckBoard);
			CreateActionButton(actBar.transform, "UndoBtn", tr ? "Geri Al" : "Undo", UndoLast);
			CreateActionButton(actBar.transform, "ClearBtn", tr ? "Temizle" : "Clear", ClearBoard);

			// Oyun bittikten sonra "Tahtayı Gör" denirse altta çıkacak Yeni Oyun / Paylaş butonu
			_postGameBarObj = CreateTopButton(safeHost.transform, "PostGameActionBtn", tr ? "Yeni Oyun" : "New Game", new Vector2(0.5f, 0.14f), new Vector2(420f, 92f), OnEndActionClicked);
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

		private void OnCellClicked(int idx)
		{
			if (_isGameOver) return;
			_selectedIdx = idx;
			if (StatsSaveService.Data.soundEnabled) SoundManager.PlayTap();
			RefreshAllCells();
		}

		private void OnNumberClicked(int digit)
		{
			if (_isGameOver || _selectedIdx < 0 || _selectedIdx >= 81) return;
			if (_givens[_selectedIdx] != 0) return;

			int prevVal = _board[_selectedIdx];
			int prevMask = _notesMask[_selectedIdx];

			if (digit == 0)
			{
				if (prevVal == 0 && prevMask == 0) return;
				_undoStack.Push((_selectedIdx, prevVal, prevMask));
				_board[_selectedIdx] = 0;
				_notesMask[_selectedIdx] = 0;
			}
			else if (_notesMode)
			{
				if (_board[_selectedIdx] != 0) return;
				_undoStack.Push((_selectedIdx, prevVal, prevMask));
				_notesMask[_selectedIdx] ^= (1 << digit);
			}
			else
			{
				_undoStack.Push((_selectedIdx, prevVal, prevMask));
				_board[_selectedIdx] = (prevVal == digit) ? 0 : digit;
				_notesMask[_selectedIdx] = 0;
			}

			_wrongCells[_selectedIdx] = false;
			if (StatsSaveService.Data.soundEnabled) SoundManager.PlayTap();
			RefreshAllCells();
			SaveActiveSession();
			CheckVictory();
		}

		private void ToggleNotesMode()
		{
			if (_isGameOver) return;
			_notesMode = !_notesMode;
			RefreshHeaderAndButtons();
		}

		private void UseHint()
		{
			if (_isGameOver) return;
			int target = -1;
			if (_selectedIdx >= 0 && _givens[_selectedIdx] == 0 && _board[_selectedIdx] != _solution[_selectedIdx])
			{
				target = _selectedIdx;
			}
			else
			{
				List<int> candidates = new List<int>();
				for (int i = 0; i < 81; i++)
					if (_givens[i] == 0 && _board[i] != _solution[i]) candidates.Add(i);
				if (candidates.Count > 0)
					target = candidates[UnityEngine.Random.Range(0, candidates.Count)];
			}
			if (target < 0) return;

			_usedHint = true;
			_undoStack.Push((target, _board[target], _notesMask[target]));
			_board[target] = _solution[target];
			_notesMask[target] = 0;
			_wrongCells[target] = false;
			_selectedIdx = target;
			RefreshAllCells();
			SaveActiveSession();
			CheckVictory();
		}

		private void CheckBoard()
		{
			if (_isGameOver) return;
			_usedCheck = true;
			int errCount = 0;
			for (int i = 0; i < 81; i++)
			{
				bool wrong = _givens[i] == 0 && _board[i] != 0 && _board[i] != _solution[i];
				_wrongCells[i] = wrong;
				if (wrong) errCount++;
			}
			bool tr = ThemeManager.IsTurkish;
			SetStatus(errCount == 0
				? (tr ? "Şu ana kadar hata yok!" : "No mistakes so far!")
				: (tr ? $"{errCount} hatalı rakam kırmızıyla işaretlendi." : $"{errCount} wrong digit(s) marked in red."));
			RefreshAllCells();
			SaveActiveSession();
		}

		private void UndoLast()
		{
			if (_isGameOver || _undoStack.Count == 0) return;
			var (idx, prevVal, prevMask) = _undoStack.Pop();
			_board[idx] = prevVal;
			_notesMask[idx] = prevMask;
			_wrongCells[idx] = false;
			_selectedIdx = idx;
			RefreshAllCells();
			SaveActiveSession();
		}

		private void ClearBoard()
		{
			if (_isGameOver) return;
			for (int i = 0; i < 81; i++)
			{
				if (_givens[i] == 0)
				{
					_board[i] = 0;
					_notesMask[i] = 0;
					_wrongCells[i] = false;
				}
			}
			_undoStack.Clear();
			RefreshAllCells();
			SaveActiveSession();
		}

		private void GiveUpGame()
		{
			if (_isGameOver) return;
			FinishGame(won: false);
		}

		private void CheckVictory()
		{
			for (int i = 0; i < 81; i++)
			{
				if (_board[i] != _solution[i]) return;
			}
			FinishGame(won: true);
		}

		private void FinishGame(bool won)
		{
			_isGameOver = true;
			if (!won)
			{
				for (int i = 0; i < 81; i++)
				{
					_board[i] = _solution[i];
					_notesMask[i] = 0;
					_wrongCells[i] = false;
				}
			}
			else if (StatsSaveService.Data.soundEnabled)
			{
				SoundManager.PlayWin();
			}

			SessionSaveService.ClearSudokuSession(_isDailyMode);
			if (_elapsedSeconds > 0f)
				StatsSaveService.AddPlayTime(_elapsedSeconds);
			if (won)
				StatsSaveService.RecordSudokuWin((int)_difficulty, _elapsedSeconds);

			string timeStr = StatsSaveService.FormatDuration(_elapsedSeconds);
			bool tr = ThemeManager.IsTurkish;

			if (_isDailyMode)
			{
				List<string> lines = new List<string> { $"Sudoku:{(int)_difficulty}" };
				DailySaveService.SaveResult(_dailyDateKey, "sudoku_daily", won, string.Empty, timeStr, lines, _usedHint, _usedCheck);
				string modeTitle = tr ? "Günlük Sudoku (9x9)" : "Daily Sudoku (9x9)";
				_lastShareText = DailySaveService.BuildShareText(_dailyDateKey, modeTitle, won, timeStr, _usedHint, tr, _usedCheck);
				if (_newOrShareBtnText != null) _newOrShareBtnText.text = tr ? "Paylaş" : "Share";
			}
			else
			{
				if (_newOrShareBtnText != null) _newOrShareBtnText.text = tr ? "Yeni Oyun" : "New Game";
			}

			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(false);
			if (_numPadObj != null) _numPadObj.SetActive(false);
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
			RefreshAllCells();
		}

		private void OnEndActionClicked()
		{
			if (_isDailyMode)
			{
				GUIUtility.systemCopyBuffer = _lastShareText ?? string.Empty;
				SetStatus(ThemeManager.IsTurkish ? "Sonuç panoya kopyalandı!" : "Result copied to clipboard!");
			}
			else
			{
				StartNewGame(_difficulty, null);
			}
		}

		private void RefreshAllCells()
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			bool isLightTheme = theme.Id == "daylight";
			bool isEmerald = theme.Id == "emerald";

			if (_boardOuterBg != null)
				_boardOuterBg.color = isEmerald
					? new Color(0.03f, 0.13f, 0.09f, 0.98f)
					: Color.Lerp(theme.BarBg, Color.black, 0.38f);
			if (_boardOuterOutline != null) _boardOuterOutline.effectColor = theme.ButtonBorder;
			for (int k = 0; k < _boxLineImages.Count; k++)
				if (_boxLineImages[k] != null) _boxLineImages[k].color = theme.ButtonBorder;

			int selR = _selectedIdx >= 0 ? _selectedIdx / 9 : -1;
			int selC = _selectedIdx >= 0 ? _selectedIdx % 9 : -1;
			int selBox = _selectedIdx >= 0 ? (selR / 3) * 3 + (selC / 3) : -1;
			int selVal = (_selectedIdx >= 0 && _board[_selectedIdx] != 0) ? _board[_selectedIdx] : 0;

			for (int i = 0; i < 81; i++)
			{
				int r = i / 9;
				int c = i % 9;
				int box = (r / 3) * 3 + (c / 3);
				bool isGiven = _givens[i] != 0;
				bool isSelected = i == _selectedIdx;
				bool sameDigit = selVal != 0 && _board[i] == selVal;
				bool related = selR >= 0 && (r == selR || c == selC || box == selBox);

				Color givenBase = isEmerald
					? new Color(0.08f, 0.27f, 0.18f, 1f)
					: (isLightTheme ? Color.Lerp(theme.ButtonBg, theme.AccentText, 0.16f) : Color.Lerp(theme.ButtonBg, theme.AccentText, 0.12f));
				Color playerBase = isEmerald
					? new Color(0.16f, 0.38f, 0.28f, 1f)
					: (isLightTheme ? Color.white : Color.Lerp(theme.ButtonBg, Color.white, 0.15f));

				Color bgCol = isGiven ? givenBase : playerBase;
				if (_wrongCells[i]) bgCol = new Color(0.55f, 0.16f, 0.18f, 1f);
				else if (isSelected) bgCol = Color.Lerp(bgCol, theme.AccentText, 0.56f);
				else if (sameDigit) bgCol = Color.Lerp(bgCol, theme.AccentText, 0.34f);
				else if (related) bgCol = Color.Lerp(bgCol, theme.AccentText, isLightTheme ? 0.16f : 0.22f);

				_cellBgs[i].color = bgCol;

				if (_board[i] != 0)
				{
					_cellDigits[i].text = _board[i].ToString();
					Color playerDigitCol = isLightTheme
						? new Color(0.08f, 0.36f, 0.82f, 1f)
						: new Color(0.42f, 0.89f, 1f, 1f);
					_cellDigits[i].color = _wrongCells[i]
						? new Color(1f, 0.72f, 0.72f, 1f)
						: (isGiven ? theme.AccentText : playerDigitCol);
					_cellDigits[i].fontStyle = isGiven ? FontStyles.Bold : FontStyles.Normal;
					_cellNotes[i].text = string.Empty;
				}
				else
				{
					_cellDigits[i].text = string.Empty;
					_cellNotes[i].text = FormatNotes(_notesMask[i]);
				}
			}
		}

		private static string FormatNotes(int mask)
		{
			if (mask == 0) return string.Empty;
			System.Text.StringBuilder sb = new System.Text.StringBuilder(18);
			for (int d = 1; d <= 9; d++)
			{
				sb.Append((mask & (1 << d)) != 0 ? (char)('0' + d) : ' ');
				if (d == 3 || d == 6) sb.Append('\n');
				else if (d != 9) sb.Append(' ');
			}
			return sb.ToString();
		}

		public void RefreshThemeColors()
		{
			if (!_built) return;
			RefreshAllCells();
			RefreshHeaderAndButtons();
		}

		public void RefreshHeaderAndButtons()
		{
			if (!_built) return;
			bool tr = ThemeManager.IsTurkish;
			string diffStr = _difficulty == SudokuDifficulty.Easy
				? (tr ? "Kolay" : "Easy")
				: (_difficulty == SudokuDifficulty.Hard ? (tr ? "Zor" : "Hard") : (tr ? "Orta" : "Medium"));
			if (_headerText != null)
				_headerText.text = _isDailyMode
					? (tr ? $"Günlük Sudoku • 9x9 {diffStr}" : $"Daily Sudoku • 9x9 {diffStr}")
					: (tr ? $"Sudoku • 9x9 {diffStr}" : $"Sudoku • 9x9 {diffStr}");

			if (_notesBtnText != null)
				_notesBtnText.text = _notesMode ? (tr ? "Not: AÇIK" : "Notes: ON") : (tr ? "Not: KAPALI" : "Notes: OFF");
			if (_giveUpBtnText != null)
				_giveUpBtnText.text = tr ? "Pes Et" : "Give Up";
		}

		private void SetStatus(string msg)
		{
			if (_statusText != null) _statusText.text = msg;
		}

		private GameObject CreateTopButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size, Action onClick)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
			obj.transform.SetParent(parent, false);
			RectTransform rt = obj.GetComponent<RectTransform>();
			rt.anchorMin = anchor; rt.anchorMax = anchor; rt.sizeDelta = size;
			RoundedSpriteProvider.Apply(obj.GetComponent<Image>(), theme.ButtonBg, 14);
			obj.GetComponent<Outline>().effectColor = theme.ButtonBorder;
			obj.GetComponent<Outline>().effectDistance = new Vector2(2f, 2f);
			obj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

			if (!string.IsNullOrEmpty(label))
			{
				TextMeshProUGUI t = CreateLabel(obj.transform, "Txt", label, 24f, Vector2.zero, Vector2.zero, theme.ButtonText);
				RectTransform trt = t.GetComponent<RectTransform>();
				trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
				trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
				t.fontStyle = FontStyles.Bold;
				t.enableAutoSizing = true; t.fontSizeMin = 15f; t.fontSizeMax = 24f;
			}
			return obj;
		}

		private GameObject CreatePadButton(Transform parent, string name, string label, Action onClick)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
			obj.transform.SetParent(parent, false);
			RoundedSpriteProvider.Apply(obj.GetComponent<Image>(), theme.ButtonBg, 14);
			obj.GetComponent<Outline>().effectColor = theme.ButtonBorder;
			obj.GetComponent<Outline>().effectDistance = new Vector2(2f, 2f);
			obj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

			TextMeshProUGUI t = CreateLabel(obj.transform, "Txt", label, 30f, Vector2.zero, Vector2.zero, theme.ButtonText);
			RectTransform trt = t.GetComponent<RectTransform>();
			trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
			trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
			t.fontStyle = FontStyles.Bold;
			t.enableAutoSizing = true; t.fontSizeMin = 18f; t.fontSizeMax = 34f;
			return obj;
		}

		private GameObject CreateActionButton(Transform parent, string name, string label, Action onClick)
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
			obj.transform.SetParent(parent, false);
			RoundedSpriteProvider.Apply(obj.GetComponent<Image>(), theme.ButtonBg, 14);
			obj.GetComponent<Outline>().effectColor = theme.ButtonBorder;
			obj.GetComponent<Outline>().effectDistance = new Vector2(2f, 2f);
			obj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

			TextMeshProUGUI t = CreateLabel(obj.transform, "Txt", label, 20f, Vector2.zero, Vector2.zero, theme.ButtonText);
			RectTransform trt = t.GetComponent<RectTransform>();
			trt.anchorMin = new Vector2(0.05f, 0.05f); trt.anchorMax = new Vector2(0.95f, 0.95f);
			trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
			t.fontStyle = FontStyles.Bold;
			t.enableAutoSizing = true; t.fontSizeMin = 13f; t.fontSizeMax = 21f;
			return obj;
		}

		private TextMeshProUGUI CreateLabel(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 sizeDelta, Color col)
		{
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
			obj.transform.SetParent(parent, false);
			RectTransform rt = obj.GetComponent<RectTransform>();
			rt.anchorMin = anchor; rt.anchorMax = anchor; rt.sizeDelta = sizeDelta;
			TextMeshProUGUI t = obj.GetComponent<TextMeshProUGUI>();
			if (_font != null) t.font = _font;
			t.text = text;
			t.fontSize = size;
			t.alignment = TextAlignmentOptions.Center;
			t.color = col;
			t.raycastTarget = false;
			return t;
		}
	}

	internal sealed class SudokuGridSizer : MonoBehaviour
	{
		private GridLayoutGroup _grid;
		private RectTransform _rt;
		private float _lastW;

		public void Init(GridLayoutGroup grid, RectTransform rt)
		{
			_grid = grid;
			_rt = rt;
		}

		private void Update()
		{
			if (_grid == null || _rt == null) return;
			float w = _rt.rect.width;
			if (w > 10f && Mathf.Abs(w - _lastW) > 1f)
			{
				_lastW = w;
				float cell = Mathf.Floor((w - 8f * 3f) / 9f);
				_grid.cellSize = new Vector2(cell, cell);
			}
		}
	}
}
