using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Queens.MiddleWord.View
{
	public class MiddleWordCardView : MonoBehaviour
	{
		private const float CardHeight = 90f;

		private LayoutElement _layoutElement;
		private CanvasGroup _canvasGroup;
		private RectTransform _visualRoot;
		private RectTransform _fillRect;
		private Image _fillImage;
		private TextMeshProUGUI _wordText;
		private TextMeshProUGUI _distanceText;
		private TextMeshProUGUI _directionText;

		private static readonly Color FarColor = new Color(0.84f, 0.36f, 0.36f, 1f);
		private static readonly Color MidColor = new Color(0.86f, 0.67f, 0.30f, 1f);
		private static readonly Color CloseColor = new Color(0.25f, 0.62f, 0.42f, 1f);

		public void Setup(
			LayoutElement layoutElement,
			CanvasGroup canvasGroup,
			RectTransform visualRoot,
			RectTransform fillRect,
			Image fillImage,
			TextMeshProUGUI wordText,
			TextMeshProUGUI distanceText,
			TextMeshProUGUI directionText)
		{
			_layoutElement = layoutElement;
			_canvasGroup = canvasGroup;
			_visualRoot = visualRoot;
			_fillRect = fillRect;
			_fillImage = fillImage;
			_wordText = wordText;
			_distanceText = distanceText;
			_directionText = directionText;
		}

		public void SetData(string word, int distance, int initialDistance, bool isBefore, bool isTurkish, bool animate = true)
		{
			if (_wordText != null) _wordText.text = isBefore ? $"▼  {word}" : $"▲  {word}";
			if (_distanceText != null) _distanceText.text = distance.ToString("N0");
			if (_directionText != null)
			{
				_directionText.text = isTurkish
					? (isBefore ? "kelime önce" : "kelime sonra")
					: (isBefore ? "alphabetically before" : "alphabetically after");
			}

			float progress = initialDistance > 0
				? 1f - Mathf.Clamp01(distance / (float)initialDistance)
				: 0f;

			// Başlangıçta solda ince kırmızı şerit görünsün
			float targetFill = Mathf.Max(0.035f, progress);

			Color targetColor = progress < 0.45f
				? FarColor
				: (progress < 0.80f ? MidColor : CloseColor);

			if (_fillImage != null)
				_fillImage.color = targetColor;

			if (_fillRect != null)
			{
				_fillRect.DOKill();
				if (animate)
				{
					_fillRect.anchorMax = new Vector2(0.035f, 1f);
					_fillRect.DOAnchorMax(new Vector2(targetFill, 1f), 1.15f)
						.SetDelay(0.18f)
						.SetEase(Ease.OutQuart);
				}
				else
				{
					_fillRect.anchorMax = new Vector2(targetFill, 1f);
				}
			}

			if (animate)
			{
				if (_layoutElement != null)
				{
					_layoutElement.DOKill();
					_layoutElement.minHeight = 0f;
					_layoutElement.preferredHeight = 0f;
					_layoutElement.DOPreferredSize(new Vector2(0f, CardHeight), 0.45f).SetEase(Ease.OutCubic);
				}

				if (_canvasGroup != null)
				{
					_canvasGroup.DOKill();
					_canvasGroup.alpha = 0f;
					_canvasGroup.DOFade(1f, 0.35f).SetEase(Ease.OutCubic);
				}

				if (_visualRoot != null)
				{
					_visualRoot.DOKill();
					_visualRoot.anchoredPosition = new Vector2(0f, isBefore ? -26f : 26f);
					_visualRoot.DOAnchorPos(Vector2.zero, 0.45f).SetEase(Ease.OutCubic);
				}
			}
			else
			{
				if (_layoutElement != null)
				{
					_layoutElement.minHeight = CardHeight;
					_layoutElement.preferredHeight = CardHeight;
				}
				if (_canvasGroup != null) _canvasGroup.alpha = 1f;
				if (_visualRoot != null) _visualRoot.anchoredPosition = Vector2.zero;
			}
		}

		private void OnDestroy()
		{
			_layoutElement?.DOKill();
			_canvasGroup?.DOKill();
			_visualRoot?.DOKill();
			_fillRect?.DOKill();
			transform.DOKill();
		}
	}
}
