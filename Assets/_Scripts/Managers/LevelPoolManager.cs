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

		public bool TryDequeue(out LevelData level)
		{
			if (_pool.Count > 0)
			{
				level = _pool.Dequeue();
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
				if (HumanLogicSolver.IsSolvableWithoutGuessing(temp) &&
					LevelGenerator.AreRegionsContiguous(temp))
				{
					return temp;
				}
			}

			return null;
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
