using UnityEngine;
using UnityEngine.UI;
using Queens.Model;
using System;

namespace Queens.View
{
	[RequireComponent(typeof(Button))]
	public class CellView : MonoBehaviour
	{
		[SerializeField] private Image background;
		[SerializeField] private Image iconImage;
		[SerializeField] private Sprite queenSprite;
		[SerializeField] private Sprite crossSprite;

		private int _x, _y;
		private Action<int, int> _onCellClicked;

		public void Initialize(int x, int y, Color regionColor, Action<int, int> onClickCallback)
		{
			_x = x;
			_y = y;
			background.color = regionColor;
			_onCellClicked = onClickCallback;

			GetComponent<Button>().onClick.AddListener(() => _onCellClicked?.Invoke(_x, _y));
			UpdateVisual(CellState.Empty);
		}

		public void UpdateVisual(CellState state)
		{
			switch (state)
			{
				case CellState.Empty:
					iconImage.enabled = false;
					break;
				case CellState.Cross:
					iconImage.sprite = crossSprite;
					iconImage.enabled = true;
					break;
				case CellState.Queen:
					iconImage.sprite = queenSprite;
					iconImage.enabled = true;
					break;
			}
		}
	}
}