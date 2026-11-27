using System;
using DG.Tweening;
using Queens.Model;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Queens.View
{
	public class CellView : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler
	{
		public int X { get; private set; }
		public int Y { get; private set; }

		private Action<int, int> _onPointerDown;
		private Action<int, int> _onPointerEnter;
		private Action _onPointerUp;

		[SerializeField] private Image bgImage;
		[SerializeField] private GameObject queenIcon;
		[SerializeField] private GameObject crossIcon;

		private Color _originalColor;

		public void Initialize(int x, int y, Color color, Action<int, int> onDown, Action<int, int> onEnter, Action onUp)
		{
			KillTweens();
			X = x;
			Y = y;

			bgImage.color = color;
			_originalColor = color;

			_onPointerDown = onDown;
			_onPointerEnter = onEnter;
			_onPointerUp = onUp;

			queenIcon.SetActive(false);
			crossIcon.SetActive(false);
		}

		public void SetRegionColor(Color color)
		{
			_originalColor = color;
			if (bgImage != null) bgImage.color = color;
		}

		private void OnDisable()
		{
			KillTweens();
		}

		private void KillTweens()
		{
			if (bgImage != null)
			{
				bgImage.DOKill();
				bgImage.rectTransform.DOKill();
				bgImage.rectTransform.anchoredPosition = Vector2.zero;
			}
			if (queenIcon != null)
			{
				queenIcon.transform.DOKill();
				queenIcon.transform.localScale = Vector3.one;
			}
			if (crossIcon != null)
			{
				crossIcon.transform.DOKill();
				crossIcon.transform.localScale = Vector3.one;
			}
		}

		public void OnPointerDown(PointerEventData eventData)
		{
			_onPointerDown?.Invoke(X, Y);
		}

		public void OnPointerEnter(PointerEventData eventData)
		{
			_onPointerEnter?.Invoke(X, Y);
		}

		public void OnPointerUp(PointerEventData eventData)
		{
			_onPointerUp?.Invoke();
		}

		public void UpdateVisual(CellState state)
		{
			bool showQueen = (state == CellState.Queen);
			bool showCross = (state == CellState.Cross);

			queenIcon.SetActive(showQueen);
			crossIcon.SetActive(showCross);

			if (showQueen)
				PlayIconPop(queenIcon.transform);
			else if (showCross)
				PlayIconPop(crossIcon.transform);
		}

		private void PlayIconPop(Transform target)
		{
			target.DOKill();
			target.localScale = Vector3.one * 0.72f;
			target.DOScale(1f, 0.14f).SetEase(Ease.OutBack);
		}

		public void HighlightError()
		{
			bgImage.DOKill();
			bgImage.rectTransform.DOKill(true);

			bgImage.color = new Color(0.92f, 0.25f, 0.25f, 1f);
			bgImage.DOColor(_originalColor, 0.75f).SetDelay(0.25f);
			bgImage.rectTransform.DOShakeAnchorPos(0.26f, 6f, 16, 90f, false, true);
		}

		public void HighlightHint(CellState suggestedState)
		{
			bgImage.DOKill();

			bgImage.color = suggestedState == CellState.Queen
				? new Color(0.25f, 0.82f, 0.45f, 1f)
				: new Color(0.25f, 0.78f, 0.90f, 1f);

			bgImage.DOColor(_originalColor, 0.9f).SetDelay(0.5f);
		}
	}
}
