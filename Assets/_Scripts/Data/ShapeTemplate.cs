using UnityEngine;
using System.Collections.Generic;

namespace Queens.Data
{
	[System.Serializable]
	public class ShapeTemplate
	{
		public int gridSize = 6; // Varsayýlan boyut
		[HideInInspector]
		public bool[] grid = new bool[25];

		[Range(1, 100)]
		public int spawnWeight = 50;

		public List<Vector2Int> GetOffsets()
		{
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

		// Grid boyutu Inspector'dan deðiþtirildiðinde çalýþýr
		public void ResizeGrid(int newSize)
		{
			bool[] newGrid = new bool[newSize * newSize];
			int minSize = Mathf.Min(gridSize, newSize);

			// Eski verileri taþý (sol üst köþeye hizalý þekilde)
			for (int y = 0; y < minSize; y++)
			{
				for (int x = 0; x < minSize; x++)
				{
					newGrid[y * newSize + x] = grid[y * gridSize + x];
				}
			}
			grid = newGrid;
			gridSize = newSize;
		}
	}

	[CreateAssetMenu(fileName = "NewShapePool", menuName = "Queens/Shape Pool")]
	public class ShapePool : ScriptableObject
	{
		public string targetSizeName = "Örn: 6x6 Havuzu";
		public List<ShapeTemplate> shapes = new List<ShapeTemplate>();
	}
}