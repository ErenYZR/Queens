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

		public Sprite QueenSprite => queenIcon != null ? queenIcon.GetComponent<Image>()?.sprite : null;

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
			if (queenIcon != null)
			{
				var qi = queenIcon.GetComponent<Image>();
				if (qi != null) qi.raycastTarget = false;
			}
			if (crossIcon != null)
			{
				var ci = crossIcon.GetComponent<Image>();
				if (ci != null) ci.raycastTarget = false;
			}
		}

		private bool _isScopeHighlighted;
		private bool _isConflictHighlighted;

		public void SetRegionColor(Color color)
		{
			_originalColor = color;
			_isScopeHighlighted = false;
			_isConflictHighlighted = false;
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
			bgImage.DOColor(GetBaseDisplayColor(), 0.75f).SetDelay(0.25f);
			bgImage.rectTransform.DOShakeAnchorPos(0.26f, 6f, 16, 90f, false, true);
		}

		public void HighlightHint(CellState suggestedState)
		{
			bgImage.DOKill();

			bgImage.color = suggestedState == CellState.Queen
				? new Color(0.25f, 0.82f, 0.45f, 1f)
				: new Color(0.25f, 0.78f, 0.90f, 1f);

			bgImage.DOColor(GetBaseDisplayColor(), 0.9f).SetDelay(0.5f);
		}

		public void PulseScopeHighlight()
		{
			if (bgImage == null) return;
			bgImage.DOKill();
			Color tint = Color.Lerp(_originalColor, Color.white, 0.52f);
			bgImage.color = tint;
			bgImage.DOColor(_originalColor, 1.35f).SetDelay(0.65f);
		}

		public void SetScopeHighlight(bool active)
		{
			_isScopeHighlighted = active;
			RefreshHighlightColor();
		}

		public void SetConflictHighlight(bool active)
		{
			_isConflictHighlighted = active;
			RefreshHighlightColor();
		}

		private Color GetBaseDisplayColor()
		{
			if (_isConflictHighlighted)
				return Color.Lerp(_originalColor, new Color(0.95f, 0.22f, 0.22f, 1f), 0.72f);
			if (_isScopeHighlighted)
				return Color.Lerp(_originalColor, Color.white, 0.45f);
			return _originalColor;
		}

		private void RefreshHighlightColor()
		{
			if (bgImage == null) return;
			bgImage.DOKill();
			bgImage.color = GetBaseDisplayColor();
		}

		public void PlayVictoryPop(float delay)
		{
			if (bgImage != null)
			{
				bgImage.DOKill();
				bgImage.color = Color.Lerp(_originalColor, new Color(1f, 0.85f, 0.30f, 1f), 0.75f);
				bgImage.DOColor(_originalColor, 0.65f).SetDelay(delay + 0.15f);
			}
			if (queenIcon != null && queenIcon.activeSelf)
			{
				queenIcon.transform.DOKill();
				queenIcon.transform.localScale = Vector3.one;
				queenIcon.transform.DOPunchScale(Vector3.one * 0.35f, 0.45f, 6, 0.5f).SetDelay(delay);
			}
		}
	}
}
