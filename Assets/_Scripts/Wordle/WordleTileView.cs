using DG.Tweening;
using Queens.Wordle.Model;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Queens.Wordle.View
{
	public class WordleTileView : MonoBehaviour
	{
		private Image _bgImage;
		private Outline _outline;
		private TextMeshProUGUI _letterText;

		private static readonly Color EmptyBg = new Color(0.11f, 0.09f, 0.13f, 0.90f);
		private static readonly Color FilledBorder = new Color(0.91f, 0.72f, 0.43f, 0.95f);
		private static readonly Color EmptyBorder = new Color(0.42f, 0.36f, 0.46f, 0.85f);

		private static readonly Color AbsentColor = new Color(0.16f, 0.14f, 0.19f, 0.96f);
		private static readonly Color PresentColor = new Color(0.85f, 0.62f, 0.18f, 1f);
		private static readonly Color CorrectColor = new Color(0.24f, 0.58f, 0.42f, 1f);
		private static readonly Color UnusedKeyColor = new Color(0.36f, 0.31f, 0.41f, 0.98f);

		public void Setup(Image bg, Outline outline, TextMeshProUGUI text)
		{
			_bgImage = bg;
			if (_bgImage != null) Queens.UI.RoundedSpriteProvider.Apply(_bgImage, 12);
			_outline = outline;
			_letterText = text;
			ResetTile();
		}

		public void ResetTile()
		{
			transform.DOKill();
			transform.localScale = Vector3.one;
			if (_bgImage != null) _bgImage.color = EmptyBg;
			if (_outline != null) _outline.effectColor = EmptyBorder;
			if (_letterText != null) _letterText.text = string.Empty;
		}

		public void SetLetter(char letter)
		{
			if (_letterText != null)
				_letterText.text = letter.ToString();

			if (_outline != null)
				_outline.effectColor = FilledBorder;

			transform.DOKill();
			transform.localScale = Vector3.one * 0.86f;
			transform.DOScale(1f, 0.1f).SetEase(Ease.OutBack);
		}

		public void ClearLetter()
		{
			if (_letterText != null)
				_letterText.text = string.Empty;

			if (_outline != null)
				_outline.effectColor = EmptyBorder;
		}

		public void RevealImmediate(LetterStatus status)
		{
			Color targetColor = status switch
			{
				LetterStatus.Correct => CorrectColor,
				LetterStatus.Present => PresentColor,
				_ => AbsentColor
			};

			transform.DOKill();
			transform.localScale = Vector3.one;
			if (_bgImage != null) _bgImage.color = targetColor;
			if (_outline != null) _outline.effectColor = targetColor;
		}

		public void Reveal(LetterStatus status, float delay)
		{
			Color targetColor = status switch
			{
				LetterStatus.Correct => CorrectColor,
				LetterStatus.Present => PresentColor,
				_ => AbsentColor
			};

			transform.DOKill();
			DOTween.Sequence()
				.SetDelay(delay)
				.Append(transform.DOScaleY(0f, 0.13f).SetEase(Ease.InQuad))
				.AppendCallback(() =>
				{
					if (_bgImage != null) _bgImage.color = targetColor;
					if (_outline != null) _outline.effectColor = targetColor;
				})
				.Append(transform.DOScaleY(1f, 0.13f).SetEase(Ease.OutQuad));
		}

		public static Color GetColorForStatus(LetterStatus status)
		{
			return status switch
			{
				LetterStatus.Correct => CorrectColor,
				LetterStatus.Present => PresentColor,
				LetterStatus.Absent => AbsentColor,
				_ => UnusedKeyColor
			};
		}

		private void OnDestroy()
		{
			transform.DOKill();
		}
	}
}
