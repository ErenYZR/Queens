#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Queens.EditorTools
{
	public static class FontSetupTool
	{
		[MenuItem("Queens/Apply Modern Font")]
		public static void ApplyModernFont()
		{
			const string ttfPath = "Assets/Fonts/ModernUI-Bold.ttf";
			const string sdfPath = "Assets/Fonts/ModernUI-Bold SDF.asset";

			Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
			if (sourceFont == null)
			{
				Debug.LogError($"Font bulunamadı: {ttfPath}");
				return;
			}

			TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
			if (fontAsset == null)
			{
				fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
				AssetDatabase.CreateAsset(fontAsset, sdfPath);

				if (fontAsset.atlasTexture != null)
					AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);

				if (fontAsset.material != null)
					AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

				AssetDatabase.SaveAssets();
				AssetDatabase.Refresh();
			}

			TextMeshProUGUI[] allTexts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			int updatedCount = 0;

			foreach (var tmp in allTexts)
			{
				Undo.RecordObject(tmp, "Apply Modern Font");
				tmp.font = fontAsset;
				EditorUtility.SetDirty(tmp);
				updatedCount++;
			}

			EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
			Debug.Log($"<color=green>Modern font ({sdfPath}) sahnedeki {updatedCount} metne uygulandı! Sahneyi Ctrl+S ile kaydedebilirsin.</color>");
		}
	}
}
#endif
