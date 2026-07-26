using Queens.Data;

namespace Queens.Model
{
	public class GameBoard
	{
		public int Size { get; private set; }
		private Cell[,] _grid;

		public GameBoard(LevelData levelData)
		{
			Size = levelData.gridSize;
			_grid = new Cell[Size, Size];

			// Veriden okuyup mantýksal hücreleri oluþturuyoruz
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

		// Oyuncunun hamlesini iþleyen metod
		public void ToggleCellState(int x, int y)
		{
			Cell cell = GetCell(x, y);
			if (cell == null) return;

			// State Machine: Boþ -> Çarpý -> Kraliçe ->  Boþ
			switch (cell.State)
			{
				case CellState.Empty:
					cell.ChangeState(CellState.Cross);
					break;
				case CellState.Cross:
					cell.ChangeState(CellState.Queen);
					break;
				case CellState.Queen:
					cell.ChangeState(CellState.Empty);
					break;

			}
		}
	}
}