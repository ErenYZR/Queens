using UnityEngine;
using Queens.Model;
using Queens.Data;
using Queens.View;

namespace Queens.Controller
{
	public class GameController : MonoBehaviour
	{
		[Header("References")]
		[SerializeField] private LevelData currentLevel;
		[SerializeField] private CellView cellPrefab;
		[SerializeField] private Transform gridParent; // GridLayoutGroup içeren UI objesi

		[Header("Settings")]
		[SerializeField] private Color[] regionColors; // Bölge ID'lerine karþýlýk gelecek renkler

		private GameBoard _board;
		private CellView[,] _cellViews;

		private void Start()
		{
			InitializeGame();
		}

		private void InitializeGame()
		{
			_board = new GameBoard(currentLevel);
			_cellViews = new CellView[_board.Size, _board.Size];

			for (int x = 0; x < _board.Size; x++)
			{
				for (int y = 0; y < _board.Size; y++)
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
			// 1. Modeli güncelle (Senin belirlediðin Boþ -> Çarpý -> Kraliçe sýrasýyla)
			_board.ToggleCellState(x, y);

			// 2. Görseli güncelle
			CellState newState = _board.GetCell(x, y).State;
			_cellViews[x, y].UpdateVisual(newState);

			// 3. Kazanma durumunu kontrol et
			if (RuleValidator.IsGameWon(_board))
			{
				Debug.Log("Bölüm Tamamlandý!");
			}
			else if (!RuleValidator.IsBoardValid(_board))
			{
				Debug.Log("Uyarý: Hatalý Kraliçe yerleþimi!");
			}
		}
	}
}