using UnityEngine;
using UnityEngine.UI;
using Queens.Model;
using Queens.Data;
using Queens.View;
using Queens.Generation;
using System.Collections.Generic;

namespace Queens.Controller
{
	public class GameController : MonoBehaviour
	{
		[Header("References")]
		[SerializeField] private LevelData currentLevel;
		[SerializeField] private CellView cellPrefab;
		[SerializeField] private Transform gridParent;
		[SerializeField] private ShapePool shapePool;

		[SerializeField] private Button randomLevelButton; // Yeni Bölüm Üret Butonu
		[SerializeField] private Button nextStepButton;    // ÝLERÝ Butonu
		[SerializeField] private Button prevStepButton;    // GERÝ Butonu

		[Header("Settings")]
		[SerializeField] private Color[] regionColors;

		private GameBoard _board;
		private CellView[,] _cellViews;

		// Zaman Çizelgesi (Timeline) Deðiþkenleri
		private List<Vector3Int> _currentDebugSteps = new List<Vector3Int>();
		private int _currentStepIndex = -1;
		private bool _isCurrentLevelSolvable = false;

		private void Start()
		{
			if (randomLevelButton != null) randomLevelButton.onClick.AddListener(GenerateAndTestLevel);
			if (nextStepButton != null) nextStepButton.onClick.AddListener(OnNextStepClicked);
			if (prevStepButton != null) prevStepButton.onClick.AddListener(OnPrevStepClicked);

			UpdateButtonStates();
			GenerateAndTestLevel(); // Oyun açýlýnca otomatik üret
		}

		private void GenerateAndTestLevel()
		{
			// 1. Yeni harita üret
			LevelData newLevel = LevelGenerator.GenerateLevelWithShapes(6, shapePool);
			LoadLevel(newLevel);

			// 2. Botu çalýþtýrýp hamle dizisini al
			_isCurrentLevelSolvable = HumanLogicSolver.IsSolvableWithoutGuessing(newLevel);

			// Botun adýmlarýný hafýzaya (zaman çizelgesine) kopyala
			_currentDebugSteps = new List<Vector3Int>(HumanLogicSolver.debugSteps);
			_currentStepIndex = -1; // En baþa (hiçbir hamle yapýlmamýþ ana) sar

			if (_isCurrentLevelSolvable)
				Debug.Log("<color=green>BAÞARILI!</color> Harita tahmin edilmeden çözülebiliyor. (Adýmlarý incele)");
			else
				Debug.LogWarning("<color=red>BOT TIKANDI!</color> Ýleri sararak nerede takýldýðýný bul.");

			DrawBoardAtCurrentStep();
		}

		private void OnNextStepClicked()
		{
			if (_currentStepIndex < _currentDebugSteps.Count - 1)
			{
				_currentStepIndex++;
				DrawBoardAtCurrentStep();
			}
		}

		private void OnPrevStepClicked()
		{
			if (_currentStepIndex >= 0)
			{
				_currentStepIndex--;
				DrawBoardAtCurrentStep();
			}
		}

		private void DrawBoardAtCurrentStep()
		{
			// Önce tahtayý tamamen temizle (0. adýma dön)
			for (int x = 0; x < _board.Size; x++)
			{
				for (int y = 0; y < _board.Size; y++)
				{
					_board.GetCell(x, y).ChangeState(CellState.Empty);
					if (_cellViews != null && _cellViews[x, y] != null)
						_cellViews[x, y].UpdateVisual(CellState.Empty);
				}
			}

			// 0'dan _currentStepIndex'e kadar olan tüm adýmlarý hýzlýca uygula
			for (int i = 0; i <= _currentStepIndex; i++)
			{
				var step = _currentDebugSteps[i];
				CellState newState = step.z == 1 ? CellState.Queen : CellState.Cross;

				_board.GetCell(step.x, step.y).ChangeState(newState);
				_cellViews[step.x, step.y].UpdateVisual(newState);
			}

			UpdateButtonStates();
		}

		private void UpdateButtonStates()
		{
			// Eðer en baþtaysak geri butonunu kapat, en sondayak ileri butonunu kapat.
			if (prevStepButton != null) prevStepButton.interactable = (_currentStepIndex >= 0);
			if (nextStepButton != null) nextStepButton.interactable = (_currentStepIndex < _currentDebugSteps.Count - 1);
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

					Color cellColor = regionId < regionColors.Length ? regionColors[regionId] : Color.white;

					newCell.Initialize(x, y, cellColor, OnCellClicked);
					_cellViews[x, y] = newCell;
				}
			}
		}

		private void OnCellClicked(int x, int y)
		{
			// Debug esnasýnda týklamaya izin vermek kafa karýþtýrabilir ama istersen açýk kalsýn:
			_board.ToggleCellState(x, y);
			CellState newState = _board.GetCell(x, y).State;
			_cellViews[x, y].UpdateVisual(newState);

			if (RuleValidator.IsGameWon(_board))
			{
				Debug.Log("Bölüm Tamamlandý!");
			}
		}
	}
}