using System.Collections.Generic;
using UnityEngine;

namespace Queens.Data
{
	[CreateAssetMenu(fileName = "Level_01", menuName = "Queens/Level Data")]
	public class LevelData : ScriptableObject
	{
		[Header("Board Settings")]
		[Min(4)]
		public int gridSize = 8;

		[Header("Region Mapping")]
		[Tooltip("Soldan saða, aþaðýdan yukarýya doðru her hücrenin Bölge ID'sini tutar.")]
		public int[] regionGrid;

		public List<Vector2Int> solutionQueens = new List<Vector2Int>();

		// X ve Y koordinatýný tek boyutlu dizi indeksine çeviren yardýmcý metod
		public int GetRegionId(int x, int y)
		{
			if (x < 0 || x >= gridSize || y < 0 || y >= gridSize)
				return -1;

			return regionGrid[y * gridSize + x];
		}

		private void OnValidate()
		{
			// Olmasý gereken toplam hücre sayýsý
			int requiredSize = gridSize * gridSize;

			// Eðer dizi boþsa veya boyutu gridSize ile uyuþmuyorsa otomatik düzelt
			if (regionGrid == null || regionGrid.Length != requiredSize)
			{
				int[] newGrid = new int[requiredSize];

				// Eðer önceden girilmiþ veriler varsa onlarý kaybetmemek için yeni diziye kopyala
				if (regionGrid != null)
				{
					for (int i = 0; i < Mathf.Min(regionGrid.Length, requiredSize); i++)
					{
						newGrid[i] = regionGrid[i];
					}
				}
				regionGrid = newGrid;
			}
		}
	}
}