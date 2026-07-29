using UnityEngine;

namespace Queens.Data
{
	[CreateAssetMenu(fileName = "NewLevelConfig", menuName = "Queens/Level Config")]
	public class LevelConfig : ScriptableObject
	{
		[Header("Genel Ayarlar")]
		public string modeName = "6x6 Klasik Mod";
		public int boardSize = 6;

		[Header("Tuzak (Þablon) Ayarlarý")]
		public ShapePool shapePool; // Bu boyutta hangi þekil havuzu kullanýlacak?
		public int minShapesToInject = 1; // Haritaya en az kaç özel þekil konulacak?
		public int maxShapesToInject = 3; // Haritaya en fazla kaç özel þekil konulacak?
	}
}