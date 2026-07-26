using System.Collections.Generic;
using UnityEngine;

namespace Queens.Model
{
	public static class RuleValidator
	{
		// Tahtada hata (kural ihlali) olup olmadýðýný kontrol eder
		public static bool IsBoardValid(GameBoard board)
		{
			// Satýr, Sütun ve Bölge kraliçe sayýlarýný tutacak yapýlar
			int[] rowQueens = new int[board.Size];
			int[] colQueens = new int[board.Size];
			Dictionary<int, int> regionQueens = new Dictionary<int, int>();

			for (int x = 0; x < board.Size; x++)
			{
				for (int y = 0; y < board.Size; y++)
				{
					Cell cell = board.GetCell(x, y);
					if (cell.State != CellState.Queen) continue;

					// 1. Ayný satýrda veya sütunda birden fazla kraliçe olamaz
					if (++rowQueens[y] > 1) return false;
					if (++colQueens[x] > 1) return false;

					// 2. Ayný bölgede birden fazla kraliçe olamaz
					if (!regionQueens.ContainsKey(cell.RegionId))
						regionQueens[cell.RegionId] = 0;

					if (++regionQueens[cell.RegionId] > 1) return false;

					// 3. Çapraz temas kontrolü (Chebyshev mesafesi)
					if (HasDiagonalContact(board, x, y)) return false;
				}
			}

			return true; // Hiçbir kural ihlal edilmedi
		}

		// Oyunun kazanýlýp kazanýlmadýðýný kontrol eder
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

			// Kurallara uygun þekilde, tahta boyutu kadar kraliçe yerleþtirilmiþse oyun biter
			return totalQueens == board.Size;
		}

		// Verilen koordinattaki kraliçenin çaprazýnda baþka kraliçe var mý?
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