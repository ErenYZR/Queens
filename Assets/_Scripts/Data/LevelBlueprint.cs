using System.Collections.Generic;
using UnityEngine;

namespace Queens.Generation
{
	/// <summary>
	/// Thread-safe saf C# veri taşıyıcısı.
	/// Background Thread'de ScriptableObject (LevelData) üretilemeyeceği için önce bu üretilir,
	/// ardından Main Thread'de LevelData'ya dönüştürülür.
	/// </summary>
	public class LevelBlueprint
	{
		public int GridSize;
		public int[] RegionGrid;
		public List<Vector2Int> SolutionQueens;

		public LevelBlueprint(int size)
		{
			GridSize = size;
			RegionGrid = new int[size * size];
			for (int i = 0; i < RegionGrid.Length; i++)
				RegionGrid[i] = -1;

			SolutionQueens = new List<Vector2Int>(size);
		}

		public int GetRegionId(int x, int y)
		{
			if (x < 0 || x >= GridSize || y < 0 || y >= GridSize)
				return -1;

			return RegionGrid[y * GridSize + x];
		}
	}

	/// <summary>
	/// Main Thread'de LevelConfig/ShapePool'dan kopyalanan thread-safe üretim isteği.
	/// </summary>
	public class GenerationRequest
	{
		public int BoardSize;
		public int MinShapesToInject;
		public int MaxShapesToInject;
		public List<ShapeEntry> Shapes = new List<ShapeEntry>();
	}

	public class ShapeEntry
	{
		public int SpawnWeight;
		public List<Vector2Int> Offsets;
	}
}
