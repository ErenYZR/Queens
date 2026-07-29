#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using Queens.Data;

namespace Queens.EditorScripts
{
	[CustomEditor(typeof(ShapePool))]
	public class ShapePoolEditor : Editor
	{
		public override void OnInspectorGUI()
		{
			ShapePool pool = (ShapePool)target;

			pool.targetSizeName = EditorGUILayout.TextField("Havuz Adý:", pool.targetSizeName);
			EditorGUILayout.Space();

			for (int i = 0; i < pool.shapes.Count; i++)
			{
				// ÇÝZÝMDEN ÖNCE GÜVENLÝK KONTROLÜ (Hatanýn çözüm noktasý)
				pool.shapes[i].ValidateGrid();

				EditorGUILayout.BeginVertical("box");

				EditorGUILayout.BeginHorizontal();
				EditorGUILayout.LabelField($"Þekil {i + 1}", EditorStyles.boldLabel);
				pool.shapes[i].spawnWeight = EditorGUILayout.IntSlider("Aðýrlýk", pool.shapes[i].spawnWeight, 1, 100);
				if (GUILayout.Button("Sil", GUILayout.Width(50)))
				{
					pool.shapes.RemoveAt(i);
					break;
				}
				EditorGUILayout.EndHorizontal();

				EditorGUILayout.BeginHorizontal();
				EditorGUILayout.LabelField("Palet Boyutu:", GUILayout.Width(80));
				int newSize = EditorGUILayout.IntSlider(pool.shapes[i].gridSize, 3, 11);
				if (newSize != pool.shapes[i].gridSize)
				{
					pool.shapes[i].ResizeGrid(newSize);
				}
				EditorGUILayout.EndHorizontal();
				EditorGUILayout.Space();

				DrawGrid(pool.shapes[i]);

				EditorGUILayout.EndVertical();
				EditorGUILayout.Space();
			}

			if (GUILayout.Button("+ Yeni Þekil Ekle", GUILayout.Height(30)))
			{
				ShapeTemplate newShape = new ShapeTemplate();
				newShape.ValidateGrid(); // Yeni þekli de temiz baþlat
				pool.shapes.Add(newShape);
			}

			if (GUI.changed)
			{
				EditorUtility.SetDirty(pool);
			}
		}

		private void DrawGrid(ShapeTemplate shape)
		{
			int size = shape.gridSize;
			for (int y = 0; y < size; y++)
			{
				EditorGUILayout.BeginHorizontal();
				GUILayout.FlexibleSpace();
				for (int x = 0; x < size; x++)
				{
					int index = y * size + x;

					Color originalColor = GUI.backgroundColor;
					GUI.backgroundColor = shape.grid[index] ? Color.green : Color.gray;

					if (GUILayout.Button("", GUILayout.Width(25), GUILayout.Height(25)))
					{
						shape.grid[index] = !shape.grid[index];
					}

					GUI.backgroundColor = originalColor;
				}
				GUILayout.FlexibleSpace();
				EditorGUILayout.EndHorizontal();
			}
		}
	}
}
#endif