using System;
using System.Collections.Generic;
using System.Threading;
using DG.Tweening;
using Queens.Data;
using Queens.UI;
using Queens.Wordle.Model;
using Queens.Wordle.View;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Queens.Wordle.Controller
{
	[RequireComponent(typeof(RectTransform))]
	public class WordleController : MonoBehaviour
	{
		public event Action OnBackToMenuRequested;

		private const int MaxRows = 6;

		private readonly Dictionary<(WordleLanguage, int), WordleWordBank> _wordBanks =
			new Dictionary<(WordleLanguage, int), WordleWordBank>();

		private WordleLanguage _currentLanguage = WordleLanguage.TR;
		private int _wordLength = 5;

		private RectTransform _gridContainerRect;
		private WordleTileView[,] _tiles;
		private RectTransform[] _rowRects;
		private WordleKeyboardView _keyboardView;
		private TextMeshProUGUI _titleText;
		private TextMeshProUGUI _langButtonText;
		private TextMeshProUGUI _lengthButtonText;
		private TextMeshProUGUI _statusText;
		private CanvasGroup _statusGroup;
		private Button _statusButton;
		private GameObject _newGameButtonObj;

		private GameObject _dictModalObj;
		private TextMeshProUGUI _dictWordTitle;
		private TextMeshProUGUI _dictBodyText;
		private readonly WordleDictionaryService _dictionaryService = new WordleDictionaryService();
		private CancellationTokenSource _dictCts;

		private string _targetWord;
		private char[] _currentGuess;
		private readonly List<string> _submittedGuesses = new List<string>();
		private int _currentRow;
		private int _currentCol;
		private bool _isGameOver;
		private bool _isBuilt;
		private float _gameStartTime;
		private float _accumulatedElapsed;

		private TMP_FontAsset _sharedFont;
		private Sequence _statusSequence;

		private void Awake()
		{
			LoadWordBanks();
		}

		private void OnEnable()
		{
			if (Keyboard.current != null)
				Keyboard.current.onTextInput += HandlePhysicalTextInput;
		}

		private void OnDisable()
		{
			if (Keyboard.current != null)
				Keyboard.current.onTextInput -= HandlePhysicalTextInput;
		}

		private void Update()
		{
			if (!_isBuilt || _isGameOver || Keyboard.current == null) return;

			if (Keyboard.current.backspaceKey.wasPressedThisFrame)
			{
				OnBackspacePressed();
			}
			else if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
			{
				OnSubmitPressed();
			}
		}

		private void HandlePhysicalTextInput(char c)
		{
			if (!_isBuilt || _isGameOver) return;
			if (!char.IsLetter(c)) return;

			string upper = WordleCulture.ToUpper(c.ToString(), _currentLanguage);
			if (upper.Length == 1)
			{
				OnLetterPressed(upper[0]);
			}
		}

		private void LoadWordBanks()
		{
			_wordBanks[(WordleLanguage.TR, 5)] = new WordleWordBank(
				Resources.Load<TextAsset>("WordLists/words_tr"),
				WordleLanguage.TR, 5,
				Resources.Load<TextAsset>("WordLists/allowed_tr_5"));

			_wordBanks[(WordleLanguage.TR, 6)] = new WordleWordBank(
				Resources.Load<TextAsset>("WordLists/words_tr_6"),
				WordleLanguage.TR, 6,
				Resources.Load<TextAsset>("WordLists/allowed_tr_6"));

			_wordBanks[(WordleLanguage.TR, 7)] = new WordleWordBank(
				Resources.Load<TextAsset>("WordLists/words_tr_7"),
				WordleLanguage.TR, 7,
				Resources.Load<TextAsset>("WordLists/allowed_tr_7"));

			_wordBanks[(WordleLanguage.EN, 5)] = new WordleWordBank(
				Resources.Load<TextAsset>("WordLists/words_en"),
				WordleLanguage.EN, 5,
				Resources.Load<TextAsset>("WordLists/allowed_en_5"));

			_wordBanks[(WordleLanguage.EN, 6)] = new WordleWordBank(
				Resources.Load<TextAsset>("WordLists/words_en_6"),
				WordleLanguage.EN, 6,
				Resources.Load<TextAsset>("WordLists/allowed_en_6"));

			_wordBanks[(WordleLanguage.EN, 7)] = new WordleWordBank(
				Resources.Load<TextAsset>("WordLists/words_en_7"),
				WordleLanguage.EN, 7,
				Resources.Load<TextAsset>("WordLists/allowed_en_7"));
		}

		private WordleWordBank ActiveBank => _wordBanks[(_currentLanguage, _wordLength)];

		public void OpenWordle(WordleLanguage language, int wordLength = 5)
		{
			gameObject.SetActive(true);
			EnsureBuilt();

			ActiveWordleSession saved = SessionSaveService.GetWordleSession(language);
			if (saved.hasActiveGame && !string.IsNullOrEmpty(saved.targetWord))
			{
				RestoreSavedGame(saved);
			}
			else
			{
				StartNewGame(language, wordLength);
			}
		}

		public void CloseWordle()
		{
			SaveActiveSession();
			gameObject.SetActive(false);
		}

		private void SaveActiveSession()
		{
			if (!_isBuilt || _isGameOver || _gameStartTime <= 0f || string.IsNullOrEmpty(_targetWord))
				return;

			float delta = Mathf.Max(0f, Time.realtimeSinceStartup - _gameStartTime);
			_accumulatedElapsed += delta;
			_gameStartTime = Time.realtimeSinceStartup;

			StatsSaveService.AddPlayTime(delta);
			StatsSaveService.Save();

			ActiveWordleSession session = SessionSaveService.GetWordleSession(_currentLanguage);
			session.hasActiveGame = true;
			session.language = _currentLanguage;
			session.wordLength = _wordLength;
			session.targetWord = _targetWord;
			session.submittedGuesses = new List<string>(_submittedGuesses);
			session.elapsedSeconds = _accumulatedElapsed;
			SessionSaveService.Save();
		}

		private void RestoreSavedGame(ActiveWordleSession saved)
		{
			_currentLanguage = saved.language;
			bool needsGridRebuild = (_tiles == null || _wordLength != saved.wordLength);
			_wordLength = saved.wordLength;

			if (needsGridRebuild)
				RebuildGrid(_wordLength);

			_currentGuess = new char[_wordLength];
			_targetWord = saved.targetWord;
			_submittedGuesses.Clear();
			_currentRow = 0;
			_currentCol = 0;
			_isGameOver = false;
			_accumulatedElapsed = saved.elapsedSeconds;
			_gameStartTime = Time.realtimeSinceStartup;

			if (_titleText != null)
				_titleText.text = $"WORDLE {_wordLength}H ({_currentLanguage})";
			if (_langButtonText != null)
				_langButtonText.text = _currentLanguage.ToString();
			if (_lengthButtonText != null)
				_lengthButtonText.text = $"{_wordLength}H";
			if (_newGameButtonObj != null)
				_newGameButtonObj.SetActive(false);

			CloseDictionaryModal();
			_statusSequence?.Kill();
			if (_statusGroup != null) _statusGroup.alpha = 0f;
			if (_statusButton != null) _statusButton.interactable = false;

			for (int r = 0; r < MaxRows; r++)
				for (int c = 0; c < _wordLength; c++)
					_tiles[r, c].ResetTile();

			_keyboardView.BuildKeyboard(_currentLanguage, _sharedFont, OnLetterPressed, OnBackspacePressed, OnSubmitPressed);

			if (saved.submittedGuesses != null)
			{
				for (int r = 0; r < saved.submittedGuesses.Count && r < MaxRows; r++)
				{
					string g = saved.submittedGuesses[r];
					if (string.IsNullOrEmpty(g) || g.Length != _wordLength) continue;

					_submittedGuesses.Add(g);
					LetterStatus[] results = WordleEvaluator.EvaluateGuess(g, _targetWord, _currentLanguage);
					for (int c = 0; c < _wordLength; c++)
					{
						_tiles[r, c].SetLetter(g[c]);
						_tiles[r, c].RevealImmediate(results[c]);
						_keyboardView.UpdateKeyStatus(g[c], results[c]);
					}
					_currentRow++;
				}
			}
		}

		private void EnsureBuilt()
		{
			if (_isBuilt) return;
			_isBuilt = true;

			if (GetComponent<SafeAreaFitter>() == null)
				gameObject.AddComponent<SafeAreaFitter>();

			var existingTmp = FindFirstObjectByType<TextMeshProUGUI>(FindObjectsInactive.Include);
			if (existingTmp != null) _sharedFont = existingTmp.font;

			BuildUI();
		}

		private void BuildUI()
		{
			// 1. Üst Panel (Back, Title, 5H/6H/7H, TR/EN)
			GameObject topBar = new GameObject("WordleTopPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			topBar.transform.SetParent(transform, false);
			RectTransform topRect = topBar.GetComponent<RectTransform>();
			topRect.anchorMin = new Vector2(0f, 1f);
			topRect.anchorMax = new Vector2(1f, 1f);
			topRect.pivot = new Vector2(0.5f, 1f);
			topRect.anchoredPosition = Vector2.zero;
			topRect.sizeDelta = new Vector2(0f, 160f);
			Color topColor = new Color(0.10f, 0.08f, 0.12f, 0.90f);
			topBar.GetComponent<Image>().color = Color.clear;
			topBar.GetComponent<Image>().raycastTarget = false;

			GameObject topFullBg = new GameObject("TopFullBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			topFullBg.transform.SetParent(topBar.transform, false);
			topFullBg.transform.SetAsFirstSibling();
			RectTransform bleedRect = topFullBg.GetComponent<RectTransform>();
			bleedRect.anchorMin = Vector2.zero;
			bleedRect.anchorMax = Vector2.one;
			bleedRect.offsetMin = new Vector2(-300f, 0f);
			bleedRect.offsetMax = new Vector2(300f, 400f);
			Image bleedImg = topFullBg.GetComponent<Image>();
			bleedImg.color = topColor;
			bleedImg.raycastTarget = false;

			CreateHeaderButton(topBar.transform, "BackBtn", "X", new Vector2(0f, 0.5f), new Vector2(80f, 0f), new Vector2(110f, 110f), () =>
			{
				CloseWordle();
				OnBackToMenuRequested?.Invoke();
			});

			GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			titleObj.transform.SetParent(topBar.transform, false);
			RectTransform titleRect = titleObj.GetComponent<RectTransform>();
			titleRect.anchorMin = new Vector2(0.5f, 0.5f);
			titleRect.anchorMax = new Vector2(0.5f, 0.5f);
			titleRect.anchoredPosition = new Vector2(-40f, 0f);
			titleRect.sizeDelta = new Vector2(400f, 100f);
			_titleText = titleObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _titleText.font = _sharedFont;
			_titleText.fontSize = 38f;
			_titleText.fontStyle = FontStyles.Bold;
			_titleText.alignment = TextAlignmentOptions.Center;
			_titleText.color = new Color(0.96f, 0.97f, 0.99f, 1f);

			var lenBtn = CreateHeaderButton(topBar.transform, "LengthBtn", "5H", new Vector2(1f, 0.5f), new Vector2(-210f, 0f), new Vector2(110f, 100f), CycleWordLength);
			_lengthButtonText = lenBtn.GetComponentInChildren<TextMeshProUGUI>();

			var langBtn = CreateHeaderButton(topBar.transform, "LangBtn", "TR", new Vector2(1f, 0.5f), new Vector2(-80f, 0f), new Vector2(110f, 100f), ToggleLanguage);
			_langButtonText = langBtn.GetComponentInChildren<TextMeshProUGUI>();

			// 2. Durum / Bildirim Yazısı (Oyun bitince kalıcı olur ve tıklanabilir)
			GameObject statusObj = new GameObject("StatusToast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(Button));
			statusObj.transform.SetParent(transform, false);
			RectTransform statusRect = statusObj.GetComponent<RectTransform>();
			statusRect.anchorMin = new Vector2(0.5f, 1f);
			statusRect.anchorMax = new Vector2(0.5f, 1f);
			statusRect.anchoredPosition = new Vector2(0f, -195f);
			statusRect.sizeDelta = new Vector2(720f, 80f);
			Queens.UI.RoundedSpriteProvider.Apply(statusObj.GetComponent<Image>(), new Color(0.12f, 0.10f, 0.15f, 0.96f), 18);
			_statusGroup = statusObj.GetComponent<CanvasGroup>();
			_statusGroup.alpha = 0f;
			_statusButton = statusObj.GetComponent<Button>();
			_statusButton.interactable = false;
			_statusButton.onClick.AddListener(OpenDictionaryModal);

			GameObject stTextObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			stTextObj.transform.SetParent(statusObj.transform, false);
			RectTransform stTextRect = stTextObj.GetComponent<RectTransform>();
			stTextRect.anchorMin = Vector2.zero;
			stTextRect.anchorMax = Vector2.one;
			stTextRect.offsetMin = new Vector2(16f, 0f);
			stTextRect.offsetMax = new Vector2(-16f, 0f);
			_statusText = stTextObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _statusText.font = _sharedFont;
			_statusText.fontSize = 28f;
			_statusText.fontStyle = FontStyles.Bold;
			_statusText.alignment = TextAlignmentOptions.Center;
			_statusText.color = Color.white;
			_statusText.raycastTarget = false;

			// 3. Dinamik Tahta Konteyneri (5, 6 veya 7 harf için)
			GameObject gridContainer = new GameObject("WordleGrid", typeof(RectTransform), typeof(VerticalLayoutGroup));
			gridContainer.transform.SetParent(transform, false);
			_gridContainerRect = gridContainer.GetComponent<RectTransform>();
			_gridContainerRect.anchorMin = new Vector2(0.5f, 0.58f);
			_gridContainerRect.anchorMax = new Vector2(0.5f, 0.58f);
			_gridContainerRect.sizeDelta = new Vector2(720f, 740f);

			VerticalLayoutGroup vGrid = gridContainer.GetComponent<VerticalLayoutGroup>();
			vGrid.spacing = 12f;
			vGrid.childAlignment = TextAnchor.MiddleCenter;
			vGrid.childControlWidth = true;
			vGrid.childControlHeight = true;
			vGrid.childForceExpandWidth = true;
			vGrid.childForceExpandHeight = true;

			// 4. Oyun Sonu "Yeni Kelime" Butonu
			_newGameButtonObj = CreateHeaderButton(transform, "NewWordButton", "Yeni Kelime / New Word", new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(460f, 92f), () => StartNewGame(_currentLanguage, _wordLength));
			_newGameButtonObj.SetActive(false);

			// 5. Sanal Klavye Paneli
			GameObject kbObj = new GameObject("WordleKeyboard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(WordleKeyboardView));
			kbObj.transform.SetParent(transform, false);
			RectTransform kbRect = kbObj.GetComponent<RectTransform>();
			kbRect.anchorMin = new Vector2(0f, 0f);
			kbRect.anchorMax = new Vector2(1f, 0f);
			kbRect.pivot = new Vector2(0.5f, 0f);
			kbRect.anchoredPosition = new Vector2(0f, 20f);
			kbRect.sizeDelta = new Vector2(-32f, 310f);
			Image kbBg = kbObj.GetComponent<Image>();
			kbBg.color = Color.clear;
			kbBg.raycastTarget = false;

			_keyboardView = kbObj.GetComponent<WordleKeyboardView>();

			// 6. Sözlük Anlamı Paneli (Overlay Modal)
			BuildDictionaryModal();
		}

		private void BuildDictionaryModal()
		{
			// 6. Sözlük Modalı (en üstte) + StatusToast her zaman kartların üstünde
			if (_statusGroup != null) _statusGroup.transform.SetAsLastSibling();
			_dictModalObj = new GameObject("DictionaryModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_dictModalObj.transform.SetParent(transform, false);
			RectTransform modalRect = _dictModalObj.GetComponent<RectTransform>();
			modalRect.anchorMin = Vector2.zero;
			modalRect.anchorMax = Vector2.one;
			modalRect.offsetMin = Vector2.zero;
			modalRect.offsetMax = Vector2.zero;
			_dictModalObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
			_dictModalObj.GetComponent<Button>().onClick.AddListener(CloseDictionaryModal);

			GameObject cardObj = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			cardObj.transform.SetParent(_dictModalObj.transform, false);
			RectTransform cardRect = cardObj.GetComponent<RectTransform>();
			cardRect.anchorMin = new Vector2(0.5f, 0.5f);
			cardRect.anchorMax = new Vector2(0.5f, 0.5f);
			cardRect.sizeDelta = new Vector2(760f, 620f);
			cardObj.GetComponent<Image>().color = new Color(0.11f, 0.09f, 0.14f, 0.98f);
			Outline cardOutline = cardObj.GetComponent<Outline>();
			cardOutline.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.90f);
			cardOutline.effectDistance = new Vector2(4f, 4f);

			GameObject titleObj = new GameObject("WordTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			titleObj.transform.SetParent(cardObj.transform, false);
			RectTransform tRect = titleObj.GetComponent<RectTransform>();
			tRect.anchorMin = new Vector2(0f, 1f);
			tRect.anchorMax = new Vector2(1f, 1f);
			tRect.anchoredPosition = new Vector2(0f, -55f);
			tRect.sizeDelta = new Vector2(-60f, 70f);
			_dictWordTitle = titleObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _dictWordTitle.font = _sharedFont;
			_dictWordTitle.fontSize = 42f;
			_dictWordTitle.fontStyle = FontStyles.Bold;
			_dictWordTitle.alignment = TextAlignmentOptions.Center;
			_dictWordTitle.color = new Color(0.95f, 0.85f, 0.52f, 1f);

			GameObject bodyObj = new GameObject("MeaningBody", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			bodyObj.transform.SetParent(cardObj.transform, false);
			RectTransform bRect = bodyObj.GetComponent<RectTransform>();
			bRect.anchorMin = Vector2.zero;
			bRect.anchorMax = Vector2.one;
			bRect.offsetMin = new Vector2(40f, 120f);
			bRect.offsetMax = new Vector2(-40f, -110f);
			_dictBodyText = bodyObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _dictBodyText.font = _sharedFont;
			_dictBodyText.fontSize = 28f;
			_dictBodyText.alignment = TextAlignmentOptions.TopLeft;
			_dictBodyText.textWrappingMode = TextWrappingModes.Normal;
			_dictBodyText.color = new Color(0.94f, 0.96f, 0.99f, 1f);

			CreateHeaderButton(cardObj.transform, "CloseDictBtn", "Kapat / Close", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(300f, 76f), CloseDictionaryModal);

			_dictModalObj.SetActive(false);
		}

		private void RebuildGrid(int wordLength)
		{
			for (int i = _gridContainerRect.childCount - 1; i >= 0; i--)
			{
				Destroy(_gridContainerRect.GetChild(i).gameObject);
			}

			_tiles = new WordleTileView[MaxRows, wordLength];
			_rowRects = new RectTransform[MaxRows];

			float fontSize = wordLength == 5 ? 54f : (wordLength == 6 ? 46f : 40f);
			float spacing = wordLength == 7 ? 10f : 12f;
			_gridContainerRect.sizeDelta = new Vector2(wordLength >= 6 ? 780f : 640f, 740f);

			for (int r = 0; r < MaxRows; r++)
			{
				GameObject rowObj = new GameObject($"Row_{r}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
				rowObj.transform.SetParent(_gridContainerRect, false);
				_rowRects[r] = rowObj.GetComponent<RectTransform>();

				HorizontalLayoutGroup hRow = rowObj.GetComponent<HorizontalLayoutGroup>();
				hRow.spacing = spacing;
				hRow.childAlignment = TextAnchor.MiddleCenter;
				hRow.childControlWidth = true;
				hRow.childControlHeight = true;
				hRow.childForceExpandWidth = true;
				hRow.childForceExpandHeight = true;

				for (int c = 0; c < wordLength; c++)
				{
					GameObject tileObj = new GameObject($"Tile_{r}_{c}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(WordleTileView));
					tileObj.transform.SetParent(rowObj.transform, false);

					Image bg = tileObj.GetComponent<Image>();
					bg.raycastTarget = false;

					Outline outline = tileObj.GetComponent<Outline>();
					outline.effectDistance = new Vector2(3f, 3f);

					GameObject letterObj = new GameObject("Letter", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
					letterObj.transform.SetParent(tileObj.transform, false);
					RectTransform lRect = letterObj.GetComponent<RectTransform>();
					lRect.anchorMin = Vector2.zero;
					lRect.anchorMax = Vector2.one;
					lRect.offsetMin = Vector2.zero;
					lRect.offsetMax = Vector2.zero;

					TextMeshProUGUI letterTmp = letterObj.GetComponent<TextMeshProUGUI>();
					if (_sharedFont != null) letterTmp.font = _sharedFont;
					letterTmp.fontSize = fontSize;
					letterTmp.fontStyle = FontStyles.Bold;
					letterTmp.alignment = TextAlignmentOptions.Center;
					letterTmp.color = new Color(0.96f, 0.97f, 0.99f, 1f);
					letterTmp.raycastTarget = false;

					WordleTileView tileView = tileObj.GetComponent<WordleTileView>();
					tileView.Setup(bg, outline, letterTmp);
					_tiles[r, c] = tileView;
				}
			}
		}

		private GameObject CreateHeaderButton(Transform parent, string name, string label, Vector2 anchor, Vector2 anchoredPos, Vector2 size, Action onClick)
		{
			GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			btnObj.transform.SetParent(parent, false);

			RectTransform rect = btnObj.GetComponent<RectTransform>();
			rect.anchorMin = anchor;
			rect.anchorMax = anchor;
			rect.anchoredPosition = anchoredPos;
			rect.sizeDelta = size;

			Queens.UI.RoundedSpriteProvider.Apply(btnObj.GetComponent<Image>(), new Color(0.91f, 0.72f, 0.43f, 0.85f), 18);
			btnObj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

			GameObject innerObj = new GameObject("Inner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			innerObj.transform.SetParent(btnObj.transform, false);
			RectTransform innerRect = innerObj.GetComponent<RectTransform>();
			innerRect.anchorMin = Vector2.zero;
			innerRect.anchorMax = Vector2.one;
			innerRect.offsetMin = new Vector2(3f, 3f);
			innerRect.offsetMax = new Vector2(-3f, -3f);
			Image innerImg = innerObj.GetComponent<Image>();
			Queens.UI.RoundedSpriteProvider.Apply(innerImg, new Color(0.165f, 0.137f, 0.188f, 1f), 18);
			innerImg.raycastTarget = false;

			GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			textObj.transform.SetParent(btnObj.transform, false);
			RectTransform tRect = textObj.GetComponent<RectTransform>();
			tRect.anchorMin = Vector2.zero;
			tRect.anchorMax = Vector2.one;
			tRect.offsetMin = Vector2.zero;
			tRect.offsetMax = Vector2.zero;

			TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) tmp.font = _sharedFont;
			tmp.text = label;
			tmp.fontSize = 32f;
			tmp.fontStyle = FontStyles.Bold;
			tmp.alignment = TextAlignmentOptions.Center;
			tmp.color = new Color(0.96f, 0.97f, 0.99f, 1f);
			tmp.raycastTarget = false;

			return btnObj;
		}

		private void ToggleLanguage()
		{
			WordleLanguage nextLang = _currentLanguage == WordleLanguage.TR ? WordleLanguage.EN : WordleLanguage.TR;
			StartNewGame(nextLang, _wordLength);
		}

		private void CycleWordLength()
		{
			int nextLen = _wordLength == 5 ? 6 : (_wordLength == 6 ? 7 : 5);
			StartNewGame(_currentLanguage, nextLen);
		}

		public void StartNewGame(WordleLanguage language, int wordLength)
		{
			_currentLanguage = language;
			bool needsGridRebuild = (_tiles == null || _wordLength != wordLength);
			_wordLength = wordLength;

			if (needsGridRebuild)
				RebuildGrid(_wordLength);

			_currentGuess = new char[_wordLength];
			_targetWord = ActiveBank.GetRandomTargetWord();
			_submittedGuesses.Clear();
			_currentRow = 0;
			_currentCol = 0;
			_isGameOver = false;
			_accumulatedElapsed = 0f;
			_gameStartTime = Time.realtimeSinceStartup;
			SessionSaveService.ClearWordleSession(_currentLanguage);

			if (_titleText != null)
				_titleText.text = $"WORDLE {_wordLength}H ({_currentLanguage})";

			if (_langButtonText != null)
				_langButtonText.text = _currentLanguage.ToString();

			if (_lengthButtonText != null)
				_lengthButtonText.text = $"{_wordLength}H";

			if (_newGameButtonObj != null)
				_newGameButtonObj.SetActive(false);

			CloseDictionaryModal();
			_statusSequence?.Kill();
			if (_statusGroup != null) _statusGroup.alpha = 0f;
			if (_statusButton != null) _statusButton.interactable = false;

			for (int r = 0; r < MaxRows; r++)
			{
				for (int c = 0; c < _wordLength; c++)
				{
					_tiles[r, c].ResetTile();
				}
			}

			_keyboardView.BuildKeyboard(_currentLanguage, _sharedFont, OnLetterPressed, OnBackspacePressed, OnSubmitPressed);
		}

		private void OnLetterPressed(char letter)
		{
			if (_isGameOver || _currentCol >= _wordLength) return;

			_currentGuess[_currentCol] = letter;
			_tiles[_currentRow, _currentCol].SetLetter(letter);
			_currentCol++;
		}

		private void OnBackspacePressed()
		{
			if (_isGameOver || _currentCol <= 0) return;

			_currentCol--;
			_currentGuess[_currentCol] = '\0';
			_tiles[_currentRow, _currentCol].ClearLetter();
		}

		private void OnSubmitPressed()
		{
			if (_isGameOver) return;

			if (_currentCol < _wordLength)
			{
				ShakeCurrentRow();
				ShowStatus(_currentLanguage == WordleLanguage.TR ? "Yetersiz harf!" : "Not enough letters!");
				return;
			}

			string guessStr = new string(_currentGuess);
			if (!ActiveBank.IsValidWord(guessStr))
			{
				ShakeCurrentRow();
				ShowStatus(_currentLanguage == WordleLanguage.TR ? "Kelime sözlükte yok!" : "Not in word list!");
				return;
			}

			LetterStatus[] results = WordleEvaluator.EvaluateGuess(guessStr, _targetWord, _currentLanguage);
			_submittedGuesses.Add(WordleCulture.ToUpper(guessStr, _currentLanguage));
			bool allCorrect = true;

			for (int c = 0; c < _wordLength; c++)
			{
				_tiles[_currentRow, c].Reveal(results[c], c * 0.08f);
				_keyboardView.UpdateKeyStatus(_currentGuess[c], results[c]);
				if (results[c] != LetterStatus.Correct)
					allCorrect = false;
			}

			if (allCorrect)
			{
				_isGameOver = true;
				StatsSaveService.AddPlayTime(Mathf.Max(0f, Time.realtimeSinceStartup - _gameStartTime));
				StatsSaveService.RecordWordleWin(_currentRow + 1, _targetWord, _currentLanguage.ToString(), _wordLength);
				SessionSaveService.ClearWordleSession(_currentLanguage);
				_gameStartTime = 0f;
				ShowPersistentResult(_targetWord, won: true);
				if (_newGameButtonObj != null) _newGameButtonObj.SetActive(true);
				return;
			}

			_currentRow++;
			_currentCol = 0;
			Array.Clear(_currentGuess, 0, _wordLength);

			if (_currentRow >= MaxRows)
			{
				_isGameOver = true;
				StatsSaveService.AddPlayTime(Mathf.Max(0f, Time.realtimeSinceStartup - _gameStartTime));
				StatsSaveService.RecordWordleLoss(_currentLanguage.ToString(), _wordLength);
				SessionSaveService.ClearWordleSession(_currentLanguage);
				_gameStartTime = 0f;
				ShowPersistentResult(_targetWord, won: false);
				if (_newGameButtonObj != null) _newGameButtonObj.SetActive(true);
			}
			else
			{
				SaveActiveSession();
			}
		}

		private void ShowPersistentResult(string word, bool won)
		{
			if (_statusText == null || _statusGroup == null) return;

			_statusSequence?.Kill();
			if (_currentLanguage == WordleLanguage.TR)
			{
				_statusText.text = won
					? $"TEBRİKLER! {word} (Anlamı için tıkla)"
					: $"Kelime: {word} (Anlamı için tıkla)";
			}
			else
			{
				_statusText.text = won
					? $"SPLENDID! {word} (Tap for meaning)"
					: $"Answer: {word} (Tap for meaning)";
			}

			_statusGroup.alpha = 0f;
			_statusGroup.DOFade(1f, 0.25f);
			if (_statusButton != null) _statusButton.interactable = true;
		}

		private async void OpenDictionaryModal()
		{
			if (_dictModalObj == null || string.IsNullOrEmpty(_targetWord)) return;

			_dictCts?.Cancel();
			_dictCts?.Dispose();
			_dictCts = new CancellationTokenSource();
			CancellationToken token = _dictCts.Token;

			_dictModalObj.SetActive(true);
			_dictWordTitle.text = _targetWord;
			_dictBodyText.text = _currentLanguage == WordleLanguage.TR ? "Sözlükten getiriliyor..." : "Fetching definition...";

			string meaning = await _dictionaryService.GetDefinitionAsync(_targetWord, _currentLanguage, token);
			if (!token.IsCancellationRequested && _dictBodyText != null)
			{
				_dictBodyText.text = meaning;
			}
		}

		private void CloseDictionaryModal()
		{
			_dictCts?.Cancel();
			if (_dictModalObj != null)
				_dictModalObj.SetActive(false);
		}

		private void ShakeCurrentRow()
		{
			if (_rowRects == null || _currentRow >= _rowRects.Length) return;
			_rowRects[_currentRow].DOKill(true);
			_rowRects[_currentRow].DOShakeAnchorPos(0.3f, new Vector2(14f, 0f), 18, 0f, false, true);
		}

		private void ShowStatus(string message, float staySeconds = 1.4f)
		{
			if (_statusText == null || _statusGroup == null) return;

			_statusSequence?.Kill();
			_statusText.text = message;
			_statusGroup.alpha = 0f;

			_statusSequence = DOTween.Sequence()
				.Append(_statusGroup.DOFade(1f, 0.15f))
				.AppendInterval(staySeconds)
				.Append(_statusGroup.DOFade(0f, 0.25f));
		}

		private void OnApplicationPause(bool pauseStatus)
		{
			if (pauseStatus) SaveActiveSession();
		}

		private void OnApplicationQuit()
		{
			SaveActiveSession();
		}

		private void OnDestroy()
		{
			SaveActiveSession();
			_dictCts?.Cancel();
			_dictCts?.Dispose();
			_statusSequence?.Kill();
		}
	}
}
