namespace Queens.Model
{
	public enum CellState
	{
		Empty,
		Queen,
		Cross
	}

	public class Cell
	{
		public int X { get; private set; }
		public int Y { get; private set; }
		public int RegionId { get; private set; }
		public CellState State { get; private set; }

		public Cell(int x, int y, int regionId)
		{
			X = x;
			Y = y;
			RegionId = regionId;
			State = CellState.Empty;
		}

		public void ChangeState(CellState newState)
		{
			State = newState;
		}
	}
}