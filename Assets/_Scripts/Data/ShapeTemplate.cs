using UnityEngine;
using System.Collections.Generic;

namespace Queens.Data
{
	[System.Serializable]
	public class ShapeTemplate
	{
		public int gridSize = 5;
		[HideInInspector]
		public bool[] grid = new bool[25];

		[Range(1, 100)]
		public int spawnWeight = 50;

		// KENDÝ KENDÝNÝ TAMÝR EDEN KONTROL SÝSTEMÝ
		public void ValidateGrid()
		{
			if (gridSize < 3) gridSize = 5; // Güvenlik sýnýrý

			if (grid == null || grid.Length != gridSize * gridSize)
			{
				bool[] newGrid = new bool[gridSize * gridSize];
				if (grid != null)
				{
					// Eski dizinin gerçek boyutunu bul
					int oldSize = Mathf.FloorToInt(Mathf.Sqrt(grid.Length));
					int minSize = Mathf.Min(oldSize, gridSize);

					for (int y = 0; y < minSize; y++)
					{
						for (int x = 0; x < minSize; x++)
						{
							newGrid[y * gridSize + x] = grid[y * oldSize + x];
						}
					}
				}
				grid = newGrid;
			}
		}

		public void ResizeGrid(int newSize)
		{
			gridSize = newSize;
			ValidateGrid();
		}

		public List<Vector2Int> GetOffsets()
		{
			ValidateGrid(); // Okumadan önce her ihtimale karþý doðrula

			List<Vector2Int> offsets = new List<Vector2Int>();
			Vector2Int? anchor = null;

			for (int y = 0; y < gridSize; y++)
			{
				for (int x = 0; x < gridSize; x++)
				{
					if (grid[y * gridSize + x])
					{
						if (anchor == null) anchor = new Vector2Int(x, y);
						offsets.Add(new Vector2Int(x - anchor.Value.x, y - anchor.Value.y));
					}
				}
			}
			return offsets;
		}
	}

	[CreateAssetMenu(fileName = "NewShapePool", menuName = "Queens/Shape Pool")]
	public class ShapePool : ScriptableObject
	{
		public string targetSizeName = "Örn: 6x6 Havuzu";
		public List<ShapeTemplate> shapes = new List<ShapeTemplate>();
	}
}