using UnityEngine;

namespace Queens.UI
{
	/// <summary>
	/// Bağlı olduğu RectTransform'un anchor'larını cihazın Screen.safeArea sınırlarına göre
	/// normalize ederek çentik (notch), Dynamic Island ve alt Home çubuğundan korur.
	/// Not: Arka plan (Background) görseline değil, butonları tutan UI panellerine eklenmelidir.
	/// </summary>
	[RequireComponent(typeof(RectTransform))]
	public class SafeAreaFitter : MonoBehaviour
	{
		private RectTransform _rectTransform;
		private Rect _lastSafeArea = Rect.zero;
		private int _lastScreenWidth;
		private int _lastScreenHeight;
		private float _nextPollTime;

		private void Awake()
		{
			_rectTransform = GetComponent<RectTransform>();
			ApplySafeArea();
		}

		private void OnEnable()
		{
			if (_rectTransform == null)
				_rectTransform = GetComponent<RectTransform>();
			ApplySafeArea();
		}

		private void OnRectTransformDimensionsChange()
		{
			if (_rectTransform != null)
				CheckAndApplySafeArea();
		}

		private void Update()
		{
			if (Time.unscaledTime < _nextPollTime) return;
			_nextPollTime = Time.unscaledTime + 0.25f;
			CheckAndApplySafeArea();
		}

		private void CheckAndApplySafeArea()
		{
			if (_lastSafeArea != Screen.safeArea ||
				_lastScreenWidth != Screen.width ||
				_lastScreenHeight != Screen.height)
			{
				ApplySafeArea();
			}
		}

		private void ApplySafeArea()
		{
			if (Screen.width <= 0 || Screen.height <= 0) return;

			Rect safeArea = Screen.safeArea;
			_lastSafeArea = safeArea;
			_lastScreenWidth = Screen.width;
			_lastScreenHeight = Screen.height;

			Vector2 anchorMin = safeArea.position;
			Vector2 anchorMax = safeArea.position + safeArea.size;

			// Piksel koordinatlarını 0.0 - 1.0 arası UI anchor oranına çevir
			anchorMin.x /= Screen.width;
			anchorMin.y /= Screen.height;
			anchorMax.x /= Screen.width;
			anchorMax.y /= Screen.height;

			_rectTransform.anchorMin = anchorMin;
			_rectTransform.anchorMax = anchorMax;
			_rectTransform.offsetMin = Vector2.zero;
			_rectTransform.offsetMax = Vector2.zero;
		}
	}
}
