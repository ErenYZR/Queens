using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Queens.Data;
using UnityEngine;

namespace Queens.Generation
{
	/// <summary>
	/// Single Responsibility: Arka plan thread'inde (Task.Run) bölüm üretip havuzda hazır tutar.
	/// </summary>
	public class LevelPoolManager
	{
		private readonly Queue<LevelData> _pool = new Queue<LevelData>();
		private readonly int _targetPoolSize;
		private CancellationTokenSource _cts;

		public int Count => _pool.Count;

		public LevelPoolManager(int targetPoolSize = 3)
		{
			_targetPoolSize = targetPoolSize;
		}

		public void SeedFromDiskCache(int boardSize)
		{
			var cached = SessionSaveService.GetCachedQueensList(boardSize);
			if (cached == null || cached.Count == 0) return;

			for (int i = 0; i < cached.Count && _pool.Count < _targetPoolSize; i++)
			{
				var c = cached[i];
				if (c == null || c.regionGrid == null || c.regionGrid.Length != boardSize * boardSize)
					continue;

				LevelBlueprint bpCheck = new LevelBlueprint(c.boardSize);
				Array.Copy(c.regionGrid, bpCheck.RegionGrid, c.regionGrid.Length);
				if (HumanLogicSolver.FindUpToTwoSolutions(bpCheck, out var verifiedSol, out _) != 1 ||
					!HumanLogicSolver.IsSolvableWithoutGuessing(bpCheck) ||
					!LevelGenerator.AreRegionsContiguous(bpCheck))
					continue;

				LevelData ld = ScriptableObject.CreateInstance<LevelData>();
				ld.gridSize = c.boardSize;
				ld.regionGrid = (int[])c.regionGrid.Clone();
				ld.solutionQueens = verifiedSol ?? new List<Vector2Int>(c.solutionQueens);
				_pool.Enqueue(ld);
			}
		}

		public bool TryDequeue(out LevelData level)
		{
			if (_pool.Count > 0)
			{
				level = _pool.Dequeue();
				if (level != null)
				{
					var cached = SessionSaveService.GetCachedQueensList(level.gridSize);
					if (cached != null && cached.Count > 0)
					{
						cached.RemoveAt(0);
						SessionSaveService.Save();
					}
				}
				return true;
			}
			level = null;
			return false;
		}

		public void StartPreGeneration(LevelConfig config, Action onLevelAdded)
		{
			StopPreGeneration();
			_cts = new CancellationTokenSource();

			// Main Thread'de ScriptableObject verisini saf C# isteğine kopyala
			GenerationRequest request = LevelGenerator.CreateRequest(config);
			_ = PreGenerateLoopAsync(request, onLevelAdded, _cts.Token);
		}

		public void StopPreGeneration()
		{
			if (_cts != null)
			{
				_cts.Cancel();
				_cts.Dispose();
				_cts = null;
			}
		}

		private async Task PreGenerateLoopAsync(GenerationRequest request, Action onLevelAdded, CancellationToken token)
		{
			try
			{
				while (!token.IsCancellationRequested)
				{
					if (_pool.Count < _targetPoolSize)
					{
						// Ağır üretimi başka CPU çekirdeğine (Background Thread) gönder
						LevelBlueprint bp = await Task.Run(() => GenerateOneValidBlueprint(request, token), token);

						if (token.IsCancellationRequested) break;

						if (bp != null)
						{
							// await sonrası otomatik olarak Main Thread'deyiz -> ScriptableObject oluşturabiliriz
							LevelData readyLevel = LevelGenerator.ToLevelData(bp);
							_pool.Enqueue(readyLevel);

							var cached = SessionSaveService.GetCachedQueensList(bp.GridSize);
							if (cached != null && cached.Count < _targetPoolSize)
							{
								cached.Add(new CachedQueensLevel
								{
									boardSize = bp.GridSize,
									regionGrid = (int[])bp.RegionGrid.Clone(),
									solutionQueens = new List<Vector2Int>(bp.SolutionQueens)
								});
								SessionSaveService.Save();
							}

							onLevelAdded?.Invoke();
						}
					}
					else
					{
						await Task.Delay(100, token);
					}
				}
			}
			catch (OperationCanceledException)
			{
				// Menüye dönüldüğünde veya oyun kapandığında beklenen normal iptal
			}
			catch (Exception ex)
			{
				Debug.LogError($"[LevelPoolManager] Arka plan üretim hatası: {ex}");
			}
		}

		private static LevelBlueprint GenerateOneValidBlueprint(GenerationRequest request, CancellationToken token)
		{
			// Her thread kendi yerel System.Random örneğini kullanır (Race Condition yok!)
			System.Random rng = new System.Random(Guid.NewGuid().GetHashCode());

			while (!token.IsCancellationRequested)
			{
				LevelBlueprint temp = LevelGenerator.GenerateBlueprintWithShapes(request, rng);
				if ((HumanLogicSolver.HasUniqueSolution(temp) || LevelGenerator.TryRepairToUnique(temp, rng)) &&
					HumanLogicSolver.IsSolvableWithoutGuessing(temp) &&
					LevelGenerator.AreRegionsContiguous(temp))
				{
					return temp;
				}
			}

			return null;
		}

		public static LevelData GenerateImmediate(LevelConfig config, QueensDifficulty difficulty = QueensDifficulty.Medium)
		{
			GenerationRequest request = LevelGenerator.CreateRequest(config);
			System.Random rng = new System.Random(Guid.NewGuid().GetHashCode());

			for (int i = 0; i < 2500; i++)
			{
				LevelBlueprint temp = LevelGenerator.GenerateBlueprintWithShapes(request, rng);
				if ((HumanLogicSolver.HasUniqueSolution(temp) || LevelGenerator.TryRepairToUnique(temp, rng)) &&
					HumanLogicSolver.IsSolvableForDifficulty(temp, difficulty) &&
					LevelGenerator.AreRegionsContiguous(temp))
				{
					return LevelGenerator.ToLevelData(temp);
				}
			}

			for (int i = 0; i < 2000; i++)
			{
				LevelBlueprint temp = LevelGenerator.GenerateBlueprintWithShapes(request, rng);
				if ((HumanLogicSolver.HasUniqueSolution(temp) || LevelGenerator.TryRepairToUnique(temp, rng)) &&
					HumanLogicSolver.IsSolvableWithoutGuessing(temp) &&
					LevelGenerator.AreRegionsContiguous(temp))
				{
					return LevelGenerator.ToLevelData(temp);
				}
			}

			// Tek çözümlü harita bulunana kadar arayış (doğrulamasız harita asla döndürülmez)
			while (true)
			{
				LevelBlueprint temp = LevelGenerator.GenerateBlueprintWithShapes(request, rng);
				if ((HumanLogicSolver.HasUniqueSolution(temp) || LevelGenerator.TryRepairToUnique(temp, rng)) &&
					LevelGenerator.AreRegionsContiguous(temp))
				{
					return LevelGenerator.ToLevelData(temp);
				}
			}
		}

		public static LevelData GenerateDeterministic(LevelConfig config, int seed, QueensDifficulty difficulty = QueensDifficulty.Medium)
		{
			GenerationRequest request = LevelGenerator.CreateRequest(config);
			System.Random rng = new System.Random(seed);

			for (int i = 0; i < 2500; i++)
			{
				LevelBlueprint temp = LevelGenerator.GenerateBlueprintWithShapes(request, rng);
				if ((HumanLogicSolver.HasUniqueSolution(temp) || LevelGenerator.TryRepairToUnique(temp, rng)) &&
					HumanLogicSolver.IsSolvableForDifficulty(temp, difficulty) &&
					LevelGenerator.AreRegionsContiguous(temp))
				{
					return LevelGenerator.ToLevelData(temp);
				}
			}

			for (int i = 0; i < 2000; i++)
			{
				LevelBlueprint temp = LevelGenerator.GenerateBlueprintWithShapes(request, rng);
				if ((HumanLogicSolver.HasUniqueSolution(temp) || LevelGenerator.TryRepairToUnique(temp, rng)) &&
					HumanLogicSolver.IsSolvableWithoutGuessing(temp) &&
					LevelGenerator.AreRegionsContiguous(temp))
				{
					return LevelGenerator.ToLevelData(temp);
				}
			}

			// Yedek: kesin tek çözümlü olana kadar deterministik tohumla ara
			while (true)
			{
				LevelBlueprint temp = LevelGenerator.GenerateBlueprintWithShapes(request, rng);
				if ((HumanLogicSolver.HasUniqueSolution(temp) || LevelGenerator.TryRepairToUnique(temp, rng)) &&
					LevelGenerator.AreRegionsContiguous(temp))
				{
					return LevelGenerator.ToLevelData(temp);
				}
			}
		}

		public void Clear()
		{
			StopPreGeneration();

			while (_pool.Count > 0)
			{
				LevelData level = _pool.Dequeue();
				if (level != null)
				{
					UnityEngine.Object.Destroy(level);
				}
			}
		}
	}
}
