using System;
using System.Collections.Generic;
using Queens.Model;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace Queens.View
{
	/// <summary>
	/// Single Responsibility: Sadece CellView havuzunu yönetip tahtayı ekranda çizmek ve parlatmaktan sorumludur.
	/// </summary>
	public class BoardView
	{
		private readonly ObjectPool<CellView> _cellPool;
		private readonly List<CellView> _activeCells = new List<CellView>(64);
		private readonly List<Vector2Int> _highlightedScopeCells = new List<Vector2Int>();
		private readonly List<Vector2Int> _conflictCells = new List<Vector2Int>();
		private readonly Transform _gridParent;
		private readonly GridLayoutGroup _gridLayout;
		private RectTransform _frameRect;
		private CellView[,] _cellViews;

		public BoardView(CellView cellPrefab, Transform gridParent)
		{
			_gridParent = gridParent;
			_gridLayout = gridParent != null ? gridParent.GetComponent<GridLayoutGroup>() : null;

			_cellPool = new ObjectPool<CellView>(
				createFunc: () => UnityEngine.Object.Instantiate(cellPrefab, gridParent),
				actionOnGet: cell =>
				{
					cell.gameObject.SetActive(true);
					cell.transform.SetAsLastSibling();
				},
				actionOnRelease: cell => cell.gameObject.SetActive(false),
				actionOnDestroy: cell => UnityEngine.Object.Destroy(cell.gameObject),
				collectionCheck: false,
				defaultCapacity: 49,
				maxSize: 100
			);
		}

		public void BuildBoard(
			GameBoard board,
			Color[] regionColors,
			Action<int, int> onDown,
			Action<int, int> onEnter,
			Action onUp)
		{
			ClearBoard();
			UpdateBoardFrame(board.Size);
			_cellViews = new CellView[board.Size, board.Size];

			for (int y = 0; y < board.Size; y++)
			{
				for (int x = 0; x < board.Size; x++)
				{
					CellView newCell = _cellPool.Get();
					_activeCells.Add(newCell);

					int regionId = board.GetCell(x, y).RegionId;
					Color cellColor = (regionId >= 0 && regionId < regionColors.Length)
						? regionColors[regionId]
						: Color.black;

					newCell.Initialize(x, y, cellColor, onDown, onEnter, onUp);
					_cellViews[x, y] = newCell;
				}
			}
		}

		private void UpdateBoardFrame(int boardSize)
		{
			if (_gridParent == null || _gridParent.parent == null || _gridLayout == null)
				return;

			// Ekranın hem genişliğine hem de Top/Bottom paneller arasındaki dikey boşluğa sığacak en büyük kare boyutu bul
			RectTransform canvasRect = _gridParent.parent as RectTransform;
			float totalWidth = (canvasRect != null && canvasRect.rect.width > 100f) ? canvasRect.rect.width : 1080f;
			float totalHeight = (canvasRect != null && canvasRect.rect.height > 100f) ? canvasRect.rect.height : 1920f;

			float availableWidth = totalWidth * 0.86f;
			float availableHeight = Mathf.Max(300f, totalHeight - 560f); // Top (240) + Bottom (240) + nefes payı (80)
			float targetBoardSize = Mathf.Min(availableWidth, availableHeight);

			float totalSpacing = Mathf.Max(0, boardSize - 1) * _gridLayout.spacing.x;
			float cellDim = Mathf.Floor((targetBoardSize - totalSpacing) / boardSize);
			_gridLayout.cellSize = new Vector2(cellDim, cellDim);

			if (_frameRect == null)
			{
				GameObject frameObj = new GameObject("BoardFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Shadow));
				_frameRect = frameObj.GetComponent<RectTransform>();
				_frameRect.SetParent(_gridParent.parent, false);
				_frameRect.SetSiblingIndex(_gridParent.GetSiblingIndex());

				// Arka planla (pastel doğa + ateşböcekleri) uyumlu sıcak koyu antrasit panel ve kehribar-altın çerçeve
				Image bg = frameObj.GetComponent<Image>();
				bg.color = new Color(0.10f, 0.08f, 0.12f, 0.90f);
				bg.raycastTarget = false;

				Outline border = frameObj.GetComponent<Outline>();
				border.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.90f);
				border.effectDistance = new Vector2(6f, 6f);

				Shadow dropShadow = frameObj.GetComponent<Shadow>();
				dropShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
				dropShadow.effectDistance = new Vector2(0f, -10f);
			}

			const float padding = 18f;
			float width = boardSize * _gridLayout.cellSize.x + Mathf.Max(0, boardSize - 1) * _gridLayout.spacing.x + padding * 2f;
			float height = boardSize * _gridLayout.cellSize.y + Mathf.Max(0, boardSize - 1) * _gridLayout.spacing.y + padding * 2f;

			_frameRect.anchorMin = new Vector2(0.5f, 0.5f);
			_frameRect.anchorMax = new Vector2(0.5f, 0.5f);
			_frameRect.pivot = new Vector2(0.5f, 0.5f);
			_frameRect.position = _gridParent.position;
			_frameRect.sizeDelta = new Vector2(width, height);
			_frameRect.gameObject.SetActive(true);
		}

		public void UpdateCell(int x, int y, CellState state)
		{
			_cellViews?[x, y]?.UpdateVisual(state);
		}

		public void HighlightError(int x, int y)
		{
			_cellViews?[x, y]?.HighlightError();
		}

		public void HighlightHint(int x, int y, CellState suggestedState)
		{
			_cellViews?[x, y]?.HighlightHint(suggestedState);
		}

		public void HighlightScopeCells(List<Vector2Int> cells)
		{
			SetScopeHighlight(cells);
		}

		public void SetScopeHighlight(List<Vector2Int> cells)
		{
			ClearScopeHighlight();
			if (_cellViews == null || cells == null) return;
			int size = _cellViews.GetLength(0);
			for (int i = 0; i < cells.Count; i++)
			{
				Vector2Int p = cells[i];
				if (p.x >= 0 && p.x < size && p.y >= 0 && p.y < size)
				{
					_highlightedScopeCells.Add(p);
					_cellViews[p.x, p.y]?.SetScopeHighlight(true);
				}
			}
		}

		public void ClearScopeHighlight()
		{
			if (_cellViews != null)
			{
				int size = _cellViews.GetLength(0);
				for (int i = 0; i < _highlightedScopeCells.Count; i++)
				{
					Vector2Int p = _highlightedScopeCells[i];
					if (p.x >= 0 && p.x < size && p.y >= 0 && p.y < size)
						_cellViews[p.x, p.y]?.SetScopeHighlight(false);
				}
			}
			_highlightedScopeCells.Clear();
		}

		public void SetConflictCells(List<Vector2Int> cells)
		{
			ClearConflictCells();
			if (_cellViews == null || cells == null) return;
			int size = _cellViews.GetLength(0);
			for (int i = 0; i < cells.Count; i++)
			{
				Vector2Int p = cells[i];
				if (p.x >= 0 && p.x < size && p.y >= 0 && p.y < size)
				{
					_conflictCells.Add(p);
					_cellViews[p.x, p.y]?.SetConflictHighlight(true);
				}
			}
		}

		public void ClearConflictCells()
		{
			if (_cellViews != null)
			{
				int size = _cellViews.GetLength(0);
				for (int i = 0; i < _conflictCells.Count; i++)
				{
					Vector2Int p = _conflictCells[i];
					if (p.x >= 0 && p.x < size && p.y >= 0 && p.y < size)
						_cellViews[p.x, p.y]?.SetConflictHighlight(false);
				}
			}
			_conflictCells.Clear();
		}

		public void PlayVictoryAnimation(List<Vector2Int> queenPositions)
		{
			if (_cellViews == null || queenPositions == null) return;
			int size = _cellViews.GetLength(0);
			for (int i = 0; i < queenPositions.Count; i++)
			{
				Vector2Int p = queenPositions[i];
				if (p.x >= 0 && p.x < size && p.y >= 0 && p.y < size)
					_cellViews[p.x, p.y]?.PlayVictoryPop(i * 0.08f);
			}
		}

		public void ClearBoard()
		{
			_highlightedScopeCells.Clear();
			_conflictCells.Clear();
			for (int i = 0; i < _activeCells.Count; i++)
			{
				_cellPool.Release(_activeCells[i]);
			}
			_activeCells.Clear();
			_cellViews = null;

			if (_frameRect != null)
			{
				_frameRect.gameObject.SetActive(false);
			}
		}
	}
}
