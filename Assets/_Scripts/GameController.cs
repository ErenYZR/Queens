using Queens.Commands;
using Queens.Data;
using Queens.Generation;
using Queens.Managers;
using Queens.Model;
using Queens.View;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Queens.Controller
{
	[Serializable]
	public struct ModeSelection
	{
		public Button modeButton;
		public LevelConfig modeConfig;
	}

	public class GameController : MonoBehaviour
	{
		// Observer Pattern: UIManager veya başka sistemler bu olaylara abone olur
		public event Action OnMenuRequested;
		public event Action OnBackToGameSelectRequested;
		public event Action OnBackToDailyMenuRequested;
		public event Action OnGameStarted;
		public event Action OnLevelWon;
		public event Action OnNoErrorsFound;
		public event Action<string, string> OnHintExplained;
		public event Action OnHintCleared;

		public bool IsDailyMode => _isDailyMode;
		public bool IsGameWon => _isGameWon;
		public QueensDifficulty CurrentDifficulty => _currentDifficulty;
		public int CurrentBoardSize => _board != null ? _board.Size : (_currentModeConfig != null ? _currentModeConfig.boardSize : 6);
		public bool IsShowingConflictWarning => _showingConflictWarning;
		public string DailyDateKey => _dailyDateKey;
		public string DailyModeKey => _dailyModeKey;
		public bool UsedHintInCurrentLevel => _usedHintInCurrentLevel;
		public bool UsedCheckInCurrentLevel => _usedCheckInCurrentLevel;
		public Sprite GetQueenSprite() => cellPrefab != null ? cellPrefab.QueenSprite : null;
		public float CurrentElapsedSeconds =>
			_board == null ? 0f : (_isGameWon ? _finalElapsed : (_accumulatedElapsed + (!_isTimerPaused && _levelStartTime > 0f ? Mathf.Max(0f, Time.realtimeSinceStartup - _levelStartTime) : 0f)));

		[Header("Menu & UI")]
		[SerializeField] private ModeSelection[] modeSelections;
		[SerializeField] private GridLayoutGroup boardGridLayout;

		[Header("References")]
		[SerializeField] private CellView cellPrefab;
		[SerializeField] private Transform gridParent;

		[Header("In-Game Buttons")]
		[SerializeField] private Button backToMenuButton;
		[SerializeField] private Button hintButton;
		[SerializeField] private Button checkErrorButton;
		[SerializeField] private Button undoButton;
		[SerializeField] private Button redoButton;

		[Header("Victory Buttons")]
		[SerializeField] private Button victoryNextButton;
		[SerializeField] private Button victoryMenuButton;

		[Header("Settings")]
		[SerializeField] private Color[] regionColors;

		private LevelConfig _currentModeConfig;
		private readonly Dictionary<int, LevelPoolManager> _modePools = new Dictionary<int, LevelPoolManager>();
		private BoardView _boardView;

		private LevelPoolManager ActivePool =>
			(_currentModeConfig != null && _modePools.TryGetValue(_currentModeConfig.boardSize, out var p)) ? p : null;

		private bool _isLoadingFromPool = false;
		private bool _showingConflictWarning = false;
		private bool _isGameWon = false;
		private bool _isDailyMode = false;
		private bool _usedHintInCurrentLevel = false;
		private bool _usedCheckInCurrentLevel = false;
		private float _finalElapsed = 0f;
		private string _dailyDateKey;
		private string _dailyModeKey;

		private GameBoard _board;
		private readonly Stack<ICommand> _undoStack = new Stack<ICommand>();
		private readonly Stack<ICommand> _redoStack = new Stack<ICommand>();
		private CompositeCommand _activeDragCommand;
		private bool _isDragging = false;
		private bool _isPaintingCross = false;
		private LevelData _currentLevelData;
		private float _levelStartTime;
		private float _accumulatedElapsed;
		private bool _isTimerPaused;
		private bool _isRandomMode;
		private QueensDifficulty _currentDifficulty = QueensDifficulty.Medium;

		private void Awake()
		{
			_boardView = new BoardView(cellPrefab, gridParent);
		}

		private void Start()
		{
			if (backToMenuButton != null)
				backToMenuButton.onClick.AddListener(ReturnToMainMenu);

			if (victoryNextButton != null)
				victoryNextButton.onClick.AddListener(LoadNextLevel);
			if (victoryMenuButton != null)
				victoryMenuButton.onClick.AddListener(ReturnToMainMenu);

			if (hintButton != null)
				hintButton.onClick.AddListener(UseHint);

			if (checkErrorButton != null)
				checkErrorButton.onClick.AddListener(CheckErrorsOnly);

			if (undoButton != null)
				undoButton.onClick.AddListener(UndoLastMove);

			if (redoButton != null)
				redoButton.onClick.AddListener(RedoLastMove);

			foreach (var selection in modeSelections)
			{
				LevelConfig configToLoad = selection.modeConfig;
				selection.modeButton.onClick.AddListener(() => StartGameMode(configToLoad));

				if (configToLoad != null && !_modePools.ContainsKey(configToLoad.boardSize))
				{
					var pool = new LevelPoolManager(targetPoolSize: 3);
					pool.SeedFromDiskCache(configToLoad.boardSize);
					int sizeKey = configToLoad.boardSize;
					pool.StartPreGeneration(configToLoad, () =>
					{
						if (_isLoadingFromPool && _currentModeConfig != null && _currentModeConfig.boardSize == sizeKey)
						{
							LoadLevelFromPool();
						}
					});
					_modePools[sizeKey] = pool;
				}
			}

			OnMenuRequested?.Invoke();
		}

		public void StartRandomGame()
		{
			int rSize = UnityEngine.Random.Range(5, 9);
			QueensDifficulty[] diffs = { QueensDifficulty.Easy, QueensDifficulty.Medium, QueensDifficulty.Hard };
			QueensDifficulty rDiff = diffs[UnityEngine.Random.Range(0, diffs.Length)];
			StartGameWithDifficulty(rSize, rDiff, keepRandom: true);
		}

		public void StartGameWithDifficulty(int boardSize, QueensDifficulty difficulty, bool keepRandom = false)
		{
			_isRandomMode = keepRandom;
			LevelConfig cfg = null;
			if (modeSelections != null)
			{
				foreach (var sel in modeSelections)
				{
					if (sel.modeConfig != null && sel.modeConfig.boardSize == boardSize)
					{
						cfg = sel.modeConfig;
						break;
					}
				}
			}
			if (cfg == null)
			{
				cfg = ScriptableObject.CreateInstance<LevelConfig>();
				cfg.boardSize = Mathf.Clamp(boardSize, 5, 8);
				cfg.modeName = $"{cfg.boardSize}x{cfg.boardSize}";
				cfg.minShapesToInject = 0;
				cfg.maxShapesToInject = 0;
			}

			_currentDifficulty = difficulty;
			if (difficulty == QueensDifficulty.Medium)
			{
				StartGameMode(cfg);
				return;
			}

			_isDailyMode = false;
			_currentModeConfig = cfg;
			_isLoadingFromPool = false;
			_isGameWon = false;

			if (boardGridLayout != null)
			{
				boardGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				boardGridLayout.constraintCount = _currentModeConfig.boardSize;
			}

			LevelData lvl = LevelPoolManager.GenerateImmediate(_currentModeConfig, difficulty);
			if (lvl != null)
				LoadLevel(lvl);
			OnGameStarted?.Invoke();
		}

		private void StartGameMode(LevelConfig selectedConfig)
		{
			_isDailyMode = false;
			_currentModeConfig = selectedConfig;

			if (boardGridLayout != null)
			{
				boardGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				boardGridLayout.constraintCount = _currentModeConfig.boardSize;
			}

			OnGameStarted?.Invoke();

			ActiveQueensSession saved = SessionSaveService.GetQueensSession(_currentModeConfig.boardSize);
			if (saved.hasActiveGame && saved.regionGrid != null && saved.regionGrid.Length == _currentModeConfig.boardSize * _currentModeConfig.boardSize)
			{
				LevelData restored = ScriptableObject.CreateInstance<LevelData>();
				restored.gridSize = saved.boardSize;
				restored.regionGrid = (int[])saved.regionGrid.Clone();
				restored.solutionQueens = new List<Vector2Int>(saved.solutionQueens);
				_isLoadingFromPool = false;
				_isGameWon = false;
				LoadLevel(restored, saved.cellStates, saved.elapsedSeconds);
			}
			else
			{
				LoadLevelFromPool();
			}
		}

		public void StartDailyMode(int boardSize, string dateKey, int seed, QueensDifficulty difficulty = QueensDifficulty.Medium)
		{
			LevelConfig cfg = null;
			if (modeSelections != null)
			{
				foreach (var sel in modeSelections)
				{
					if (sel.modeConfig != null && sel.modeConfig.boardSize == boardSize)
					{
						cfg = sel.modeConfig;
						break;
					}
				}
			}
			if (cfg == null)
			{
				cfg = ScriptableObject.CreateInstance<LevelConfig>();
				cfg.boardSize = Mathf.Clamp(boardSize, 5, 8);
				cfg.modeName = $"{cfg.boardSize}x{cfg.boardSize}";
				cfg.minShapesToInject = 0;
				cfg.maxShapesToInject = 0;
			}

			_isDailyMode = true;
			_currentDifficulty = difficulty;
			_dailyDateKey = dateKey;
			_dailyModeKey = "queens_daily";
			_currentModeConfig = cfg;
			_isLoadingFromPool = false;
			_isGameWon = false;

			if (boardGridLayout != null)
			{
				boardGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				boardGridLayout.constraintCount = _currentModeConfig.boardSize;
			}

			ActiveQueensSession saved = SessionSaveService.GetQueensSession(boardSize, isDaily: true);
			if (saved.hasActiveGame && saved.dateKey == dateKey && saved.regionGrid != null && saved.regionGrid.Length == boardSize * boardSize)
			{
				LevelBlueprint bpCheck = new LevelBlueprint(saved.boardSize);
				System.Array.Copy(saved.regionGrid, bpCheck.RegionGrid, saved.regionGrid.Length);
				if (HumanLogicSolver.FindUpToTwoSolutions(bpCheck, out var verifiedSol, out _) == 1)
				{
					LevelData restored = ScriptableObject.CreateInstance<LevelData>();
					restored.gridSize = saved.boardSize;
					restored.regionGrid = (int[])saved.regionGrid.Clone();
					restored.solutionQueens = verifiedSol ?? new List<Vector2Int>(saved.solutionQueens);
					LoadLevel(restored, saved.cellStates, saved.elapsedSeconds);
					OnGameStarted?.Invoke();
					return;
				}
			}

			LevelData dailyLevel = LevelPoolManager.GenerateDeterministic(_currentModeConfig, seed, _currentDifficulty);
			LoadLevel(dailyLevel);
			OnGameStarted?.Invoke();
		}

		public bool OpenCompletedDailyQueens(DailyPuzzleResult res)
		{
			if (res == null || !res.completed || res.boardSize <= 0 || res.boardRegions == null || res.boardRegions.Length != res.boardSize * res.boardSize)
				return false;

			if (modeSelections != null)
			{
				foreach (var sel in modeSelections)
				{
					if (sel.modeConfig != null && sel.modeConfig.boardSize == res.boardSize)
					{
						_currentModeConfig = sel.modeConfig;
						break;
					}
				}
			}
			if (boardGridLayout != null)
			{
				boardGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				boardGridLayout.constraintCount = res.boardSize;
			}

			_isDailyMode = true;
			_dailyDateKey = res.dateKey;
			_dailyModeKey = res.modeKey;
			_isGameWon = false;

			LevelData completedLevel = ScriptableObject.CreateInstance<LevelData>();
			completedLevel.gridSize = res.boardSize;
			completedLevel.regionGrid = (int[])res.boardRegions.Clone();
			completedLevel.solutionQueens = new List<Vector2Int>();

			LoadLevel(completedLevel, res.boardStates, 0f);
			_isGameWon = true;
			OnGameStarted?.Invoke();
			if (!string.IsNullOrEmpty(res.scoreSummary))
			{
				string[] parts = res.scoreSummary.Split(':');
				if (parts.Length == 2 && int.TryParse(parts[0], out int mins) && int.TryParse(parts[1], out int secs))
					_finalElapsed = mins * 60 + secs;
			}
			_usedHintInCurrentLevel = res.usedHint;
			_usedCheckInCurrentLevel = res.usedCheck;

			string trInfo = $"Günlük tamamlandı! ({res.scoreSummary})" +
				(res.usedHint ? " · İpucu" : " · İpucusuz") +
				(res.usedCheck ? " · Kontrol kullanıldı" : string.Empty);
			string enInfo = $"Daily completed! ({res.scoreSummary})" +
				(res.usedHint ? " · Hint used" : " · No hints") +
				(res.usedCheck ? " · Check used" : string.Empty);
			OnHintExplained?.Invoke(trInfo, enInfo);
			return true;
		}

		public void LoadNextLevel()
		{
			SoundManager.PlayNewPuzzle();
			if (_isRandomMode)
			{
				StartRandomGame();
				return;
			}
			if (_currentDifficulty != QueensDifficulty.Medium && _currentModeConfig != null)
			{
				_isGameWon = false;
				LevelData lvl = LevelPoolManager.GenerateImmediate(_currentModeConfig, _currentDifficulty);
				if (lvl != null) LoadLevel(lvl);
				OnGameStarted?.Invoke();
				return;
			}
			OnGameStarted?.Invoke();
			LoadLevelFromPool();
		}

		private void LoadLevelFromPool()
		{
			_isLoadingFromPool = true;
			_isGameWon = false;

			var pool = ActivePool;
			if (pool != null && pool.TryDequeue(out LevelData readyLevel))
			{
				LoadLevel(readyLevel);
				_isLoadingFromPool = false;
			}
			else if (_currentModeConfig != null)
			{
				// Havuz henüz hazır değilse (veya mobilde arka plan thread'i geciktiyse) anında üret
				LevelData immediate = LevelPoolManager.GenerateImmediate(_currentModeConfig);
				if (immediate != null)
				{
					LoadLevel(immediate);
					_isLoadingFromPool = false;
				}
			}
		}

		private void LoadLevel(LevelData levelData, int[] savedCellStates = null, float previousElapsed = 0f)
		{
			if (_board != null)
			{
				_board.OnCellStateChanged -= HandleBoardCellStateChanged;
			}

			if (_currentLevelData != null)
			{
				Destroy(_currentLevelData);
			}
			_currentLevelData = levelData;

			_undoStack.Clear();
			_redoStack.Clear();
			_activeDragCommand = null;

			_board = new GameBoard(levelData);
			if (savedCellStates != null && savedCellStates.Length == _board.Size * _board.Size)
			{
				for (int y = 0; y < _board.Size; y++)
				{
					for (int x = 0; x < _board.Size; x++)
					{
						int st = savedCellStates[y * _board.Size + x];
						if (st >= 0 && st <= 2)
							_board.GetCell(x, y).ChangeState((CellState)st);
					}
				}
			}

			_board.OnCellStateChanged += HandleBoardCellStateChanged;
			_accumulatedElapsed = previousElapsed;
			_levelStartTime = Time.realtimeSinceStartup;
			_isTimerPaused = false;
			_usedHintInCurrentLevel = false;
			_usedCheckInCurrentLevel = false;
			_finalElapsed = 0f;

			Color[] activeColors = Queens.UI.ThemeManager.CurrentQueensPalette.Colors;
			if (activeColors == null || activeColors.Length == 0) activeColors = regionColors;
			_boardView.BuildBoard(_board, activeColors, OnCellPointerDown, OnCellPointerEnter, OnCellPointerUp);

			// Kaydedilmiş hücre ikonlarını ekrana bas
			if (savedCellStates != null)
			{
				for (int y = 0; y < _board.Size; y++)
				{
					for (int x = 0; x < _board.Size; x++)
					{
						CellState st = _board.GetCell(x, y).State;
						if (st != CellState.Empty)
							_boardView.UpdateCell(x, y, st);
					}
				}
			}

			SaveActiveQueensSession();
		}

		private void HandleBoardCellStateChanged(int x, int y, CellState newState)
		{
			_boardView.UpdateCell(x, y, newState);
			if (!_isGameWon)
				EvaluateQueenConflicts();
		}

		private void EvaluateQueenConflicts()
		{
			if (_board == null || _boardView == null) return;

			List<Vector2Int> queens = new List<Vector2Int>();
			for (int y = 0; y < _board.Size; y++)
				for (int x = 0; x < _board.Size; x++)
					if (_board.GetCell(x, y).State == CellState.Queen)
						queens.Add(new Vector2Int(x, y));

			HashSet<Vector2Int> conflictSet = new HashSet<Vector2Int>();
			bool sameRow = false, sameCol = false, sameReg = false, touching = false;

			for (int i = 0; i < queens.Count; i++)
			{
				for (int j = i + 1; j < queens.Count; j++)
				{
					Vector2Int a = queens[i];
					Vector2Int b = queens[j];
					bool r = a.y == b.y;
					bool c = a.x == b.x;
					bool g = _board.GetCell(a.x, a.y).RegionId == _board.GetCell(b.x, b.y).RegionId;
					bool t = Mathf.Abs(a.x - b.x) <= 1 && Mathf.Abs(a.y - b.y) <= 1;

					if (r || c || g || t)
					{
						conflictSet.Add(a);
						conflictSet.Add(b);
						if (r) sameRow = true;
						if (c) sameCol = true;
						if (g) sameReg = true;
						if (t) touching = true;
					}
				}
			}

			if (conflictSet.Count > 0)
			{
				_boardView.SetConflictCells(new List<Vector2Int>(conflictSet));
				List<string> trParts = new List<string>();
				List<string> enParts = new List<string>();
				if (sameRow) { trParts.Add("aynı satırda"); enParts.Add("in the same row"); }
				if (sameCol) { trParts.Add("aynı sütunda"); enParts.Add("in the same column"); }
				if (sameReg) { trParts.Add("aynı renkli bölgede"); enParts.Add("in the same region"); }
				if (touching) { trParts.Add("yan yana/çapraz komşu"); enParts.Add("touching/diagonal"); }

				string trMsg = $"Uyarı: Kırmızı vezirler {string.Join(", ", trParts)} olamaz!";
				string enMsg = $"Warning: Red Queens cannot be {string.Join(", ", enParts)}!";
				_showingConflictWarning = true;
				OnHintExplained?.Invoke(trMsg, enMsg);
			}
			else
			{
				_boardView.ClearConflictCells();
				if (_showingConflictWarning)
				{
					_showingConflictWarning = false;
					OnHintCleared?.Invoke();
				}
			}
		}

		private void OnCellPointerDown(int x, int y)
		{
			if (_isGameWon) return;
			if (_isTimerPaused)
			{
				_isTimerPaused = false;
				_levelStartTime = Time.realtimeSinceStartup;
			}
			ClearHintFeedback();

			_isDragging = true;
			CellState currentState = _board.GetCell(x, y).State;
			_isPaintingCross = (currentState == CellState.Empty);

			if (_isPaintingCross)
			{
				_activeDragCommand = new CompositeCommand();
				_activeDragCommand.AddAndExecute(new ChangeCellStateCommand(_board, x, y, CellState.Empty, CellState.Cross));
				Queens.Managers.SoundManager.PlayTap();
			}
			else
			{
				CellState nextState = GameBoard.GetNextToggleState(currentState);
				if (nextState == CellState.Queen) Queens.Managers.SoundManager.PlayPlace();
				else Queens.Managers.SoundManager.PlayErase();
				if (nextState == CellState.Queen && StatsSaveService.Data.autoCrossEnabled)
				{
					ExecuteQueenWithAutoCross(x, y, currentState);
				}
				else
				{
					ExecuteCommand(new ChangeCellStateCommand(_board, x, y, currentState, nextState));
				}
			}

			CheckWinCondition();
		}

		private void OnCellPointerEnter(int x, int y)
		{
			if (_isGameWon || !_isDragging || !_isPaintingCross || _activeDragCommand == null) return;

			Cell currentCell = _board.GetCell(x, y);
			if (currentCell.State == CellState.Empty)
			{
				_activeDragCommand.AddAndExecute(new ChangeCellStateCommand(_board, x, y, CellState.Empty, CellState.Cross));
				CheckWinCondition();
			}
		}

		private void OnCellPointerUp()
		{
			if (_activeDragCommand != null && _activeDragCommand.Count > 0)
			{
				_undoStack.Push(_activeDragCommand);
				_redoStack.Clear();
			}
			_activeDragCommand = null;
			_isDragging = false;
			_isPaintingCross = false;

			if (!_isGameWon)
				SaveActiveQueensSession();
		}

		private void ExecuteQueenWithAutoCross(int qx, int qy, CellState previousState)
		{
			var batch = new CompositeCommand();
			batch.AddAndExecute(new ChangeCellStateCommand(_board, qx, qy, previousState, CellState.Queen));

			int qRegion = _board.GetCell(qx, qy).RegionId;
			for (int y = 0; y < _board.Size; y++)
			{
				for (int x = 0; x < _board.Size; x++)
				{
					if (x == qx && y == qy) continue;
					Cell target = _board.GetCell(x, y);
					if (target.State != CellState.Empty) continue;

					bool sameRowOrCol = (x == qx || y == qy);
					bool sameRegion = target.RegionId == qRegion;
					bool diagonal = Mathf.Abs(x - qx) <= 1 && Mathf.Abs(y - qy) <= 1;

					if (sameRowOrCol || sameRegion || diagonal)
					{
						batch.AddAndExecute(new ChangeCellStateCommand(_board, x, y, CellState.Empty, CellState.Cross));
					}
				}
			}

			ExecuteCommand(batch);
		}

		private void ExecuteCommand(ICommand command)
		{
			command.Execute();
			_undoStack.Push(command);
			_redoStack.Clear();
		}

		public void UndoLastMove()
		{
			if (_isGameWon || _board == null || _undoStack.Count == 0) return;

			ICommand lastCommand = _undoStack.Pop();
			lastCommand.Undo();
			_redoStack.Push(lastCommand);
			SaveActiveQueensSession();
		}

		public void RedoLastMove()
		{
			if (_isGameWon || _board == null || _redoStack.Count == 0) return;

			ICommand command = _redoStack.Pop();
			command.Execute();
			_undoStack.Push(command);
			CheckWinCondition();
			if (!_isGameWon) SaveActiveQueensSession();
		}

		private void CheckWinCondition()
		{
			if (_isGameWon) return;

			if (RuleValidator.IsGameWon(_board))
			{
				_isGameWon = true;
				float delta = (!_isTimerPaused && _levelStartTime > 0f) ? Mathf.Max(0f, Time.realtimeSinceStartup - _levelStartTime) : 0f;
				float elapsed = _accumulatedElapsed + delta;
				_finalElapsed = elapsed;
				_isTimerPaused = true;
				_levelStartTime = 0f;
				if (delta > 0f) StatsSaveService.AddPlayTime(delta);
				StatsSaveService.RecordQueensWin(_board.Size, elapsed);
				if (_isDailyMode)
				{
					int[] finalStates = new int[_board.Size * _board.Size];
					for (int y = 0; y < _board.Size; y++)
						for (int x = 0; x < _board.Size; x++)
							finalStates[y * _board.Size + x] = (int)_board.GetCell(x, y).State;

					DailySaveService.SaveResult(
						_dailyDateKey,
						_dailyModeKey,
						true,
						string.Empty,
						StatsSaveService.FormatDuration(elapsed),
						null,
						_usedHintInCurrentLevel,
						_usedCheckInCurrentLevel,
						_board.Size,
						_currentLevelData != null ? _currentLevelData.regionGrid : null,
						finalStates);
					SessionSaveService.ClearQueensSession(_board.Size, isDaily: true);
				}
				else
				{
					SessionSaveService.ClearQueensSession(_board.Size, isDaily: false);
				}
#if UNITY_EDITOR
				Debug.Log($"<color=green>TEBRİKLER! BÖLÜM TAMAMLANDI. Süre: {elapsed:F1}s</color>");
#endif
				ClearHintFeedback();
				_boardView.ClearConflictCells();
				List<Vector2Int> wonQueens = new List<Vector2Int>();
				for (int y = 0; y < _board.Size; y++)
					for (int x = 0; x < _board.Size; x++)
						if (_board.GetCell(x, y).State == CellState.Queen)
							wonQueens.Add(new Vector2Int(x, y));
				_boardView.PlayVictoryAnimation(wonQueens);
				Queens.Managers.SoundManager.PlayWin();
				StartCoroutine(InvokeVictoryAfterDelay(0.75f));
			}
		}

		private IEnumerator InvokeVictoryAfterDelay(float delay)
		{
			yield return new WaitForSeconds(delay);
			OnLevelWon?.Invoke();
		}

		private void SaveActiveQueensSession()
		{
			if (_board == null || _currentLevelData == null || _isGameWon) return;

			if (!_isTimerPaused && _levelStartTime > 0f)
			{
				float delta = Mathf.Max(0f, Time.realtimeSinceStartup - _levelStartTime);
				_accumulatedElapsed += delta;
				_levelStartTime = Time.realtimeSinceStartup;
				StatsSaveService.AddPlayTime(delta);
				StatsSaveService.Save();
			}

			var session = SessionSaveService.GetQueensSession(_board.Size, _isDailyMode);
			session.hasActiveGame = true;
			session.dateKey = _isDailyMode ? _dailyDateKey : string.Empty;
			session.boardSize = _board.Size;
			session.regionGrid = (int[])_currentLevelData.regionGrid.Clone();
			session.solutionQueens = new List<Vector2Int>(_currentLevelData.solutionQueens);
			session.elapsedSeconds = _accumulatedElapsed;

			int total = _board.Size * _board.Size;
			if (session.cellStates == null || session.cellStates.Length != total)
				session.cellStates = new int[total];

			for (int y = 0; y < _board.Size; y++)
			{
				for (int x = 0; x < _board.Size; x++)
				{
					session.cellStates[y * _board.Size + x] = (int)_board.GetCell(x, y).State;
				}
			}

			SessionSaveService.Save();
		}

		private void ReturnToMainMenu()
		{
			SoundManager.PlayTap();
			StopAllCoroutines();
			SaveActiveQueensSession();
			_isTimerPaused = true;
			_levelStartTime = 0f;

			if (_currentLevelData != null)
			{
				Destroy(_currentLevelData);
				_currentLevelData = null;
			}

			if (_board != null)
			{
				_board.OnCellStateChanged -= HandleBoardCellStateChanged;
			}

			_boardView.ClearBoard();
			_undoStack.Clear();
			_redoStack.Clear();
			_activeDragCommand = null;
			_board = null;
			_isGameWon = false;

			if (_isDailyMode)
			{
				_isDailyMode = false;
				OnBackToDailyMenuRequested?.Invoke();
			}
			else
			{
				OnBackToGameSelectRequested?.Invoke();
			}
		}

		private void OnApplicationPause(bool pauseStatus) => HandleQueensBackgroundState(pauseStatus, saveSession: pauseStatus);
		private void OnApplicationFocus(bool hasFocus) => HandleQueensBackgroundState(!hasFocus, saveSession: false);

		private void HandleQueensBackgroundState(bool paused, bool saveSession)
		{
			if (paused)
			{
				if (!_isTimerPaused && _board != null && !_isGameWon && _levelStartTime > 0f)
				{
					float delta = Mathf.Max(0f, Time.realtimeSinceStartup - _levelStartTime);
					_accumulatedElapsed += delta;
					StatsSaveService.AddPlayTime(delta);
					StatsSaveService.Save();
				}
				_isTimerPaused = true;
				_levelStartTime = 0f;
				if (saveSession) SaveActiveQueensSession();
			}
			else
			{
				if (_isTimerPaused && _board != null && !_isGameWon)
				{
					_isTimerPaused = false;
					_levelStartTime = Time.realtimeSinceStartup;
				}
			}
		}

		private void OnApplicationQuit()
		{
			SaveActiveQueensSession();
		}

		private void OnDestroy()
		{
			SaveActiveQueensSession();
			foreach (var pool in _modePools.Values)
				pool?.Clear();
			_modePools.Clear();
		}

		private void UseHint()
		{
			if (_isGameWon || _currentLevelData == null) return;
			ClearHintFeedback();

			bool hasError = false;

			for (int y = 0; y < _board.Size; y++)
			{
				for (int x = 0; x < _board.Size; x++)
				{
					Vector2Int pos = new Vector2Int(x, y);
					CellState st = _board.GetCell(x, y).State;
					bool inSol = _currentLevelData.solutionQueens.Contains(pos);

					if ((st == CellState.Queen && !inSol) || (st == CellState.Cross && inSol))
					{
						_boardView.HighlightError(x, y);
						hasError = true;
					}
				}
			}

			if (hasError)
			{
				Queens.Managers.SoundManager.PlayError();
				_usedHintInCurrentLevel = true;
				OnHintExplained?.Invoke(
					"Önce tahtadaki hatalı vezir veya çarpıları düzeltmelisin (kırmızıyla işaretlendi).",
					"Fix the wrong Queens or Xs highlighted in red first.");
				return;
			}

			_usedHintInCurrentLevel = true;
			Queens.Managers.SoundManager.PlayHint();
			LogicalHint nextMove = HumanLogicSolver.GetNextLogicalHint(_board);

			if (nextMove.Found && !(nextMove.SuggestedState == CellState.Queen && !_currentLevelData.solutionQueens.Contains(nextMove.Position)))
			{
				if (nextMove.HighlightCells != null && nextMove.HighlightCells.Count > 0)
					_boardView.SetScopeHighlight(nextMove.HighlightCells);

				OnHintExplained?.Invoke(nextMove.ReasonTR, nextMove.ReasonEN);
				ApplyHintAndHighlight(nextMove.Position.x, nextMove.Position.y, nextMove.SuggestedState);
			}
			else
			{
				foreach (Vector2Int correctPos in _currentLevelData.solutionQueens)
				{
					if (_board.GetCell(correctPos.x, correctPos.y).State != CellState.Queen)
					{
						OnHintExplained?.Invoke(
							"Kalan boş kareler yalnızca tek bir geçerli dizilime izin veriyor; bu kareye vezir kondu.",
							"Only one valid arrangement remains on the board; a Queen belongs on this square.");
						ApplyHintAndHighlight(correctPos.x, correctPos.y, CellState.Queen);
						break;
					}
				}
			}
		}

		public void ClearHintFeedback()
		{
			_boardView?.ClearScopeHighlight();
			OnHintCleared?.Invoke();
		}

		public void ClearBoardMoves()
		{
			if (_isGameWon || _board == null) return;
			ClearHintFeedback();

			var batch = new CompositeCommand();
			for (int y = 0; y < _board.Size; y++)
			{
				for (int x = 0; x < _board.Size; x++)
				{
					CellState cur = _board.GetCell(x, y).State;
					if (cur != CellState.Empty)
						batch.AddAndExecute(new ChangeCellStateCommand(_board, x, y, cur, CellState.Empty));
				}
			}

			if (batch.Count > 0)
			{
				_undoStack.Push(batch);
				_redoStack.Clear();
				SaveActiveQueensSession();
			}
		}

		private void ApplyHintAndHighlight(int x, int y, CellState targetState)
		{
			CellState currentState = _board.GetCell(x, y).State;
			ExecuteCommand(new ChangeCellStateCommand(_board, x, y, currentState, targetState));
			_boardView.HighlightHint(x, y, targetState);
			CheckWinCondition();
			if (!_isGameWon) SaveActiveQueensSession();
		}

		private void CheckErrorsOnly()
		{
			if (_isGameWon || _currentLevelData == null) return;
			_usedCheckInCurrentLevel = true;

			bool foundError = false;

			for (int y = 0; y < _board.Size; y++)
			{
				for (int x = 0; x < _board.Size; x++)
				{
					Vector2Int pos = new Vector2Int(x, y);
					CellState currentState = _board.GetCell(x, y).State;
					bool isQueenInSolution = _currentLevelData.solutionQueens.Contains(pos);

					bool isWrongQueen = (currentState == CellState.Queen && !isQueenInSolution);
					bool isWrongCross = (currentState == CellState.Cross && isQueenInSolution);

					if (isWrongQueen || isWrongCross)
					{
						_boardView.HighlightError(x, y);
						foundError = true;
					}
				}
			}

			if (!foundError)
			{
#if UNITY_EDITOR
				Debug.Log("<color=cyan>Tahtada şu an hiçbir hata yok, harika gidiyorsun!</color>");
#endif
				OnNoErrorsFound?.Invoke();
			}
		}

		public void GiveUpLevel()
		{
			if (_isGameWon || _board == null || _currentLevelData == null) return;

			_isGameWon = true;
			float delta = (!_isTimerPaused && _levelStartTime > 0f) ? Mathf.Max(0f, Time.realtimeSinceStartup - _levelStartTime) : 0f;
			_finalElapsed = _accumulatedElapsed + delta;
			_isTimerPaused = true;
			_levelStartTime = 0f;
			StatsSaveService.AddPlayTime(delta);
			StatsSaveService.Save();
			if (_isDailyMode)
			{
				DailySaveService.SaveResult(_dailyDateKey, _dailyModeKey, false, string.Empty,
					Queens.UI.ThemeManager.IsTurkish ? "Pes Edildi" : "Gave Up", null, _usedHintInCurrentLevel);
				SessionSaveService.ClearQueensSession(_board.Size, isDaily: true);
			}
			else
			{
				SessionSaveService.ClearQueensSession(_board.Size, isDaily: false);
			}

			for (int y = 0; y < _board.Size; y++)
			{
				for (int x = 0; x < _board.Size; x++)
				{
					bool isSol = _currentLevelData.solutionQueens.Contains(new Vector2Int(x, y));
					CellState target = isSol ? CellState.Queen : CellState.Empty;
					_board.SetCellState(x, y, target);
					_boardView.UpdateCell(x, y, target);
				}
			}
		}

		public void RefreshRegionColors()
		{
			if (_board == null) return;
			Color[] activeColors = Queens.UI.ThemeManager.CurrentQueensPalette.Colors;
			if (activeColors == null || activeColors.Length == 0) activeColors = regionColors;

			foreach (var cv in FindObjectsByType<Queens.View.CellView>(FindObjectsInactive.Exclude))
			{
				int rid = _board.GetCell(cv.X, cv.Y).RegionId;
				if (rid >= 0 && rid < activeColors.Length)
					cv.SetRegionColor(activeColors[rid]);
			}
		}
	}
}
