using UnityEngine;
using Queens.Data;
using System.Collections.Generic;

namespace Queens.Generation
{
	public static class HumanLogicSolver
	{
		// KAYIT CÝHAZIMIZ: X, Y ve Durum (1: Kraliçe, 2: Çarpý)
		public static List<Vector3Int> debugSteps = new List<Vector3Int>();

		public static bool IsSolvableWithoutGuessing(LevelData level)
		{
			int size = level.gridSize;
			int[,] state = new int[size, size];
			int queensPlaced = 0;
			bool changed = true;

			debugSteps.Clear(); // Yeni teste baþlarken eski kaydý sil

			int maxIterations = size * size;
			int iterations = 0;

			while (changed && queensPlaced < size && iterations < maxIterations)
			{
				iterations++;
				changed = false;

				for (int region = 0; region < size; region++)
					if (TryPlaceQueen(state, level, size, GetCellsInRegion(level, region, size), ref queensPlaced)) changed = true;

				for (int y = 0; y < size; y++)
					if (TryPlaceQueen(state, level, size, GetCellsInLine(size, y, true), ref queensPlaced)) changed = true;

				for (int x = 0; x < size; x++)
					if (TryPlaceQueen(state, level, size, GetCellsInLine(size, x, false), ref queensPlaced)) changed = true;

				if (!changed) changed = ApplyAdvancedDeductions(state, level, size);
				if (!changed) changed = ApplySubsetDeductions(state, level, size);
				if (!changed) changed = ApplyLightweightLookahead(state, level, size);
			}

			return queensPlaced == size;
		}

		private static bool TryPlaceQueen(int[,] state, LevelData level, int size, List<Vector2Int> cells, ref int queensPlaced)
		{
			int emptyCount = 0;
			Vector2Int lastEmpty = Vector2Int.zero;
			bool hasQueen = false;

			foreach (var cell in cells)
			{
				if (state[cell.x, cell.y] == 1) hasQueen = true;
				else if (state[cell.x, cell.y] == 0) { emptyCount++; lastEmpty = cell; }
			}

			if (hasQueen || emptyCount != 1) return false;

			PlaceQueenAndCrossOut(state, level, lastEmpty.x, lastEmpty.y, size, true); // true = Gerçek hamle, kaydet
			queensPlaced++;
			return true;
		}

		// isRealMove parametresi ile simülasyonlarý kaydetmeyi engelliyoruz
		private static void PlaceQueenAndCrossOut(int[,] state, LevelData level, int x, int y, int size, bool isRealMove)
		{
			state[x, y] = 1;
			if (isRealMove) debugSteps.Add(new Vector3Int(x, y, 1));

			int regionId = level.GetRegionId(x, y);

			for (int i = 0; i < size; i++)
			{
				for (int j = 0; j < size; j++)
				{
					if (i == x && j == y) continue;

					bool isSameRowOrCol = (i == x || j == y);
					bool isSameRegion = level.GetRegionId(i, j) == regionId;
					bool isTouching = Mathf.Abs(i - x) <= 1 && Mathf.Abs(j - y) <= 1;

					if ((isSameRowOrCol || isTouching || isSameRegion) && state[i, j] == 0)
					{
						state[i, j] = 2;
						if (isRealMove) debugSteps.Add(new Vector3Int(i, j, 2));
					}
				}
			}
		}

		private static bool ApplyAdvancedDeductions(int[,] state, LevelData level, int size)
		{
			bool changed = false;
			for (int region = 0; region < size; region++)
			{
				var emptyCells = GetCellsInRegion(level, region, size).FindAll(c => state[c.x, c.y] == 0);
				if (emptyCells.Count > 1)
				{
					if (emptyCells.TrueForAll(c => c.y == emptyCells[0].y))
					{
						int rowY = emptyCells[0].y;
						for (int x = 0; x < size; x++)
							if (level.GetRegionId(x, rowY) != region && state[x, rowY] == 0)
							{ state[x, rowY] = 2; debugSteps.Add(new Vector3Int(x, rowY, 2)); changed = true; }
					}
					if (emptyCells.TrueForAll(c => c.x == emptyCells[0].x))
					{
						int colX = emptyCells[0].x;
						for (int y = 0; y < size; y++)
							if (level.GetRegionId(colX, y) != region && state[colX, y] == 0)
							{ state[colX, y] = 2; debugSteps.Add(new Vector3Int(colX, y, 2)); changed = true; }
					}
				}
			}

			for (int i = 0; i < size; i++)
			{
				var emptyInRow = GetCellsInLine(size, i, true).FindAll(c => state[c.x, c.y] == 0);
				if (emptyInRow.Count > 1 && emptyInRow.TrueForAll(c => level.GetRegionId(c.x, c.y) == level.GetRegionId(emptyInRow[0].x, emptyInRow[0].y)))
				{
					int reg = level.GetRegionId(emptyInRow[0].x, emptyInRow[0].y);
					for (int x = 0; x < size; x++)
						for (int y = 0; y < size; y++)
							if (level.GetRegionId(x, y) == reg && y != i && state[x, y] == 0)
							{ state[x, y] = 2; debugSteps.Add(new Vector3Int(x, y, 2)); changed = true; }
				}

				var emptyInCol = GetCellsInLine(size, i, false).FindAll(c => state[c.x, c.y] == 0);
				if (emptyInCol.Count > 1 && emptyInCol.TrueForAll(c => level.GetRegionId(c.x, c.y) == level.GetRegionId(emptyInCol[0].x, emptyInCol[0].y)))
				{
					int reg = level.GetRegionId(emptyInCol[0].x, emptyInCol[0].y);
					for (int x = 0; x < size; x++)
						for (int y = 0; y < size; y++)
							if (level.GetRegionId(x, y) == reg && x != i && state[x, y] == 0)
							{ state[x, y] = 2; debugSteps.Add(new Vector3Int(x, y, 2)); changed = true; }
				}
			}
			return changed;
		}

		private static bool ApplyLightweightLookahead(int[,] state, LevelData level, int size)
		{
			bool changed = false;
			for (int x = 0; x < size; x++)
			{
				for (int y = 0; y < size; y++)
				{
					if (state[x, y] == 0)
					{
						if (WouldPlacingQueenBreakGameLight(state, level, x, y, size))
						{
							state[x, y] = 2;
							debugSteps.Add(new Vector3Int(x, y, 2)); // Çýkarým gerçek bir hamledir, kaydet.
							changed = true;
						}
					}
				}
			}
			return changed;
		}

		private static bool WouldPlacingQueenBreakGameLight(int[,] state, LevelData level, int testX, int testY, int size)
		{
			int[,] tempState = (int[,])state.Clone();

			// Simülasyon yapýyoruz, O YÜZDEN isRealMove = false (kameraya yakalanmasýn)
			PlaceQueenAndCrossOut(tempState, level, testX, testY, size, false);

			for (int r = 0; r < size; r++) if (IsAreaDead(tempState, GetCellsInRegion(level, r, size))) return true;
			for (int y = 0; y < size; y++) if (IsAreaDead(tempState, GetCellsInLine(size, y, true))) return true;
			for (int x = 0; x < size; x++) if (IsAreaDead(tempState, GetCellsInLine(size, x, false))) return true;

			return false;
		}

		private static bool IsAreaDead(int[,] state, List<Vector2Int> cells)
		{
			int emptyCount = 0;
			int queenCount = 0;
			foreach (var c in cells)
			{
				if (state[c.x, c.y] == 1) queenCount++;
				else if (state[c.x, c.y] == 0) emptyCount++;
			}
			return queenCount == 0 && emptyCount == 0;
		}

		private static List<Vector2Int> GetCellsInRegion(LevelData level, int regionId, int size)
		{
			var cells = new List<Vector2Int>();
			for (int x = 0; x < size; x++)
				for (int y = 0; y < size; y++)
					if (level.GetRegionId(x, y) == regionId) cells.Add(new Vector2Int(x, y));
			return cells;
		}

		private static List<Vector2Int> GetCellsInLine(int size, int index, bool isRow)
		{
			var cells = new List<Vector2Int>();
			for (int i = 0; i < size; i++)
				cells.Add(isRow ? new Vector2Int(i, index) : new Vector2Int(index, i));
			return cells;
		}

		private static bool ApplySubsetDeductions(int[,] state, LevelData level, int size)
		{
			bool changed = false;
			int limit = 1 << size; // 2^size kadar kombinasyon var (Örn: 8 için 256)

			// Tüm ikili, üçlü, dörtlü... satýr/sütun/bölge kombinasyonlarýný tara
			for (int mask = 1; mask < limit; mask++)
			{
				int k = 0;
				for (int i = 0; i < size; i++) if ((mask & (1 << i)) != 0) k++;

				if (k < 2 || k >= size) continue; // 1'leri önceki aþama çözüyor, tamamýný aramaya da gerek yok.

				// 1. Satýrlara bak (K adet satýrda tam K adet renk mi var?)
				if (CheckLineSubset(state, level, size, mask, k, true)) changed = true;

				// 2. Sütunlara bak (K adet sütunda tam K adet renk mi var?)
				if (CheckLineSubset(state, level, size, mask, k, false)) changed = true;

				// 3. Bölgelere bak (K adet renk, tam K adet satýra veya sütuna mý sýkýþmýþ?)
				if (CheckRegionSubset(state, level, size, mask, k)) changed = true;
			}

			return changed;
		}

		private static bool CheckLineSubset(int[,] state, LevelData level, int size, int mask, int k, bool isRow)
		{
			bool changed = false;
			HashSet<int> colorsInLines = new HashSet<int>();

			for (int i = 0; i < size; i++)
			{
				if ((mask & (1 << i)) != 0)
				{
					var cells = GetCellsInLine(size, i, isRow);
					foreach (var cell in cells)
						if (state[cell.x, cell.y] == 0) colorsInLines.Add(level.GetRegionId(cell.x, cell.y));
				}
			}

			// Eðer tam K adet satýrda, sadece K adet renk varsa... BÝNGO!
			if (colorsInLines.Count == k)
			{
				// Bu renklerin, BU SATIRLAR DIÞINDAKÝ tüm hücrelerini çarpýla!
				foreach (int color in colorsInLines)
				{
					var cellsInColor = GetCellsInRegion(level, color, size);
					foreach (var cell in cellsInColor)
					{
						if (state[cell.x, cell.y] == 0)
						{
							int lineIndex = isRow ? cell.y : cell.x;
							if ((mask & (1 << lineIndex)) == 0) // Eðer bu hücrenin satýrý/sütunu bizim Kilitli Kümeye dahil deðilse
							{
								state[cell.x, cell.y] = 2;
								debugSteps.Add(new Vector3Int(cell.x, cell.y, 2)); // Kameraya kaydet
								changed = true;
							}
						}
					}
				}
			}
			return changed;
		}

		private static bool CheckRegionSubset(int[,] state, LevelData level, int size, int mask, int k)
		{
			bool changed = false;
			HashSet<int> rowsInColors = new HashSet<int>();
			HashSet<int> colsInColors = new HashSet<int>();

			for (int r = 0; r < size; r++)
			{
				if ((mask & (1 << r)) != 0)
				{
					var cells = GetCellsInRegion(level, r, size);
					foreach (var cell in cells)
					{
						if (state[cell.x, cell.y] == 0)
						{
							rowsInColors.Add(cell.y);
							colsInColors.Add(cell.x);
						}
					}
				}
			}

			// K adet renk, K adet satýra sýkýþmýþsa o satýrlardaki DÝÐER renklere çarpý at
			if (rowsInColors.Count == k)
			{
				foreach (int row in rowsInColors)
				{
					var cellsInRow = GetCellsInLine(size, row, true);
					foreach (var cell in cellsInRow)
					{
						if (state[cell.x, cell.y] == 0 && (mask & (1 << level.GetRegionId(cell.x, cell.y))) == 0)
						{
							state[cell.x, cell.y] = 2; debugSteps.Add(new Vector3Int(cell.x, cell.y, 2)); changed = true;
						}
					}
				}
			}

			// K adet renk, K adet sütuna sýkýþmýþsa o sütunlardaki DÝÐER renklere çarpý at
			if (colsInColors.Count == k)
			{
				foreach (int col in colsInColors)
				{
					var cellsInCol = GetCellsInLine(size, col, false);
					foreach (var cell in cellsInCol)
					{
						if (state[cell.x, cell.y] == 0 && (mask & (1 << level.GetRegionId(cell.x, cell.y))) == 0)
						{
							state[cell.x, cell.y] = 2; debugSteps.Add(new Vector3Int(cell.x, cell.y, 2)); changed = true;
						}
					}
				}
			}
			return changed;
		}
	}
}