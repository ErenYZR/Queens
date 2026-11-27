using System;
using Queens.Data;

namespace Queens.Model
{
	public class GameBoard
	{
		public int Size { get; private set; }
		private Cell[,] _grid;

		// Observer Pattern: Model değiştiğinde View'ı haberdar eder (Model View'ı tanımaz!)
		public event Action<int, int, CellState> OnCellStateChanged;

		public GameBoard(LevelData levelData)
		{
			Size = levelData.gridSize;
			_grid = new Cell[Size, Size];

			// Veriden okuyup mantıksal hücreleri oluşturuyoruz
			for (int x = 0; x < Size; x++)
			{
				for (int y = 0; y < Size; y++)
				{
					int regionId = levelData.GetRegionId(x, y);
					_grid[x, y] = new Cell(x, y, regionId);
				}
			}
		}

		public Cell GetCell(int x, int y)
		{
			if (x < 0 || x >= Size || y < 0 || y >= Size) return null;
			return _grid[x, y];
		}

		public void SetCellState(int x, int y, CellState newState)
		{
			Cell cell = GetCell(x, y);
			if (cell == null || cell.State == newState) return;

			cell.ChangeState(newState);
			OnCellStateChanged?.Invoke(x, y, newState);
		}

		public static CellState GetNextToggleState(CellState current)
		{
			// State Machine: Boş -> Çarpı -> Kraliçe -> Boş
			switch (current)
			{
				case CellState.Empty: return CellState.Cross;
				case CellState.Cross: return CellState.Queen;
				case CellState.Queen: return CellState.Empty;
				default: return CellState.Empty;
			}
		}

		// Oyuncunun hamlesini işleyen metod
		public void ToggleCellState(int x, int y)
		{
			Cell cell = GetCell(x, y);
			if (cell == null) return;

			SetCellState(x, y, GetNextToggleState(cell.State));
		}
	}
}