using System.Collections.Generic;
using UnityEngine;

namespace Queens.Model
{
	public static class RuleValidator
	{
		public static bool IsBoardValid(GameBoard board)
		{
			int[] rowQueens = new int[board.Size];
			int[] colQueens = new int[board.Size];
			Dictionary<int, int> regionQueens = new Dictionary<int, int>();

			for (int x = 0; x < board.Size; x++)
			{
				for (int y = 0; y < board.Size; y++)
				{
					Cell cell = board.GetCell(x, y);
					if (cell.State != CellState.Queen) continue;

					// 1. Satýr / Sütun Kontrolü
					if (++rowQueens[y] > 1)
					{
						Debug.LogWarning($"HATA: {y}. Satýrda birden fazla kraliçe var!");
						return false;
					}
					if (++colQueens[x] > 1)
					{
						Debug.LogWarning($"HATA: {x}. Sütunda birden fazla kraliçe var!");
						return false;
					}

					// 2. Bölge Kontrolü
					if (!regionQueens.ContainsKey(cell.RegionId))
						regionQueens[cell.RegionId] = 0;

					if (++regionQueens[cell.RegionId] > 1)
					{
						Debug.LogWarning($"HATA: {cell.RegionId} numaralý bölgede birden fazla kraliçe var!");
						return false;
					}

					// 3. Çapraz Temas Kontrolü
					if (HasDiagonalContact(board, x, y))
					{
						Debug.LogWarning($"HATA: ({x}, {y}) konumundaki kraliçenin çaprazýnda baþka kraliçe var!");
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
			int[] dx = { -1, 1, -1, 1 };
			int[] dy = { -1, -1, 1, 1 };

			for (int i = 0; i < 4; i++)
			{
				Cell neighbor = board.GetCell(x + dx[i], y + dy[i]);
				if (neighbor != null && neighbor.State == CellState.Queen)
				{
					return true;
				}
			}
			return false;
		}
	}
}