using System.Collections.Generic;
using UnityEngine;
using Queens.Data;

namespace Queens.Generation
{
	public static class LevelGenerator
	{
		public static LevelData GenerateLevelWithShapes(LevelConfig config)
		{
			int size = config.boardSize;
			LevelData newLevel = ScriptableObject.CreateInstance<LevelData>();
			newLevel.gridSize = size;
			newLevel.regionGrid = new int[size * size];

			for (int i = 0; i < newLevel.regionGrid.Length; i++)
				newLevel.regionGrid[i] = -1;

			// ADIM 1: Tohumlarý yerleþtir
			List<Vector2Int> queens = PlaceValidQueens(size);

			// Þekil giydirilen (Kilitli) bölgelerin listesi
			List<int> lockedRegions = new List<int>();

			// ADIM 2 ve 3: Þekilleri çak ve kilitli listesine ekle
			if (config.shapePool != null && config.shapePool.shapes.Count > 0)
			{
				lockedRegions = InjectShapes(newLevel, queens, config);
			}

			// Kalan boþ kraliçeleri kendi rengine boya
			for (int i = 0; i < queens.Count; i++)
			{
				int idx = queens[i].y * size + queens[i].x;
				if (newLevel.regionGrid[idx] == -1)
					newLevel.regionGrid[idx] = i;
			}

			// ADIM 4: Dolgu yap (Ama kilitli bölgelere DOKUNMA)
			FillEmptySpaces(newLevel, size, lockedRegions);

			return newLevel;
		}

		private static List<int> InjectShapes(LevelData level, List<Vector2Int> queens, LevelConfig config)
		{
			int size = level.gridSize;

			// Random.Range integer'da son deðeri dahil etmez, bu yüzden max + 1 yapýyoruz
			int maxShapesToInject = Random.Range(config.minShapesToInject, config.maxShapesToInject + 1);
			ShapePool pool = config.shapePool;

			List<Vector2Int> availableQueens = new List<Vector2Int>(queens);
			List<int> lockedRegionIds = new List<int>();

			int attempts = 0;
			int injectedCount = 0;

			while (injectedCount < maxShapesToInject && availableQueens.Count > 0 && attempts < 50)
			{
				attempts++;

				int qIndex = Random.Range(0, availableQueens.Count);
				Vector2Int targetQueen = availableQueens[qIndex];

				// Aðýrlýða göre seçim yap
				int totalWeight = 0;
				foreach (var s in pool.shapes) totalWeight += s.spawnWeight;

				int randomWeight = Random.Range(0, totalWeight);
				ShapeTemplate selectedShape = null;
				foreach (var s in pool.shapes)
				{
					randomWeight -= s.spawnWeight;
					if (randomWeight <= 0) { selectedShape = s; break; }
				}
				if (selectedShape == null) selectedShape = pool.shapes[pool.shapes.Count - 1];

				List<Vector2Int> offsets = selectedShape.GetOffsets();
				if (offsets.Count == 0) continue;

				List<Vector2Int> shuffledOffsets = new List<Vector2Int>(offsets);
				ShuffleList(shuffledOffsets);

				bool placed = false;

				foreach (var anchorOffset in shuffledOffsets)
				{
					Vector2Int boardOrigin = targetQueen - anchorOffset;
					bool isValid = true;
					List<Vector2Int> finalPositions = new List<Vector2Int>();

					foreach (var offset in offsets)
					{
						Vector2Int pos = boardOrigin + offset;

						// Sýnýr kontrolü (Haritadan dýþarý taþýyor mu?)
						if (pos.x < 0 || pos.x >= size || pos.y < 0 || pos.y >= size)
						{ isValid = false; break; }

						// Baþka bir þeklin üstüne biniyor mu?
						if (level.regionGrid[pos.y * size + pos.x] != -1)
						{ isValid = false; break; }

						// Baþka bir Kraliçeyi içine hapsedip yutuyor mu?
						if (pos != targetQueen && queens.Contains(pos))
						{ isValid = false; break; }

						finalPositions.Add(pos);
					}

					if (isValid)
					{
						int regionId = queens.IndexOf(targetQueen);
						foreach (var pos in finalPositions)
						{
							level.regionGrid[pos.y * size + pos.x] = regionId;
						}
						placed = true;
						injectedCount++;
						lockedRegionIds.Add(regionId); // ÞEKLÝ BOZULMAMASI ÝÇÝN KÝLÝTLE
						availableQueens.RemoveAt(qIndex);
						break;
					}
				}

				if (!placed) availableQueens.RemoveAt(qIndex);
			}

			return lockedRegionIds;
		}

		private static void FillEmptySpaces(LevelData level, int size, List<int> lockedRegions)
		{
			List<Vector2Int>[] regions = new List<Vector2Int>[size];
			for (int i = 0; i < size; i++) regions[i] = new List<Vector2Int>();

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					int id = level.regionGrid[y * size + x];
					if (id != -1) regions[id].Add(new Vector2Int(x, y));
				}
			}

			int unassigned = 0;
			foreach (int id in level.regionGrid) if (id == -1) unassigned++;

			Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

			while (unassigned > 0)
			{
				int smallestSize = int.MaxValue;
				int chosenRegion = -1;
				List<Vector2Int> possibleExpansions = new List<Vector2Int>();
				bool anyGrew = false;

				List<int> regOrder = new List<int>();
				for (int i = 0; i < size; i++) regOrder.Add(i);
				ShuffleList(regOrder);

				foreach (int i in regOrder)
				{
					// KRÝTÝK: Eðer bölge KÝLÝTLÝYSE, büyümesine asla izin verme!
					if (lockedRegions.Contains(i)) continue;

					if (regions[i].Count > smallestSize) continue;

					List<Vector2Int> neighbors = new List<Vector2Int>();
					foreach (var cell in regions[i])
					{
						foreach (var dir in dirs)
						{
							Vector2Int n = cell + dir;
							if (n.x >= 0 && n.x < size && n.y >= 0 && n.y < size && level.regionGrid[n.y * size + n.x] == -1)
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
					Vector2Int chosenCell = possibleExpansions[Random.Range(0, possibleExpansions.Count)];
					level.regionGrid[chosenCell.y * size + chosenCell.x] = chosenRegion;
					regions[chosenRegion].Add(chosenCell);
					unassigned--;
					anyGrew = true;
				}

				if (!anyGrew) break;
			}

			FixTrappedCells(level, size, lockedRegions);
		}

		private static void FixTrappedCells(LevelData level, int size, List<int> lockedRegions)
		{
			bool changed = true;
			int[] dx = { 0, 0, 1, -1 };
			int[] dy = { 1, -1, 0, 0 };

			// 1. Aþama: Sýkýþmýþ hücreleri sadece kilitli OLMAYAN organik komþulara baðla
			while (changed)
			{
				changed = false;
				for (int x = 0; x < size; x++)
				{
					for (int y = 0; y < size; y++)
					{
						if (level.regionGrid[y * size + x] == -1)
						{
							for (int i = 0; i < 4; i++)
							{
								int nx = x + dx[i];
								int ny = y + dy[i];
								if (nx >= 0 && nx < size && ny >= 0 && ny < size && level.regionGrid[ny * size + nx] != -1)
								{
									int neighborId = level.regionGrid[ny * size + nx];
									if (!lockedRegions.Contains(neighborId)) // Kilitli þekli bozma!
									{
										level.regionGrid[y * size + x] = neighborId;
										changed = true;
										break;
									}
								}
							}
						}
					}
				}
			}

			// 2. Aþama (Soft Lock): Eðer hücre sadece ve sadece senin çizdiðin þekillerin arasýna sýkýþtýysa, 
			// mecburen þekillerden birine baðla (Oyunun çökmemesi veya siyah ekran kalmamasý için)
			for (int x = 0; x < size; x++)
			{
				for (int y = 0; y < size; y++)
				{
					if (level.regionGrid[y * size + x] == -1)
					{
						for (int i = 0; i < 4; i++)
						{
							int nx = x + dx[i];
							int ny = y + dy[i];
							if (nx >= 0 && nx < size && ny >= 0 && ny < size && level.regionGrid[ny * size + nx] != -1)
							{
								level.regionGrid[y * size + x] = level.regionGrid[ny * size + nx];
								break;
							}
						}
					}
				}
			}
		}

		private static List<Vector2Int> PlaceValidQueens(int size)
		{
			List<Vector2Int> queens = new List<Vector2Int>();
			SolveNQueens(0, size, queens);
			return queens;
		}

		private static bool SolveNQueens(int row, int size, List<Vector2Int> queens)
		{
			if (row == size) return true;

			List<int> cols = new List<int>();
			for (int i = 0; i < size; i++) cols.Add(i);
			ShuffleList(cols);

			foreach (int col in cols)
			{
				if (IsSafe(row, col, queens))
				{
					queens.Add(new Vector2Int(col, row));

					if (SolveNQueens(row + 1, size, queens))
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

		private static void ShuffleList<T>(List<T> list)
		{
			for (int i = list.Count - 1; i > 0; i--)
			{
				int randomIndex = Random.Range(0, i + 1);
				T temp = list[i];
				list[i] = list[randomIndex];
				list[randomIndex] = temp;
			}
		}
	}
}