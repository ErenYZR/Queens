using System.Collections.Generic;
using UnityEngine;
using Queens.Data;

namespace Queens.Generation
{
	public static class LevelGenerator
	{
		// Sonsuz mod için rastgele, kurallara uygun bir bölüm üretir
		// Sonsuz mod için rastgele, kurallara uygun ve çözülebilir bir bölüm üretir
		public static LevelData GenerateRandomLevel(int size)
		{
			int maxAttempts = 1500; // Sonsuz döngüyü önlemek için güvenlik sýnýrý
			int attempts = 0;

			while (attempts < maxAttempts)
			{
				attempts++;
				LevelData newLevel = ScriptableObject.CreateInstance<LevelData>();
				newLevel.gridSize = size;
				newLevel.regionGrid = new int[size * size];

				for (int i = 0; i < newLevel.regionGrid.Length; i++)
					newLevel.regionGrid[i] = -1;

				// 1. Kusursuz tohumlarý yerleþtir (N-Queens Backtracking)
				List<Vector2Int> seeds = PlaceValidQueens(size);

				// 2. Bölgeleri büyüt (Voronoi)
				ExpandRegionsBalanced(newLevel, seeds);

				// 3. KALÝTE KONTROL: Bot bu haritayý tahmin etmeden çözebiliyor mu?
				if (HumanLogicSolver.IsSolvableWithoutGuessing(newLevel))
				{
					Debug.Log($"Mükemmel seviye {attempts}. denemede üretildi!");
					return newLevel;
				}

				// Çözülemiyorsa hafýzadan temizle ve döngü baþtan baþlasýn
				Object.DestroyImmediate(newLevel);
			}

			Debug.LogError("Çok fazla deneme yapýldý ancak kusursuz harita bulunamadý.");
			return null;
		}

		private static List<Vector2Int> PlaceValidQueens(int size)
		{
			List<Vector2Int> queens = new List<Vector2Int>();
			SolveNQueens(0, size, queens);
			return queens;
		}

		private static void ExpandRegionsBalanced(LevelData level, List<Vector2Int> seeds)
		{
			int size = level.gridSize;
			List<Vector2Int>[] regions = new List<Vector2Int>[size];

			for (int i = 0; i < size; i++)
			{
				regions[i] = new List<Vector2Int> { seeds[i] };
				level.regionGrid[seeds[i].y * size + seeds[i].x] = i;
			}

			int unassigned = size * size - size;
			Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

			while (unassigned > 0)
			{
				int smallestSize = int.MaxValue;
				int chosenRegion = -1;
				List<Vector2Int> possibleExpansions = new List<Vector2Int>();
				bool anyGrew = false;

				// Bölge büyüme sýrasýný her adýmda karýþtýr
				List<int> regOrder = new List<int>();
				for (int i = 0; i < size; i++) regOrder.Add(i);
				ShuffleList(regOrder);

				foreach (int i in regOrder)
				{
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

				// Eðer hiçbir bölge geniþleyemiyorsa (arada sýkýþan hücreler kaldýysa) döngüyü kýr
				if (!anyGrew) break;
			}

			// Sýkýþýp boþ (-1) kalan hücreleri zorla en yakýn komþusuna baðla
			FixTrappedCells(level, size);
		}

		private static void FixTrappedCells(LevelData level, int size)
		{
			bool changed = true;
			int[] dx = { 0, 0, 1, -1 };
			int[] dy = { 1, -1, 0, 0 };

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
									level.regionGrid[y * size + x] = level.regionGrid[ny * size + nx];
									changed = true;
									break;
								}
							}
						}
					}
				}
			}
		}

		// --- YENÝ HÝBRÝT JENERATÖR (SHATTER & MERGE) ---
		private static void ExpandRegionsShatterAndMerge(LevelData level, List<Vector2Int> queens)
		{
			int size = level.gridSize;
			int targetRegions = size; // Olmasý gereken gerçek bölge sayýsý
			int numMicroRegions = size * 3; // Haritayý 3 katý fazla minik parçaya bölüyoruz

			// 1. GERÇEK VE SAHTE TOHUMLARI HAZIRLA
			List<Vector2Int> allSeeds = new List<Vector2Int>(queens); // Ýlk tohumlar her zaman GERÇEK Kraliçelerdir
			int safeCounter = 0;

			while (allSeeds.Count < numMicroRegions && safeCounter < 1000)
			{
				safeCounter++;
				Vector2Int rnd = new Vector2Int(Random.Range(0, size), Random.Range(0, size));
				if (!allSeeds.Contains(rnd)) allSeeds.Add(rnd);
			}

			// 2. PARÇALA (SHATTER): Tahtayý bu 24 minik tohuma göre dengeli böl
			// Not: Halihazýrda yazdýðýmýz ExpandRegionsBalanced metodunu kullanýyoruz.
			ExpandRegionsBalanced(level, allSeeds);

			// 3. BÝRLEÞTÝR (MERGE): Sahte bölgeleri (ID'si targetRegions'dan büyük olanlarý) Gerçek bölgelere yedir.
			bool merging = true;
			while (merging)
			{
				merging = false;
				for (int y = 0; y < size; y++)
				{
					for (int x = 0; x < size; x++)
					{
						int currentId = level.regionGrid[y * size + x];

						// Eðer bu hücre SAHTE bir bölgeye aitse
						if (currentId >= targetRegions)
						{
							// Etrafýnda "GERÇEK" bir komþu var mý diye bak
							List<int> validNeighbors = new List<int>();
							Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

							foreach (var d in dirs)
							{
								int nx = x + d.x, ny = y + d.y;
								if (nx >= 0 && nx < size && ny >= 0 && ny < size)
								{
									int neighborId = level.regionGrid[ny * size + nx];
									// Komþu bölge GERÇEK mi?
									if (neighborId < targetRegions && !validNeighbors.Contains(neighborId))
									{
										validNeighbors.Add(neighborId);
									}
								}
							}

							// Eðer etrafýnda gerçek bir bölge bulduysa, bütün sahte bloðu ona yapýþtýr!
							if (validNeighbors.Count > 0)
							{
								// Rastgele bir gerçek komþu seç (Burasý þekillerin o girintili çýkýntýlý yapýsýný oluþturur)
								int chosenRealId = validNeighbors[Random.Range(0, validNeighbors.Count)];

								// O sahte ID'ye sahip TÜM hücreleri, yeni Gerçek ID'ye çevir
								for (int i = 0; i < size * size; i++)
								{
									if (level.regionGrid[i] == currentId)
										level.regionGrid[i] = chosenRealId;
								}
								merging = true; // Haritada deðiþiklik yaptýk, döngü baþtan kontrol etsin
							}
						}
					}
				}
			}
		}

		public static LevelData GenerateRawLevel(int size)
		{
			LevelData newLevel = ScriptableObject.CreateInstance<LevelData>();
			newLevel.gridSize = size;
			newLevel.regionGrid = new int[size * size];

			for (int i = 0; i < newLevel.regionGrid.Length; i++)
				newLevel.regionGrid[i] = -1;

			List<Vector2Int> seeds = PlaceValidQueens(size);

			ExpandRegionsShatterAndMerge(newLevel, seeds);

			return newLevel;
		}

		private static bool SolveNQueens(int row, int size, List<Vector2Int> queens)
		{
			// Temel Durum (Base Case): Eðer tahtanýn dýþýna taþtýysak (tüm satýrlar dolduysa) çözüm bulunmuþtur
			if (row == size) return true;

			// Her seferinde tamamen farklý bir bulmaca üretmek için sütunlarý sýrayla deðil, rastgele deniyoruz
			List<int> cols = new List<int>();
			for (int i = 0; i < size; i++) cols.Add(i);
			ShuffleList(cols); // Mevcut ShuffleArray metoduna benzer bir List versiyonu eklemeliyiz

			foreach (int col in cols)
			{
				if (IsSafe(row, col, queens))
				{
					// Güvenliyse Kraliçeyi yerleþtir
					queens.Add(new Vector2Int(col, row));

					// Bir sonraki satýr için kendini çaðýr (Recursive)
					if (SolveNQueens(row + 1, size, queens))
						return true;

					// Çýkmaz sokaða girildiyse (alt satýrlarda çözüm bulunamadýysa) geri adým at (Backtrack)
					queens.RemoveAt(queens.Count - 1);
				}
			}

			return false; // Bu konfigürasyonla hiçbir çözüm bulunamadý, bir üst satýra dön
		}


		private static bool IsSafe(int row, int col, List<Vector2Int> queens)
		{
			foreach (var q in queens)
			{
				// Ayný sütunda mý? (Satýra bakmýyoruz çünkü döngü zaten satýr satýr iniyor)
				if (q.x == col) return false;

				if (Mathf.Abs(q.x - col) <= 1 && Mathf.Abs(q.y - row) <= 1) return false;
			}
			return true;
		}

		// Algoritmaya organik bir his vermek için yön karýþtýrýcý
		private static void ShuffleArray(Vector2Int[] array)
		{
			for (int i = array.Length - 1; i > 0; i--)
			{
				int randomIndex = Random.Range(0, i + 1);
				Vector2Int temp = array[i];
				array[i] = array[randomIndex];
				array[randomIndex] = temp;
			}
		}

		private static void ShuffleList(List<int> list)
		{
			for (int i = list.Count - 1; i > 0; i--)
			{
				int randomIndex = Random.Range(0, i + 1);
				int temp = list[i];
				list[i] = list[randomIndex];
				list[randomIndex] = temp;
			}
		}
	}
}