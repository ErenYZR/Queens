using Queens.Data;
using Queens.Generation;
using Queens.Model;
using Queens.UI;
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
		[Header("Menu & UI")]
		[SerializeField] private ModeSelection[] modeSelections;
		[SerializeField] private GridLayoutGroup boardGridLayout;

		[Header("References")]
		[SerializeField] private CellView cellPrefab;
		[SerializeField] private Transform gridParent;

		[Header("In-Game Buttons")]
		[SerializeField] private Button backToMenuButton;

		[Header("Victory Buttons")]
		[SerializeField] private Button victoryNextButton; // YENÝ: Zafer ekranýndaki Yeni Bölüm butonu
		[SerializeField] private Button victoryMenuButton; // YENÝ: Zafer ekranýndaki Ana Menü butonu

		[Header("Settings")]
		[SerializeField] private Color[] regionColors;

		private LevelConfig currentModeConfig;

		private Queue<LevelData> _levelPool = new Queue<LevelData>();
		private int _targetPoolSize = 3;
		private bool _isLoadingFromPool = false;
		private bool _isGameWon = false; // YENÝ: Oyun bittiyse týklamalarý engellemek için

		private GameBoard _board;
		private CellView[,] _cellViews;
		private bool _isDragging = false;
		private bool _isPaintingCross = false;

		private void Start()
		{
			if (backToMenuButton != null)
				backToMenuButton.onClick.AddListener(ReturnToMainMenu);

			// Zafer ekraný buton atamalarý
			if (victoryNextButton != null)
				victoryNextButton.onClick.AddListener(LoadNextLevel);
			if (victoryMenuButton != null)
				victoryMenuButton.onClick.AddListener(ReturnToMainMenu);

			foreach (var selection in modeSelections)
			{
				LevelConfig configToLoad = selection.modeConfig;
				selection.modeButton.onClick.AddListener(() => StartGameMode(configToLoad));
			}

			UIManager.instance.ShowMainMenu();
		}

		private void StartGameMode(LevelConfig selectedConfig)
		{
			currentModeConfig = selectedConfig;

			if (boardGridLayout != null)
			{
				boardGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				boardGridLayout.constraintCount = currentModeConfig.boardSize;
			}

			_levelPool.Clear();
			UIManager.instance.ShowInGameUI();

			StartCoroutine(PreGenerateLevelsRoutine());
			LoadLevelFromPool();
		}

		private IEnumerator PreGenerateLevelsRoutine()
		{
			while (true)
			{
				if (_levelPool.Count < _targetPoolSize)
				{
					LevelData tempLevel = LevelGenerator.GenerateLevelWithShapes(currentModeConfig);

					bool isSolvable = HumanLogicSolver.IsSolvableWithoutGuessing(tempLevel);
					bool isContiguous = LevelGenerator.AreRegionsContiguous(tempLevel);

					if (isSolvable && isContiguous)
					{
						_levelPool.Enqueue(tempLevel);

						if (_board == null && !_isLoadingFromPool)
						{
							LoadLevelFromPool();
						}
					}
					else
					{
						Destroy(tempLevel);
					}
				}
				yield return null;
			}
		}

		private void LoadNextLevel()
		{
			UIManager.instance.ShowInGameUI(); // Zafer panelini kapat, oyun içi UI'ý aç
			LoadLevelFromPool();      // Yeni bölümü çek
		}

		private void LoadLevelFromPool()
		{
			_isLoadingFromPool = true;
			_isGameWon = false; // Yeni bölüm baþladýðýnda kilidi aç

			if (_levelPool.Count > 0)
			{
				LevelData readyLevel = _levelPool.Dequeue();
				LoadLevel(readyLevel);
				_isLoadingFromPool = false;
			}
			else
			{
				Debug.LogWarning("Depoda hazýr harita kalmadý! Arka plan üretimi bekleniyor...");
				Invoke(nameof(LoadLevelFromPool), 0.5f);
			}
		}

		private void LoadLevel(LevelData levelData)
		{
			foreach (Transform child in gridParent)
			{
				Destroy(child.gameObject);
			}

			_board = new GameBoard(levelData);
			_cellViews = new CellView[_board.Size, _board.Size];

			for (int y = 0; y < _board.Size; y++)
			{
				for (int x = 0; x < _board.Size; x++)
				{
					CellView newCell = Instantiate(cellPrefab, gridParent);
					int regionId = _board.GetCell(x, y).RegionId;

					Color cellColor = (regionId >= 0 && regionId < regionColors.Length)
									  ? regionColors[regionId]
									  : Color.black;

					newCell.Initialize(x, y, cellColor, OnCellPointerDown, OnCellPointerEnter, OnCellPointerUp);
					_cellViews[x, y] = newCell;
				}
			}
		}

		private void OnCellPointerDown(int x, int y)
		{
			if (_isGameWon) return; // Oyun bittiyse týklamaya izin verme

			_isDragging = true;
			CellState currentState = _board.GetCell(x, y).State;
			_isPaintingCross = (currentState == CellState.Empty);
			_board.ToggleCellState(x, y);
			_cellViews[x, y].UpdateVisual(_board.GetCell(x, y).State);
			CheckWinCondition();
		}

		private void OnCellPointerEnter(int x, int y)
		{
			if (_isGameWon || !_isDragging || !_isPaintingCross) return; // Oyun bittiyse kaydýrmaya izin verme

			Cell currentCell = _board.GetCell(x, y);
			if (currentCell.State == CellState.Empty)
			{
				currentCell.ChangeState(CellState.Cross);
				_cellViews[x, y].UpdateVisual(CellState.Cross);
				CheckWinCondition();
			}
		}

		private void OnCellPointerUp()
		{
			_isDragging = false;
			_isPaintingCross = false;
		}

		private void CheckWinCondition()
		{
			if (_isGameWon) return;

			if (RuleValidator.IsGameWon(_board))
			{
				_isGameWon = true; // Tahtayý kilitle
				Debug.Log("<color=green>TEBRÝKLER! BÖLÜM TAMAMLANDI.</color>");
				UIManager.instance.ShowVictoryPanel();
			}
		}

		private void ReturnToMainMenu()
		{
			StopAllCoroutines();
			_levelPool.Clear();

			foreach (Transform child in gridParent)
			{
				Destroy(child.gameObject);
			}
			_board = null;
			_isGameWon = false;

			UIManager.instance.ShowMainMenu();
		}
	}
}