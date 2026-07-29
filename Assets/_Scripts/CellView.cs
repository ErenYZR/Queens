using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems; // Bu kütüphane þart
using System;
using Queens.Model;

namespace Queens.View
{
	// IPointer arayüzleri hem PC mouse hem de Mobil touch eventlerini otomatik algýlar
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

		public void Initialize(int x, int y, Color color, Action<int, int> onDown, Action<int, int> onEnter, Action onUp)
		{
			X = x;
			Y = y;
			bgImage.color = color;

			_onPointerDown = onDown;
			_onPointerEnter = onEnter;
			_onPointerUp = onUp;

			UpdateVisual(CellState.Empty);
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
			queenIcon.SetActive(state == CellState.Queen);
			crossIcon.SetActive(state == CellState.Cross);
		}
	}
}