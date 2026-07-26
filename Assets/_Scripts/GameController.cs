using UnityEngine;
using UnityEngine.UI;
using Queens.Model;
using Queens.Data;
using Queens.View;
using Queens.Generation;

namespace Queens.Controller
{
	public class GameController : MonoBehaviour
	{
		[Header("References")]
		[SerializeField] private LevelData currentLevel;
		[SerializeField] private CellView cellPrefab;
		[SerializeField] private Transform gridParent;

		// Sadece bölüm bitince çýkan buton (eski)
		[SerializeField] private Button nextLevelButton;

		// Her zaman ekranda duracak yeni buton
		[SerializeField] private Button randomLevelButton;

		[Header("Settings")]
		[SerializeField] private Color[] regionColors;

		private GameBoard _board;
		private CellView[,] _cellViews;

		private Coroutine _generationRoutine;

		private void Start()
		{
			if (nextLevelButton != null) { nextLevelButton.onClick.AddListener(OnNextLevelClicked); nextLevelButton.gameObject.SetActive(false); }
			if (randomLevelButton != null) { randomLevelButton.onClick.AddListener(StartVisualGeneration); }

			StartVisualGeneration(); // Oyun açýlýnca otomatik baþla
		}

		private void OnNextLevelClicked()
		{
			if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(false);
			StartVisualGeneration();
		}

		private void StartVisualGeneration()
		{
			if (_generationRoutine != null) StopCoroutine(_generationRoutine);
			_generationRoutine = StartCoroutine(VisualGenerationLoop());
		}

		private System.Collections.IEnumerator VisualGenerationLoop()
		{
			bool levelFound = false;

			while (!levelFound)
			{
				// 1. Rastgele Ham Harita Üret
				LevelData newLevel = LevelGenerator.GenerateRawLevel(6);
				LoadLevel(newLevel);

				yield return new WaitForSeconds(0.5f); // Harita ilk oluþtuðunda yarým saniye görelim

				// 2. Botu çalýþtýrýp hamle dizisini al
				bool isSolvable = HumanLogicSolver.IsSolvableWithoutGuessing(newLevel);

				// 3. Botun hamlelerini sinema gibi izle
				foreach (var step in HumanLogicSolver.debugSteps)
				{
					int x = step.x;
					int y = step.y;
					CellState newState = step.z == 1 ? CellState.Queen : CellState.Cross;

					_board.GetCell(x, y).ChangeState(newState);
					_cellViews[x, y].UpdateVisual(newState);

					yield return new WaitForSeconds(0.05f); // Animasyon hýzý (çok yavaþ olmasýn)
				}

				if (isSolvable)
				{
					Debug.Log("<color=green>BAÞARILI!</color> Kusursuz bir harita bulundu.");
					levelFound = true; // Döngüyü kýr

					yield return new WaitForSeconds(2f); // Çözümü 2 saniye övünerek göster
					ResetBoard(); // Oynaman için tahtayý temizle
				}
				else
				{
					Debug.LogWarning("<color=red>BOT TIKANDI!</color> Hatayý incelemeniz için 3 saniye bekleniyor...");
					yield return new WaitForSeconds(3f); // Týkandýðý yeri inceleme süresi
				}
			}
		}

		private void ResetBoard()
		{
			for (int x = 0; x < _board.Size; x++)
			{
				for (int y = 0; y < _board.Size; y++)
				{
					_board.GetCell(x, y).ChangeState(CellState.Empty);
					_cellViews[x, y].UpdateVisual(CellState.Empty);
				}
			}
		}

		private System.Collections.IEnumerator PlayBotSteps()
		{
			yield return new WaitForSeconds(1f); // Baþlamadan önce 1 saniye bekle

			foreach (var step in HumanLogicSolver.debugSteps)
			{
				int x = step.x;
				int y = step.y;
				int state = step.z; // 1: Kraliçe, 2: Çarpý

				CellState newState = state == 1 ? CellState.Queen : CellState.Cross;

				// Arka plan verisini güncelle
				_board.GetCell(x, y).ChangeState(newState);
				// UI'ý güncelle
				_cellViews[x, y].UpdateVisual(newState);

				// Her hamle arasý 0.15 saniye bekle (Hýzlandýrmak istersen düþür)
				yield return new WaitForSeconds(0.15f);
			}

			Debug.Log("Botun aklýnýn durduðu ve takýldýðý son nokta burasý!");
		}

		private void LoadLevel(LevelData levelData)
		{
			foreach (Transform child in gridParent)
			{
				Destroy(child.gameObject);
			}

			_board = new GameBoard(levelData);
			_cellViews = new CellView[_board.Size, _board.Size];

			for (int y = 0; y < _board.Size; y++)
			{
				for (int x = 0; x < _board.Size; x++)
				{
					CellView newCell = Instantiate(cellPrefab, gridParent);
					int regionId = _board.GetCell(x, y).RegionId;

					Color cellColor = regionId < regionColors.Length ? regionColors[regionId] : Color.white;

					newCell.Initialize(x, y, cellColor, OnCellClicked);
					_cellViews[x, y] = newCell;
				}
			}
		}

		private void OnCellClicked(int x, int y)
		{
			_board.ToggleCellState(x, y);
			CellState newState = _board.GetCell(x, y).State;
			_cellViews[x, y].UpdateVisual(newState);

			if (RuleValidator.IsGameWon(_board))
			{
				Debug.Log("Bölüm Tamamlandý!");
				if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(true);
			}
		}

		// Yeni bölüm üretme iþlemini tek bir metoda topladýk
		private void GenerateNewRandomLevel()
		{
			LevelData newLevel = LevelGenerator.GenerateRandomLevel(8);

			if (newLevel != null)
			{
				LoadLevel(newLevel);
			}
			else
			{
				Debug.LogWarning("Prosedürel harita üretilemedi, yedek harita (currentLevel) yükleniyor.");
				LoadLevel(currentLevel);
			}
		}
	}
}