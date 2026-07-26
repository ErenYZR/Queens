using UnityEngine;
using UnityEditor;
using Queens.Data;

namespace Queens.EditorTools
{
	// Bu script'in LevelData objelerini özelleþtireceðini belirtiyoruz
	[CustomEditor(typeof(LevelData))]
	public class LevelDataEditor : Editor
	{
		private int selectedRegionId = 0;

		public override void OnInspectorGUI()
		{
			LevelData data = (LevelData)target;

			// Orijinal deðiþkenleri çiz
			DrawDefaultInspector();

			GUILayout.Space(20);
			GUILayout.Label("Seviye Tasarým Aracý", EditorStyles.boldLabel);

			// Fýrça rengini (Bölge ID) seçeceðimiz slider
			selectedRegionId = EditorGUILayout.IntSlider("Fýrça (Region ID)", selectedRegionId, 0, 10);
			GUILayout.Space(10);

			// Dizinin boyutu doðru deðilse çizimi iptal et (Hata almamak için)
			if (data.regionGrid == null || data.regionGrid.Length != data.gridSize * data.gridSize)
				return;

			// Inspector üzerinde Grid çizimi
			for (int y = 0; y < data.gridSize; y++)
			{
				EditorGUILayout.BeginHorizontal();
				for (int x = 0; x < data.gridSize; x++)
				{
					int index = y * data.gridSize + x;
					int currentRegion = data.regionGrid[index];

					// Butonun arka plan rengini bölgeye göre deðiþtir
					GUI.backgroundColor = GetEditorColor(currentRegion);

					// Grid butonu (Týklanýrsa fýrçadaki ID'yi hücreye atar)
					if (GUILayout.Button(currentRegion.ToString(), GUILayout.Width(40), GUILayout.Height(40)))
					{
						Undo.RecordObject(data, "Bölge Deðiþtirildi"); // Ctrl+Z desteði
						data.regionGrid[index] = selectedRegionId;
						EditorUtility.SetDirty(data); // Deðiþiklikleri kaydetmesi için Unity'yi uyar
					}

					GUI.backgroundColor = Color.white; // Rengi sýfýrla ki diðer menüler bozulmasýn
				}
				EditorGUILayout.EndHorizontal();
			}
		}

		// Editörde ayrýmý görebilmek için rastgele standart renkler
		private Color GetEditorColor(int regionId)
		{
			Color[] colors = { Color.white, Color.red, Color.cyan, Color.green, Color.yellow, new Color(1f, 0.5f, 0f), Color.magenta, Color.gray };
			return colors[regionId % colors.Length];
		}
	}
}