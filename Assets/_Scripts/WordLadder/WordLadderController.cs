using System;
using System.Collections.Generic;
using System.Threading;
using DG.Tweening;
using Queens.Data;
using Queens.Managers;
using Queens.UI;
using Queens.WordLadder.Model;
using Queens.Wordle.Model;
using Queens.Wordle.View;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Queens.WordLadder.Controller
{
	[RequireComponent(typeof(RectTransform))]
	public class WordLadderController : MonoBehaviour
	{
		private const int WordLength = 4;

		public event Action OnBackToMenuRequested;
		public event Action OnBackToDailyMenuRequested;
		public event Action OnSettingsRequested;

		private WordLadderBank _trBank;
		private WordLadderBank _enBank;
		private WordleLanguage _currentLanguage = WordleLanguage.TR;

		private WordLadderPuzzle _currentPuzzle;
		private readonly List<string> _steps = new List<string>();
		private List<string> _preResetSteps;
		private string _currentInput = string.Empty;
		private bool _isGameOver;
		private bool _isBuilt;
		private float _gameStartTime;

		private RectTransform _stepsContent;
		private ScrollRect _stepsScroll;
		private readonly TextMeshProUGUI[] _startTileTexts = new TextMeshProUGUI[WordLength];
		private readonly TextMeshProUGUI[] _targetTileTexts = new TextMeshProUGUI[WordLength];
		private readonly TextMeshProUGUI[] _inputTileTexts = new TextMeshProUGUI[WordLength];
		private readonly Image[] _inputTileBgs = new Image[WordLength];
		private TextMeshProUGUI _titleText;
		private TextMeshProUGUI _stepCountText;
		private TextMeshProUGUI _langButtonText;
		private RectTransform _inputRowRect;
		private TextMeshProUGUI _statusText;
		private CanvasGroup _statusGroup;
		private Button _statusButton;
		private GameObject _newGameButtonObj;
		private GameObject _bestRouteButtonObj;
		private TextMeshProUGUI _bestRouteButtonText;
		private GameObject _dailyShareButtonObj;
		private TextMeshProUGUI _dailyShareButtonText;
		private string _lastShareText;
		private GameObject _langButtonObj;
		private WordleKeyboardView _keyboardView;

		private bool _isDailyMode;
		private bool _usedHint;
		private bool _showingBestRoute;
		private string _dailyDateKey;
		private string _dailyModeKey;

		private GameObject _dictModalObj;
		private TextMeshProUGUI _dictWordTitle;
		private TextMeshProUGUI _dictBodyText;
		private readonly WordleDictionaryService _dictionaryService = new WordleDictionaryService();
		private CancellationTokenSource _dictCts;

		private TMP_FontAsset _sharedFont;
		private Sprite _roundedSprite;
		private Sequence _statusSequence;

		private static readonly Color StartTileColor = new Color(0.20f, 0.29f, 0.39f, 0.98f);
		private static readonly Color TargetTileColor = new Color(0.20f, 0.45f, 0.34f, 0.98f);
		private static readonly Color InputEmptyColor = new Color(0.11f, 0.09f, 0.14f, 0.92f);
		private static readonly Color InputFilledColor = new Color(0.19f, 0.16f, 0.23f, 0.98f);
		private static readonly Color StepNormalColor = new Color(0.20f, 0.17f, 0.24f, 0.96f);
		private static readonly Color StepChangedColor = new Color(0.83f, 0.52f, 0.18f, 1f);
		private static readonly Color StepMatchColor = new Color(0.24f, 0.58f, 0.42f, 1f);

		private WordLadderBank ActiveBank
		{
			get
			{
				if (_currentLanguage == WordleLanguage.TR)
					return _trBank ??= WordLadderBank.GetOrCreateSync(WordleLanguage.TR);
				return _enBank ??= WordLadderBank.GetOrCreateSync(WordleLanguage.EN);
			}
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

		private void OnApplicationPause(bool pauseStatus)
		{
			HandleBackgroundState(pauseStatus);
		}

		private void OnApplicationFocus(bool hasFocus)
		{
			HandleBackgroundState(!hasFocus);
		}

		private void HandleBackgroundState(bool paused)
		{
			if (!_isBuilt || _isGameOver || !gameObject.activeInHierarchy) return;
			if (paused)
			{
				SaveActiveSession();
				if (_gameStartTime > 0f)
				{
					StatsSaveService.AddPlayTime(Mathf.Max(0f, Time.realtimeSinceStartup - _gameStartTime));
					StatsSaveService.Save();
					_gameStartTime = 0f;
				}
			}
			else
			{
				_gameStartTime = Time.realtimeSinceStartup;
			}
		}

		private void OnApplicationQuit() => SaveActiveSession();

		private bool IsBlockingModalOpen()
		{
			Transform htp = transform.Find("HowToPlayModal");
			if (htp != null && htp.gameObject.activeSelf) return true;
			Transform dict = transform.Find("DictionaryModal");
			if (dict != null && dict.gameObject.activeSelf) return true;
			Transform settings = transform.parent != null ? transform.parent.Find("SettingsPanel") : null;
			return settings != null && settings.gameObject.activeSelf;
		}

		private void Update()
		{
			if (!_isBuilt || _isGameOver || Keyboard.current == null || IsBlockingModalOpen()) return;

			if (Keyboard.current.backspaceKey.wasPressedThisFrame)
				OnBackspacePressed();
			else if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
				OnSubmitStep();
		}

		private void HandlePhysicalTextInput(char c)
		{
			if (!_isBuilt || _isGameOver || IsBlockingModalOpen() || !char.IsLetter(c)) return;
			string upper = WordleCulture.ToUpper(c.ToString(), _currentLanguage);
			if (upper.Length == 1) OnLetterPressed(upper[0]);
		}

		public void OpenWordLadder(WordleLanguage language)
		{
			_isDailyMode = false;
			gameObject.SetActive(true);
			EnsureBuilt();
			if (_langButtonObj != null) _langButtonObj.SetActive(true);

			ActiveWordLadderSession saved = SessionSaveService.GetWordLadderSession(language, isDaily: false);
			if (saved.hasActiveGame && saved.steps != null && saved.steps.Count > 1 &&
				!string.IsNullOrEmpty(saved.startWord) && !string.IsNullOrEmpty(saved.targetWord))
			{
				RestoreFromSession(saved);
				return;
			}

			StartNewGame(language);
			if (!StatsSaveService.HasSeenHowTo("ladder"))
			{
				StatsSaveService.MarkHowToSeen("ladder");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.WordLadder, _sharedFont);
			}
		}

		public void OpenDailyWordLadder(WordleLanguage language, string dateKey, int seed)
		{
			_isDailyMode = true;
			_dailyDateKey = dateKey;
			_dailyModeKey = language == WordleLanguage.TR ? "ladder_tr" : "ladder_en";
			gameObject.SetActive(true);
			EnsureBuilt();
			if (_langButtonObj != null) _langButtonObj.SetActive(false);

			DailyPuzzleResult completed = DailySaveService.GetResult(dateKey, _dailyModeKey);
			if (completed != null && completed.completed && completed.detailLines != null && completed.detailLines.Count >= 1)
			{
				ShowCompletedDailyWordLadder(language, completed, seed);
				return;
			}

			ActiveWordLadderSession saved = SessionSaveService.GetWordLadderSession(language, isDaily: true);
			if (saved.hasActiveGame && saved.dateKey == dateKey && saved.steps != null && saved.steps.Count > 1)
			{
				RestoreFromSession(saved, seed);
				return;
			}

			StartNewGame(language, seed);
			if (!StatsSaveService.HasSeenHowTo("ladder"))
			{
				StatsSaveService.MarkHowToSeen("ladder");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.WordLadder, _sharedFont);
			}
		}

		private void RestoreFromSession(ActiveWordLadderSession saved, int? deterministicSeed = null)
		{
			StartNewGame(saved.language, deterministicSeed);
			if (saved.steps != null && saved.steps.Count > 1)
			{
				_steps.Clear();
				_steps.AddRange(saved.steps);
				ClearStepsKeepingInput();
				for (int i = 1; i < _steps.Count; i++)
					CreateStepCard(_steps[i - 1], _steps[i], i);
			}
			_usedHint = saved.usedHint;
			UpdateStepCountText();
		}

		private void SaveActiveSession()
		{
			if (!_isBuilt || _isGameOver || _steps.Count <= 1) return;
			ActiveWordLadderSession s = SessionSaveService.GetWordLadderSession(_currentLanguage, _isDailyMode);
			s.hasActiveGame = true;
			s.dateKey = _isDailyMode ? _dailyDateKey : string.Empty;
			s.language = _currentLanguage;
			s.startWord = _currentPuzzle.StartWord;
			s.targetWord = _currentPuzzle.TargetWord;
			s.steps = new List<string>(_steps);
			s.usedHint = _usedHint;
			SessionSaveService.Save();
		}

		private void ShowCompletedDailyWordLadder(WordleLanguage language, DailyPuzzleResult res, int seed)
		{
			StartNewGame(language, seed);
			_steps.Clear();
			_steps.AddRange(res.detailLines);
			for (int i = 1; i < _steps.Count; i++)
				CreateStepCard(_steps[i - 1], _steps[i], i);

			_isGameOver = true;
			_usedHint = res.usedHint;
			UpdateStepCountText();
			if (_inputRowRect != null) _inputRowRect.gameObject.SetActive(false);
			if (_keyboardView != null) _keyboardView.gameObject.SetActive(false);
			if (_newGameButtonObj != null) _newGameButtonObj.SetActive(false);

			int stepCount = Mathf.Max(1, _steps.Count - 1);
			if (_bestRouteButtonObj != null)
			{
				bool canShowRoute = _currentPuzzle.ShortestPath != null && _currentPuzzle.ShortestPath.Count > 1;
				if (_bestRouteButtonText != null)
					_bestRouteButtonText.text = ThemeManager.IsTurkish ? "En Kısa Rota" : "Best Route";
				_bestRouteButtonObj.SetActive(canShowRoute);
			}
			if (_dailyShareButtonObj != null)
			{
				bool tr = ThemeManager.IsTurkish;
				string modeTitle = _currentLanguage == WordleLanguage.TR
					? (tr ? "Günlük Merdiven (TR)" : "Daily Word Ladder (TR)")
					: (tr ? "Günlük Merdiven (EN)" : "Daily Word Ladder (EN)");
				_lastShareText = DailySaveService.BuildShareText(_dailyDateKey, modeTitle, res.won, res.scoreSummary, _usedHint, tr);
				if (_dailyShareButtonText != null) _dailyShareButtonText.text = tr ? "Paylaş" : "Share";
				_dailyShareButtonObj.SetActive(true);
			}
			if (_statusText != null && _statusGroup != null)
			{
				int best = _currentPuzzle.ShortestPath != null ? Mathf.Max(1, _currentPuzzle.ShortestPath.Count - 1) : 3;
				_statusText.text = res.won
					? (ThemeManager.IsTurkish
						? $"TEBRİKLER! {stepCount} adımda (En kısa: {best}) — Anlamı için tıkla"
						: $"SOLVED in {stepCount} steps! (Best: {best}) — Tap for meaning")
					: (ThemeManager.IsTurkish
						? $"Hedef: {_currentPuzzle.TargetWord} — Anlamı için tıkla"
						: $"Target: {_currentPuzzle.TargetWord} — Tap for meaning");
				_statusGroup.alpha = 1f;
				if (_statusButton != null) _statusButton.interactable = true;
			}
		}

		public void CloseWordLadder()
		{
			SaveActiveSession();
			if (_isBuilt && !_isGameOver && _gameStartTime > 0f)
			{
				StatsSaveService.AddPlayTime(Mathf.Max(0f, Time.realtimeSinceStartup - _gameStartTime));
				StatsSaveService.Save();
				_gameStartTime = 0f;
			}
			gameObject.SetActive(false);
		}

		private void EnsureBuilt()
		{
			if (_isBuilt) return;
			_isBuilt = true;

			if (GetComponent<SafeAreaFitter>() == null)
				gameObject.AddComponent<SafeAreaFitter>();

			_roundedSprite = RoundedSpriteProvider.Get(18);

			var existingTmp = FindAnyObjectByType<TextMeshProUGUI>(FindObjectsInactive.Include);
			_sharedFont = WordGameUIHelper.GetSharedBoldFont(existingTmp != null ? existingTmp.font : null);

			BuildUI();
			ThemeManager.ApplyToScene(transform.parent, null);
		}

		private void BuildUI()
		{
			// 1. Üst Bar
			GameObject topBar = new GameObject("LadderTopPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			topBar.transform.SetParent(transform, false);
			RectTransform topRect = topBar.GetComponent<RectTransform>();
			topRect.anchorMin = new Vector2(0f, 1f);
			topRect.anchorMax = new Vector2(1f, 1f);
			topRect.pivot = new Vector2(0.5f, 1f);
			topRect.anchoredPosition = Vector2.zero;
			topRect.sizeDelta = new Vector2(0f, 150f);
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
			bleedImg.color = new Color(0.10f, 0.08f, 0.12f, 0.90f);
			bleedImg.raycastTarget = false;

			CreateButton(topBar.transform, "BackBtn", "X", new Vector2(0f, 0.5f), new Vector2(75f, 0f), new Vector2(100f, 100f), () =>
			{
				CloseWordLadder();
				if (_isDailyMode) OnBackToDailyMenuRequested?.Invoke();
				else OnBackToMenuRequested?.Invoke();
			});

			CreateButton(topBar.transform, "GiveUpBtn", "Pes", new Vector2(0f, 0.5f), new Vector2(188f, 0f), new Vector2(100f, 100f), GiveUpLadder);

			GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			titleObj.transform.SetParent(topBar.transform, false);
			RectTransform titleRect = titleObj.GetComponent<RectTransform>();
			titleRect.anchorMin = new Vector2(0.5f, 0.5f);
			titleRect.anchorMax = new Vector2(0.5f, 0.5f);
			titleRect.anchoredPosition = new Vector2(-10f, 16f);
			titleRect.sizeDelta = new Vector2(360f, 56f);
			_titleText = titleObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _titleText.font = _sharedFont;
			_titleText.fontSize = 28f;
			_titleText.fontStyle = FontStyles.Bold;
			_titleText.alignment = TextAlignmentOptions.Center;
			_titleText.color = new Color(0.95f, 0.80f, 0.48f, 1f);
			_titleText.raycastTarget = false;

			GameObject cntObj = new GameObject("StepCount", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			cntObj.transform.SetParent(topBar.transform, false);
			RectTransform cntRect = cntObj.GetComponent<RectTransform>();
			cntRect.anchorMin = new Vector2(0.5f, 0.5f);
			cntRect.anchorMax = new Vector2(0.5f, 0.5f);
			cntRect.anchoredPosition = new Vector2(-10f, -30f);
			cntRect.sizeDelta = new Vector2(380f, 44f);
			_stepCountText = cntObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _stepCountText.font = _sharedFont;
			_stepCountText.fontSize = 22f;
			_stepCountText.alignment = TextAlignmentOptions.Center;
			_stepCountText.color = new Color(0.88f, 0.86f, 0.82f, 1f);
			_stepCountText.raycastTarget = false;

			_langButtonObj = CreateButton(topBar.transform, "LangBtn", "TR", new Vector2(1f, 0.5f), new Vector2(-280f, 0f), new Vector2(92f, 96f), ToggleLanguage);
			_langButtonText = _langButtonObj.GetComponentInChildren<TextMeshProUGUI>();

			CreateButton(topBar.transform, "HowToBtn", "?", new Vector2(1f, 0.5f), new Vector2(-178f, 0f), new Vector2(88f, 96f), () =>
			{
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.WordLadder, _sharedFont);
			});

			GameObject lSetBtn = CreateButton(topBar.transform, "InGameSettingsBtn", "", new Vector2(1f, 0.5f), new Vector2(-76f, 0f), new Vector2(104f, 96f), () => OnSettingsRequested?.Invoke());
			WordGameUIHelper.ApplyGearIcon(lSetBtn, 46f);

			// 2. Bildirim Toast
			GameObject statusObj = new GameObject("StatusToast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(Button));
			statusObj.transform.SetParent(transform, false);
			RectTransform statusRect = statusObj.GetComponent<RectTransform>();
			statusRect.anchorMin = new Vector2(0.5f, 1f);
			statusRect.anchorMax = new Vector2(0.5f, 1f);
			statusRect.anchoredPosition = new Vector2(0f, -195f);
			statusRect.sizeDelta = new Vector2(740f, 76f);
			RoundedSpriteProvider.Apply(statusObj.GetComponent<Image>(), new Color(0.12f, 0.10f, 0.15f, 0.96f), 18);
			_statusGroup = statusObj.GetComponent<CanvasGroup>();
			_statusGroup.alpha = 0f;
			_statusButton = statusObj.GetComponent<Button>();
			_statusButton.interactable = false;
			_statusButton.onClick.AddListener(OpenDictionaryModal);

			GameObject stTextObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			stTextObj.transform.SetParent(statusObj.transform, false);
			StretchFull(stTextObj.GetComponent<RectTransform>());
			_statusText = stTextObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _statusText.font = _sharedFont;
			_statusText.fontSize = 24f;
			_statusText.fontStyle = FontStyles.Bold;
			_statusText.alignment = TextAlignmentOptions.Center;
			_statusText.color = Color.white;
			_statusText.raycastTarget = false;

			// 3. Başlangıç Kelimesi Kutucukları (Üst)
			CreateTileRow(transform, "StartTileRow", new Vector2(0.06f, 0.818f), new Vector2(0.94f, 0.885f), StartTileColor, new Color(0.91f, 0.72f, 0.43f, 0.85f), _startTileTexts, null);

			// 4. Orta Adımlar Listesi (Kaydırılabilir)
			GameObject scrollObj = new GameObject("StepsScroll", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
			scrollObj.transform.SetParent(transform, false);
			RectTransform scrollRect = scrollObj.GetComponent<RectTransform>();
			scrollRect.anchorMin = new Vector2(0.06f, 0.508f);
			scrollRect.anchorMax = new Vector2(0.94f, 0.805f);
			scrollRect.offsetMin = Vector2.zero;
			scrollRect.offsetMax = Vector2.zero;

			GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			contentObj.transform.SetParent(scrollObj.transform, false);
			_stepsContent = contentObj.GetComponent<RectTransform>();
			_stepsContent.anchorMin = new Vector2(0f, 1f);
			_stepsContent.anchorMax = new Vector2(1f, 1f);
			_stepsContent.pivot = new Vector2(0.5f, 1f);
			_stepsContent.anchoredPosition = Vector2.zero;
			_stepsContent.sizeDelta = Vector2.zero;

			VerticalLayoutGroup vLayout = contentObj.GetComponent<VerticalLayoutGroup>();
			vLayout.spacing = 18f;
			vLayout.padding = new RectOffset(0, 0, 10, 10);
			vLayout.childAlignment = TextAnchor.UpperCenter;
			vLayout.childControlWidth = true;
			vLayout.childControlHeight = false;
			vLayout.childForceExpandWidth = true;
			vLayout.childForceExpandHeight = false;
			contentObj.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_stepsScroll = scrollObj.GetComponent<ScrollRect>();
			_stepsScroll.viewport = scrollRect;
			_stepsScroll.content = _stepsContent;
			_stepsScroll.horizontal = false;
			_stepsScroll.vertical = true;
			_stepsScroll.movementType = ScrollRect.MovementType.Clamped;

			// 5. Aktif 4 Kutucuklu Tahmin Satırı + Alttaki Buton Satırı (İpucu / Geri / Onayla)
			BuildInputAndActionRows();

			// 6. Hedef Kelime Kutucukları (Adımların hemen altında, butonların üstünde)
			CreateTileRow(transform, "TargetTileRow", new Vector2(0.06f, 0.428f), new Vector2(0.94f, 0.496f), TargetTileColor, new Color(0.38f, 0.84f, 0.58f, 0.90f), _targetTileTexts, null);

			// 7. Sanal Klavye
			GameObject kbObj = new GameObject("LadderVirtualKeyboard", typeof(RectTransform), typeof(WordleKeyboardView));
			kbObj.transform.SetParent(transform, false);
			RectTransform kbRect = kbObj.GetComponent<RectTransform>();
			kbRect.anchorMin = new Vector2(0.015f, 0.06f);
			kbRect.anchorMax = new Vector2(0.985f, 0.335f);
			kbRect.offsetMin = Vector2.zero;
			kbRect.offsetMax = Vector2.zero;
			_keyboardView = kbObj.GetComponent<WordleKeyboardView>();

			// 8. Oyun Sonu Yeni Merdiven, En Kısa Rota ve Paylaş Butonları
			_bestRouteButtonObj = CreateButton(transform, "BestRouteLadderBtn", "En Kısa Rota", new Vector2(0.5f, 0.255f), Vector2.zero, new Vector2(460f, 84f), ToggleRouteView);
			_bestRouteButtonText = _bestRouteButtonObj.GetComponentInChildren<TextMeshProUGUI>();
			_bestRouteButtonObj.SetActive(false);

			_newGameButtonObj = CreateButton(transform, "NewLadderBtn", "Yeni Merdiven / New Ladder", new Vector2(0.5f, 0.145f), Vector2.zero, new Vector2(520f, 94f), () => { SoundManager.PlayNewPuzzle(); StartNewGame(_currentLanguage); });
			_newGameButtonObj.SetActive(false);

			_dailyShareButtonObj = CreateButton(transform, "DailyShareLadderBtn", "Paylaş / Share", new Vector2(0.5f, 0.145f), Vector2.zero, new Vector2(420f, 94f), () =>
			{
				if (!string.IsNullOrEmpty(_lastShareText))
				{
					GUIUtility.systemCopyBuffer = _lastShareText;
					if (_dailyShareButtonText != null)
						_dailyShareButtonText.text = ThemeManager.IsTurkish ? "Kopyalandı!" : "Copied!";
				}
			});
			_dailyShareButtonText = _dailyShareButtonObj.GetComponentInChildren<TextMeshProUGUI>();
			_dailyShareButtonObj.SetActive(false);

			// 9. Sözlük Modalı
			BuildDictionaryModal();
			statusObj.transform.SetAsLastSibling();
			_dictModalObj.transform.SetAsLastSibling();
		}

		private void CreateTileRow(
			Transform parent,
			string name,
			Vector2 anchorMin,
			Vector2 anchorMax,
			Color fillColor,
			Color borderColor,
			TextMeshProUGUI[] outTexts,
			Image[] outBgs)
		{
			GameObject rowObj = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
			rowObj.transform.SetParent(parent, false);
			RectTransform rowRect = rowObj.GetComponent<RectTransform>();
			rowRect.anchorMin = anchorMin;
			rowRect.anchorMax = anchorMax;
			rowRect.offsetMin = Vector2.zero;
			rowRect.offsetMax = Vector2.zero;

			HorizontalLayoutGroup h = rowObj.GetComponent<HorizontalLayoutGroup>();
			h.spacing = 12f;
			h.childAlignment = TextAnchor.MiddleCenter;
			h.childControlWidth = false;
			h.childControlHeight = false;
			h.childForceExpandWidth = false;
			h.childForceExpandHeight = false;

			for (int i = 0; i < WordLength; i++)
			{
				GameObject tileObj = new GameObject($"Tile_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
				tileObj.transform.SetParent(rowObj.transform, false);
				tileObj.GetComponent<RectTransform>().sizeDelta = new Vector2(116f, 116f);

				Image bg = tileObj.GetComponent<Image>();
				RoundedSpriteProvider.Apply(bg, fillColor, 14);
				Outline outline = tileObj.GetComponent<Outline>();
				outline.effectColor = borderColor;
				outline.effectDistance = new Vector2(2.5f, 2.5f);

				GameObject txtObj = new GameObject("Letter", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				txtObj.transform.SetParent(tileObj.transform, false);
				StretchFull(txtObj.GetComponent<RectTransform>());
				TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) tmp.font = _sharedFont;
				tmp.fontSize = 44f;
				tmp.fontStyle = FontStyles.Bold;
				tmp.alignment = TextAlignmentOptions.Center;
				tmp.color = Color.white;
				tmp.raycastTarget = false;

				if (outTexts != null) outTexts[i] = tmp;
				if (outBgs != null) outBgs[i] = bg;
			}
		}

		private void BuildInputAndActionRows()
		{
			// 4 Kutucuklu Aktif Giriş Satırı (_stepsContent içinde, üstten başlar ve tahmin yaptıkça aşağı kayar)
			GameObject inputRow = new GameObject("LadderInputTiles", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
			inputRow.transform.SetParent(_stepsContent, false);
			_inputRowRect = inputRow.GetComponent<RectTransform>();
			_inputRowRect.sizeDelta = new Vector2(0f, 122f);
			inputRow.GetComponent<LayoutElement>().minHeight = 122f;

			HorizontalLayoutGroup h = inputRow.GetComponent<HorizontalLayoutGroup>();
			h.spacing = 14f;
			h.childAlignment = TextAnchor.MiddleCenter;
			h.childControlWidth = false;
			h.childControlHeight = false;
			h.childForceExpandWidth = false;
			h.childForceExpandHeight = false;

			for (int i = 0; i < WordLength; i++)
			{
				GameObject tileObj = new GameObject($"InTile_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
				tileObj.transform.SetParent(inputRow.transform, false);
				tileObj.GetComponent<RectTransform>().sizeDelta = new Vector2(116f, 116f);

				Image bg = tileObj.GetComponent<Image>();
				RoundedSpriteProvider.Apply(bg, InputEmptyColor, 14);
				Outline outline = tileObj.GetComponent<Outline>();
				outline.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.90f);
				outline.effectDistance = new Vector2(2.5f, 2.5f);

				GameObject txtObj = new GameObject("Letter", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				txtObj.transform.SetParent(tileObj.transform, false);
				StretchFull(txtObj.GetComponent<RectTransform>());
				TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) tmp.font = _sharedFont;
				tmp.fontSize = 44f;
				tmp.fontStyle = FontStyles.Bold;
				tmp.alignment = TextAlignmentOptions.Center;
				tmp.color = Color.white;
				tmp.raycastTarget = false;

				_inputTileBgs[i] = bg;
				_inputTileTexts[i] = tmp;
			}

			// İpucu / Geri Al / Sıfırla / Onayla Butonları (alttaki hedef kelimenin altında, klavyenin hemen üstünde)
			GameObject actRow = new GameObject("LadderActions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
			actRow.transform.SetParent(transform, false);
			RectTransform actRect = actRow.GetComponent<RectTransform>();
			actRect.anchorMin = new Vector2(0.05f, 0.348f);
			actRect.anchorMax = new Vector2(0.95f, 0.415f);
			actRect.offsetMin = Vector2.zero;
			actRect.offsetMax = Vector2.zero;

			HorizontalLayoutGroup actHlg = actRow.GetComponent<HorizontalLayoutGroup>();
			actHlg.spacing = 12f;
			actHlg.childAlignment = TextAnchor.MiddleCenter;
			actHlg.childControlWidth = true;
			actHlg.childControlHeight = true;
			actHlg.childForceExpandWidth = true;
			actHlg.childForceExpandHeight = true;

			CreateButton(actRow.transform, "HintBtn", ThemeManager.IsTurkish ? "İpucu" : "Hint", Vector2.zero, Vector2.zero, Vector2.zero, UseHint);
			CreateButton(actRow.transform, "UndoBtn", ThemeManager.IsTurkish ? "Geri Al" : "Undo", Vector2.zero, Vector2.zero, Vector2.zero, UndoLastStep);
			CreateButton(actRow.transform, "ResetLadderBtn", ThemeManager.IsTurkish ? "Sıfırla" : "Reset", Vector2.zero, Vector2.zero, Vector2.zero, ResetLadder);
			CreateButton(actRow.transform, "SubmitBtn", ThemeManager.IsTurkish ? "ONAYLA" : "SUBMIT", Vector2.zero, Vector2.zero, Vector2.zero, OnSubmitStep);

			foreach (TextMeshProUGUI btnTmp in actRow.GetComponentsInChildren<TextMeshProUGUI>(true))
			{
				btnTmp.enableAutoSizing = true;
				btnTmp.fontSizeMin = 18f;
				btnTmp.fontSizeMax = 28f;
			}
		}

		private void ToggleLanguage()
		{
			StartNewGame(_currentLanguage == WordleLanguage.TR ? WordleLanguage.EN : WordleLanguage.TR);
		}

		public void StartNewGame(WordleLanguage language, int? deterministicSeed = null)
		{
			_currentLanguage = language;
			_currentPuzzle = deterministicSeed.HasValue
				? ActiveBank.CreateDeterministicPuzzle(deterministicSeed.Value)
				: ActiveBank.CreatePuzzle();
			_steps.Clear();
			_preResetSteps = null;
			_steps.Add(_currentPuzzle.StartWord);
			_currentInput = string.Empty;
			_isGameOver = false;
			_usedHint = false;
			_showingBestRoute = false;
			_gameStartTime = Time.realtimeSinceStartup;

			if (_titleText != null) _titleText.text = ThemeManager.IsTurkish ? $"KELİME MERDİVENİ ({_currentLanguage})" : $"WORD LADDER ({_currentLanguage})";
			if (_langButtonText != null) _langButtonText.text = _currentLanguage.ToString();
			if (_langButtonObj != null) _langButtonObj.SetActive(!_isDailyMode);

			SetTileRowLetters(_startTileTexts, _currentPuzzle.StartWord);
			SetTileRowLetters(_targetTileTexts, _currentPuzzle.TargetWord);
			UpdateStepCountText();

			if (_newGameButtonObj != null) _newGameButtonObj.SetActive(false);
			if (_bestRouteButtonObj != null) _bestRouteButtonObj.SetActive(false);
			if (_dailyShareButtonObj != null) _dailyShareButtonObj.SetActive(false);
			if (_keyboardView != null)
			{
				_keyboardView.gameObject.SetActive(true);
				_keyboardView.BuildKeyboard(_currentLanguage, _sharedFont, OnLetterPressed, OnBackspacePressed, OnSubmitStep, _roundedSprite, includeEnterKey: false);
			}

			RefreshInputDisplay();
			CloseDictionaryModal();
			_statusSequence?.Kill();
			if (_statusGroup != null) _statusGroup.alpha = 0f;
			if (_statusButton != null) _statusButton.interactable = false;

			ClearStepsKeepingInput();
			if (_inputRowRect != null)
			{
				_inputRowRect.gameObject.SetActive(true);
				_inputRowRect.SetAsLastSibling();
			}
		}

		private static void SetTileRowLetters(TextMeshProUGUI[] texts, string word)
		{
			for (int i = 0; i < WordLength; i++)
			{
				if (texts[i] != null)
					texts[i].text = (!string.IsNullOrEmpty(word) && i < word.Length) ? word[i].ToString() : string.Empty;
			}
		}

		private void OnLetterPressed(char c)
		{
			if (_isGameOver || _currentInput.Length >= WordLength) return;
			_currentInput += WordleCulture.ToUpper(c.ToString(), _currentLanguage);
			RefreshInputDisplay();
			Queens.Managers.SoundManager.PlayTap();
		}

		private void OnBackspacePressed()
		{
			if (_isGameOver || _currentInput.Length == 0) return;
			_currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
			RefreshInputDisplay();
			Queens.Managers.SoundManager.PlayErase();
		}

		private void RefreshInputDisplay()
		{
			for (int i = 0; i < WordLength; i++)
			{
				bool hasChar = i < _currentInput.Length;
				if (_inputTileTexts[i] != null)
					_inputTileTexts[i].text = hasChar ? _currentInput[i].ToString() : string.Empty;
				if (_inputTileBgs[i] != null)
					_inputTileBgs[i].color = hasChar ? InputFilledColor : InputEmptyColor;
			}
		}

		private void UndoLastStep()
		{
			if (_isGameOver) return;

			if (_steps.Count <= 1)
			{
				if (_preResetSteps != null && _preResetSteps.Count > 1)
				{
					_steps.Clear();
					_steps.AddRange(_preResetSteps);
					_preResetSteps = null;
					ClearStepsKeepingInput();
					for (int i = 1; i < _steps.Count; i++)
						CreateStepCard(_steps[i - 1], _steps[i], i);
					if (_inputRowRect != null) _inputRowRect.SetAsLastSibling();
					UpdateStepCountText();
				}
				return;
			}

			_steps.RemoveAt(_steps.Count - 1);
			for (int i = _stepsContent.childCount - 1; i >= 0; i--)
			{
				Transform ch = _stepsContent.GetChild(i);
				if (ch != _inputRowRect)
				{
					Destroy(ch.gameObject);
					break;
				}
			}
			if (_inputRowRect != null) _inputRowRect.SetAsLastSibling();
			UpdateStepCountText();
		}

		private void ResetLadder()
		{
			if (_isGameOver || _currentPuzzle.StartWord == null || _steps.Count <= 1) return;
			_preResetSteps = new List<string>(_steps);
			_steps.Clear();
			_steps.Add(_currentPuzzle.StartWord);
			_currentInput = string.Empty;
			ClearStepsKeepingInput();
			RefreshInputDisplay();
			UpdateStepCountText();
			if (_inputRowRect != null) _inputRowRect.SetAsLastSibling();
		}

		private void ToggleRouteView()
		{
			var path = _currentPuzzle.ShortestPath;
			if (path == null || path.Count < 2) return;

			if (!_showingBestRoute)
			{
				ClearStepsKeepingInput();
				for (int i = 1; i < path.Count; i++)
					CreateStepCard(path[i - 1], path[i], i);

				_showingBestRoute = true;
				if (_bestRouteButtonText != null)
					_bestRouteButtonText.text = ThemeManager.IsTurkish ? "Çözümüne Dön" : "My Solution";
				if (_statusText != null)
				{
					string route = string.Join(" → ", path);
					_statusText.text = ThemeManager.IsTurkish
						? $"En kısa rota ({path.Count - 1} adım): {route}"
						: $"Best route ({path.Count - 1} steps): {route}";
				}
			}
			else
			{
				ClearStepsKeepingInput();
				for (int i = 1; i < _steps.Count; i++)
					CreateStepCard(_steps[i - 1], _steps[i], i);

				_showingBestRoute = false;
				if (_bestRouteButtonText != null)
					_bestRouteButtonText.text = ThemeManager.IsTurkish ? "En Kısa Rota" : "Best Route";
				if (_statusText != null)
				{
					int stepCount = Mathf.Max(1, _steps.Count - 1);
					int best = Mathf.Max(1, path.Count - 1);
					_statusText.text = ThemeManager.IsTurkish
						? $"TEBRİKLER! {stepCount} adımda (En kısa: {best}) — Anlamı için tıkla"
						: $"SOLVED in {stepCount} steps! (Best: {best}) — Tap for meaning";
				}
			}
		}

		private void UseHint()
		{
			if (_isGameOver || _steps.Count == 0) return;

			string currentLast = _steps[_steps.Count - 1];
			List<string> path = ActiveBank.FindShortestPath(currentLast, _currentPuzzle.TargetWord);
			if (path == null || path.Count < 2)
			{
				ShowStatus(ThemeManager.IsTurkish
					? "Bu kelimeden hedefe yol yok! Geri Al ile bir adım geri dön."
					: "No path from here! Tap Undo to go back.");
				return;
			}

			string nextWord = path[1];
			_usedHint = true;
			_steps.Add(nextWord);
			CreateStepCard(currentLast, nextWord, _steps.Count - 1);
			_currentInput = string.Empty;
			RefreshInputDisplay();
			UpdateStepCountText();

			if (nextWord == _currentPuzzle.TargetWord)
			{
				EndGame(won: true);
			}
		}

		private void OnSubmitStep()
		{
			if (_isGameOver) return;

			string guess = WordleCulture.ToUpper(_currentInput, _currentLanguage);
			if (guess.Length != WordLength)
			{
				ShakeInput();
				ShowStatus(ThemeManager.IsTurkish ? "4 harfli bir kelime yaz!" : "Enter a 4-letter word!");
				return;
			}

			string prev = _steps[_steps.Count - 1];
			if (!WordLadderBank.DifferByOneLetter(prev, guess))
			{
				ShakeInput();
				ShowStatus(ThemeManager.IsTurkish
					? $"'{prev}' ile sadece 1 harf farklı olmalı!"
					: $"Must differ from '{prev}' by 1 letter!");
				return;
			}

			if (!ActiveBank.IsValidWord(guess))
			{
				ShakeInput();
				ShowStatus(ThemeManager.IsTurkish ? "Kelime sözlükte yok!" : "Word not in dictionary!");
				return;
			}

			SoundManager.PlaySubmit();
			_steps.Add(guess);
			CreateStepCard(prev, guess, _steps.Count - 1);
			_currentInput = string.Empty;
			RefreshInputDisplay();
			UpdateStepCountText();

			if (guess == _currentPuzzle.TargetWord)
			{
				EndGame(won: true);
			}
			else
			{
				SaveActiveSession();
			}
		}

		private void GiveUpLadder()
		{
			if (!_isBuilt || _isGameOver) return;

			ClearStepsKeepingInput();
			var path = _currentPuzzle.ShortestPath;
			if (path != null && path.Count > 1)
			{
				for (int i = 1; i < path.Count; i++)
				{
					CreateStepCard(path[i - 1], path[i], i);
				}
			}
			EndGame(won: false);
		}

		private void EndGame(bool won)
		{
			_isGameOver = true;
			_currentInput = _currentPuzzle.TargetWord;
			RefreshInputDisplay();
			for (int i = 0; i < WordLength; i++)
			{
				if (_inputTileBgs[i] != null)
					_inputTileBgs[i].color = won ? StepMatchColor : StepChangedColor;
			}

			StatsSaveService.AddPlayTime(Mathf.Max(0f, Time.realtimeSinceStartup - _gameStartTime));
			_gameStartTime = 0f;

			int stepCount = Mathf.Max(1, _steps.Count - 1);
			if (won)
			{
				Queens.Managers.SoundManager.PlayWin();
				StatsSaveService.RecordWordLadderWin(stepCount, _currentPuzzle.TargetWord, _currentLanguage.ToString());
			}
			else
				StatsSaveService.RecordWordLadderLoss();

			if (_isDailyMode)
			{
				SessionSaveService.ClearWordLadderSession(_currentLanguage, isDaily: true);
				string summary = won
					? (ThemeManager.IsTurkish
						? $"Günlük Merdiven çözüldü! ({stepCount} adım)"
						: $"Daily Ladder solved! ({stepCount} steps)")
					: (ThemeManager.IsTurkish
						? $"Hedef: {_currentPuzzle.TargetWord}"
						: $"Target: {_currentPuzzle.TargetWord}");
				DailySaveService.SaveResult(_dailyDateKey, _dailyModeKey, won, _currentPuzzle.TargetWord, summary, _steps, _usedHint);
			}
			else
			{
				SessionSaveService.ClearWordLadderSession(_currentLanguage, isDaily: false);
			}

			if (won && _inputRowRect != null)
			{
				_inputRowRect.DOKill(true);
				_inputRowRect.DOPunchScale(new Vector3(0.07f, 0.07f, 0f), 0.4f, 6, 0.5f);
			}

			if (_inputRowRect != null) _inputRowRect.gameObject.SetActive(false);
			if (_keyboardView != null) _keyboardView.gameObject.SetActive(false);
			if (_newGameButtonObj != null) _newGameButtonObj.SetActive(!_isDailyMode);
			if (_dailyShareButtonObj != null)
			{
				if (_isDailyMode)
				{
					bool tr = ThemeManager.IsTurkish;
					string modeTitle = _currentLanguage == WordleLanguage.TR
						? (tr ? "Günlük Merdiven (TR)" : "Daily Word Ladder (TR)")
						: (tr ? "Günlük Merdiven (EN)" : "Daily Word Ladder (EN)");
					string stepStr = won
						? (tr ? $"{stepCount} adım" : $"{stepCount} steps")
						: (tr ? "Tamamlanamadı" : "Not Solved");
					_lastShareText = DailySaveService.BuildShareText(_dailyDateKey, modeTitle, won, stepStr, _usedHint, tr);
					if (_dailyShareButtonText != null) _dailyShareButtonText.text = tr ? "Paylaş" : "Share";
					_dailyShareButtonObj.SetActive(true);
				}
				else
				{
					_dailyShareButtonObj.SetActive(false);
				}
			}

			if (_bestRouteButtonObj != null)
			{
				bool canShowRoute = won && _currentPuzzle.ShortestPath != null && _currentPuzzle.ShortestPath.Count > 1;
				if (_bestRouteButtonText != null)
					_bestRouteButtonText.text = ThemeManager.IsTurkish ? "En Kısa Rota" : "Best Route";
				_bestRouteButtonObj.SetActive(canShowRoute);
			}

			_statusSequence?.Kill();
			if (_statusText != null && _statusGroup != null)
			{
				int best = _currentPuzzle.ShortestPath != null ? Mathf.Max(1, _currentPuzzle.ShortestPath.Count - 1) : 3;
				_statusText.text = won
					? (ThemeManager.IsTurkish
						? $"TEBRİKLER! {stepCount} adımda (En kısa: {best}) — Anlamı için tıkla"
						: $"SOLVED in {stepCount} steps! (Best: {best}) — Tap for meaning")
					: (ThemeManager.IsTurkish
						? $"BİTTİ! Örnek çözüm ({best} adım) gösterildi — Anlamı için tıkla"
						: $"GAME OVER! Best path ({best} steps) shown — Tap for meaning");
				_statusGroup.alpha = 0f;
				_statusGroup.DOFade(1f, 0.25f);
				if (_statusButton != null) _statusButton.interactable = true;
			}
		}

		private void CreateStepCard(string prevWord, string word, int stepNum)
		{
			GameObject rowObj = new GameObject($"Step_{stepNum}", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
			rowObj.transform.SetParent(_stepsContent, false);
			rowObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 122f);
			rowObj.GetComponent<LayoutElement>().minHeight = 122f;

			HorizontalLayoutGroup h = rowObj.GetComponent<HorizontalLayoutGroup>();
			h.spacing = 14f;
			h.childAlignment = TextAnchor.MiddleCenter;
			h.childControlWidth = false;
			h.childControlHeight = false;
			h.childForceExpandWidth = false;
			h.childForceExpandHeight = false;

			for (int i = 0; i < WordLength; i++)
			{
				bool changed = i < prevWord.Length && i < word.Length && word[i] != prevWord[i];
				bool matchesTarget = i < _currentPuzzle.TargetWord.Length && i < word.Length && word[i] == _currentPuzzle.TargetWord[i];

				GameObject tileObj = new GameObject($"T_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
				tileObj.transform.SetParent(rowObj.transform, false);
				tileObj.GetComponent<RectTransform>().sizeDelta = new Vector2(116f, 116f);

				Color bgCol = changed ? StepChangedColor : (matchesTarget ? StepMatchColor : StepNormalColor);
				RoundedSpriteProvider.Apply(tileObj.GetComponent<Image>(), bgCol, 14);
				Outline outline = tileObj.GetComponent<Outline>();
				outline.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.55f);
				outline.effectDistance = new Vector2(2f, 2f);

				GameObject txtObj = new GameObject("L", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
				txtObj.transform.SetParent(tileObj.transform, false);
				StretchFull(txtObj.GetComponent<RectTransform>());
				TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
				if (_sharedFont != null) tmp.font = _sharedFont;
				tmp.text = i < word.Length ? word[i].ToString() : string.Empty;
				tmp.fontSize = 42f;
				tmp.fontStyle = FontStyles.Bold;
				tmp.alignment = TextAlignmentOptions.Center;
				tmp.color = Color.white;
				tmp.raycastTarget = false;
			}

			if (_inputRowRect != null) _inputRowRect.SetAsLastSibling();
			Canvas.ForceUpdateCanvases();
			if (_stepsScroll != null) _stepsScroll.verticalNormalizedPosition = 0f;
		}

		private void UpdateStepCountText()
		{
			if (_stepCountText == null) return;
			int steps = Mathf.Max(0, _steps.Count - 1);
			int best = _currentPuzzle.ShortestPath != null ? Mathf.Max(1, _currentPuzzle.ShortestPath.Count - 1) : 3;
			_stepCountText.text = ThemeManager.IsTurkish
				? $"Adım: {steps}  (En kısa: {best})"
				: $"Steps: {steps}  (Best: {best})";
		}

		private void ShakeInput()
		{
			if (_inputRowRect == null) return;
			_inputRowRect.DOKill(true);
			_inputRowRect.DOShakeAnchorPos(0.28f, new Vector2(14f, 0f), 18, 0f, false, true);
		}

		private void ShowStatus(string msg, float staySeconds = 1.8f)
		{
			if (_statusText == null || _statusGroup == null) return;
			_statusSequence?.Kill();
			_statusText.text = msg;
			_statusGroup.alpha = 0f;
			if (_statusButton != null) _statusButton.interactable = false;

			_statusSequence = DOTween.Sequence()
				.Append(_statusGroup.DOFade(1f, 0.15f))
				.AppendInterval(staySeconds)
				.Append(_statusGroup.DOFade(0f, 0.25f));
		}

		private void BuildDictionaryModal()
		{
			_dictModalObj = new GameObject("LadderDictModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_dictModalObj.transform.SetParent(transform, false);
			StretchFull(_dictModalObj.GetComponent<RectTransform>());
			_dictModalObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
			_dictModalObj.GetComponent<Button>().onClick.AddListener(CloseDictionaryModal);

			GameObject cardObj = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
			cardObj.transform.SetParent(_dictModalObj.transform, false);
			RectTransform cardRect = cardObj.GetComponent<RectTransform>();
			cardRect.anchorMin = new Vector2(0.5f, 0.5f);
			cardRect.anchorMax = new Vector2(0.5f, 0.5f);
			cardRect.sizeDelta = new Vector2(760f, 600f);
			RoundedSpriteProvider.Apply(cardObj.GetComponent<Image>(), new Color(0.11f, 0.09f, 0.14f, 0.98f), 20);
			Outline co = cardObj.GetComponent<Outline>();
			co.effectColor = new Color(0.91f, 0.72f, 0.43f, 0.90f);
			co.effectDistance = new Vector2(3f, 3f);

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
			_dictWordTitle.color = new Color(0.95f, 0.80f, 0.48f, 1f);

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

			CreateButton(cardObj.transform, "CloseDictBtn", "Kapat / Close", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(300f, 76f), CloseDictionaryModal);
			_dictModalObj.SetActive(false);
		}

		private async void OpenDictionaryModal()
		{
			string word = _currentPuzzle.TargetWord;
			if (_dictModalObj == null || string.IsNullOrEmpty(word)) return;

			_dictCts?.Cancel();
			_dictCts?.Dispose();
			_dictCts = new CancellationTokenSource();
			CancellationToken token = _dictCts.Token;

			_dictModalObj.SetActive(true);
			_dictWordTitle.text = word;
			_dictBodyText.text = ThemeManager.IsTurkish ? "Sözlükten getiriliyor..." : "Fetching definition...";

			string meaning = await _dictionaryService.GetDefinitionAsync(word, _currentLanguage, token);
			if (!token.IsCancellationRequested && _dictBodyText != null)
				_dictBodyText.text = meaning;
		}

		private void CloseDictionaryModal()
		{
			_dictCts?.Cancel();
			if (_dictModalObj != null) _dictModalObj.SetActive(false);
		}

		private GameObject CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 anchoredPos, Vector2 size, Action onClick)
		{
			GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			btnObj.transform.SetParent(parent, false);

			RectTransform rect = btnObj.GetComponent<RectTransform>();
			rect.anchorMin = anchor;
			rect.anchorMax = anchor;
			rect.anchoredPosition = anchoredPos;
			rect.sizeDelta = size;

			RoundedSpriteProvider.Apply(btnObj.GetComponent<Image>(), new Color(0.91f, 0.72f, 0.43f, 0.85f), 18);
			btnObj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

			GameObject innerObj = new GameObject("Inner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			innerObj.transform.SetParent(btnObj.transform, false);
			RectTransform innerRect = innerObj.GetComponent<RectTransform>();
			innerRect.anchorMin = Vector2.zero;
			innerRect.anchorMax = Vector2.one;
			innerRect.offsetMin = new Vector2(2.5f, 2.5f);
			innerRect.offsetMax = new Vector2(-2.5f, -2.5f);
			RoundedSpriteProvider.Apply(innerObj.GetComponent<Image>(), new Color(0.165f, 0.137f, 0.188f, 1f), 18);
			innerObj.GetComponent<Image>().raycastTarget = false;

			GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			textObj.transform.SetParent(btnObj.transform, false);
			StretchFull(textObj.GetComponent<RectTransform>());

			TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) tmp.font = _sharedFont;
			tmp.text = label;
			tmp.fontSize = 26f;
			tmp.fontStyle = FontStyles.Bold;
			tmp.alignment = TextAlignmentOptions.Center;
			tmp.color = new Color(0.96f, 0.94f, 0.90f, 1f);
			tmp.raycastTarget = false;

			return btnObj;
		}

		private void ClearStepsKeepingInput()
		{
			if (_stepsContent == null) return;
			for (int i = _stepsContent.childCount - 1; i >= 0; i--)
			{
				Transform ch = _stepsContent.GetChild(i);
				if (ch != _inputRowRect)
					Destroy(ch.gameObject);
			}
		}

		private static void StretchFull(RectTransform rect)
		{
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
		}

		private void OnDestroy()
		{
			_dictCts?.Cancel();
			_dictCts?.Dispose();
			_statusSequence?.Kill();
		}
	}
}
