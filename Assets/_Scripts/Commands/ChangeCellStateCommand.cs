using Queens.Model;

namespace Queens.Commands
{
	/// <summary>
	/// Tek bir hücrenin durumunu değiştiren ve geri alabilen komut.
	/// Sadece Model (GameBoard) ile konuşur; View'ı (CellView) bilmez.
	/// </summary>
	public class ChangeCellStateCommand : ICommand
	{
		private readonly GameBoard _board;
		private readonly int _x;
		private readonly int _y;
		private readonly CellState _previousState;
		private readonly CellState _newState;

		public ChangeCellStateCommand(GameBoard board, int x, int y, CellState previousState, CellState newState)
		{
			_board = board;
			_x = x;
			_y = y;
			_previousState = previousState;
			_newState = newState;
		}

		public void Execute()
		{
			_board.SetCellState(_x, _y, _newState);
		}

		public void Undo()
		{
			_board.SetCellState(_x, _y, _previousState);
		}
	}
}
