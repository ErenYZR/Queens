using Queens.Commands;
using Queens.Data;
using Queens.Generation;
using Queens.Model;
using Queens.View;
using System;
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
		public event Action OnGameStarted;
		public event Action OnLevelWon;
		public event Action OnNoErrorsFound;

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
		private LevelPoolManager _levelPoolManager;
		private BoardView _boardView;

		private bool _isLoadingFromPool = false;
		private bool _isGameWon = false;

		private GameBoard _board;
		private readonly Stack<ICommand> _undoStack = new Stack<ICommand>();
		private readonly Stack<ICommand> _redoStack = new Stack<ICommand>();
		private CompositeCommand _activeDragCommand;
		private bool _isDragging = false;
		private bool _isPaintingCross = false;
		private LevelData _currentLevelData;
		private float _levelStartTime;
		private float _accumulatedElapsed;

		private void Awake()
		{
			_levelPoolManager = new LevelPoolManager(targetPoolSize: 3);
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
			}

			OnMenuRequested?.Invoke();
		}

		private void StartGameMode(LevelConfig selectedConfig)
		{
			_currentModeConfig = selectedConfig;

			if (boardGridLayout != null)
			{
				boardGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				boardGridLayout.constraintCount = _currentModeConfig.boardSize;
			}

			_levelPoolManager.Clear();
			OnGameStarted?.Invoke();

			_levelPoolManager.StartPreGeneration(_currentModeConfig, () =>
			{
				if (_isLoadingFromPool)
				{
					LoadLevelFromPool();
				}
			});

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

		private void LoadNextLevel()
		{
			OnGameStarted?.Invoke();
			LoadLevelFromPool();
		}

		private void LoadLevelFromPool()
		{
			_isLoadingFromPool = true;
			_isGameWon = false;

			if (_levelPoolManager.TryDequeue(out LevelData readyLevel))
			{
				LoadLevel(readyLevel);
				_isLoadingFromPool = false;
			}
			else
			{
#if UNITY_EDITOR
				Debug.LogWarning("Depoda hazır harita kalmadı! Arka plan thread'i bekleniyor...");
#endif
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
		}

		private void HandleBoardCellStateChanged(int x, int y, CellState newState)
		{
			_boardView.UpdateCell(x, y, newState);
		}

		private void OnCellPointerDown(int x, int y)
		{
			if (_isGameWon) return;

			_isDragging = true;
			CellState currentState = _board.GetCell(x, y).State;
			_isPaintingCross = (currentState == CellState.Empty);

			if (_isPaintingCross)
			{
				_activeDragCommand = new CompositeCommand();
				_activeDragCommand.AddAndExecute(new ChangeCellStateCommand(_board, x, y, CellState.Empty, CellState.Cross));
			}
			else
			{
				CellState nextState = GameBoard.GetNextToggleState(currentState);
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
		}

		public void RedoLastMove()
		{
			if (_isGameWon || _board == null || _redoStack.Count == 0) return;

			ICommand command = _redoStack.Pop();
			command.Execute();
			_undoStack.Push(command);
			CheckWinCondition();
		}

		private void CheckWinCondition()
		{
			if (_isGameWon) return;

			if (RuleValidator.IsGameWon(_board))
			{
				_isGameWon = true;
				float elapsed = _accumulatedElapsed + Mathf.Max(0f, Time.realtimeSinceStartup - _levelStartTime);
				StatsSaveService.AddPlayTime(Mathf.Max(0f, Time.realtimeSinceStartup - _levelStartTime));
				StatsSaveService.RecordQueensWin(_board.Size, elapsed);
				SessionSaveService.ClearQueensSession(_board.Size);
#if UNITY_EDITOR
				Debug.Log($"<color=green>TEBRİKLER! BÖLÜM TAMAMLANDI. Süre: {elapsed:F1}s</color>");
#endif
				OnLevelWon?.Invoke();
			}
		}

		private void SaveActiveQueensSession()
		{
			if (_board == null || _currentLevelData == null || _isGameWon) return;

			float delta = Mathf.Max(0f, Time.realtimeSinceStartup - _levelStartTime);
			_accumulatedElapsed += delta;
			_levelStartTime = Time.realtimeSinceStartup;

			StatsSaveService.AddPlayTime(delta);
			StatsSaveService.Save();

			var session = SessionSaveService.GetQueensSession(_board.Size);
			session.hasActiveGame = true;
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
			SaveActiveQueensSession();

			_levelPoolManager.Clear();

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

			OnMenuRequested?.Invoke();
		}

		private void OnApplicationPause(bool pauseStatus)
		{
			if (pauseStatus) SaveActiveQueensSession();
		}

		private void OnApplicationQuit()
		{
			SaveActiveQueensSession();
		}

		private void OnDestroy()
		{
			SaveActiveQueensSession();
			_levelPoolManager?.Clear();
		}

		private void UseHint()
		{
			if (_isGameWon || _currentLevelData == null) return;

			bool hasError = false;

			for (int y = 0; y < _board.Size; y++)
			{
				for (int x = 0; x < _board.Size; x++)
				{
					Vector2Int pos = new Vector2Int(x, y);

					if (_board.GetCell(x, y).State == CellState.Queen &&
						!_currentLevelData.solutionQueens.Contains(pos))
					{
						_boardView.HighlightError(x, y);
						hasError = true;
					}
				}
			}

			if (hasError) return;

			LogicalHint nextMove = HumanLogicSolver.GetNextLogicalHint(_board);

			if (nextMove.Found)
			{
				ApplyHintAndHighlight(nextMove.Position.x, nextMove.Position.y, nextMove.SuggestedState);
			}
			else
			{
				foreach (Vector2Int correctPos in _currentLevelData.solutionQueens)
				{
					if (_board.GetCell(correctPos.x, correctPos.y).State != CellState.Queen)
					{
						ApplyHintAndHighlight(correctPos.x, correctPos.y, CellState.Queen);
						break;
					}
				}
			}
		}

		private void ApplyHintAndHighlight(int x, int y, CellState targetState)
		{
			CellState currentState = _board.GetCell(x, y).State;
			ExecuteCommand(new ChangeCellStateCommand(_board, x, y, currentState, targetState));
			_boardView.HighlightHint(x, y, targetState);
			CheckWinCondition();
		}

		private void CheckErrorsOnly()
		{
			if (_isGameWon || _currentLevelData == null) return;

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
	}
}
