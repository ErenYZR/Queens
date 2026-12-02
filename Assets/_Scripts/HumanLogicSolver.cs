using Queens.Data;
using Queens.Model;
using System.Collections.Generic;
using UnityEngine;

namespace Queens.Generation
{
	public enum QueensDifficulty
	{
		Easy = 0,
		Medium = 1,
		Hard = 2
	}

	public struct LogicalHint
	{
		public bool Found;
		public Vector2Int Position;
		public CellState SuggestedState;
		public string ReasonTR;
		public string ReasonEN;
		public List<Vector2Int> HighlightCells;
	}

	public static class HumanLogicSolver
	{
		// KAYIT CİHAZIMIZ: X, Y ve Durum (1: Kraliçe, 2: Çarpı)
		
		public static bool IsSolvableWithoutGuessing(LevelData levelData)
		{
			var bp = new LevelBlueprint(levelData.gridSize);
			System.Array.Copy(levelData.regionGrid, bp.RegionGrid, bp.RegionGrid.Length);
			return IsSolvableWithoutGuessing(bp);
		}

		public static bool HasUniqueSolution(LevelBlueprint level)
		{
			if (level == null || level.GridSize <= 0 || level.RegionGrid == null) return false;
			int size = level.GridSize;
			bool[] colUsed = new bool[size];
			bool[] regionUsed = new bool[size];
			int[] queenColInRow = new int[size];
			int solutions = 0;
			CountSolutionsBacktrack(level, size, 0, colUsed, regionUsed, queenColInRow, ref solutions);
			return solutions == 1;
		}

		private static void CountSolutionsBacktrack(
			LevelBlueprint level,
			int size,
			int row,
			bool[] colUsed,
			bool[] regionUsed,
			int[] queenColInRow,
			ref int solutions)
		{
			if (solutions >= 2) return;
			if (row == size)
			{
				solutions++;
				return;
			}

			int prevCol = row > 0 ? queenColInRow[row - 1] : -99;
			for (int col = 0; col < size; col++)
			{
				if (colUsed[col]) continue;
				if (row > 0 && Mathf.Abs(col - prevCol) <= 1) continue;
				int reg = level.GetRegionId(col, row);
				if (reg < 0 || reg >= size || regionUsed[reg]) continue;

				colUsed[col] = true;
				regionUsed[reg] = true;
				queenColInRow[row] = col;

				CountSolutionsBacktrack(level, size, row + 1, colUsed, regionUsed, queenColInRow, ref solutions);

				colUsed[col] = false;
				regionUsed[reg] = false;
				if (solutions >= 2) return;
			}
		}

		public static int FindUpToTwoSolutions(LevelBlueprint level, out List<Vector2Int> sol1, out List<Vector2Int> sol2)
		{
			sol1 = null;
			sol2 = null;
			if (level == null || level.GridSize <= 0 || level.RegionGrid == null) return 0;
			int size = level.GridSize;
			bool[] colUsed = new bool[size];
			bool[] regionUsed = new bool[size];
			int[] queenColInRow = new int[size];
			int solutions = 0;
			FindTwoSolutionsBacktrack(level, size, 0, colUsed, regionUsed, queenColInRow, ref solutions, ref sol1, ref sol2);
			return solutions;
		}

		private static void FindTwoSolutionsBacktrack(
			LevelBlueprint level,
			int size,
			int row,
			bool[] colUsed,
			bool[] regionUsed,
			int[] queenColInRow,
			ref int solutions,
			ref List<Vector2Int> sol1,
			ref List<Vector2Int> sol2)
		{
			if (solutions >= 2) return;
			if (row == size)
			{
				solutions++;
				var list = new List<Vector2Int>(size);
				for (int r = 0; r < size; r++)
					list.Add(new Vector2Int(queenColInRow[r], r));
				if (solutions == 1) sol1 = list;
				else if (solutions == 2) sol2 = list;
				return;
			}

			int prevCol = row > 0 ? queenColInRow[row - 1] : -99;
			for (int col = 0; col < size; col++)
			{
				if (colUsed[col]) continue;
				if (row > 0 && Mathf.Abs(col - prevCol) <= 1) continue;
				int reg = level.GetRegionId(col, row);
				if (reg < 0 || reg >= size || regionUsed[reg]) continue;

				colUsed[col] = true;
				regionUsed[reg] = true;
				queenColInRow[row] = col;

				FindTwoSolutionsBacktrack(level, size, row + 1, colUsed, regionUsed, queenColInRow, ref solutions, ref sol1, ref sol2);

				colUsed[col] = false;
				regionUsed[reg] = false;
				if (solutions >= 2) return;
			}
		}

		public static bool IsSolvableWithoutGuessing(LevelBlueprint level)
		{
			return SolveWithStats(level, out _, out _);
		}

		public static bool IsSolvableForDifficulty(LevelBlueprint level, QueensDifficulty difficulty)
		{
			if (!SolveWithStats(level, out bool usedSubset, out int lookaheadUsed))
				return false;

			switch (difficulty)
			{
				case QueensDifficulty.Easy:
					return !usedSubset && lookaheadUsed == 0;
				case QueensDifficulty.Medium:
					return lookaheadUsed == 0;
				case QueensDifficulty.Hard:
					return usedSubset || lookaheadUsed > 0;
				default:
					return true;
			}
		}

		private static bool SolveWithStats(LevelBlueprint level, out bool usedSubset, out int lookaheadUsed)
		{
			usedSubset = false;
			lookaheadUsed = 0;
			int size = level.GridSize;
			int[,] state = new int[size, size];
			int queensPlaced = 0;
			bool changed = true;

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
				if (!changed && ApplySubsetDeductions(state, level, size))
				{
					changed = true;
					usedSubset = true;
				}
				if (!changed && lookaheadUsed < 1)
				{
					if (ApplyLightweightLookahead(state, level, size))
					{
						changed = true;
						lookaheadUsed++;
					}
				}
			}

			return queensPlaced == size;
		}

		private static bool TryPlaceQueen(int[,] state, LevelBlueprint level, int size, List<Vector2Int> cells, ref int queensPlaced)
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

		// isRealMove parametresi ile simülasyonları kaydetmeyi engelliyoruz
		private static void PlaceQueenAndCrossOut(int[,] state, LevelBlueprint level, int x, int y, int size, bool isRealMove)
		{
			state[x, y] = 1;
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
						}
				}
			}
		}

		private static bool ApplyAdvancedDeductions(int[,] state, LevelBlueprint level, int size)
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
							{ state[x, rowY] = 2; changed = true; }
					}
					if (emptyCells.TrueForAll(c => c.x == emptyCells[0].x))
					{
						int colX = emptyCells[0].x;
						for (int y = 0; y < size; y++)
							if (level.GetRegionId(colX, y) != region && state[colX, y] == 0)
							{ state[colX, y] = 2; changed = true; }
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
							{ state[x, y] = 2; changed = true; }
				}

				var emptyInCol = GetCellsInLine(size, i, false).FindAll(c => state[c.x, c.y] == 0);
				if (emptyInCol.Count > 1 && emptyInCol.TrueForAll(c => level.GetRegionId(c.x, c.y) == level.GetRegionId(emptyInCol[0].x, emptyInCol[0].y)))
				{
					int reg = level.GetRegionId(emptyInCol[0].x, emptyInCol[0].y);
					for (int x = 0; x < size; x++)
						for (int y = 0; y < size; y++)
							if (level.GetRegionId(x, y) == reg && x != i && state[x, y] == 0)
							{ state[x, y] = 2; changed = true; }
				}
			}
			return changed;
		}

		private static bool ApplyLightweightLookahead(int[,] state, LevelBlueprint level, int size)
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
							// Çıkarım gerçek bir hamledir, kaydet.
							changed = true;
						}
					}
				}
			}
			return changed;
		}

		private static bool WouldPlacingQueenBreakGameLight(int[,] state, LevelBlueprint level, int testX, int testY, int size)
		{
			int[,] tempState = (int[,])state.Clone();

			// Simülasyon yapıyoruz, O YÜZDEN isRealMove = false (kameraya yakalanmasın)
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

		private static List<Vector2Int> GetCellsInRegion(LevelBlueprint level, int regionId, int size)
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

		private static bool ApplySubsetDeductions(int[,] state, LevelBlueprint level, int size)
		{
			bool changed = false;
			int limit = 1 << size; // 2^size kadar kombinasyon var (Örn: 8 için 256)

			// Tüm ikili, üçlü, dörtlü... satır/sütun/bölge kombinasyonlarını tara
			for (int mask = 1; mask < limit; mask++)
			{
				int k = 0;
				for (int i = 0; i < size; i++) if ((mask & (1 << i)) != 0) k++;

				if (k < 2 || k >= size) continue; // 1'leri önceki aşama çözüyor, tamamını aramaya da gerek yok.

				// 1. Satırlara bak (K adet satırda tam K adet renk mi var?)
				if (CheckLineSubset(state, level, size, mask, k, true)) changed = true;

				// 2. Sütunlara bak (K adet sütunda tam K adet renk mi var?)
				if (CheckLineSubset(state, level, size, mask, k, false)) changed = true;

				// 3. Bölgelere bak (K adet renk, tam K adet satıra veya sütuna mı sıkışmış?)
				if (CheckRegionSubset(state, level, size, mask, k)) changed = true;
			}

			return changed;
		}

		private static bool CheckLineSubset(int[,] state, LevelBlueprint level, int size, int mask, int k, bool isRow)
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

			// Eğer tam K adet satırda, sadece K adet renk varsa... BİNGO!
			if (colorsInLines.Count == k)
			{
				// Bu renklerin, BU SATIRLAR DIŞINDAKİ tüm hücrelerini çarpıla!
				foreach (int color in colorsInLines)
				{
					var cellsInColor = GetCellsInRegion(level, color, size);
					foreach (var cell in cellsInColor)
					{
						if (state[cell.x, cell.y] == 0)
						{
							int lineIndex = isRow ? cell.y : cell.x;
							if ((mask & (1 << lineIndex)) == 0) // Eğer bu hücrenin satırı/sütunu bizim Kilitli Kümeye dahil değilse
							{
								state[cell.x, cell.y] = 2;
								// Kameraya kaydet
								changed = true;
							}
						}
					}
				}
			}
			return changed;
		}

		private static bool CheckRegionSubset(int[,] state, LevelBlueprint level, int size, int mask, int k)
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

			// K adet renk, K adet satıra sıkışmışsa o satırlardaki DİĞER renklere çarpı at
			if (rowsInColors.Count == k)
			{
				foreach (int row in rowsInColors)
				{
					var cellsInRow = GetCellsInLine(size, row, true);
					foreach (var cell in cellsInRow)
					{
						if (state[cell.x, cell.y] == 0 && (mask & (1 << level.GetRegionId(cell.x, cell.y))) == 0)
						{
							state[cell.x, cell.y] = 2; changed = true;
						}
					}
				}
			}

			// K adet renk, K adet sütuna sıkışmışsa o sütunlardaki DİĞER renklere çarpı at
			if (colsInColors.Count == k)
			{
				foreach (int col in colsInColors)
				{
					var cellsInCol = GetCellsInLine(size, col, false);
					foreach (var cell in cellsInCol)
					{
						if (state[cell.x, cell.y] == 0 && (mask & (1 << level.GetRegionId(cell.x, cell.y))) == 0)
						{
							state[cell.x, cell.y] = 2; changed = true;
						}
					}
				}
			}
			return changed;
		}

		public static LogicalHint GetNextLogicalHint(GameBoard board)
		{
			int size = board.Size;

			// KURAL 1: Zaten yerleştirilmiş bir kraliçe varsa, onun satır, sütun, bölge ve çaprazındaki tüm boşluklar ÇARPI olmalıdır.
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					if (board.GetCell(x, y).State == CellState.Queen)
					{
						LogicalHint crossHint = FindEmptyCellToCross(board, x, y);
						if (crossHint.Found) return crossHint;
					}
				}
			}

			// KURAL 2: Bir bölgede hiç kraliçe yoksa ve sadece TEK BİR BOŞ HÜCRE kaldıysa, orası Vezir olmalıdır.
			for (int regionId = 0; regionId < size; regionId++)
			{
				int emptyCount = 0;
				int queenCount = 0;
				Vector2Int lastEmptyPos = new Vector2Int(-1, -1);

				for (int y = 0; y < size; y++)
				{
					for (int x = 0; x < size; x++)
					{
						Cell cell = board.GetCell(x, y);
						if (cell.RegionId == regionId)
						{
							if (cell.State == CellState.Queen) queenCount++;
							else if (cell.State == CellState.Empty)
							{
								emptyCount++;
								lastEmptyPos = new Vector2Int(x, y);
							}
						}
					}
				}

				if (queenCount == 0 && emptyCount == 1)
				{
					return new LogicalHint
					{
						Found = true,
						Position = lastEmptyPos,
						SuggestedState = CellState.Queen,
						ReasonTR = "Vurgulanan bölgede başka boş kare kalmadığı için buraya vezir kondu.",
						ReasonEN = "Only one empty square remains in the highlighted region, so a Queen must go here.",
						HighlightCells = CollectRegionCells(board, regionId)
					};
				}
			}

			// KURAL 3: Bir satır veya sütunda vezir yoksa ve TEK BİR BOŞ HÜCRE kaldıysa, orası Vezir olmalıdır.
			for (int y = 0; y < size; y++)
			{
				int emptyCount = 0;
				bool hasQueen = false;
				Vector2Int lastPos = Vector2Int.zero;
				for (int x = 0; x < size; x++)
				{
					CellState st = board.GetCell(x, y).State;
					if (st == CellState.Queen) hasQueen = true;
					else if (st == CellState.Empty) { emptyCount++; lastPos = new Vector2Int(x, y); }
				}
				if (!hasQueen && emptyCount == 1)
				{
					return new LogicalHint
					{
						Found = true,
						Position = lastPos,
						SuggestedState = CellState.Queen,
						ReasonTR = $"{y + 1}. satırda başka boş kare kalmadığı için buraya vezir kondu.",
						ReasonEN = $"Only one empty square remains in row {y + 1}, so a Queen goes here.",
						HighlightCells = CollectLineCells(size, y, true)
					};
				}
			}

			for (int x = 0; x < size; x++)
			{
				int emptyCount = 0;
				bool hasQueen = false;
				Vector2Int lastPos = Vector2Int.zero;
				for (int y = 0; y < size; y++)
				{
					CellState st = board.GetCell(x, y).State;
					if (st == CellState.Queen) hasQueen = true;
					else if (st == CellState.Empty) { emptyCount++; lastPos = new Vector2Int(x, y); }
				}
				if (!hasQueen && emptyCount == 1)
				{
					return new LogicalHint
					{
						Found = true,
						Position = lastPos,
						SuggestedState = CellState.Queen,
						ReasonTR = $"{x + 1}. sütunda başka boş kare kalmadığı için buraya vezir kondu.",
						ReasonEN = $"Only one empty square remains in column {x + 1}, so a Queen goes here.",
						HighlightCells = CollectLineCells(size, x, false)
					};
				}
			}

			// KURAL 4: Bir bölgenin tüm boş kareleri tek bir satırda (veya sütunda) toplandıysa, o satırdaki diğer bölgeler elenir.
			for (int regionId = 0; regionId < size; regionId++)
			{
				List<Vector2Int> empties = new List<Vector2Int>();
				bool hasQueen = false;
				for (int y = 0; y < size; y++)
				{
					for (int x = 0; x < size; x++)
					{
						Cell c = board.GetCell(x, y);
						if (c.RegionId == regionId)
						{
							if (c.State == CellState.Queen) hasQueen = true;
							else if (c.State == CellState.Empty) empties.Add(new Vector2Int(x, y));
						}
					}
				}
				if (hasQueen || empties.Count <= 1) continue;

				bool sameRow = empties.TrueForAll(p => p.y == empties[0].y);
				if (sameRow)
				{
					int rowY = empties[0].y;
					for (int x = 0; x < size; x++)
					{
						Cell c = board.GetCell(x, rowY);
						if (c.RegionId != regionId && c.State == CellState.Empty)
						{
							return new LogicalHint
							{
								Found = true,
								Position = new Vector2Int(x, rowY),
								SuggestedState = CellState.Cross,
								ReasonTR = $"Vurgulanan bölgenin tüm boş yerleri {rowY + 1}. satırda olduğu için bu satırdaki diğer bölgelere vezir konamaz.",
								ReasonEN = $"The highlighted region is confined to row {rowY + 1}, so other regions in this row are crossed out.",
								HighlightCells = CollectRegionCells(board, regionId)
							};
						}
					}
				}

				bool sameCol = empties.TrueForAll(p => p.x == empties[0].x);
				if (sameCol)
				{
					int colX = empties[0].x;
					for (int y = 0; y < size; y++)
					{
						Cell c = board.GetCell(colX, y);
						if (c.RegionId != regionId && c.State == CellState.Empty)
						{
							return new LogicalHint
							{
								Found = true,
								Position = new Vector2Int(colX, y),
								SuggestedState = CellState.Cross,
								ReasonTR = $"Vurgulanan bölgenin tüm boş yerleri {colX + 1}. sütunda olduğu için bu sütundaki diğer bölgelere vezir konamaz.",
								ReasonEN = $"The highlighted region is confined to column {colX + 1}, so other regions in this column are crossed out.",
								HighlightCells = CollectRegionCells(board, regionId)
							};
						}
					}
				}
			}

			// KURAL 5: Alt küme sıkışması (2 veya 3 bölge aynı 2 veya 3 satıra/sütuna sıkışmışsa)
			LogicalHint subsetHint = TrySubsetConfinementHint(board);
			if (subsetHint.Found) return subsetHint;

			// KURAL 6: 1 adımlı çelişki kontrolü (Buraya vezir koyarsan başka bir bölge/satır/sütun tamamen kapanıyorsa çarpı!)
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					if (board.GetCell(x, y).State != CellState.Empty) continue;
					if (CausesImmediateDeadEnd(board, x, y, out string reasonTr, out string reasonEn, out List<Vector2Int> highlightCells))
					{
						return new LogicalHint
						{
							Found = true,
							Position = new Vector2Int(x, y),
							SuggestedState = CellState.Cross,
							ReasonTR = reasonTr,
							ReasonEN = reasonEn,
							HighlightCells = highlightCells
						};
					}
				}
			}

			// KURAL 7: Çok adımlı zincir çelişki kontrolü (Zorunlu hamle zinciriyle çelişkiye düşen kareyi açıklar)
			LogicalHint chainHint = TryChainContradictionHint(board);
			if (chainHint.Found) return chainHint;

			return new LogicalHint { Found = false };
		}

		private static int CountBits(int mask)
		{
			int count = 0;
			while (mask != 0)
			{
				mask &= mask - 1;
				count++;
			}
			return count;
		}

		private static LogicalHint TrySubsetConfinementHint(GameBoard board)
		{
			int size = board.Size;
			int maxMask = 1 << size;

			for (int k = 2; k <= 3 && k < size; k++)
			{
				for (int mask = 1; mask < maxMask; mask++)
				{
					if (CountBits(mask) != k) continue;

					HashSet<int> rows = new HashSet<int>();
					HashSet<int> cols = new HashSet<int>();
					bool valid = true;

					for (int r = 0; r < size && valid; r++)
					{
						if ((mask & (1 << r)) == 0) continue;
						bool hasQueen = false;
						bool hasEmpty = false;
						for (int y = 0; y < size; y++)
						{
							for (int x = 0; x < size; x++)
							{
								Cell c = board.GetCell(x, y);
								if (c.RegionId != r) continue;
								if (c.State == CellState.Queen) hasQueen = true;
								else if (c.State == CellState.Empty)
								{
									hasEmpty = true;
									rows.Add(y);
									cols.Add(x);
								}
							}
						}
						if (hasQueen || !hasEmpty) valid = false;
					}

					if (!valid) continue;

					if (rows.Count == k)
					{
						foreach (int rowY in rows)
						{
							for (int x = 0; x < size; x++)
							{
								Cell c = board.GetCell(x, rowY);
								if (c.State == CellState.Empty && (mask & (1 << c.RegionId)) == 0)
								{
									List<Vector2Int> hl = new List<Vector2Int>();
									for (int r = 0; r < size; r++)
										if ((mask & (1 << r)) != 0) hl.AddRange(CollectRegionCells(board, r));
									return new LogicalHint
									{
										Found = true,
										Position = new Vector2Int(x, rowY),
										SuggestedState = CellState.Cross,
										ReasonTR = $"Vurgulanan {k} bölge yalnızca bu {k} satıra sıkıştığı için bu satırlardaki diğer bölgelere çarpı kondu.",
										ReasonEN = $"The {k} highlighted regions are confined to these {k} rows, so other regions in these rows are crossed out.",
										HighlightCells = hl
									};
								}
							}
						}
					}

					if (cols.Count == k)
					{
						foreach (int colX in cols)
						{
							for (int y = 0; y < size; y++)
							{
								Cell c = board.GetCell(colX, y);
								if (c.State == CellState.Empty && (mask & (1 << c.RegionId)) == 0)
								{
									List<Vector2Int> hl = new List<Vector2Int>();
									for (int r = 0; r < size; r++)
										if ((mask & (1 << r)) != 0) hl.AddRange(CollectRegionCells(board, r));
									return new LogicalHint
									{
										Found = true,
										Position = new Vector2Int(colX, y),
										SuggestedState = CellState.Cross,
										ReasonTR = $"Vurgulanan {k} bölge yalnızca bu {k} sütuna sıkıştığı için bu sütunlardaki diğer bölgelere çarpı kondu.",
										ReasonEN = $"The {k} highlighted regions are confined to these {k} columns, so other regions in these columns are crossed out.",
										HighlightCells = hl
									};
								}
							}
						}
					}
				}
			}

			return new LogicalHint { Found = false };
		}

		private static bool CausesImmediateDeadEnd(GameBoard board, int qx, int qy, out string reasonTr, out string reasonEn, out List<Vector2Int> highlightCells)
		{
			int size = board.Size;
			int qRegion = board.GetCell(qx, qy).RegionId;

			// Her bölgede en az 1 boş kare kalıyor mu?
			for (int reg = 0; reg < size; reg++)
			{
				if (reg == qRegion) continue;
				bool hasQueen = false;
				bool hasSurvivingEmpty = false;
				for (int y = 0; y < size && !hasQueen; y++)
				{
					for (int x = 0; x < size; x++)
					{
						Cell c = board.GetCell(x, y);
						if (c.RegionId != reg) continue;
						if (c.State == CellState.Queen) { hasQueen = true; break; }
						if (c.State == CellState.Empty && !IsAttackedBy(x, y, qx, qy, qRegion, c.RegionId))
						{
							hasSurvivingEmpty = true;
							break;
						}
					}
				}
				if (!hasQueen && !hasSurvivingEmpty)
				{
					reasonTr = "Buraya vezir koyarsan vurgulanan bölgede vezir koyacak yer kalmayacağı için buraya vezir konamaz.";
					reasonEn = "Placing a Queen here leaves the highlighted region with no valid squares, so this must be crossed out.";
					highlightCells = CollectRegionCells(board, reg);
					return true;
				}
			}

			// Her satırda en az 1 boş kare kalıyor mu?
			for (int y = 0; y < size; y++)
			{
				if (y == qy) continue;
				bool hasQueen = false;
				bool hasSurvivingEmpty = false;
				for (int x = 0; x < size; x++)
				{
					Cell c = board.GetCell(x, y);
					if (c.State == CellState.Queen) { hasQueen = true; break; }
					if (c.State == CellState.Empty && !IsAttackedBy(x, y, qx, qy, qRegion, c.RegionId))
					{
						hasSurvivingEmpty = true;
						break;
					}
				}
				if (!hasQueen && !hasSurvivingEmpty)
				{
					reasonTr = $"Buraya vezir koyarsan {y + 1}. satırda vezir koyacak yer kalmayacağı için buraya çarpı kondu.";
					reasonEn = $"Placing a Queen here leaves row {y + 1} with no valid squares, so this must be crossed out.";
					highlightCells = CollectLineCells(size, y, true);
					return true;
				}
			}

			// Her sütunda en az 1 boş kare kalıyor mu?
			for (int x = 0; x < size; x++)
			{
				if (x == qx) continue;
				bool hasQueen = false;
				bool hasSurvivingEmpty = false;
				for (int y = 0; y < size; y++)
				{
					Cell c = board.GetCell(x, y);
					if (c.State == CellState.Queen) { hasQueen = true; break; }
					if (c.State == CellState.Empty && !IsAttackedBy(x, y, qx, qy, qRegion, c.RegionId))
					{
						hasSurvivingEmpty = true;
						break;
					}
				}
				if (!hasQueen && !hasSurvivingEmpty)
				{
					reasonTr = $"Buraya vezir koyarsan {x + 1}. sütunda vezir koyacak yer kalmayacağı için buraya çarpı kondu.";
					reasonEn = $"Placing a Queen here leaves column {x + 1} with no valid squares, so this must be crossed out.";
					highlightCells = CollectLineCells(size, x, false);
					return true;
				}
			}

			reasonTr = string.Empty;
			reasonEn = string.Empty;
			highlightCells = null;
			return false;
		}

		private static List<Vector2Int> CollectRegionCells(GameBoard board, int regionId)
		{
			List<Vector2Int> list = new List<Vector2Int>();
			int size = board.Size;
			for (int y = 0; y < size; y++)
				for (int x = 0; x < size; x++)
					if (board.GetCell(x, y).RegionId == regionId)
						list.Add(new Vector2Int(x, y));
			return list;
		}

		private static List<Vector2Int> CollectLineCells(int size, int fixedIndex, bool isRow)
		{
			List<Vector2Int> list = new List<Vector2Int>(size);
			for (int i = 0; i < size; i++)
				list.Add(isRow ? new Vector2Int(i, fixedIndex) : new Vector2Int(fixedIndex, i));
			return list;
		}

		private static bool IsAttackedBy(int x, int y, int qx, int qy, int qRegion, int cellRegion)
		{
			return x == qx || y == qy || cellRegion == qRegion || (Mathf.Abs(x - qx) <= 1 && Mathf.Abs(y - qy) <= 1);
		}

		// Kraliçenin etrafındaki (satır, sütun, bölge, çapraz) ilk boş hücreyi bulur
		private static LogicalHint FindEmptyCellToCross(GameBoard board, int qx, int qy)
		{
			int size = board.Size;
			int qRegion = board.GetCell(qx, qy).RegionId;

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					if (x == qx && y == qy) continue;

					Cell target = board.GetCell(x, y);
					if (target.State == CellState.Empty)
					{
						bool sameRow = (y == qy);
						bool sameCol = (x == qx);
						bool sameReg = (target.RegionId == qRegion);
						bool touch = (Mathf.Abs(x - qx) <= 1 && Mathf.Abs(y - qy) <= 1);

						if (sameRow || sameCol || sameReg || touch)
						{
							string whyTr = sameReg
								? "Aynı renkli bölgede zaten vezir olduğu için buraya çarpı kondu."
								: (touch
									? "Mevcut bir vezire çapraz komşu olduğu için buraya çarpı kondu."
									: (sameRow
										? $"{qy + 1}. satırda zaten vezir olduğu için buraya çarpı kondu."
										: $"{qx + 1}. sütunda zaten vezir olduğu için buraya çarpı kondu."));
							string whyEn = sameReg
								? "This region already has a Queen, so this square is crossed out."
								: (touch
									? "Touches an existing Queen diagonally, so this square is crossed out."
									: (sameRow
										? $"Row {qy + 1} already has a Queen, so this square is crossed out."
										: $"Column {qx + 1} already has a Queen, so this square is crossed out."));

							return new LogicalHint
							{
								Found = true,
								Position = new Vector2Int(x, y),
								SuggestedState = CellState.Cross,
								ReasonTR = whyTr,
								ReasonEN = whyEn
							};
						}
					}
				}
			}
			return new LogicalHint { Found = false };
		}

		private static LogicalHint TryChainContradictionHint(GameBoard board)
		{
			int size = board.Size;
			int[,] baseState = new int[size, size];
			int[,] regionGrid = new int[size, size];

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					Cell c = board.GetCell(x, y);
					baseState[x, y] = c.State == CellState.Queen ? 1 : (c.State == CellState.Cross ? 2 : 0);
					regionGrid[x, y] = c.RegionId;
				}
			}

			// Önce vezir koymayı dene -> çelişki varsa orası kesin ÇARPI
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					if (baseState[x, y] != 0) continue;
					if (SimulateChainForContradiction(baseState, regionGrid, size, x, y, tryQueen: true, out int steps, out string scopeTr, out string scopeEn, out List<Vector2Int> hl))
					{
						return new LogicalHint
						{
							Found = true,
							Position = new Vector2Int(x, y),
							SuggestedState = CellState.Cross,
							ReasonTR = steps <= 1
								? $"Buraya vezir konursa vurgulanan {scopeTr} tamamen kapanacağı için bu kare çarpı olmalıdır."
								: $"Buraya vezir konursa {steps} zorunlu adım sonra vurgulanan {scopeTr} vezirsiz kalacağı için bu kare çarpı olmalıdır.",
							ReasonEN = steps <= 1
								? $"Placing a Queen here leaves the highlighted {scopeEn} with no valid squares, so this must be crossed out."
								: $"Placing a Queen here forces {steps} moves that leave the highlighted {scopeEn} empty, so this must be crossed out.",
							HighlightCells = hl
						};
					}
				}
			}

			// Ardından çarpı koymayı dene -> çelişki varsa orası kesin VEZİR
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					if (baseState[x, y] != 0) continue;
					if (SimulateChainForContradiction(baseState, regionGrid, size, x, y, tryQueen: false, out int steps, out string scopeTr, out string scopeEn, out List<Vector2Int> hl))
					{
						return new LogicalHint
						{
							Found = true,
							Position = new Vector2Int(x, y),
							SuggestedState = CellState.Queen,
							ReasonTR = steps <= 1
								? $"Buraya çarpı konursa vurgulanan {scopeTr} tamamen kapanacağı için buraya vezir konmalıdır."
								: $"Buraya çarpı konursa {steps} zorunlu adım sonra vurgulanan {scopeTr} vezirsiz kalacağı için buraya vezir konmalıdır.",
							ReasonEN = steps <= 1
								? $"Crossing out this square leaves the highlighted {scopeEn} with no valid squares, so a Queen belongs here."
								: $"Crossing out this square forces {steps} moves that leave the highlighted {scopeEn} empty, so a Queen belongs here.",
							HighlightCells = hl
						};
					}
				}
			}

			return new LogicalHint { Found = false };
		}

		private static bool SimulateChainForContradiction(
			int[,] baseState,
			int[,] regionGrid,
			int size,
			int testX,
			int testY,
			bool tryQueen,
			out int forcedSteps,
			out string scopeTr,
			out string scopeEn,
			out List<Vector2Int> highlightCells)
		{
			forcedSteps = 0;
			scopeTr = string.Empty;
			scopeEn = string.Empty;
			highlightCells = null;

			int[,] sim = (int[,])baseState.Clone();
			if (tryQueen)
				SimPlaceQueenAndCross(sim, regionGrid, size, testX, testY);
			else
				sim[testX, testY] = 2;

			bool progress = true;
			while (progress)
			{
				progress = false;

				// 1) Bölgeleri kontrol et
				for (int reg = 0; reg < size; reg++)
				{
					bool hasQueen = false;
					int emptyCount = 0;
					int lastX = -1, lastY = -1;
					for (int y = 0; y < size && !hasQueen; y++)
					{
						for (int x = 0; x < size; x++)
						{
							if (regionGrid[x, y] != reg) continue;
							if (sim[x, y] == 1) { hasQueen = true; break; }
							if (sim[x, y] == 0) { emptyCount++; lastX = x; lastY = y; }
						}
					}
					if (hasQueen) continue;
					if (emptyCount == 0)
					{
						scopeTr = "bölge";
						scopeEn = "region";
						highlightCells = CollectRegionCellsFromGrid(regionGrid, size, reg);
						return true;
					}
					if (emptyCount == 1)
					{
						SimPlaceQueenAndCross(sim, regionGrid, size, lastX, lastY);
						forcedSteps++;
						progress = true;
					}
				}

				// 2) Satırları kontrol et
				for (int y = 0; y < size; y++)
				{
					bool hasQueen = false;
					int emptyCount = 0;
					int lastX = -1;
					for (int x = 0; x < size; x++)
					{
						if (sim[x, y] == 1) { hasQueen = true; break; }
						if (sim[x, y] == 0) { emptyCount++; lastX = x; }
					}
					if (hasQueen) continue;
					if (emptyCount == 0)
					{
						scopeTr = $"{y + 1}. satır";
						scopeEn = $"row {y + 1}";
						highlightCells = new List<Vector2Int>(size);
						for (int x = 0; x < size; x++) highlightCells.Add(new Vector2Int(x, y));
						return true;
					}
					if (emptyCount == 1)
					{
						SimPlaceQueenAndCross(sim, regionGrid, size, lastX, y);
						forcedSteps++;
						progress = true;
					}
				}

				// 3) Sütunları kontrol et
				for (int x = 0; x < size; x++)
				{
					bool hasQueen = false;
					int emptyCount = 0;
					int lastY = -1;
					for (int y = 0; y < size; y++)
					{
						if (sim[x, y] == 1) { hasQueen = true; break; }
						if (sim[x, y] == 0) { emptyCount++; lastY = y; }
					}
					if (hasQueen) continue;
					if (emptyCount == 0)
					{
						scopeTr = $"{x + 1}. sütun";
						scopeEn = $"column {x + 1}";
						highlightCells = new List<Vector2Int>(size);
						for (int y = 0; y < size; y++) highlightCells.Add(new Vector2Int(x, y));
						return true;
					}
					if (emptyCount == 1)
					{
						SimPlaceQueenAndCross(sim, regionGrid, size, x, lastY);
						forcedSteps++;
						progress = true;
					}
				}
			}

			return false;
		}

		private static void SimPlaceQueenAndCross(int[,] sim, int[,] regionGrid, int size, int qx, int qy)
		{
			sim[qx, qy] = 1;
			int qReg = regionGrid[qx, qy];
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					if (x == qx && y == qy) continue;
					if (sim[x, y] != 0) continue;
					if (x == qx || y == qy || regionGrid[x, y] == qReg || (Mathf.Abs(x - qx) <= 1 && Mathf.Abs(y - qy) <= 1))
						sim[x, y] = 2;
				}
			}
		}

		private static List<Vector2Int> CollectRegionCellsFromGrid(int[,] regionGrid, int size, int regionId)
		{
			List<Vector2Int> list = new List<Vector2Int>();
			for (int y = 0; y < size; y++)
				for (int x = 0; x < size; x++)
					if (regionGrid[x, y] == regionId)
						list.Add(new Vector2Int(x, y));
			return list;
		}
	}
}