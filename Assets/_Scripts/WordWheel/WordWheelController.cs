using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using Queens.Data;
using Queens.Managers;
using Queens.UI;
using Queens.Wordle.Model;

namespace Queens.WordWheel
{
	public class WordWheelController : MonoBehaviour
	{
		public event Action OnMenuRequested;
		public event Action OnBackToDailyMenuRequested;
		public event Action OnSettingsRequested;

		private const int CurrentWordListVersion = 8;

		private WordleLanguage _currentLanguage = WordleLanguage.TR;
		private WordWheelPuzzle _currentPuzzle;
		private bool _isDailyMode;
		private string _dailyDateKey;
		private bool _isGameOver;
		private bool _isInspectingCompleted;
		private bool _usedHint;
		private float _elapsedSeconds;
		private int _lastDisplayedSecond = -1;
		private string _lastShareText = string.Empty;

		private readonly List<char> _wheelLetters = new List<char>();
		private readonly List<int> _selectedIndices = new List<int>();
		private readonly HashSet<string> _solvedWords = new HashSet<string>();
		private readonly HashSet<string> _foundBonusWords = new HashSet<string>();
		private bool[,] _revealedCells;

		private TMP_FontAsset _sharedFont;
		private bool _uiBuilt;
		private bool _pendingStart;
		private bool _pendingDaily;
		private string _pendingDailyKey;
		private WordleLanguage _pendingLang;

		// UI refs
		private TextMeshProUGUI _titleText;
		private TextMeshProUGUI _subTitleText;
		private RectTransform _gridContainer;
		private Image[,] _cellBgImages;
		private TextMeshProUGUI[,] _cellTexts;
		private RectTransform[,] _cellRects;

		private GameObject _activePillObj;
		private TextMeshProUGUI _activeWordText;
		private GameObject _statusBannerObj;
		private TextMeshProUGUI _statusText;

		private RectTransform _wheelContainer;
		private RectTransform _linesLayer;
		private RectTransform _nodesLayer;
		private readonly List<RectTransform> _nodeRects = new List<RectTransform>();
		private readonly List<Image> _nodeBgs = new List<Image>();
		private readonly List<TextMeshProUGUI> _nodeTexts = new List<TextMeshProUGUI>();
		private readonly List<Image> _linePool = new List<Image>();

		private GameObject _hintBtnObj;
		private GameObject _giveUpBtnObj;
		private GameObject _shuffleBtnObj;
		private GameObject _bonusBtnObj;
		private TextMeshProUGUI _bonusBtnText;
		private GameObject _newGameBtnObj;
		private GameObject _dailyShareBtnObj;
		private TextMeshProUGUI _dailyShareBtnText;

		private GameObject _bonusModalObj;
		private TextMeshProUGUI _bonusModalListText;

		private bool _isDragging;
		private Vector2 _currentPointerLocal;

		private void Awake()
		{
			BuildUI();
		}

		private void Update()
		{
			if (!gameObject.activeInHierarchy || _isGameOver || _currentPuzzle == null) return;
			if (_bonusModalObj != null && _bonusModalObj.activeSelf) return;

			if (_isDailyMode && !_isInspectingCompleted)
			{
				_elapsedSeconds += Time.deltaTime;
				int sec = Mathf.FloorToInt(_elapsedSeconds);
				if (sec != _lastDisplayedSecond)
				{
					_lastDisplayedSecond = sec;
					UpdateSubTitleText();
				}
			}

			if (UnityEngine.InputSystem.Keyboard.current != null &&
				UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
			{
				ShuffleWheel();
			}
		}

		private void OnApplicationPause(bool pauseStatus)
		{
			if (pauseStatus) SaveActiveSession();
		}

		private void OnApplicationFocus(bool hasFocus)
		{
			if (!hasFocus) SaveActiveSession();
		}

		private void OnApplicationQuit() => SaveActiveSession();

		public void OpenWordWheel(WordleLanguage language)
		{
			gameObject.SetActive(true);
			StartNewGame(language);
			RefreshThemeColors();
			if (!StatsSaveService.HasSeenHowTo("wheel"))
			{
				StatsSaveService.MarkHowToSeen("wheel");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.WordWheel, _sharedFont);
			}
		}

		public void OpenDailyWordWheel(WordleLanguage language, string dateKey)
		{
			gameObject.SetActive(true);
			StartDailyGame(language, dateKey);
			RefreshThemeColors();
			if (!_isInspectingCompleted && !StatsSaveService.HasSeenHowTo("wheel"))
			{
				StatsSaveService.MarkHowToSeen("wheel");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.WordWheel, _sharedFont);
			}
		}

		public void CloseWordWheel()
		{
			_pendingStart = false;
			if (gameObject.activeSelf)
			{
				SaveActiveSession();
				gameObject.SetActive(false);
			}
		}

		public void StartNewGame(WordleLanguage language)
		{
			_isDailyMode = false;
			_dailyDateKey = null;
			_isInspectingCompleted = false;
			_currentLanguage = language;

			var session = SessionSaveService.GetWordWheelSession(language, isDaily: false);
			if (session != null && session.hasActiveGame && session.wordListVersion == CurrentWordListVersion && session.slotEntries != null && session.slotEntries.Count > 0 && !string.IsNullOrEmpty(session.rootWord))
			{
				RestoreFromSession(session, language);
				return;
			}

			StartOrQueueGeneration(language, isDaily: false, dailyKey: null);
		}

		public void StartDailyGame(WordleLanguage language, string dateKey)
		{
			_isDailyMode = true;
			_dailyDateKey = dateKey;
			_currentLanguage = language;

			string modeKey = language == WordleLanguage.TR ? "wheel_tr" : "wheel_en";
			DailyPuzzleResult existing = DailySaveService.GetResult(dateKey, modeKey);
			if (existing != null && existing.completed)
			{
				_isInspectingCompleted = true;
				int seed = DailySaveService.GetDeterministicSeed(dateKey, modeKey);
				StartOrQueueGeneration(language, isDaily: true, dailyKey: dateKey, inspectResult: existing, overrideSeed: seed);
				return;
			}

			_isInspectingCompleted = false;
			var session = SessionSaveService.GetWordWheelSession(language, isDaily: true);
			if (session != null && session.hasActiveGame && session.wordListVersion == CurrentWordListVersion && session.dateKey == dateKey && session.slotEntries != null && session.slotEntries.Count > 0)
			{
				RestoreFromSession(session, language);
				return;
			}

			StartOrQueueGeneration(language, isDaily: true, dailyKey: dateKey);
		}

		private void StartOrQueueGeneration(
			WordleLanguage language,
			bool isDaily,
			string dailyKey,
			DailyPuzzleResult inspectResult = null,
			int? overrideSeed = null)
		{
			WordWheelBank bank = WordWheelBank.GetOrCreate(language);
			if (!bank.IsLoaded)
			{
				_pendingStart = true;
				_pendingLang = language;
				_pendingDaily = isDaily;
				_pendingDailyKey = dailyKey;
				ShowStatus(ThemeManager.IsTurkish ? "Kelimeler yükleniyor..." : "Loading words...");
				WordWheelBank.PreloadAsync(language, () =>
				{
					if (_pendingStart && gameObject.activeInHierarchy)
					{
						_pendingStart = false;
						BeginPuzzleNow(_pendingLang, _pendingDaily, _pendingDailyKey, inspectResult, overrideSeed);
					}
				});
				return;
			}

			BeginPuzzleNow(language, isDaily, dailyKey, inspectResult, overrideSeed);
		}

		private void BeginPuzzleNow(
			WordleLanguage language,
			bool isDaily,
			string dailyKey,
			DailyPuzzleResult inspectResult = null,
			int? overrideSeed = null)
		{
			WordWheelBank bank = WordWheelBank.GetOrCreate(language);
			int? seed = overrideSeed;
			if (isDaily && !seed.HasValue)
			{
				string modeKey = language == WordleLanguage.TR ? "wheel_tr" : "wheel_en";
				seed = DailySaveService.GetDeterministicSeed(dailyKey, modeKey);
			}

			WordWheelPuzzle puzzle = bank.GeneratePuzzle(seed, isDaily ? null : StatsSaveService.Data.recentWheelRoots);
			if (puzzle == null)
			{
				ShowStatus(ThemeManager.IsTurkish ? "Bulmaca oluşturulamadı." : "Could not generate puzzle.");
				return;
			}
			if (!isDaily && inspectResult == null)
				StatsSaveService.RecordWheelRootUsed(puzzle.RootWord);

			_currentPuzzle = puzzle;
			_isGameOver = false;
			_usedHint = false;
			_elapsedSeconds = 0f;
			_lastDisplayedSecond = 0;
			_solvedWords.Clear();
			_foundBonusWords.Clear();
			_selectedIndices.Clear();
			_revealedCells = new bool[puzzle.Height, puzzle.Width];

			if (_statusBannerObj != null)
			{
				_statusBannerObj.transform.DOKill();
				_statusBannerObj.SetActive(false);
			}
			if (_activePillObj != null)
				_activePillObj.SetActive(false);

			SetupWheelLetters(puzzle.RootWord);
			RenderBoard();
			RenderWheel();
			RefreshHeaderAndButtons();

			if (inspectResult != null && inspectResult.completed)
			{
				ApplyCompletedInspection(inspectResult);
			}
			else
			{
				SaveActiveSession();
			}
		}

		private void RestoreFromSession(ActiveWordWheelSession s, WordleLanguage language)
		{
			WordWheelBank bank = WordWheelBank.GetOrCreate(language);
			if (!bank.IsLoaded) bank.LoadSync();

			var slots = new List<WordWheelSlot>();
			var bonus = new HashSet<string>(bank.FindBonusWords(s.rootWord));
			if (s.slotEntries != null)
			{
				for (int i = 0; i < s.slotEntries.Count; i++)
				{
					string[] parts = s.slotEntries[i].Split(',');
					if (parts.Length == 4 && int.TryParse(parts[1], out int r) && int.TryParse(parts[2], out int c))
					{
						var slot = new WordWheelSlot
						{
							word = parts[0],
							row = r,
							col = c,
							horizontal = parts[3] == "H"
						};
						slots.Add(slot);
						bonus.Remove(slot.word);
					}
				}
			}

			_currentPuzzle = new WordWheelPuzzle(language, s.rootWord, s.width, s.height, slots, bonus);
			_isGameOver = false;
			_usedHint = s.usedHint;
			_elapsedSeconds = s.elapsedSeconds;
			_lastDisplayedSecond = Mathf.FloorToInt(_elapsedSeconds);
			_solvedWords.Clear();
			if (s.foundWords != null)
				foreach (string w in s.foundWords) _solvedWords.Add(w);

			_foundBonusWords.Clear();
			if (s.bonusWords != null)
				foreach (string b in s.bonusWords) _foundBonusWords.Add(b);

			_revealedCells = new bool[_currentPuzzle.Height, _currentPuzzle.Width];
			if (s.revealedCells != null)
			{
				for (int i = 0; i < s.revealedCells.Count; i++)
				{
					string[] rc = s.revealedCells[i].Split(',');
					if (rc.Length == 2 && int.TryParse(rc[0], out int r) && int.TryParse(rc[1], out int c))
					{
						if (r >= 0 && r < _currentPuzzle.Height && c >= 0 && c < _currentPuzzle.Width)
							_revealedCells[r, c] = true;
					}
				}
			}

			if (_statusBannerObj != null)
			{
				_statusBannerObj.transform.DOKill();
				_statusBannerObj.SetActive(false);
			}
			if (_activePillObj != null)
				_activePillObj.SetActive(false);

			SetupWheelLetters(_currentPuzzle.RootWord);
			RenderBoard();
			RenderWheel();
			RefreshHeaderAndButtons();
		}

		private void ApplyCompletedInspection(DailyPuzzleResult res)
		{
			_isGameOver = true;
			_isInspectingCompleted = true;

			for (int r = 0; r < _currentPuzzle.Height; r++)
				for (int c = 0; c < _currentPuzzle.Width; c++)
					if (_currentPuzzle.HasCell(r, c))
						_revealedCells[r, c] = true;

			for (int i = 0; i < _currentPuzzle.Slots.Count; i++)
				_solvedWords.Add(_currentPuzzle.Slots[i].word);

			RefreshAllBoardCells(animate: false);
			RefreshHeaderAndButtons();

			bool tr = ThemeManager.IsTurkish;
			string modeTitle = _currentLanguage == WordleLanguage.TR
				? (tr ? "Günlük Kelime Çarkı (TR)" : "Daily Word Wheel (TR)")
				: (tr ? "Günlük Kelime Çarkı (EN)" : "Daily Word Wheel (EN)");
			_lastShareText = DailySaveService.BuildShareText(_dailyDateKey, modeTitle, res.won, res.scoreSummary, res.usedHint, tr, res.usedCheck);

			if (res.won)
				ShowStatus(ThemeManager.IsTurkish ? $"GÜNLÜK TAMAMLANDI! ({_currentPuzzle.RootWord})" : $"DAILY COMPLETED! ({_currentPuzzle.RootWord})", persistent: true);
			else
				ShowStatus(ThemeManager.IsTurkish ? $"Kök Kelime: {_currentPuzzle.RootWord}" : $"Root Word: {_currentPuzzle.RootWord}", persistent: true);
		}

		private void SetupWheelLetters(string rootWord)
		{
			_wheelLetters.Clear();
			for (int i = 0; i < rootWord.Length; i++)
				_wheelLetters.Add(rootWord[i]);

			if (_wheelLetters.Count <= 1) return;

			string doubled = rootWord + rootWord;
			for (int attempt = 0; attempt < 8; attempt++)
			{
				for (int i = _wheelLetters.Count - 1; i > 0; i--)
				{
					int j = UnityEngine.Random.Range(0, i + 1);
					char tmp = _wheelLetters[i];
					_wheelLetters[i] = _wheelLetters[j];
					_wheelLetters[j] = tmp;
				}
				string candidate = new string(_wheelLetters.ToArray());
				if (!doubled.Contains(candidate))
					break;
			}
		}

		private void ShuffleWheel()
		{
			if (_isGameOver || _wheelLetters.Count <= 1) return;
			SoundManager.PlayTap();
			for (int i = _wheelLetters.Count - 1; i > 0; i--)
			{
				int j = UnityEngine.Random.Range(0, i + 1);
				char tmp = _wheelLetters[i];
				_wheelLetters[i] = _wheelLetters[j];
				_wheelLetters[j] = tmp;
			}
			for (int i = 0; i < _nodeTexts.Count && i < _wheelLetters.Count; i++)
			{
				_nodeTexts[i].text = _wheelLetters[i].ToString();
				_nodeRects[i].DOKill(true);
				_nodeRects[i].DOPunchScale(Vector3.one * 0.14f, 0.2f, 4, 0.4f);
			}
		}

		private void BuildUI()
		{
			if (_uiBuilt) return;
			_uiBuilt = true;

			_sharedFont = WordGameUIHelper.GetSharedBoldFont();

			// 1. Header
			GameObject headerObj = new GameObject("HeaderBar", typeof(RectTransform), typeof(Image));
			headerObj.transform.SetParent(transform, false);
			RectTransform hRect = headerObj.GetComponent<RectTransform>();
			hRect.anchorMin = new Vector2(0f, 1f);
			hRect.anchorMax = new Vector2(1f, 1f);
			hRect.pivot = new Vector2(0.5f, 1f);
			hRect.sizeDelta = new Vector2(0f, 135f);
			headerObj.GetComponent<Image>().color = Color.clear;
			headerObj.GetComponent<Image>().raycastTarget = false;

			GameObject topFullBg = new GameObject("TopFullBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			topFullBg.transform.SetParent(headerObj.transform, false);
			topFullBg.transform.SetAsFirstSibling();
			RectTransform bleedRect = topFullBg.GetComponent<RectTransform>();
			bleedRect.anchorMin = Vector2.zero;
			bleedRect.anchorMax = Vector2.one;
			bleedRect.offsetMin = new Vector2(-300f, 0f);
			bleedRect.offsetMax = new Vector2(300f, 400f);
			Image bleedImg = topFullBg.GetComponent<Image>();
			bleedImg.color = ThemeManager.CurrentTheme.BarBg;
			bleedImg.raycastTarget = false;

			WordGameUIHelper.CreateStyledButton(headerObj.transform, "BackBtn", "X", _sharedFont,
				new Vector2(0f, 0.5f), new Vector2(68f, 0f), new Vector2(96f, 84f), OnBackPressed, 34f);

			_giveUpBtnObj = WordGameUIHelper.CreateStyledButton(headerObj.transform, "GiveUpBtn",
				ThemeManager.IsTurkish ? "Pes" : "Give Up", _sharedFont,
				new Vector2(0f, 0.5f), new Vector2(182f, 0f), new Vector2(106f, 84f), OnGiveUpPressed, 24f);

			_titleText = CreateLabel(headerObj.transform, "Title", "KELİME ÇARKI",
				34f, new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(400f, 46f), ThemeManager.CurrentTheme.AccentText);
			_titleText.enableAutoSizing = true;
			_titleText.fontSizeMin = 20f;
			_titleText.fontSizeMax = 36f;

			_subTitleText = CreateLabel(headerObj.transform, "SubTitleLabel", "0 / 0",
				22f, new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(400f, 34f), ThemeManager.CurrentTheme.ButtonText);

			WordGameUIHelper.CreateStyledButton(headerObj.transform, "HowToBtn", "?", _sharedFont,
				new Vector2(1f, 0.5f), new Vector2(-182f, 0f), new Vector2(84f, 84f),
				() => { SoundManager.PlayTap(); WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.WordWheel, _sharedFont); }, 34f);

			GameObject gearBtn = WordGameUIHelper.CreateStyledButton(headerObj.transform, "SettingsBtn", "Ayar", _sharedFont,
				new Vector2(1f, 0.5f), new Vector2(-72f, 0f), new Vector2(104f, 84f),
				() => { SoundManager.PlayTap(); OnSettingsRequested?.Invoke(); }, 22f);
			WordGameUIHelper.ApplyGearIcon(gearBtn, 46f);

			// 2. Crossword Grid Container
			GameObject gridObj = new GameObject("CrosswordGrid", typeof(RectTransform));
			gridObj.transform.SetParent(transform, false);
			_gridContainer = gridObj.GetComponent<RectTransform>();
			_gridContainer.anchorMin = new Vector2(0.04f, 0.49f);
			_gridContainer.anchorMax = new Vector2(0.96f, 0.875f);
			_gridContainer.offsetMin = Vector2.zero;
			_gridContainer.offsetMax = Vector2.zero;

			// 3. Active Word Pill & Status Banner
			_activePillObj = new GameObject("ActiveWordPill", typeof(RectTransform), typeof(Image));
			_activePillObj.transform.SetParent(transform, false);
			RectTransform pillRect = _activePillObj.GetComponent<RectTransform>();
			pillRect.anchorMin = new Vector2(0.5f, 0.455f);
			pillRect.anchorMax = new Vector2(0.5f, 0.455f);
			pillRect.sizeDelta = new Vector2(360f, 64f);
			RoundedSpriteProvider.Apply(_activePillObj.GetComponent<Image>(), ThemeManager.CurrentTheme.ButtonBg, 20);
			_activeWordText = CreateLabel(_activePillObj.transform, "ActiveWordText", "",
				34f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340f, 56f), ThemeManager.CurrentTheme.ButtonText);
			_activePillObj.SetActive(false);

			_statusBannerObj = new GameObject("StatusBanner", typeof(RectTransform), typeof(Image));
			_statusBannerObj.transform.SetParent(transform, false);
			RectTransform sbRect = _statusBannerObj.GetComponent<RectTransform>();
			sbRect.anchorMin = new Vector2(0.5f, 0.455f);
			sbRect.anchorMax = new Vector2(0.5f, 0.455f);
			sbRect.sizeDelta = new Vector2(560f, 62f);
			RoundedSpriteProvider.Apply(_statusBannerObj.GetComponent<Image>(), new Color(0.11f, 0.10f, 0.16f, 0.94f), 18);
			_statusText = CreateLabel(_statusBannerObj.transform, "StatusText", "",
				25f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 54f), Color.white);
			_statusText.enableAutoSizing = true;
			_statusText.fontSizeMin = 16f;
			_statusText.fontSizeMax = 25f;
			_statusBannerObj.SetActive(false);

			// 4. Letter Wheel Container
			GameObject wheelObj = new GameObject("LetterWheel", typeof(RectTransform), typeof(Image), typeof(WordWheelDragCatcher));
			wheelObj.transform.SetParent(transform, false);
			_wheelContainer = wheelObj.GetComponent<RectTransform>();
			_wheelContainer.anchorMin = new Vector2(0.5f, 0.215f);
			_wheelContainer.anchorMax = new Vector2(0.5f, 0.215f);
			_wheelContainer.sizeDelta = new Vector2(660f, 660f);
			Image wheelBg = wheelObj.GetComponent<Image>();
			Color bgCol = ThemeManager.CurrentTheme.BarBg;
			bgCol.a = 0.90f;
			RoundedSpriteProvider.ApplyCircle(wheelBg, bgCol);
			AddCircleBorder(wheelObj.transform, ThemeManager.CurrentTheme.ButtonBorder, 4);

			var catcher = wheelObj.GetComponent<WordWheelDragCatcher>();
			catcher.Init(OnWheelPointerDown, OnWheelDrag, OnWheelPointerUp);

			// Center Shuffle button inside the wheel (placed BEFORE LinesLayer so drag lines pass OVER it!)
			_shuffleBtnObj = WordGameUIHelper.CreateStyledButton(_wheelContainer, "ShuffleBtn", "", _sharedFont,
				new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92f, 92f), ShuffleWheel, 24f);
			WordGameUIHelper.ApplyShuffleIcon(_shuffleBtnObj, 50f);

			GameObject linesObj = new GameObject("LinesLayer", typeof(RectTransform));
			linesObj.transform.SetParent(_wheelContainer, false);
			_linesLayer = linesObj.GetComponent<RectTransform>();
			_linesLayer.anchorMin = Vector2.zero;
			_linesLayer.anchorMax = Vector2.one;
			_linesLayer.offsetMin = Vector2.zero;
			_linesLayer.offsetMax = Vector2.zero;

			GameObject nodesObj = new GameObject("NodesLayer", typeof(RectTransform));
			nodesObj.transform.SetParent(_wheelContainer, false);
			_nodesLayer = nodesObj.GetComponent<RectTransform>();
			_nodesLayer.anchorMin = Vector2.zero;
			_nodesLayer.anchorMax = Vector2.one;
			_nodesLayer.offsetMin = Vector2.zero;
			_nodesLayer.offsetMax = Vector2.zero;

			// 5. Bonus Button on Left (İpucu kaldırıldı)
			_bonusBtnObj = WordGameUIHelper.CreateStyledButton(transform, "BonusBtn", "Bonus: 0", _sharedFont,
				new Vector2(0.095f, 0.215f), Vector2.zero, new Vector2(164f, 90f), OpenBonusModal, 26f);
			_bonusBtnText = _bonusBtnObj.GetComponentInChildren<TextMeshProUGUI>();
			if (_bonusBtnText != null)
			{
				_bonusBtnText.fontStyle = FontStyles.Bold;
				_bonusBtnText.enableAutoSizing = true;
				_bonusBtnText.fontSizeMin = 20f;
				_bonusBtnText.fontSizeMax = 28f;
				_bonusBtnText.outlineWidth = 0.24f;
				_bonusBtnText.outlineColor = new Color32(10, 8, 16, 255);
			}

			// 6. End-game buttons (oyun bitince çarkın yerinde orta-alt alanda görünür)
			_newGameBtnObj = WordGameUIHelper.CreateStyledButton(transform, "NewWheelBtn",
				ThemeManager.IsTurkish ? "Yeni Bulmaca" : "New Puzzle", _sharedFont,
				new Vector2(0.5f, 0.24f), Vector2.zero, new Vector2(460f, 96f),
				() => { SoundManager.PlayNewPuzzle(); StartNewGame(_currentLanguage); }, 32f);
			_newGameBtnObj.SetActive(false);

			_dailyShareBtnObj = WordGameUIHelper.CreateStyledButton(transform, "DailyShareWheelBtn",
				ThemeManager.IsTurkish ? "Paylaş" : "Share", _sharedFont,
				new Vector2(0.5f, 0.24f), Vector2.zero, new Vector2(420f, 96f), () =>
				{
					SoundManager.PlayTap();
					if (!string.IsNullOrEmpty(_lastShareText))
					{
						GUIUtility.systemCopyBuffer = _lastShareText;
						if (_dailyShareBtnText != null)
							_dailyShareBtnText.text = ThemeManager.IsTurkish ? "Kopyalandı!" : "Copied!";
					}
				}, 30f);
			_dailyShareBtnText = _dailyShareBtnObj.GetComponentInChildren<TextMeshProUGUI>();
			_dailyShareBtnObj.SetActive(false);

			BuildBonusModal();
		}

		private void BuildBonusModal()
		{
			_bonusModalObj = new GameObject("BonusModal", typeof(RectTransform), typeof(Image));
			_bonusModalObj.transform.SetParent(transform, false);
			RectTransform mRect = _bonusModalObj.GetComponent<RectTransform>();
			mRect.anchorMin = Vector2.zero;
			mRect.anchorMax = Vector2.one;
			mRect.offsetMin = Vector2.zero;
			mRect.offsetMax = Vector2.zero;
			_bonusModalObj.GetComponent<Image>().color = new Color(0.04f, 0.04f, 0.08f, 0.80f);

			GameObject card = new GameObject("BonusCard", typeof(RectTransform), typeof(Image));
			card.transform.SetParent(_bonusModalObj.transform, false);
			RectTransform cRect = card.GetComponent<RectTransform>();
			cRect.anchorMin = new Vector2(0.5f, 0.5f);
			cRect.anchorMax = new Vector2(0.5f, 0.5f);
			cRect.sizeDelta = new Vector2(640f, 520f);
			RoundedSpriteProvider.Apply(card.GetComponent<Image>(), ThemeManager.CurrentTheme.BarBg, 26);
			AddRoundedBorder(card.transform, ThemeManager.CurrentTheme.ButtonBorder, 26);

			CreateLabel(card.transform, "BonusTitle",
				ThemeManager.IsTurkish ? "BONUS KELİMELER" : "BONUS WORDS",
				34f, new Vector2(0.5f, 0.86f), Vector2.zero, new Vector2(540f, 56f), ThemeManager.CurrentTheme.AccentText);

			_bonusModalListText = CreateLabel(card.transform, "BonusList", "",
				26f, new Vector2(0.5f, 0.48f), Vector2.zero, new Vector2(560f, 280f), ThemeManager.CurrentTheme.ButtonText);
			_bonusModalListText.textWrappingMode = TextWrappingModes.Normal;

			WordGameUIHelper.CreateStyledButton(card.transform, "CloseBonusBtn",
				ThemeManager.IsTurkish ? "Kapat" : "Close", _sharedFont,
				new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(240f, 76f),
				() => { SoundManager.PlayTap(); _bonusModalObj.SetActive(false); }, 28f);

			_bonusModalObj.SetActive(false);
		}

		private void OpenBonusModal()
		{
			SoundManager.PlayTap();
			if (_bonusModalObj == null || _bonusModalListText == null) return;

			if (_foundBonusWords.Count == 0)
			{
				_bonusModalListText.text = ThemeManager.IsTurkish
					? "Henüz bonus kelime bulunamadı.\nBulmacada olmayan geçerli kelimeler buraya eklenir."
					: "No bonus words yet.\nValid words not in the crossword count as bonus words.";
			}
			else
			{
				var list = new List<string>(_foundBonusWords);
				list.Sort();
				_bonusModalListText.text = string.Join("   •   ", list);
			}
			_bonusModalObj.SetActive(true);
		}

		private void RenderBoard()
		{
			for (int i = _gridContainer.childCount - 1; i >= 0; i--)
				Destroy(_gridContainer.GetChild(i).gameObject);

			int rows = _currentPuzzle.Height;
			int cols = _currentPuzzle.Width;
			_cellBgImages = new Image[rows, cols];
			_cellTexts = new TextMeshProUGUI[rows, cols];
			_cellRects = new RectTransform[rows, cols];

			Rect area = _gridContainer.rect;
			float availW = area.width > 100f ? area.width : 880f;
			float availH = area.height > 100f ? area.height : 720f;
			float gap = 8f;
			float cellSize = Mathf.Min((availW - (cols - 1) * gap) / cols, (availH - (rows - 1) * gap) / rows);
			cellSize = Mathf.Clamp(cellSize, 42f, 96f);

			float totalW = cols * cellSize + (cols - 1) * gap;
			float totalH = rows * cellSize + (rows - 1) * gap;
			float startX = -totalW * 0.5f + cellSize * 0.5f;
			float startY = totalH * 0.5f - cellSize * 0.5f;

			for (int r = 0; r < rows; r++)
			{
				for (int c = 0; c < cols; c++)
				{
					if (!_currentPuzzle.HasCell(r, c)) continue;

					GameObject cellObj = new GameObject($"Cell_{r}_{c}", typeof(RectTransform), typeof(Image));
					cellObj.transform.SetParent(_gridContainer, false);
					RectTransform rt = cellObj.GetComponent<RectTransform>();
					rt.anchorMin = new Vector2(0.5f, 0.5f);
					rt.anchorMax = new Vector2(0.5f, 0.5f);
					rt.sizeDelta = new Vector2(cellSize, cellSize);
					rt.anchoredPosition = new Vector2(startX + c * (cellSize + gap), startY - r * (cellSize + gap));

					Image bg = cellObj.GetComponent<Image>();
					RoundedSpriteProvider.Apply(bg, ThemeManager.CurrentTheme.ButtonBg, 14);
					AddRoundedBorder(cellObj.transform, ThemeManager.CurrentTheme.ButtonBorder, 14);

					TextMeshProUGUI txt = CreateLabel(cellObj.transform, "Letter", "",
						cellSize * 0.56f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cellSize, cellSize), Color.white);

					_cellBgImages[r, c] = bg;
					_cellTexts[r, c] = txt;
					_cellRects[r, c] = rt;
				}
			}

			RefreshAllBoardCells(animate: false);
		}

		private void RefreshAllBoardCells(bool animate)
		{
			if (_currentPuzzle == null) return;
			for (int r = 0; r < _currentPuzzle.Height; r++)
			{
				for (int c = 0; c < _currentPuzzle.Width; c++)
				{
					if (!_currentPuzzle.HasCell(r, c) || _cellBgImages[r, c] == null) continue;
					bool rev = _revealedCells[r, c];
					_cellTexts[r, c].text = rev ? _currentPuzzle.Grid[r, c].ToString() : string.Empty;
					_cellBgImages[r, c].color = rev ? new Color(0.24f, 0.62f, 0.40f, 1f) : ThemeManager.CurrentTheme.ButtonBg;
					_cellTexts[r, c].color = rev ? Color.white : ThemeManager.CurrentTheme.ButtonText;
					if (animate && rev)
						_cellRects[r, c].DOPunchScale(Vector3.one * 0.16f, 0.24f, 4, 0.4f);
				}
			}
		}

		private void RenderWheel()
		{
			for (int i = _nodesLayer.childCount - 1; i >= 0; i--)
				Destroy(_nodesLayer.GetChild(i).gameObject);
			_nodeRects.Clear();
			_nodeBgs.Clear();
			_nodeTexts.Clear();

			int n = _wheelLetters.Count;
			float radius = 236f;
			float nodeSize = n >= 7 ? 110f : (n == 6 ? 120f : 130f);
			float charFontSize = n >= 7 ? 54f : 62f;

			for (int i = 0; i < n; i++)
			{
				float angleRad = (90f - i * (360f / n)) * Mathf.Deg2Rad;
				Vector2 pos = new Vector2(Mathf.Cos(angleRad) * radius, Mathf.Sin(angleRad) * radius);

				GameObject nodeObj = new GameObject($"Node_{i}", typeof(RectTransform), typeof(Image));
				nodeObj.transform.SetParent(_nodesLayer, false);
				RectTransform rt = nodeObj.GetComponent<RectTransform>();
				rt.anchorMin = new Vector2(0.5f, 0.5f);
				rt.anchorMax = new Vector2(0.5f, 0.5f);
				rt.sizeDelta = new Vector2(nodeSize, nodeSize);
				rt.anchoredPosition = pos;

				Image bg = nodeObj.GetComponent<Image>();
				bg.raycastTarget = false;
				RoundedSpriteProvider.ApplyCircle(bg, ThemeManager.CurrentTheme.ButtonBg);
				AddCircleBorder(nodeObj.transform, ThemeManager.CurrentTheme.ButtonBorder, 8);

				TextMeshProUGUI txt = CreateLabel(nodeObj.transform, "Char", _wheelLetters[i].ToString(),
					charFontSize, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(nodeSize, nodeSize), ThemeManager.CurrentTheme.ButtonText);

				_nodeRects.Add(rt);
				_nodeBgs.Add(bg);
				_nodeTexts.Add(txt);
			}

			ClearLines();
		}

		private void OnWheelPointerDown(PointerEventData eventData)
		{
			if (_isGameOver || _currentPuzzle == null) return;
			_isDragging = true;
			_selectedIndices.Clear();
			UpdateDragAtScreenPos(eventData.position, eventData.pressEventCamera);
		}

		private void OnWheelDrag(PointerEventData eventData)
		{
			if (!_isDragging || _isGameOver || _currentPuzzle == null) return;
			UpdateDragAtScreenPos(eventData.position, eventData.pressEventCamera);
		}

		private void OnWheelPointerUp(PointerEventData eventData)
		{
			if (!_isDragging) return;
			_isDragging = false;
			ClearLines();

			if (_selectedIndices.Count >= 3)
			{
				char[] chars = new char[_selectedIndices.Count];
				for (int i = 0; i < _selectedIndices.Count; i++)
					chars[i] = _wheelLetters[_selectedIndices[i]];
				string formed = new string(chars);
				SubmitFormedWord(formed);
			}

			_selectedIndices.Clear();
			RefreshNodeHighlights();
			if (_activePillObj != null) _activePillObj.SetActive(false);
		}

		private void UpdateDragAtScreenPos(Vector2 screenPos, Camera cam)
		{
			RectTransformUtility.ScreenPointToLocalPointInRectangle(_wheelContainer, screenPos, cam, out _currentPointerLocal);

			float hitRadius = 66f;
			for (int i = 0; i < _nodeRects.Count; i++)
			{
				if (Vector2.Distance(_currentPointerLocal, _nodeRects[i].anchoredPosition) <= hitRadius)
				{
					int existingIdx = _selectedIndices.IndexOf(i);
					if (existingIdx < 0)
					{
						_selectedIndices.Add(i);
						SoundManager.PlayTap();
					}
					else if (_selectedIndices.Count >= 2 && existingIdx == _selectedIndices.Count - 2)
					{
						// Backtrack one letter
						_selectedIndices.RemoveAt(_selectedIndices.Count - 1);
						SoundManager.PlayErase();
					}
					break;
				}
			}

			RefreshNodeHighlights();
			UpdateActiveWordPill();
			RedrawConnectorLines();
		}

		private void RefreshNodeHighlights()
		{
			for (int i = 0; i < _nodeBgs.Count; i++)
			{
				bool selected = _selectedIndices.Contains(i);
				_nodeBgs[i].color = selected ? ThemeManager.CurrentTheme.AccentText : ThemeManager.CurrentTheme.ButtonBg;
				_nodeTexts[i].color = selected ? ThemeManager.CurrentTheme.BarBg : ThemeManager.CurrentTheme.ButtonText;
			}
		}

		private void UpdateActiveWordPill()
		{
			if (_activePillObj == null || _activeWordText == null) return;
			if (_selectedIndices.Count == 0)
			{
				_activePillObj.SetActive(false);
				return;
			}

			char[] chars = new char[_selectedIndices.Count];
			for (int i = 0; i < _selectedIndices.Count; i++)
				chars[i] = _wheelLetters[_selectedIndices[i]];

			_activeWordText.text = string.Join(" ", chars);
			_activePillObj.SetActive(true);
		}

		private void RedrawConnectorLines()
		{
			ClearLines();
			if (_selectedIndices.Count == 0) return;

			int lineIdx = 0;
			for (int i = 0; i < _selectedIndices.Count - 1; i++)
			{
				Vector2 a = _nodeRects[_selectedIndices[i]].anchoredPosition;
				Vector2 b = _nodeRects[_selectedIndices[i + 1]].anchoredPosition;
				DrawSegment(lineIdx++, a, b);
			}

			Vector2 last = _nodeRects[_selectedIndices[_selectedIndices.Count - 1]].anchoredPosition;
			if (Vector2.Distance(last, _currentPointerLocal) > 12f)
				DrawSegment(lineIdx++, last, _currentPointerLocal);
		}

		private void DrawSegment(int poolIndex, Vector2 from, Vector2 to)
		{
			while (_linePool.Count <= poolIndex)
			{
				GameObject obj = new GameObject($"Line_{_linePool.Count}", typeof(RectTransform), typeof(Image));
				obj.transform.SetParent(_linesLayer, false);
				Image img = obj.GetComponent<Image>();
				img.raycastTarget = false;
				_linePool.Add(img);
			}

			Image line = _linePool[poolIndex];
			line.gameObject.SetActive(true);
			line.color = ThemeManager.CurrentTheme.AccentText;

			Vector2 dir = to - from;
			float len = dir.magnitude;
			float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

			RectTransform rt = line.rectTransform;
			rt.anchorMin = new Vector2(0.5f, 0.5f);
			rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = (from + to) * 0.5f;
			rt.sizeDelta = new Vector2(len, 16f);
			rt.localRotation = Quaternion.Euler(0f, 0f, angle);
		}

		private void ClearLines()
		{
			for (int i = 0; i < _linePool.Count; i++)
				_linePool[i].gameObject.SetActive(false);
		}

		private void SubmitFormedWord(string word)
		{
			if (_currentPuzzle == null) return;

			// 1. Check puzzle slots
			for (int i = 0; i < _currentPuzzle.Slots.Count; i++)
			{
				WordWheelSlot slot = _currentPuzzle.Slots[i];
				if (slot.word == word)
				{
					if (_solvedWords.Contains(word))
					{
						ShowStatus(ThemeManager.IsTurkish ? $"{word} zaten bulundu!" : $"{word} already found!");
						return;
					}

					_solvedWords.Add(word);
					StatsSaveService.RecordWordWheelWordFound();
					RevealSlot(slot, animate: true);
					CheckAutoSolvedSlots();

					if (AreAllCellsRevealed())
					{
						EndGame(won: true);
					}
					else
					{
						SoundManager.PlaySubmit();
						RefreshHeaderAndButtons();
						SaveActiveSession();
					}
					return;
				}
			}

			// 2. Check bonus words
			if (_currentPuzzle.BonusWords.Contains(word))
			{
				if (_foundBonusWords.Add(word))
				{
					SoundManager.PlayPlace();
					StatsSaveService.RecordWordWheelBonusWord(word, _currentLanguage == WordleLanguage.TR ? "TR" : "EN");
					PlayBonusFlyEffect(word);
					RefreshHeaderAndButtons();
					SaveActiveSession();
				}
				else
				{
					ShowStatus(ThemeManager.IsTurkish ? $"Bonus zaten bulundu: {word}" : $"Bonus already found: {word}");
				}
				return;
			}

			// 3. Invalid
			SoundManager.PlayError();
			_wheelContainer.DOShakePosition(0.22f, new Vector3(10f, 0f, 0f), 12, 0f);
		}

		private void PlayBonusFlyEffect(string word)
		{
			if (_bonusBtnObj == null) return;

			ThemePalette theme = ThemeManager.CurrentTheme;
			GameObject flyObj = new GameObject("BonusFlyText", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
			flyObj.transform.SetParent(transform, false);
			RectTransform frt = flyObj.GetComponent<RectTransform>();
			frt.anchorMin = new Vector2(0.5f, 0.455f);
			frt.anchorMax = new Vector2(0.5f, 0.455f);
			frt.pivot = new Vector2(0.5f, 0.5f);
			frt.anchoredPosition = Vector2.zero;
			frt.sizeDelta = new Vector2(360f, 76f);

			TextMeshProUGUI fTxt = flyObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) fTxt.font = _sharedFont;
			fTxt.text = $"+1 {word}";
			fTxt.fontSize = 44f;
			fTxt.fontStyle = FontStyles.Bold;
			fTxt.alignment = TextAlignmentOptions.Center;
			fTxt.color = theme.Id == "daylight" ? theme.AccentText : Color.Lerp(theme.AccentText, Color.white, 0.28f);
			fTxt.outlineWidth = 0.16f;
			fTxt.outlineColor = new Color32(12, 10, 18, 230);
			fTxt.raycastTarget = false;

			Shadow sh = flyObj.GetComponent<Shadow>();
			sh.effectColor = new Color(0f, 0f, 0f, 0.72f);
			sh.effectDistance = new Vector2(0f, -3.5f);

			Vector3 startWorld = frt.position;
			Vector3 targetWorld = _bonusBtnObj.transform.position;
			Vector3 controlWorld = (startWorld + targetWorld) * 0.5f + new Vector3(-40f, 110f, 0f);

			float duration = 0.52f;
			float lastTrailTime = -0.1f;

			Sequence seq = DOTween.Sequence();
			seq.Append(frt.DOScale(1.22f, 0.10f).SetEase(Ease.OutBack));
			seq.Append(DOVirtual.Float(0f, 1f, duration, t =>
			{
				if (frt == null) return;
				float u = 1f - t;
				frt.position = u * u * startWorld + 2f * u * t * controlWorld + t * t * targetWorld;
				frt.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.55f, t);

				if (t - lastTrailTime >= 0.07f && t < 0.92f)
				{
					lastTrailTime = t;
					SpawnSparkleDot(frt.position, theme.AccentText, 14f, 0.32f, new Vector3(
						UnityEngine.Random.Range(-18f, 18f),
						UnityEngine.Random.Range(-18f, 18f), 0f));
				}
			}).SetEase(Ease.InOutCubic));
			seq.OnComplete(() =>
			{
				if (flyObj != null) Destroy(flyObj);
				if (_bonusBtnObj != null)
				{
					_bonusBtnObj.transform.DOKill();
					_bonusBtnObj.transform.localScale = Vector3.one;
					_bonusBtnObj.transform.DOPunchScale(Vector3.one * 0.28f, 0.30f, 5, 0.4f);

					for (int i = 0; i < 6; i++)
					{
						float ang = i * 60f * Mathf.Deg2Rad;
						Vector3 offset = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * UnityEngine.Random.Range(38f, 64f);
						SpawnSparkleDot(_bonusBtnObj.transform.position, theme.AccentText, 13f, 0.36f, offset);
					}
				}
			});
		}

		private void SpawnSparkleDot(Vector3 worldPos, Color col, float size, float life, Vector3 drift)
		{
			GameObject dot = new GameObject("Sparkle", typeof(RectTransform), typeof(Image));
			dot.transform.SetParent(transform, false);
			RectTransform drt = dot.GetComponent<RectTransform>();
			drt.position = worldPos;
			drt.sizeDelta = new Vector2(size, size);
			Image img = dot.GetComponent<Image>();
			img.raycastTarget = false;
			RoundedSpriteProvider.ApplyCircle(img, col);

			Sequence s = DOTween.Sequence();
			s.Append(drt.DOMove(worldPos + drift, life).SetEase(Ease.OutQuad));
			s.Join(drt.DOScale(0f, life).SetEase(Ease.InQuad));
			s.Join(img.DOFade(0f, life));
			s.OnComplete(() => { if (dot != null) Destroy(dot); });
		}

		private void RevealSlot(WordWheelSlot slot, bool animate)
		{
			for (int k = 0; k < slot.word.Length; k++)
			{
				int r = slot.horizontal ? slot.row : slot.row + k;
				int c = slot.horizontal ? slot.col + k : slot.col;
				bool newlyRevealed = !_revealedCells[r, c];
				_revealedCells[r, c] = true;
				if (_cellBgImages[r, c] != null)
				{
					_cellTexts[r, c].text = _currentPuzzle.Grid[r, c].ToString();
					_cellBgImages[r, c].color = new Color(0.24f, 0.62f, 0.40f, 1f);
					_cellTexts[r, c].color = Color.white;
					if (animate && newlyRevealed)
						_cellRects[r, c].DOPunchScale(Vector3.one * 0.2f, 0.25f, 4, 0.4f);
				}
			}
		}

		private void CheckAutoSolvedSlots()
		{
			for (int i = 0; i < _currentPuzzle.Slots.Count; i++)
			{
				WordWheelSlot slot = _currentPuzzle.Slots[i];
				if (_solvedWords.Contains(slot.word)) continue;

				bool allRevealed = true;
				for (int k = 0; k < slot.word.Length; k++)
				{
					int r = slot.horizontal ? slot.row : slot.row + k;
					int c = slot.horizontal ? slot.col + k : slot.col;
					if (!_revealedCells[r, c])
					{
						allRevealed = false;
						break;
					}
				}
				if (allRevealed)
					_solvedWords.Add(slot.word);
			}
		}

		private bool AreAllCellsRevealed()
		{
			for (int r = 0; r < _currentPuzzle.Height; r++)
				for (int c = 0; c < _currentPuzzle.Width; c++)
					if (_currentPuzzle.HasCell(r, c) && !_revealedCells[r, c])
						return false;
			return true;
		}

		private void UseHint()
		{
			if (_isGameOver || _currentPuzzle == null) return;

			var unrevealed = new List<(int r, int c)>();
			for (int r = 0; r < _currentPuzzle.Height; r++)
				for (int c = 0; c < _currentPuzzle.Width; c++)
					if (_currentPuzzle.HasCell(r, c) && !_revealedCells[r, c])
						unrevealed.Add((r, c));

			if (unrevealed.Count == 0) return;

			var pick = unrevealed[UnityEngine.Random.Range(0, unrevealed.Count)];
			_revealedCells[pick.r, pick.c] = true;
			_usedHint = true;

			if (_cellBgImages[pick.r, pick.c] != null)
			{
				_cellTexts[pick.r, pick.c].text = _currentPuzzle.Grid[pick.r, pick.c].ToString();
				_cellBgImages[pick.r, pick.c].color = new Color(0.24f, 0.62f, 0.40f, 1f);
				_cellTexts[pick.r, pick.c].color = Color.white;
				_cellRects[pick.r, pick.c].DOPunchScale(Vector3.one * 0.24f, 0.28f, 4, 0.4f);
			}

			SoundManager.PlayPlace();
			CheckAutoSolvedSlots();

			if (AreAllCellsRevealed())
			{
				EndGame(won: true);
			}
			else
			{
				RefreshHeaderAndButtons();
				SaveActiveSession();
			}
		}

		private void OnGiveUpPressed()
		{
			if (_isGameOver || _currentPuzzle == null) return;
			SoundManager.PlayTap();
			EndGame(won: false);
		}

		private void EndGame(bool won)
		{
			_isGameOver = true;

			for (int r = 0; r < _currentPuzzle.Height; r++)
				for (int c = 0; c < _currentPuzzle.Width; c++)
					if (_currentPuzzle.HasCell(r, c))
						_revealedCells[r, c] = true;

			RefreshAllBoardCells(animate: won);

			if (won)
			{
				SoundManager.PlayWin();
				StatsSaveService.RecordWordWheelWin(
					_currentPuzzle.RootWord,
					_currentLanguage == WordleLanguage.TR ? "TR" : "EN",
					_foundBonusWords.Count);
				ShowStatus(ThemeManager.IsTurkish
					? $"TEBRİKLER! {_currentPuzzle.Slots.Count} kelime tamamlandı!"
					: $"CONGRATS! All {_currentPuzzle.Slots.Count} words found!", persistent: true);
			}
			else
			{
				SoundManager.PlayError();
				StatsSaveService.RecordWordWheelLoss();
				ShowStatus(ThemeManager.IsTurkish
					? $"Kök kelime: {_currentPuzzle.RootWord}"
					: $"Root word: {_currentPuzzle.RootWord}", persistent: true);
			}

			SessionSaveService.ClearWordWheelSession(_currentLanguage, _isDailyMode);

			if (_isDailyMode)
			{
				string modeKey = _currentLanguage == WordleLanguage.TR ? "wheel_tr" : "wheel_en";
				string timeStr = StatsSaveService.FormatDuration(_elapsedSeconds);
				string summary = $"{_solvedWords.Count}/{_currentPuzzle.Slots.Count} • {timeStr} (+{_foundBonusWords.Count} bonus)";
				var lines = new List<string> { $"Root: {_currentPuzzle.RootWord}" };
				for (int i = 0; i < _currentPuzzle.Slots.Count; i++)
					lines.Add(_currentPuzzle.Slots[i].word);

				DailySaveService.SaveResult(
					_dailyDateKey,
					modeKey,
					won,
					_currentPuzzle.RootWord,
					summary,
					lines,
					_usedHint,
					false,
					_currentPuzzle.RootWord.Length);

				bool tr = ThemeManager.IsTurkish;
				string modeTitle = _currentLanguage == WordleLanguage.TR
					? (tr ? "Günlük Kelime Çarkı (TR)" : "Daily Word Wheel (TR)")
					: (tr ? "Günlük Kelime Çarkı (EN)" : "Daily Word Wheel (EN)");
				_lastShareText = DailySaveService.BuildShareText(_dailyDateKey, modeTitle, won, summary, _usedHint, tr);
			}

			if (_elapsedSeconds > 0f)
				StatsSaveService.AddPlayTime(_elapsedSeconds);

			RefreshHeaderAndButtons();
		}

		private void RefreshHeaderAndButtons()
		{
			bool tr = ThemeManager.IsTurkish;
			string langTag = _currentLanguage == WordleLanguage.TR ? "TR" : "EN";

			if (_titleText != null)
			{
				_titleText.text = _isDailyMode
					? (tr ? $"GÜNLÜK ÇARK ({langTag})" : $"DAILY WHEEL ({langTag})")
					: (tr ? $"KELİME ÇARKI ({langTag})" : $"WORD WHEEL ({langTag})");
			}

			UpdateSubTitleText();

			if (_bonusBtnText != null)
				_bonusBtnText.text = $"Bonus: {_foundBonusWords.Count}";

			if (_wheelContainer != null) _wheelContainer.gameObject.SetActive(!_isGameOver && !_isInspectingCompleted);
			if (_giveUpBtnObj != null) _giveUpBtnObj.SetActive(!_isGameOver && !_isInspectingCompleted);
			if (_hintBtnObj != null) _hintBtnObj.SetActive(!_isGameOver && !_isInspectingCompleted);
			if (_shuffleBtnObj != null) _shuffleBtnObj.SetActive(!_isGameOver && !_isInspectingCompleted);
			if (_newGameBtnObj != null) _newGameBtnObj.SetActive(_isGameOver && !_isDailyMode);
			if (_dailyShareBtnObj != null)
			{
				_dailyShareBtnObj.SetActive(_isGameOver && _isDailyMode);
				if (_dailyShareBtnText != null)
					_dailyShareBtnText.text = tr ? "Paylaş" : "Share";
			}
		}

		public void RefreshThemeColors()
		{
			ThemePalette theme = ThemeManager.CurrentTheme;
			if (_wheelContainer != null)
			{
				Image wImg = _wheelContainer.GetComponent<Image>();
				if (wImg != null)
				{
					Color bgCol = theme.BarBg;
					bgCol.a = 0.90f;
					wImg.color = bgCol;
				}
				Transform cb = _wheelContainer.Find("CircleBorder");
				if (cb != null)
				{
					Image cbi = cb.GetComponent<Image>();
					if (cbi != null) cbi.color = theme.ButtonBorder;
				}
			}

			if (_activePillObj != null)
			{
				Image pImg = _activePillObj.GetComponent<Image>();
				if (pImg != null) pImg.color = theme.ButtonBg;
				if (_activeWordText != null) _activeWordText.color = theme.ButtonText;
			}

			if (_shuffleBtnObj != null)
			{
				Transform icon = _shuffleBtnObj.transform.Find("ShuffleIcon");
				if (icon != null)
				{
					Image ii = icon.GetComponent<Image>();
					if (ii != null) ii.color = theme.ButtonText;
				}
			}

			if (_bonusModalObj != null)
			{
				Transform card = _bonusModalObj.transform.Find("BonusCard");
				if (card != null)
				{
					Image cImg = card.GetComponent<Image>();
					if (cImg != null) cImg.color = theme.BarBg;
					Transform bTr = card.Find("Border");
					if (bTr != null)
					{
						Image bImg = bTr.GetComponent<Image>();
						if (bImg != null) bImg.color = theme.ButtonBorder;
					}
					TextMeshProUGUI bt = card.Find("BonusTitle")?.GetComponent<TextMeshProUGUI>();
					if (bt != null) bt.color = theme.AccentText;
					if (_bonusModalListText != null) _bonusModalListText.color = theme.ButtonText;
				}
			}

			for (int i = 0; i < _nodeRects.Count; i++)
			{
				Transform cb = _nodeRects[i].Find("CircleBorder");
				if (cb != null)
				{
					Image cbi = cb.GetComponent<Image>();
					if (cbi != null) cbi.color = theme.ButtonBorder;
				}
			}

			RefreshNodeHighlights();
			RefreshAllBoardCells(animate: false);
		}

		private void UpdateSubTitleText()
		{
			if (_subTitleText == null || _currentPuzzle == null) return;
			bool tr = ThemeManager.IsTurkish;
			string baseStr = tr
				? $"Bulunan: {_solvedWords.Count}/{_currentPuzzle.Slots.Count}   •   Bonus: {_foundBonusWords.Count}"
				: $"Found: {_solvedWords.Count}/{_currentPuzzle.Slots.Count}   •   Bonus: {_foundBonusWords.Count}";
			if (_isDailyMode && !_isInspectingCompleted)
			{
				int mins = Mathf.FloorToInt(_elapsedSeconds / 60f);
				int secs = Mathf.FloorToInt(_elapsedSeconds % 60f);
				_subTitleText.text = $"{baseStr}   •   {mins:00}:{secs:00}";
			}
			else
			{
				_subTitleText.text = baseStr;
			}
		}

		private void SaveActiveSession()
		{
			if (_isGameOver || _isInspectingCompleted || _currentPuzzle == null) return;

			var slotEntries = new List<string>(_currentPuzzle.Slots.Count);
			for (int i = 0; i < _currentPuzzle.Slots.Count; i++)
			{
				WordWheelSlot sl = _currentPuzzle.Slots[i];
				slotEntries.Add($"{sl.word},{sl.row},{sl.col},{(sl.horizontal ? "H" : "V")}");
			}

			var revealedList = new List<string>();
			for (int r = 0; r < _currentPuzzle.Height; r++)
				for (int c = 0; c < _currentPuzzle.Width; c++)
					if (_revealedCells[r, c])
						revealedList.Add($"{r},{c}");

			var session = new ActiveWordWheelSession
			{
				hasActiveGame = true,
				dateKey = _isDailyMode ? _dailyDateKey : string.Empty,
				language = _currentLanguage,
				rootWord = _currentPuzzle.RootWord,
				wordListVersion = CurrentWordListVersion,
				width = _currentPuzzle.Width,
				height = _currentPuzzle.Height,
				slotEntries = slotEntries,
				foundWords = new List<string>(_solvedWords),
				bonusWords = new List<string>(_foundBonusWords),
				revealedCells = revealedList,
				elapsedSeconds = _elapsedSeconds,
				usedHint = _usedHint
			};

			SessionSaveService.SaveWordWheelSession(_currentLanguage, _isDailyMode, session);
		}

		private void OnBackPressed()
		{
			SoundManager.PlayTap();
			SaveActiveSession();
			if (_isDailyMode)
				OnBackToDailyMenuRequested?.Invoke();
			else
				OnMenuRequested?.Invoke();
		}

		private void ShowStatus(string message, bool persistent = false)
		{
			if (_statusBannerObj == null || _statusText == null) return;
			_statusBannerObj.SetActive(true);
			_statusText.text = message;
			_statusBannerObj.transform.DOKill();
			if (!persistent)
			{
				DOVirtual.DelayedCall(1.8f, () =>
				{
					if (_statusBannerObj != null && !_isGameOver)
						_statusBannerObj.SetActive(false);
				}).SetTarget(_statusBannerObj.transform);
			}
		}

		private TextMeshProUGUI CreateLabel(Transform parent, string name, string text, float fontSize, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
		{
			GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
			obj.transform.SetParent(parent, false);
			RectTransform rt = obj.GetComponent<RectTransform>();
			rt.anchorMin = anchor;
			rt.anchorMax = anchor;
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = pos;
			rt.sizeDelta = size;
			TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) tmp.font = _sharedFont;
			tmp.text = text;
			tmp.fontSize = fontSize;
			tmp.color = color;
			tmp.alignment = TextAlignmentOptions.Center;
			tmp.raycastTarget = false;
			return tmp;
		}

		private static void AddRoundedBorder(Transform parent, Color color, int radius, int thickness = 4)
		{
			GameObject borderObj = new GameObject("Border", typeof(RectTransform), typeof(Image));
			borderObj.transform.SetParent(parent, false);
			RectTransform br = borderObj.GetComponent<RectTransform>();
			br.anchorMin = Vector2.zero;
			br.anchorMax = Vector2.one;
			br.offsetMin = Vector2.zero;
			br.offsetMax = Vector2.zero;
			Image bImg = borderObj.GetComponent<Image>();
			bImg.raycastTarget = false;
			RoundedSpriteProvider.ApplyBorder(bImg, color, radius, thickness);
		}

		private static void AddCircleBorder(Transform parent, Color color, int thickness = 6)
		{
			GameObject borderObj = new GameObject("CircleBorder", typeof(RectTransform), typeof(Image));
			borderObj.transform.SetParent(parent, false);
			RectTransform br = borderObj.GetComponent<RectTransform>();
			br.anchorMin = Vector2.zero;
			br.anchorMax = Vector2.one;
			br.offsetMin = Vector2.zero;
			br.offsetMax = Vector2.zero;
			Image bImg = borderObj.GetComponent<Image>();
			bImg.raycastTarget = false;
			RoundedSpriteProvider.ApplyCircleBorder(bImg, color, thickness);
		}
	}

	public class WordWheelDragCatcher : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
	{
		private Action<PointerEventData> _onDown;
		private Action<PointerEventData> _onDrag;
		private Action<PointerEventData> _onUp;

		public void Init(Action<PointerEventData> onDown, Action<PointerEventData> onDrag, Action<PointerEventData> onUp)
		{
			_onDown = onDown;
			_onDrag = onDrag;
			_onUp = onUp;
		}

		public void OnPointerDown(PointerEventData eventData) => _onDown?.Invoke(eventData);
		public void OnDrag(PointerEventData eventData) => _onDrag?.Invoke(eventData);
		public void OnPointerUp(PointerEventData eventData) => _onUp?.Invoke(eventData);
	}
}
