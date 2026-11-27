using UnityEngine;

namespace Queens.Model
{
	public static class RuleValidator
	{
		// Her hamlede Heap Allocation (0 byte GC) yapmamak için önceden ayrılmış tampon diziler
		private static int[] _rowQueens = new int[16];
		private static int[] _colQueens = new int[16];
		private static int[] _regionQueens = new int[16];

		private static readonly int[] _diagDx = { -1, 1, -1, 1 };
		private static readonly int[] _diagDy = { -1, -1, 1, 1 };

		private static void PrepareBuffers(int size)
		{
			if (_rowQueens.Length < size)
			{
				_rowQueens = new int[size];
				_colQueens = new int[size];
				_regionQueens = new int[size];
			}
			else
			{
				System.Array.Clear(_rowQueens, 0, size);
				System.Array.Clear(_colQueens, 0, size);
				System.Array.Clear(_regionQueens, 0, size);
			}
		}

		public static bool IsBoardValid(GameBoard board)
		{
			PrepareBuffers(board.Size);

			for (int x = 0; x < board.Size; x++)
			{
				for (int y = 0; y < board.Size; y++)
				{
					Cell cell = board.GetCell(x, y);
					if (cell.State != CellState.Queen) continue;

					// 1. Satır / Sütun Kontrolü
					if (++_rowQueens[y] > 1)
					{
#if UNITY_EDITOR
						Debug.LogWarning($"HATA: {y}. Satırda birden fazla kraliçe var!");
#endif
						return false;
					}
					if (++_colQueens[x] > 1)
					{
#if UNITY_EDITOR
						Debug.LogWarning($"HATA: {x}. Sütunda birden fazla kraliçe var!");
#endif
						return false;
					}

					// 2. Bölge Kontrolü
					if (cell.RegionId < 0 || cell.RegionId >= board.Size)
						return false;

					if (++_regionQueens[cell.RegionId] > 1)
					{
#if UNITY_EDITOR
						Debug.LogWarning($"HATA: {cell.RegionId} numaralı bölgede birden fazla kraliçe var!");
#endif
						return false;
					}

					// 3. Çapraz Temas Kontrolü
					if (HasDiagonalContact(board, x, y))
					{
#if UNITY_EDITOR
						Debug.LogWarning($"HATA: ({x}, {y}) konumundaki kraliçenin çaprazında başka kraliçe var!");
#endif
						return false;
					}
				}
			}
			return true;
		}

		public static bool IsGameWon(GameBoard board)
		{
			if (!IsBoardValid(board)) return false;

			int totalQueens = 0;
			for (int x = 0; x < board.Size; x++)
			{
				for (int y = 0; y < board.Size; y++)
				{
					if (board.GetCell(x, y).State == CellState.Queen)
						totalQueens++;
				}
			}

			if (totalQueens != board.Size)
			{
				return false;
			}

			return true;
		}

		private static bool HasDiagonalContact(GameBoard board, int x, int y)
		{
			for (int i = 0; i < 4; i++)
			{
				Cell neighbor = board.GetCell(x + _diagDx[i], y + _diagDy[i]);
				if (neighbor != null && neighbor.State == CellState.Queen)
				{
					return true;
				}
			}
			return false;
		}
	}
}