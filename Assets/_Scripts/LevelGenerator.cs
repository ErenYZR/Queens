using System.Collections.Generic;
using UnityEngine;
using Queens.Data;

namespace Queens.Generation
{
	public static class LevelGenerator
	{
		public static GenerationRequest CreateRequest(LevelConfig config)
		{
			var request = new GenerationRequest
			{
				BoardSize = config.boardSize,
				MinShapesToInject = config.minShapesToInject,
				MaxShapesToInject = config.maxShapesToInject
			};

			if (config.shapePool != null && config.shapePool.shapes != null)
			{
				foreach (var shape in config.shapePool.shapes)
				{
					var offsets = shape.GetOffsets();
					if (offsets.Count > 0)
					{
						request.Shapes.Add(new ShapeEntry
						{
							SpawnWeight = shape.spawnWeight,
							Offsets = offsets
						});
					}
				}
			}

			return request;
		}

		public static LevelData ToLevelData(LevelBlueprint bp)
		{
			LevelData newLevel = ScriptableObject.CreateInstance<LevelData>();
			newLevel.gridSize = bp.GridSize;
			newLevel.regionGrid = bp.RegionGrid;
			newLevel.solutionQueens = bp.SolutionQueens;
			return newLevel;
		}

		public static LevelData GenerateLevelWithShapes(LevelConfig config)
		{
			GenerationRequest request = CreateRequest(config);
			System.Random rng = new System.Random();
			LevelBlueprint bp = GenerateBlueprintWithShapes(request, rng);
			return ToLevelData(bp);
		}

		public static LevelBlueprint GenerateBlueprintWithShapes(GenerationRequest request, System.Random rng)
		{
			int size = request.BoardSize;
			LevelBlueprint newLevel = new LevelBlueprint(size);

			// ADIM 1: Tohumları yerleştir
			List<Vector2Int> queens = PlaceValidQueens(size, rng);
			newLevel.SolutionQueens = new List<Vector2Int>(queens);

			// Şekil giydirilen (Kilitli) bölgelerin listesi
			List<int> lockedRegions = new List<int>();

			// ADIM 2 ve 3: Şekilleri çak ve kilitli listesine ekle
			if (request.Shapes != null && request.Shapes.Count > 0)
			{
				lockedRegions = InjectShapes(newLevel, queens, request, rng);
			}

			// Kalan boş kraliçeleri kendi rengine boya
			for (int i = 0; i < queens.Count; i++)
			{
				int idx = queens[i].y * size + queens[i].x;
				if (newLevel.RegionGrid[idx] == -1)
					newLevel.RegionGrid[idx] = i;
			}

			// ADIM 4: Dolgu yap (Ama kilitli bölgelere DOKUNMA)
			FillEmptySpaces(newLevel, size, lockedRegions, rng);

			return newLevel;
		}

		private static List<int> InjectShapes(LevelBlueprint level, List<Vector2Int> queens, GenerationRequest request, System.Random rng)
		{
			int size = level.GridSize;
			int maxShapesToInject = rng.Next(request.MinShapesToInject, request.MaxShapesToInject + 1);
			List<ShapeEntry> shapes = request.Shapes;

			List<Vector2Int> availableQueens = new List<Vector2Int>(queens);
			List<int> lockedRegionIds = new List<int>();

			int attempts = 0;
			int injectedCount = 0;

			while (injectedCount < maxShapesToInject && availableQueens.Count > 0 && attempts < 50)
			{
				attempts++;

				// 1. ÖNCE ŞEKLİ SEÇİYORUZ (Ağırlığa göre)
				int totalWeight = 0;
				foreach (var s in shapes) totalWeight += s.SpawnWeight;

				int randomWeight = rng.Next(0, totalWeight);
				ShapeEntry selectedShape = null;
				foreach (var s in shapes)
				{
					randomWeight -= s.SpawnWeight;
					if (randomWeight <= 0) { selectedShape = s; break; }
				}
				if (selectedShape == null) selectedShape = shapes[shapes.Count - 1];

				List<Vector2Int> offsets = selectedShape.Offsets;
				if (offsets.Count == 0) continue;

				// 2. SEÇİLEN ŞEKLE UYGUN BİR KRALİÇE ARIYORUZ
				List<Vector2Int> shuffledQueens = new List<Vector2Int>(availableQueens);
				ShuffleList(shuffledQueens, rng);

				bool placed = false;

				foreach (var targetQueen in shuffledQueens)
				{
					List<Vector2Int> shuffledOffsets = new List<Vector2Int>(offsets);
					ShuffleList(shuffledOffsets, rng);

					foreach (var anchorOffset in shuffledOffsets)
					{
						Vector2Int boardOrigin = targetQueen - anchorOffset;
						bool isValid = true;
						List<Vector2Int> finalPositions = new List<Vector2Int>();

						foreach (var offset in offsets)
						{
							Vector2Int pos = boardOrigin + offset;

							if (pos.x < 0 || pos.x >= size || pos.y < 0 || pos.y >= size)
							{ isValid = false; break; }

							if (level.RegionGrid[pos.y * size + pos.x] != -1)
							{ isValid = false; break; }

							if (pos != targetQueen && queens.Contains(pos))
							{ isValid = false; break; }

							finalPositions.Add(pos);
						}

						if (isValid)
						{
							int regionId = queens.IndexOf(targetQueen);
							foreach (var pos in finalPositions)
							{
								level.RegionGrid[pos.y * size + pos.x] = regionId;
							}
							placed = true;
							injectedCount++;
							lockedRegionIds.Add(regionId);

							availableQueens.Remove(targetQueen);
							break;
						}
					}

					if (placed) break;
				}
			}

			return lockedRegionIds;
		}

		private static void FillEmptySpaces(LevelBlueprint level, int size, List<int> lockedRegions, System.Random rng)
		{
			List<Vector2Int>[] regions = new List<Vector2Int>[size];
			for (int i = 0; i < size; i++) regions[i] = new List<Vector2Int>();

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					int id = level.RegionGrid[y * size + x];
					if (id != -1) regions[id].Add(new Vector2Int(x, y));
				}
			}

			int unassigned = 0;
			foreach (int id in level.RegionGrid) if (id == -1) unassigned++;

			Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

			while (unassigned > 0)
			{
				int smallestSize = int.MaxValue;
				int chosenRegion = -1;
				List<Vector2Int> possibleExpansions = new List<Vector2Int>();
				bool anyGrew = false;

				List<int> regOrder = new List<int>();
				for (int i = 0; i < size; i++) regOrder.Add(i);
				ShuffleList(regOrder, rng);

				foreach (int i in regOrder)
				{
					// KRİTİK: Eğer bölge KİLİTLİYSE, büyümesine asla izin verme!
					if (lockedRegions.Contains(i)) continue;

					if (regions[i].Count > smallestSize) continue;

					List<Vector2Int> neighbors = new List<Vector2Int>();
					foreach (var cell in regions[i])
					{
						foreach (var dir in dirs)
						{
							Vector2Int n = cell + dir;
							if (n.x >= 0 && n.x < size && n.y >= 0 && n.y < size && level.RegionGrid[n.y * size + n.x] == -1)
							{
								if (!neighbors.Contains(n)) neighbors.Add(n);
							}
						}
					}

					if (neighbors.Count > 0 && regions[i].Count < smallestSize)
					{
						smallestSize = regions[i].Count;
						chosenRegion = i;
						possibleExpansions = neighbors;
					}
				}

				if (chosenRegion != -1)
				{
					Vector2Int chosenCell = possibleExpansions[rng.Next(0, possibleExpansions.Count)];
					level.RegionGrid[chosenCell.y * size + chosenCell.x] = chosenRegion;
					regions[chosenRegion].Add(chosenCell);
					unassigned--;
					anyGrew = true;
				}

				if (!anyGrew) break;
			}

			FixTrappedCells(level, size, lockedRegions);
		}

		private static void FixTrappedCells(LevelBlueprint level, int size, List<int> lockedRegions)
		{
			bool changed = true;
			int[] dx = { 0, 0, 1, -1 };
			int[] dy = { 1, -1, 0, 0 };

			// 1. Aşama: Sıkışmış hücreleri sadece kilitli OLMAYAN organik komşulara bağla
			while (changed)
			{
				changed = false;
				for (int x = 0; x < size; x++)
				{
					for (int y = 0; y < size; y++)
					{
						if (level.RegionGrid[y * size + x] == -1)
						{
							for (int i = 0; i < 4; i++)
							{
								int nx = x + dx[i];
								int ny = y + dy[i];
								if (nx >= 0 && nx < size && ny >= 0 && ny < size && level.RegionGrid[ny * size + nx] != -1)
								{
									int neighborId = level.RegionGrid[ny * size + nx];
									if (!lockedRegions.Contains(neighborId)) // Kilitli şekli bozma!
									{
										level.RegionGrid[y * size + x] = neighborId;
										changed = true;
										break;
									}
								}
							}
						}
					}
				}
			}

			// 2. Aşama (Soft Lock): Eğer hücre sadece ve sadece senin çizdiğin şekillerin arasına sıkıştıysa, 
			// mecburen şekillerden birine bağla (Oyunun çökmemesi veya siyah ekran kalmaması için)
			for (int x = 0; x < size; x++)
			{
				for (int y = 0; y < size; y++)
				{
					if (level.RegionGrid[y * size + x] == -1)
					{
						for (int i = 0; i < 4; i++)
						{
							int nx = x + dx[i];
							int ny = y + dy[i];
							if (nx >= 0 && nx < size && ny >= 0 && ny < size && level.RegionGrid[ny * size + nx] != -1)
							{
								level.RegionGrid[y * size + x] = level.RegionGrid[ny * size + nx];
								break;
							}
						}
					}
				}
			}
		}

		private static List<Vector2Int> PlaceValidQueens(int size, System.Random rng)
		{
			List<Vector2Int> queens = new List<Vector2Int>();
			SolveNQueens(0, size, queens, rng);
			return queens;
		}

		private static bool SolveNQueens(int row, int size, List<Vector2Int> queens, System.Random rng)
		{
			if (row == size) return true;

			List<int> cols = new List<int>();
			for (int i = 0; i < size; i++) cols.Add(i);
			ShuffleList(cols, rng);

			foreach (int col in cols)
			{
				if (IsSafe(row, col, queens))
				{
					queens.Add(new Vector2Int(col, row));

					if (SolveNQueens(row + 1, size, queens, rng))
						return true;

					queens.RemoveAt(queens.Count - 1);
				}
			}
			return false;
		}

		private static bool IsSafe(int row, int col, List<Vector2Int> queens)
		{
			foreach (var q in queens)
			{
				if (q.x == col) return false;
				if (Mathf.Abs(q.x - col) <= 1 && Mathf.Abs(q.y - row) <= 1) return false;
			}
			return true;
		}

		private static void ShuffleList<T>(List<T> list, System.Random rng)
		{
			for (int i = list.Count - 1; i > 0; i--)
			{
				int randomIndex = rng.Next(0, i + 1);
				T temp = list[i];
				list[i] = list[randomIndex];
				list[randomIndex] = temp;
			}
		}

		public static bool AreRegionsContiguous(LevelData levelData)
		{
			var bp = new LevelBlueprint(levelData.gridSize);
			System.Array.Copy(levelData.regionGrid, bp.RegionGrid, bp.RegionGrid.Length);
			return AreRegionsContiguous(bp);
		}

		public static bool AreRegionsContiguous(LevelBlueprint level)
		{
			int size = level.GridSize;
			int numRegions = size;

			for (int i = 0; i < numRegions; i++)
			{
				int totalCells = 0;
				Vector2Int startCell = new Vector2Int(-1, -1);

				for (int y = 0; y < size; y++)
				{
					for (int x = 0; x < size; x++)
					{
						if (level.RegionGrid[y * size + x] == i)
						{
							totalCells++;
							if (startCell.x == -1) startCell = new Vector2Int(x, y);
						}
					}
				}

				if (totalCells == 0) continue;

				int connectedCells = 0;
				bool[] visited = new bool[size * size];
				Queue<Vector2Int> queue = new Queue<Vector2Int>();

				queue.Enqueue(startCell);
				visited[startCell.y * size + startCell.x] = true;

				Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

				while (queue.Count > 0)
				{
					Vector2Int current = queue.Dequeue();
					connectedCells++;

					foreach (var dir in dirs)
					{
						Vector2Int neighbor = current + dir;
						if (neighbor.x >= 0 && neighbor.x < size && neighbor.y >= 0 && neighbor.y < size)
						{
							int nIdx = neighbor.y * size + neighbor.x;
							if (!visited[nIdx] && level.RegionGrid[nIdx] == i)
							{
								visited[nIdx] = true;
								queue.Enqueue(neighbor);
							}
						}
					}
				}

				if (connectedCells != totalCells) return false;
			}

			return true;
		}

		public static bool TryRepairToUnique(LevelBlueprint bp, System.Random rng, int maxRepairSteps = 10)
		{
			if (bp == null || bp.GridSize <= 0 || bp.RegionGrid == null || bp.SolutionQueens == null)
				return false;

			int size = bp.GridSize;
			HashSet<Vector2Int> seedSet = new HashSet<Vector2Int>(bp.SolutionQueens);
			Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

			for (int step = 0; step < maxRepairSteps; step++)
			{
				int count = HumanLogicSolver.FindUpToTwoSolutions(bp, out var sol1, out var sol2);
				if (count == 1 && sol1 != null)
				{
					bp.SolutionQueens = sol1;
					return true;
				}
				if (count != 2 || sol2 == null)
					return false;

				List<Vector2Int> candidates = new List<Vector2Int>();
				for (int i = 0; i < sol2.Count; i++)
				{
					if (!seedSet.Contains(sol2[i]))
						candidates.Add(sol2[i]);
				}
				if (sol1 != null)
				{
					for (int i = 0; i < sol1.Count; i++)
					{
						if (!seedSet.Contains(sol1[i]) && !candidates.Contains(sol1[i]))
							candidates.Add(sol1[i]);
					}
				}
				ShuffleList(candidates, rng);

				bool madeProgress = false;
				for (int c = 0; c < candidates.Count && !madeProgress; c++)
				{
					Vector2Int p = candidates[c];
					int idx = p.y * size + p.x;
					int oldReg = bp.RegionGrid[idx];

					List<int> neighborRegs = new List<int>(4);
					foreach (var d in dirs)
					{
						int nx = p.x + d.x;
						int ny = p.y + d.y;
						if (nx >= 0 && nx < size && ny >= 0 && ny < size)
						{
							int nr = bp.RegionGrid[ny * size + nx];
							if (nr != oldReg && !neighborRegs.Contains(nr))
								neighborRegs.Add(nr);
						}
					}
					ShuffleList(neighborRegs, rng);

					foreach (int newReg in neighborRegs)
					{
						bp.RegionGrid[idx] = newReg;
						if (!AreRegionsContiguous(bp))
						{
							bp.RegionGrid[idx] = oldReg;
							continue;
						}

						int afterCount = HumanLogicSolver.FindUpToTwoSolutions(bp, out var nSol1, out _);
						if (afterCount == 1 && nSol1 != null)
						{
							bp.SolutionQueens = nSol1;
							return true;
						}
						if (afterCount == 2)
						{
							madeProgress = true;
							break;
						}
						bp.RegionGrid[idx] = oldReg;
					}
				}

				if (!madeProgress) break;
			}

			int finalCount = HumanLogicSolver.FindUpToTwoSolutions(bp, out var finalSol, out _);
			if (finalCount == 1 && finalSol != null)
			{
				bp.SolutionQueens = finalSol;
				return true;
			}
			return false;
		}
	}
}