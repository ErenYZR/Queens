using System;
using System.Collections.Generic;
using System.Threading;
using DG.Tweening;
using Queens.Data;
using Queens.Managers;
using Queens.MiddleWord.Model;
using Queens.MiddleWord.View;
using Queens.UI;
using Queens.Wordle.Model;
using Queens.Wordle.View;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Queens.MiddleWord.Controller
{
	[RequireComponent(typeof(RectTransform))]
	public class MiddleWordController : MonoBehaviour
	{
		private const int MaxGuesses = 10;
		private const int MaxInputLength = 20;

		public event Action OnBackToMenuRequested;
		public event Action OnBackToDailyMenuRequested;
		public event Action OnSettingsRequested;

		private MiddleWordBank _trBank;
		private MiddleWordBank _enBank;
		private WordleLanguage _currentLanguage = WordleLanguage.TR;

		private RectTransform _beforeContent;
		private RectTransform _afterContent;
		private RectTransform _inputRowRect;
		private Image _inputBorderImage;
		private Image _inputFillImage;
		private TextMeshProUGUI _inputText;
		private TextMeshProUGUI _placeholderText;
		private TextMeshProUGUI _inputCounterText;
		private TextMeshProUGUI _titleText;
		private TextMeshProUGUI _langButtonText;
		private TextMeshProUGUI _guessCountText;
		private TextMeshProUGUI _statusText;
		private CanvasGroup _statusGroup;
		private Button _statusButton;
		private GameObject _newGameButtonObj;
		private GameObject _dailyShareButtonObj;
		private TextMeshProUGUI _dailyShareButtonText;
		private string _lastShareText;
		private GameObject _langButtonObj;
		private WordleKeyboardView _keyboardView;

		private bool _isDailyMode;
		private string _dailyDateKey;
		private string _dailyModeKey;

		private GameObject _dictModalObj;
		private TextMeshProUGUI _dictWordTitle;
		private TextMeshProUGUI _dictBodyText;
		private readonly WordleDictionaryService _dictionaryService = new WordleDictionaryService();
		private CancellationTokenSource _dictCts;

		private int _targetIndex;
		private int _lowerBoundIndex;
		private int _upperBoundIndex;
		private int _initialDistance;
		private int _guessCount;
		private string _currentInput = string.Empty;
		private bool _isGameOver;
		private bool _isBuilt;
		private float _gameStartTime;
		private float _accumulatedElapsed;
		private readonly List<string> _beforeWords = new List<string>();
		private readonly List<string> _afterWords = new List<string>();

		private TMP_FontAsset _sharedFont;
		private Sprite _roundedSprite;
		private Sequence _statusSequence;

		private MiddleWordBank ActiveBank
		{
			get
			{
				if (_currentLanguage == WordleLanguage.TR)
					return _trBank ??= MiddleWordBank.GetOrCreateSync(WordleLanguage.TR);
				return _enBank ??= MiddleWordBank.GetOrCreateSync(WordleLanguage.EN);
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
					float delta = Mathf.Max(0f, Time.realtimeSinceStartup - _gameStartTime);
					_accumulatedElapsed += delta;
					StatsSaveService.AddPlayTime(delta);
					StatsSaveService.Save();
					_gameStartTime = 0f;
				}
			}
			else
			{
				_gameStartTime = Time.realtimeSinceStartup;
			}
		}

		private bool IsBlockingModalOpen()
		{
			Transform htp = transform.Find("HowToPlayModal");
			if (htp != null && htp.gameObject.activeSelf) return true;
			Transform dict = transform.Find("DictionaryModal");
			if (dict != null && dict.gameObject.activeSelf) return true;
			Transform settings = transform.parent != null ? transform.parent.Find("SettingsPanel") : null;
			return settings != null && settings.gameObject.activeSelf;
		}

		private void OnApplicationQuit() => SaveActiveSession();

		private void Update()
		{
			if (!_isBuilt || _isGameOver || Keyboard.current == null || IsBlockingModalOpen()) return;

			if (Keyboard.current.backspaceKey.wasPressedThisFrame)
			{
				OnBackspacePressed();
			}
			else if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
			{
				OnSubmitGuess();
			}
		}

		private void HandlePhysicalTextInput(char c)
		{
			if (!_isBuilt || _isGameOver || IsBlockingModalOpen()) return;
			if (c == ' ')
			{
				OnLetterPressed(' ');
				return;
			}
			if (!char.IsLetter(c)) return;

			string upper = WordleCulture.ToUpper(c.ToString(), _currentLanguage);
			if (upper.Length == 1)
				OnLetterPressed(upper[0]);
		}

		public void OpenMiddleWord(WordleLanguage language)
		{
			_isDailyMode = false;
			gameObject.SetActive(true);
			EnsureBuilt();

			if (_langButtonObj != null) _langButtonObj.SetActive(true);

			ActiveMiddleWordSession saved = SessionSaveService.GetMiddleWordSession(language);
			if (saved.hasActiveGame && saved.guessCount >= 1 && !string.IsNullOrEmpty(saved.targetWord))
			{
				RestoreFromSession(saved);
			}
			else
			{
				StartNewGame(language);
			}

			if (!StatsSaveService.HasSeenHowTo("middle"))
			{
				StatsSaveService.MarkHowToSeen("middle");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.MiddleWord, _sharedFont);
			}
		}

		public void OpenDailyMiddleWord(WordleLanguage language, string dateKey, int seed)
		{
			_isDailyMode = true;
			_dailyDateKey = dateKey;
			_dailyModeKey = language == WordleLanguage.TR ? "middle_tr" : "middle_en";

			gameObject.SetActive(true);
			EnsureBuilt();

			if (_langButtonObj != null) _langButtonObj.SetActive(false);

			DailyPuzzleResult completed = DailySaveService.GetResult(dateKey, _dailyModeKey);
			if (completed != null && completed.completed)
			{
				ShowCompletedDailyMiddleWord(language, completed, seed);
				return;
			}

			ActiveMiddleWordSession saved = SessionSaveService.GetMiddleWordSession(language, isDaily: true);
			if (saved.hasActiveGame && saved.dateKey == dateKey && saved.guessCount >= 1 && !string.IsNullOrEmpty(saved.targetWord))
			{
				RestoreFromSession(saved);
			}
			else
			{
				StartNewGame(language, seed);
			}

			if (!StatsSaveService.HasSeenHowTo("middle"))
			{
				StatsSaveService.MarkHowToSeen("middle");
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.MiddleWord, _sharedFont);
			}
		}

		private void ShowCompletedDailyMiddleWord(WordleLanguage language, DailyPuzzleResult res, int seed)
		{
			StartNewGame(language, seed);
			if (res.detailLines != null)
			{
				List<(string word, int idx)> extraBefore = new List<(string, int)>();
				List<(string word, int idx)> extraAfter = new List<(string, int)>();

				foreach (string entry in res.detailLines)
				{
					if (string.IsNullOrEmpty(entry) || entry.Length < 3) continue;
					bool isBefore = entry.StartsWith("B:");
					string w = entry.Substring(2);
					if (!ActiveBank.TryGetIndex(w, out int idx)) continue;
					if (isBefore)
					{
						if (!_beforeWords.Contains(w))
						{
							_beforeWords.Add(w);
							extraBefore.Add((w, idx));
							_guessCount++;
						}
					}
					else
					{
						if (!_afterWords.Contains(w))
						{
							_afterWords.Add(w);
							extraAfter.Add((w, idx));
							_guessCount++;
						}
					}
				}

				// Üst liste: alfabetik olarak en küçükten hedefe doğru (yukarıdan aşağıya)
				extraBefore.Sort((a, b) => a.idx.CompareTo(b.idx));
				foreach (var item in extraBefore)
				{
					var card = CreateBoundaryCard(_beforeContent, insertAtTop: false);
					card.SetData(item.word, Mathf.Abs(_targetIndex - item.idx), _initialDistance, isBefore: true, _currentLanguage == WordleLanguage.TR, animate: false);
				}

				// Alt liste: hedefe en yakından en büyüğe doğru (yukarıdan aşağıya)
				extraAfter.Sort((a, b) => a.idx.CompareTo(b.idx));
				foreach (var item in extraAfter)
				{
					var card = CreateBoundaryCard(_afterContent, insertAtTop: false);
					card.SetData(item.word, Mathf.Abs(item.idx - _targetIndex), _initialDistance, isBefore: false, _currentLanguage == WordleLanguage.TR, animate: false);
				}

				if (res.won) _guessCount++;
			}
			UpdateGuessCountText();
			_isGameOver = true;
			_currentInput = !string.IsNullOrEmpty(res.targetWord) ? res.targetWord : ActiveBank.GetWordAt(_targetIndex);
			RefreshInputDisplay();
			if (_keyboardView != null) _keyboardView.gameObject.SetActive(false);
			if (_newGameButtonObj != null) _newGameButtonObj.SetActive(false);
			if (_dailyShareButtonObj != null)
			{
				bool tr = ThemeManager.IsTurkish;
				string modeTitle = _currentLanguage == WordleLanguage.TR
					? (tr ? "Günlük Middle Word (TR)" : "Daily Middle Word (TR)")
					: (tr ? "Günlük Middle Word (EN)" : "Daily Middle Word (EN)");
				_lastShareText = DailySaveService.BuildShareText(_dailyDateKey, modeTitle, res.won, res.scoreSummary, false, tr);
				if (_dailyShareButtonText != null) _dailyShareButtonText.text = tr ? "Paylaş" : "Share";
				_dailyShareButtonObj.SetActive(true);
			}
			ShowPersistentEndBanner(res.won, _currentInput);
		}

		public void CloseMiddleWord()
		{
			if (_isBuilt && !_isGameOver && _gameStartTime > 0f)
			{
				SaveActiveSession();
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
			// 1. Üst Panel
			GameObject topBar = new GameObject("MiddleTopPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			topBar.transform.SetParent(transform, false);
			RectTransform topRect = topBar.GetComponent<RectTransform>();
			topRect.anchorMin = new Vector2(0f, 1f);
			topRect.anchorMax = new Vector2(1f, 1f);
			topRect.pivot = new Vector2(0.5f, 1f);
			topRect.anchoredPosition = Vector2.zero;
			topRect.sizeDelta = new Vector2(0f, 150f);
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

			CreateButton(topBar.transform, "BackBtn", "X", new Vector2(0f, 0.5f), new Vector2(80f, 0f), new Vector2(105f, 105f), () =>
			{
				CloseMiddleWord();
				if (_isDailyMode) OnBackToDailyMenuRequested?.Invoke();
				else OnBackToMenuRequested?.Invoke();
			});

			CreateButton(topBar.transform, "GiveUpBtn", "Pes", new Vector2(0f, 0.5f), new Vector2(196f, 0f), new Vector2(100f, 100f), GiveUpMiddleWord);

			GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			titleObj.transform.SetParent(topBar.transform, false);
			RectTransform titleRect = titleObj.GetComponent<RectTransform>();
			titleRect.anchorMin = new Vector2(0.5f, 0.5f);
			titleRect.anchorMax = new Vector2(0.5f, 0.5f);
			titleRect.anchoredPosition = new Vector2(0f, 14f);
			titleRect.sizeDelta = new Vector2(520f, 60f);
			_titleText = titleObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _titleText.font = _sharedFont;
			_titleText.fontSize = 36f;
			_titleText.fontStyle = FontStyles.Bold;
			_titleText.alignment = TextAlignmentOptions.Center;
			_titleText.color = new Color(0.95f, 0.80f, 0.48f, 1f);
			_titleText.raycastTarget = false;

			GameObject countObj = new GameObject("GuessCount", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			countObj.transform.SetParent(topBar.transform, false);
			RectTransform countRect = countObj.GetComponent<RectTransform>();
			countRect.anchorMin = new Vector2(0.5f, 0.5f);
			countRect.anchorMax = new Vector2(0.5f, 0.5f);
			countRect.anchoredPosition = new Vector2(0f, -34f);
			countRect.sizeDelta = new Vector2(400f, 44f);
			_guessCountText = countObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _guessCountText.font = _sharedFont;
			_guessCountText.fontSize = 24f;
			_guessCountText.alignment = TextAlignmentOptions.Center;
			_guessCountText.color = new Color(0.88f, 0.86f, 0.82f, 1f);
			_guessCountText.raycastTarget = false;

			_langButtonObj = CreateButton(topBar.transform, "LangBtn", "TR", new Vector2(1f, 0.5f), new Vector2(-280f, 0f), new Vector2(92f, 96f), ToggleLanguage);
			_langButtonText = _langButtonObj.GetComponentInChildren<TextMeshProUGUI>();

			CreateButton(topBar.transform, "HowToBtn", "?", new Vector2(1f, 0.5f), new Vector2(-178f, 0f), new Vector2(88f, 96f), () =>
			{
				WordGameUIHelper.ShowHowToPlay(transform, GameHowToType.MiddleWord, _sharedFont);
			});

			GameObject mSetBtn = CreateButton(topBar.transform, "InGameSettingsBtn", "", new Vector2(1f, 0.5f), new Vector2(-76f, 0f), new Vector2(104f, 96f), () => OnSettingsRequested?.Invoke());
			WordGameUIHelper.ApplyGearIcon(mSetBtn, 46f);

			// 2. Durum / Bildirim Banner'ı
			GameObject statusObj = new GameObject("StatusToast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(Button));
			statusObj.transform.SetParent(transform, false);
			RectTransform statusRect = statusObj.GetComponent<RectTransform>();
			statusRect.anchorMin = new Vector2(0.5f, 1f);
			statusRect.anchorMax = new Vector2(0.5f, 1f);
			statusRect.anchoredPosition = new Vector2(0f, -195f);
			statusRect.sizeDelta = new Vector2(760f, 76f);
			Image statusImg = statusObj.GetComponent<Image>();
			ApplyRounded(statusImg, new Color(0.12f, 0.10f, 0.15f, 0.96f));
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

			// 3. Üst Liste (Before — en yakın tahmin altta, eskiler yukarı doğru kayar)
			_beforeContent = CreateScrollStack("BeforeStack", new Vector2(0.05f, 0.59f), new Vector2(0.95f, 0.87f), TextAnchor.LowerCenter);

			// 4. Ortadaki Tahmin Kutusu + OK Butonu
			BuildInputRow();

			// 5. Alt Liste (After — en yakın tahmin üstte, eskiler aşağı doğru kayar)
			_afterContent = CreateScrollStack("AfterStack", new Vector2(0.05f, 0.315f), new Vector2(0.95f, 0.49f), TextAnchor.UpperCenter);

			// 6. Sanal Klavye (Mobil ve masaüstü kullanım için)
			GameObject kbObj = new GameObject("MiddleVirtualKeyboard", typeof(RectTransform), typeof(WordleKeyboardView));
			kbObj.transform.SetParent(transform, false);
			RectTransform kbRect = kbObj.GetComponent<RectTransform>();
			kbRect.anchorMin = new Vector2(0.015f, 0.06f);
			kbRect.anchorMax = new Vector2(0.985f, 0.335f);
			kbRect.offsetMin = Vector2.zero;
			kbRect.offsetMax = Vector2.zero;
			_keyboardView = kbObj.GetComponent<WordleKeyboardView>();

			// 7. Oyun Sonu Yeni Kelime Butonu (oyun bitince klavyenin yerinde görünür)
			_newGameButtonObj = CreateButton(transform, "NewMiddleBtn", "Yeni Kelime / New Word", new Vector2(0.5f, 0.13f), Vector2.zero, new Vector2(480f, 92f), () => { SoundManager.PlayNewPuzzle(); StartNewGame(_currentLanguage); });
			_newGameButtonObj.SetActive(false);

			_dailyShareButtonObj = CreateButton(transform, "DailyShareMiddleBtn", "Paylaş / Share", new Vector2(0.5f, 0.13f), Vector2.zero, new Vector2(420f, 92f), () =>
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

			// 8. Sözlük Modalı
			BuildDictionaryModal();
		}

		private RectTransform CreateScrollStack(string name, Vector2 anchorMin, Vector2 anchorMax, TextAnchor alignment)
		{
			GameObject scrollObj = new GameObject(name, typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
			scrollObj.transform.SetParent(transform, false);
			RectTransform scrollRect = scrollObj.GetComponent<RectTransform>();
			scrollRect.anchorMin = anchorMin;
			scrollRect.anchorMax = anchorMax;
			scrollRect.offsetMin = Vector2.zero;
			scrollRect.offsetMax = Vector2.zero;

			GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			contentObj.transform.SetParent(scrollObj.transform, false);
			RectTransform contentRect = contentObj.GetComponent<RectTransform>();
			contentRect.anchorMin = new Vector2(0f, alignment == TextAnchor.LowerCenter ? 0f : 1f);
			contentRect.anchorMax = new Vector2(1f, alignment == TextAnchor.LowerCenter ? 0f : 1f);
			contentRect.pivot = new Vector2(0.5f, alignment == TextAnchor.LowerCenter ? 0f : 1f);
			contentRect.anchoredPosition = Vector2.zero;
			contentRect.sizeDelta = Vector2.zero;

			VerticalLayoutGroup vLayout = contentObj.GetComponent<VerticalLayoutGroup>();
			vLayout.spacing = 12f;
			vLayout.childAlignment = alignment;
			vLayout.childControlWidth = true;
			vLayout.childControlHeight = false;
			vLayout.childForceExpandWidth = true;
			vLayout.childForceExpandHeight = false;

			ContentSizeFitter fitter = contentObj.GetComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
			sr.viewport = scrollRect;
			sr.content = contentRect;
			sr.horizontal = false;
			sr.vertical = true;
			sr.movementType = ScrollRect.MovementType.Clamped;

			return contentRect;
		}

		private void BuildInputRow()
		{
			GameObject rowObj = new GameObject("InputRow", typeof(RectTransform));
			rowObj.transform.SetParent(transform, false);
			_inputRowRect = rowObj.GetComponent<RectTransform>();
			_inputRowRect.anchorMin = new Vector2(0.05f, 0.505f);
			_inputRowRect.anchorMax = new Vector2(0.95f, 0.578f);
			_inputRowRect.offsetMin = Vector2.zero;
			_inputRowRect.offsetMax = Vector2.zero;

			// Yumuşak kenarlı altın çerçeveli tahmin kutusu
			GameObject borderObj = new GameObject("GuessInputBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			borderObj.transform.SetParent(rowObj.transform, false);
			RectTransform borderRect = borderObj.GetComponent<RectTransform>();
			borderRect.anchorMin = new Vector2(0f, 0.04f);
			borderRect.anchorMax = new Vector2(0.76f, 0.96f);
			borderRect.offsetMin = Vector2.zero;
			borderRect.offsetMax = Vector2.zero;
			_inputBorderImage = borderObj.GetComponent<Image>();
			ApplyRounded(_inputBorderImage, new Color(0.91f, 0.72f, 0.43f, 0.95f));

			GameObject fillObj = new GameObject("GuessInputFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			fillObj.transform.SetParent(borderObj.transform, false);
			RectTransform fillRect = fillObj.GetComponent<RectTransform>();
			fillRect.anchorMin = Vector2.zero;
			fillRect.anchorMax = Vector2.one;
			fillRect.offsetMin = new Vector2(3f, 3f);
			fillRect.offsetMax = new Vector2(-3f, -3f);
			_inputFillImage = fillObj.GetComponent<Image>();
			ApplyRounded(_inputFillImage, new Color(0.95f, 0.93f, 0.89f, 1f));

			GameObject placeholderObj = new GameObject("Placeholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			placeholderObj.transform.SetParent(fillObj.transform, false);
			RectTransform phRect = placeholderObj.GetComponent<RectTransform>();
			phRect.anchorMin = Vector2.zero;
			phRect.anchorMax = Vector2.one;
			phRect.offsetMin = new Vector2(24f, 4f);
			phRect.offsetMax = new Vector2(-108f, -4f);
			_placeholderText = placeholderObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _placeholderText.font = _sharedFont;
			_placeholderText.text = "Ortadaki kelimeyi yaz...";
			_placeholderText.fontSize = 28f;
			_placeholderText.alignment = TextAlignmentOptions.MidlineLeft;
			_placeholderText.color = new Color(0.45f, 0.42f, 0.46f, 0.80f);
			_placeholderText.raycastTarget = false;

			GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			textObj.transform.SetParent(fillObj.transform, false);
			RectTransform txtRect = textObj.GetComponent<RectTransform>();
			txtRect.anchorMin = Vector2.zero;
			txtRect.anchorMax = Vector2.one;
			txtRect.offsetMin = new Vector2(24f, 4f);
			txtRect.offsetMax = new Vector2(-108f, -4f);
			_inputText = textObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _inputText.font = _sharedFont;
			_inputText.fontSize = 34f;
			_inputText.fontStyle = FontStyles.Bold;
			_inputText.alignment = TextAlignmentOptions.MidlineLeft;
			_inputText.color = new Color(0.12f, 0.10f, 0.14f, 1f);
			_inputText.raycastTarget = false;

			// Sağdaki 4/10 Tahmin Sayacı
			GameObject cntObj = new GameObject("InputCounter", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			cntObj.transform.SetParent(fillObj.transform, false);
			RectTransform cntRect = cntObj.GetComponent<RectTransform>();
			cntRect.anchorMin = new Vector2(1f, 0f);
			cntRect.anchorMax = new Vector2(1f, 1f);
			cntRect.pivot = new Vector2(1f, 0.5f);
			cntRect.anchoredPosition = new Vector2(-20f, 0f);
			cntRect.sizeDelta = new Vector2(88f, 0f);
			_inputCounterText = cntObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) _inputCounterText.font = _sharedFont;
			_inputCounterText.fontSize = 24f;
			_inputCounterText.fontStyle = FontStyles.Bold;
			_inputCounterText.alignment = TextAlignmentOptions.MidlineRight;
			_inputCounterText.color = new Color(0.38f, 0.34f, 0.40f, 0.85f);
			_inputCounterText.raycastTarget = false;

			// OK Butonu
			GameObject okBtn = CreateButton(rowObj.transform, "SubmitBtn", "OK", Vector2.zero, Vector2.zero, Vector2.zero, OnSubmitGuess);
			RectTransform okRect = okBtn.GetComponent<RectTransform>();
			okRect.anchorMin = new Vector2(0.79f, 0.04f);
			okRect.anchorMax = new Vector2(1f, 0.96f);
			okRect.offsetMin = Vector2.zero;
			okRect.offsetMax = Vector2.zero;
		}

		private MiddleWordCardView CreateBoundaryCard(Transform parent, bool insertAtTop)
		{
			GameObject cardObj = new GameObject("BoundaryCard", typeof(RectTransform), typeof(LayoutElement), typeof(CanvasGroup), typeof(MiddleWordCardView));
			cardObj.transform.SetParent(parent, false);
			if (insertAtTop) cardObj.transform.SetAsFirstSibling();

			LayoutElement le = cardObj.GetComponent<LayoutElement>();
			le.minHeight = 90f;
			le.preferredHeight = 90f;
			CanvasGroup cg = cardObj.GetComponent<CanvasGroup>();

			// Yumuşak kenarlı kart gövdesi + ince dış çerçeve (outline) + içindeki barın köşelere uyması için Mask
			GameObject borderObj = new GameObject("VisualRoot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			borderObj.transform.SetParent(cardObj.transform, false);
			RectTransform visualRect = borderObj.GetComponent<RectTransform>();
			StretchFull(visualRect);
			ApplyRounded(borderObj.GetComponent<Image>(), new Color(0.22f, 0.18f, 0.25f, 0.45f));

			GameObject visualObj = new GameObject("CardInner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
			visualObj.transform.SetParent(borderObj.transform, false);
			RectTransform innerRect = visualObj.GetComponent<RectTransform>();
			innerRect.anchorMin = Vector2.zero;
			innerRect.anchorMax = Vector2.one;
			innerRect.offsetMin = new Vector2(2f, 2f);
			innerRect.offsetMax = new Vector2(-2f, -2f);
			ApplyRounded(visualObj.GetComponent<Image>(), new Color(0.92f, 0.89f, 0.84f, 0.96f));
			visualObj.GetComponent<Mask>().showMaskGraphic = true;

			// İlerleme Dolgu Barı (Soldan sağa dolan bar)
			GameObject fillObj = new GameObject("FillBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			fillObj.transform.SetParent(visualObj.transform, false);
			RectTransform fillRect = fillObj.GetComponent<RectTransform>();
			fillRect.anchorMin = Vector2.zero;
			fillRect.anchorMax = new Vector2(0.035f, 1f);
			fillRect.offsetMin = Vector2.zero;
			fillRect.offsetMax = Vector2.zero;
			Image fillImg = fillObj.GetComponent<Image>();
			fillImg.raycastTarget = false;

			// Sol Kelime
			GameObject wordObj = new GameObject("Word", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			wordObj.transform.SetParent(visualObj.transform, false);
			RectTransform wRect = wordObj.GetComponent<RectTransform>();
			wRect.anchorMin = new Vector2(0f, 0f);
			wRect.anchorMax = new Vector2(0.60f, 1f);
			wRect.offsetMin = new Vector2(36f, 0f);
			wRect.offsetMax = Vector2.zero;
			TextMeshProUGUI wordTmp = wordObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) wordTmp.font = _sharedFont;
			wordTmp.fontSize = 34f;
			wordTmp.fontStyle = FontStyles.Bold;
			wordTmp.alignment = TextAlignmentOptions.MidlineLeft;
			wordTmp.color = new Color(0.11f, 0.09f, 0.13f, 1f);

			// Sağ Uzaklık Sayısı
			GameObject distObj = new GameObject("Distance", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			distObj.transform.SetParent(visualObj.transform, false);
			RectTransform dRect = distObj.GetComponent<RectTransform>();
			dRect.anchorMin = new Vector2(0.55f, 0.42f);
			dRect.anchorMax = new Vector2(1f, 1f);
			dRect.offsetMin = Vector2.zero;
			dRect.offsetMax = new Vector2(-28f, -6f);
			TextMeshProUGUI distTmp = distObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) distTmp.font = _sharedFont;
			distTmp.fontSize = 32f;
			distTmp.fontStyle = FontStyles.Bold;
			distTmp.alignment = TextAlignmentOptions.BottomRight;
			distTmp.color = new Color(0.11f, 0.09f, 0.13f, 1f);

			// Sağ Alt Yön Yazısı ("kelime önce" / "kelime sonra")
			GameObject dirObj = new GameObject("Direction", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			dirObj.transform.SetParent(visualObj.transform, false);
			RectTransform dirRect = dirObj.GetComponent<RectTransform>();
			dirRect.anchorMin = new Vector2(0.50f, 0f);
			dirRect.anchorMax = new Vector2(1f, 0.45f);
			dirRect.offsetMin = Vector2.zero;
			dirRect.offsetMax = new Vector2(-28f, 6f);
			TextMeshProUGUI dirTmp = dirObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) dirTmp.font = _sharedFont;
			dirTmp.fontSize = 20f;
			dirTmp.alignment = TextAlignmentOptions.TopRight;
			dirTmp.color = new Color(0.24f, 0.21f, 0.26f, 0.90f);

			MiddleWordCardView view = cardObj.GetComponent<MiddleWordCardView>();
			view.Setup(le, cg, visualRect, fillRect, fillImg, wordTmp, distTmp, dirTmp);
			return view;
		}

		private void ToggleLanguage()
		{
			if (_isBuilt && !_isGameOver && _gameStartTime > 0f)
			{
				SaveActiveSession();
				_gameStartTime = 0f;
			}
			WordleLanguage next = _currentLanguage == WordleLanguage.TR ? WordleLanguage.EN : WordleLanguage.TR;
			OpenMiddleWord(next);
		}

		private void GiveUpMiddleWord()
		{
			if (!_isBuilt || _isGameOver) return;
			EndGame(won: false, ActiveBank.GetWordAt(_targetIndex));
		}

		public void StartNewGame(WordleLanguage language, int? deterministicSeed = null)
		{
			_currentLanguage = language;
			if (!_isDailyMode)
				SessionSaveService.ClearMiddleWordSession(_currentLanguage);

			var puzzle = deterministicSeed.HasValue
				? ActiveBank.CreateDeterministicPuzzle(deterministicSeed.Value)
				: ActiveBank.CreatePuzzle();
			_targetIndex = puzzle.targetIndex;
			_lowerBoundIndex = puzzle.lowerIndex;
			_upperBoundIndex = puzzle.upperIndex;
			_initialDistance = Mathf.Max(1, _targetIndex - _lowerBoundIndex);
			_guessCount = 0;
			_accumulatedElapsed = 0f;
			_beforeWords.Clear();
			_afterWords.Clear();
			_beforeWords.Add(ActiveBank.GetWordAt(_lowerBoundIndex));
			_afterWords.Add(ActiveBank.GetWordAt(_upperBoundIndex));

			SetupBoardVisuals();
		}

		private void RestoreFromSession(ActiveMiddleWordSession saved)
		{
			_currentLanguage = saved.language;
			if (!ActiveBank.TryGetIndex(saved.targetWord, out _targetIndex))
			{
				StartNewGame(saved.language);
				return;
			}

			_lowerBoundIndex = saved.lowerBoundIndex;
			_upperBoundIndex = saved.upperBoundIndex;
			_initialDistance = Mathf.Max(1, saved.initialDistance);
			_guessCount = saved.guessCount;
			_accumulatedElapsed = saved.elapsedSeconds;

			_beforeWords.Clear();
			if (saved.beforeWords != null) _beforeWords.AddRange(saved.beforeWords);
			_afterWords.Clear();
			if (saved.afterWords != null) _afterWords.AddRange(saved.afterWords);

			SetupBoardVisuals();
		}

		private void SetupBoardVisuals()
		{
			_isGameOver = false;
			_gameStartTime = Time.realtimeSinceStartup;

			if (_titleText != null) _titleText.text = _isDailyMode ? $"GÜNLÜK MIDDLE ({_currentLanguage})" : $"MIDDLE WORD ({_currentLanguage})";
			if (_langButtonText != null) _langButtonText.text = _currentLanguage.ToString();
			if (_placeholderText != null)
			{
				_placeholderText.fontSize = 24f;
				_placeholderText.text = _currentLanguage == WordleLanguage.TR
					? "▲ ARADAKİ KELİMEYİ YAZ ▼"
					: "▲ TYPE WORD IN BETWEEN ▼";
			}
			UpdateGuessCountText();

			if (_newGameButtonObj != null) _newGameButtonObj.SetActive(false);
			if (_dailyShareButtonObj != null) _dailyShareButtonObj.SetActive(false);
			if (_keyboardView != null)
			{
				_keyboardView.gameObject.SetActive(true);
				_keyboardView.BuildKeyboard(_currentLanguage, _sharedFont, OnLetterPressed, OnBackspacePressed, OnSubmitGuess, _roundedSprite, includeSpaceKey: true, includeEnterKey: false);
			}
			CloseDictionaryModal();
			_statusSequence?.Kill();
			if (_statusGroup != null) _statusGroup.alpha = 0f;
			if (_statusButton != null) _statusButton.interactable = false;

			_currentInput = string.Empty;
			if (_placeholderText != null)
				_placeholderText.text = _currentLanguage == WordleLanguage.TR ? "Ortadaki kelimeyi yaz..." : "Guess the middle word...";
			if (_inputBorderImage != null)
			{
				_inputBorderImage.DOKill();
				_inputBorderImage.color = new Color(0.91f, 0.72f, 0.43f, 0.95f);
			}
			if (_inputFillImage != null)
			{
				_inputFillImage.DOKill();
				_inputFillImage.color = new Color(0.95f, 0.93f, 0.89f, 1f);
			}
			if (_inputText != null) _inputText.color = new Color(0.12f, 0.10f, 0.14f, 1f);
			if (_inputCounterText != null) _inputCounterText.color = new Color(0.38f, 0.34f, 0.40f, 0.85f);
			if (_inputRowRect != null)
			{
				_inputRowRect.DOKill();
				_inputRowRect.localScale = Vector3.one;
			}
			RefreshInputDisplay();

			ClearContainer(_beforeContent);
			ClearContainer(_afterContent);

			bool isTr = _currentLanguage == WordleLanguage.TR;
			foreach (string w in _beforeWords)
			{
				if (ActiveBank.TryGetIndex(w, out int idx))
				{
					MiddleWordCardView card = CreateBoundaryCard(_beforeContent, insertAtTop: false);
					card.SetData(w, Mathf.Max(0, _targetIndex - idx), _initialDistance, isBefore: true, isTr, animate: false);
				}
			}

			foreach (string w in _afterWords)
			{
				if (ActiveBank.TryGetIndex(w, out int idx))
				{
					MiddleWordCardView card = CreateBoundaryCard(_afterContent, insertAtTop: false);
					card.SetData(w, Mathf.Max(0, idx - _targetIndex), _initialDistance, isBefore: false, isTr, animate: false);
				}
			}
		}

		private void SaveActiveSession()
		{
			if (_isGameOver || _guessCount < 1) return;

			float delta = _gameStartTime > 0f ? Mathf.Max(0f, Time.realtimeSinceStartup - _gameStartTime) : 0f;
			_accumulatedElapsed += delta;
			_gameStartTime = Time.realtimeSinceStartup;

			StatsSaveService.AddPlayTime(delta);
			StatsSaveService.Save();

			ActiveMiddleWordSession s = SessionSaveService.GetMiddleWordSession(_currentLanguage, _isDailyMode);
			s.hasActiveGame = true;
			s.dateKey = _isDailyMode ? _dailyDateKey : string.Empty;
			s.language = _currentLanguage;
			s.targetWord = ActiveBank.GetWordAt(_targetIndex);
			s.initialDistance = _initialDistance;
			s.lowerBoundIndex = _lowerBoundIndex;
			s.upperBoundIndex = _upperBoundIndex;
			s.guessCount = _guessCount;
			s.beforeWords = new List<string>(_beforeWords);
			s.afterWords = new List<string>(_afterWords);
			s.elapsedSeconds = _accumulatedElapsed;

			SessionSaveService.Save();
		}

		private void OnLetterPressed(char c)
		{
			if (_isGameOver || _currentInput.Length >= MaxInputLength) return;
			if (c == ' ')
			{
				if (_currentInput.Length == 0 || _currentInput[_currentInput.Length - 1] == ' ')
					return;
				_currentInput += ' ';
			}
			else
			{
				_currentInput += WordleCulture.ToUpper(c.ToString(), _currentLanguage);
			}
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
			if (_inputText != null) _inputText.text = _currentInput;
			if (_placeholderText != null) _placeholderText.enabled = string.IsNullOrEmpty(_currentInput);
		}

		private void OnSubmitGuess()
		{
			if (_isGameOver) return;

			string guess = WordleCulture.ToUpper(_currentInput, _currentLanguage);
			if (string.IsNullOrEmpty(guess)) return;

			if (!ActiveBank.TryGetIndex(guess, out int guessIdx))
			{
				ShakeInput();
				ShowStatus(_currentLanguage == WordleLanguage.TR ? "Kelime sözlükte yok!" : "Word not in dictionary!");
				return;
			}

			SoundManager.PlaySubmit();
			if (guessIdx == _targetIndex)
			{
				_guessCount++;
				UpdateGuessCountText();
				EndGame(won: true, guess);
				return;
			}

			if (guessIdx <= _lowerBoundIndex || guessIdx >= _upperBoundIndex)
			{
				ShakeInput();
				ShowStatus(_currentLanguage == WordleLanguage.TR
					? "Sınırlar arasında bir kelime yaz!"
					: "Guess must be between the bounds!");
				return;
			}

			_guessCount++;
			UpdateGuessCountText();
			_currentInput = string.Empty;
			RefreshInputDisplay();

			if (guessIdx < _targetIndex)
			{
				_lowerBoundIndex = guessIdx;
				_beforeWords.Add(guess);
				// Yeni tahmin tahmin kutusunun hemen üstüne (BeforeStack'in en altına) gelir; eskiler yukarı kayar!
				MiddleWordCardView card = CreateBoundaryCard(_beforeContent, insertAtTop: false);
				card.SetData(guess, _targetIndex - guessIdx, _initialDistance, isBefore: true, _currentLanguage == WordleLanguage.TR, animate: true);
			}
			else
			{
				_upperBoundIndex = guessIdx;
				_afterWords.Insert(0, guess);
				// Yeni tahmin tahmin kutusunun hemen altına (AfterStack'in en üstüne) gelir; eskiler aşağı kayar!
				MiddleWordCardView card = CreateBoundaryCard(_afterContent, insertAtTop: true);
				card.SetData(guess, guessIdx - _targetIndex, _initialDistance, isBefore: false, _currentLanguage == WordleLanguage.TR, animate: true);
			}

			if (_guessCount >= MaxGuesses)
			{
				EndGame(won: false, ActiveBank.GetWordAt(_targetIndex));
			}
			else
			{
				SaveActiveSession();
			}
		}

		private void EndGame(bool won, string targetWord)
		{
			_isGameOver = true;
			_currentInput = targetWord;
			RefreshInputDisplay();

			if (_gameStartTime > 0f)
				StatsSaveService.AddPlayTime(Mathf.Max(0f, Time.realtimeSinceStartup - _gameStartTime));
			_gameStartTime = 0f;
			if (_isDailyMode)
			{
				SessionSaveService.ClearMiddleWordSession(_currentLanguage, isDaily: true);
				int closestDist = Mathf.Max(1, Mathf.Min(_targetIndex - _lowerBoundIndex, _upperBoundIndex - _targetIndex));
				string summary = won
					? $"{_guessCount}/{MaxGuesses}"
					: (ThemeManager.IsTurkish ? $"X/{MaxGuesses} (Fark: {closestDist})" : $"X/{MaxGuesses} (Diff: {closestDist})");
				List<string> details = new List<string>(_beforeWords.Count + _afterWords.Count);
				for (int i = 0; i < _beforeWords.Count; i++) details.Add("B:" + _beforeWords[i]);
				for (int i = 0; i < _afterWords.Count; i++) details.Add("A:" + _afterWords[i]);
				DailySaveService.SaveResult(_dailyDateKey, _dailyModeKey, won, targetWord, summary, details);
			}
			else
			{
				SessionSaveService.ClearMiddleWordSession(_currentLanguage);
			}

			if (won)
			{
				Queens.Managers.SoundManager.PlayWin();
				StatsSaveService.RecordMiddleWordWin(_guessCount, targetWord, _currentLanguage.ToString());

				if (_inputFillImage != null)
					_inputFillImage.DOColor(new Color(0.25f, 0.62f, 0.42f, 1f), 0.28f);
				if (_inputBorderImage != null)
					_inputBorderImage.DOColor(new Color(0.38f, 0.84f, 0.58f, 1f), 0.28f);
				if (_inputText != null) _inputText.color = Color.white;
				if (_inputCounterText != null) _inputCounterText.color = new Color(0.92f, 0.98f, 0.94f, 0.95f);

				if (_inputRowRect != null)
				{
					_inputRowRect.DOKill(true);
					_inputRowRect.localScale = Vector3.one;
					_inputRowRect.DOPunchScale(new Vector3(0.08f, 0.08f, 0f), 0.45f, 6, 0.5f);
				}

				SpawnConfettiBurst();
			}
			else
			{
				StatsSaveService.RecordMiddleWordLoss(_currentLanguage.ToString());
			}

			if (_keyboardView != null) _keyboardView.gameObject.SetActive(false);
			if (_newGameButtonObj != null) _newGameButtonObj.SetActive(!_isDailyMode);
			if (_dailyShareButtonObj != null)
			{
				if (_isDailyMode)
				{
					bool tr = ThemeManager.IsTurkish;
					string modeTitle = _currentLanguage == WordleLanguage.TR
						? (tr ? "Günlük Middle Word (TR)" : "Daily Middle Word (TR)")
						: (tr ? "Günlük Middle Word (EN)" : "Daily Middle Word (EN)");
					string attemptsStr = won
						? (tr ? $"{_guessCount}/{MaxGuesses} deneme" : $"{_guessCount}/{MaxGuesses} attempts")
						: $"X/{MaxGuesses}";
					_lastShareText = DailySaveService.BuildShareText(_dailyDateKey, modeTitle, won, attemptsStr, false, tr);
					if (_dailyShareButtonText != null) _dailyShareButtonText.text = tr ? "Paylaş" : "Share";
					_dailyShareButtonObj.SetActive(true);
				}
				else
				{
					_dailyShareButtonObj.SetActive(false);
				}
			}
			ShowPersistentEndBanner(won, targetWord);
		}

		private void UpdateGuessCountText()
		{
			if (_guessCountText != null)
			{
				_guessCountText.text = _currentLanguage == WordleLanguage.TR
					? $"Tahmin: {_guessCount}/{MaxGuesses}"
					: $"Guesses: {_guessCount}/{MaxGuesses}";
			}

			if (_inputCounterText != null)
			{
				_inputCounterText.text = $"{_guessCount}/{MaxGuesses}";
			}
		}

		private void ShakeInput()
		{
			if (_inputRowRect == null) return;
			_inputRowRect.DOKill(true);
			_inputRowRect.DOShakeAnchorPos(0.28f, new Vector2(14f, 0f), 18, 0f, false, true);
		}

		private void SpawnConfettiBurst()
		{
			Color[] palette =
			{
				new Color(0.95f, 0.80f, 0.35f, 1f),
				new Color(0.30f, 0.78f, 0.52f, 1f),
				new Color(0.92f, 0.42f, 0.44f, 1f),
				new Color(0.45f, 0.72f, 0.96f, 1f),
				new Color(0.96f, 0.62f, 0.28f, 1f)
			};

			for (int i = 0; i < 34; i++)
			{
				GameObject piece = new GameObject("Confetti", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
				piece.transform.SetParent(transform, false);
				RectTransform rt = piece.GetComponent<RectTransform>();
				rt.anchorMin = new Vector2(0.5f, 0.54f);
				rt.anchorMax = new Vector2(0.5f, 0.54f);
				rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-180f, 180f), UnityEngine.Random.Range(-15f, 15f));
				rt.sizeDelta = new Vector2(UnityEngine.Random.Range(14f, 24f), UnityEngine.Random.Range(10f, 18f));
				rt.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

				Image img = piece.GetComponent<Image>();
				if (_roundedSprite != null)
				{
					img.sprite = _roundedSprite;
					img.type = Image.Type.Sliced;
				}
				img.color = palette[i % palette.Length];
				img.raycastTarget = false;

				float dx = UnityEngine.Random.Range(-420f, 420f);
				float peakY = UnityEngine.Random.Range(160f, 440f);
				float endY = UnityEngine.Random.Range(-360f, -120f);
				float duration = UnityEngine.Random.Range(1.05f, 1.65f);
				float spin = UnityEngine.Random.Range(-540f, 540f);

				Sequence seq = DOTween.Sequence();
				seq.Join(rt.DOAnchorPosX(rt.anchoredPosition.x + dx, duration).SetEase(Ease.OutQuad));
				seq.Join(
					DOTween.Sequence()
						.Append(rt.DOAnchorPosY(rt.anchoredPosition.y + peakY, duration * 0.42f).SetEase(Ease.OutCubic))
						.Append(rt.DOAnchorPosY(rt.anchoredPosition.y + endY, duration * 0.58f).SetEase(Ease.InQuad))
				);
				seq.Join(rt.DORotate(new Vector3(0f, 0f, spin), duration, RotateMode.FastBeyond360));
				seq.Join(img.DOFade(0f, duration * 0.35f).SetDelay(duration * 0.65f));
				seq.OnComplete(() =>
				{
					if (piece != null) Destroy(piece);
				});
			}
		}

		private void ShowStatus(string msg, float staySeconds = 1.5f)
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

		private void ShowPersistentEndBanner(bool won, string word)
		{
			if (_statusText == null || _statusGroup == null) return;
			_statusSequence?.Kill();
			if (won)
			{
				_statusText.text = _currentLanguage == WordleLanguage.TR
					? $"TEBRİKLER! {word} ({_guessCount}/{MaxGuesses}) — Anlamı için tıkla"
					: $"FOUND IT! {word} ({_guessCount}/{MaxGuesses}) — Tap for meaning";
			}
			else
			{
				_statusText.text = _currentLanguage == WordleLanguage.TR
					? $"BİLEMEDİN! Doğru: {word} — Anlamı için tıkla"
					: $"OUT OF GUESSES! Word: {word} — Tap for meaning";
			}
			_statusGroup.alpha = 0f;
			_statusGroup.DOFade(1f, 0.25f);
			if (_statusButton != null) _statusButton.interactable = true;
		}

		private void BuildDictionaryModal()
		{
			_dictModalObj = new GameObject("MiddleDictModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			_dictModalObj.transform.SetParent(transform, false);
			StretchFull(_dictModalObj.GetComponent<RectTransform>());
			_dictModalObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
			_dictModalObj.GetComponent<Button>().onClick.AddListener(CloseDictionaryModal);

			GameObject cardBorderObj = new GameObject("CardBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			cardBorderObj.transform.SetParent(_dictModalObj.transform, false);
			RectTransform borderRect = cardBorderObj.GetComponent<RectTransform>();
			borderRect.anchorMin = new Vector2(0.5f, 0.5f);
			borderRect.anchorMax = new Vector2(0.5f, 0.5f);
			borderRect.sizeDelta = new Vector2(768f, 628f);
			ApplyRounded(cardBorderObj.GetComponent<Image>(), new Color(0.91f, 0.72f, 0.43f, 0.90f));

			GameObject cardObj = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			cardObj.transform.SetParent(cardBorderObj.transform, false);
			RectTransform cardRect = cardObj.GetComponent<RectTransform>();
			cardRect.anchorMin = Vector2.zero;
			cardRect.anchorMax = Vector2.one;
			cardRect.offsetMin = new Vector2(4f, 4f);
			cardRect.offsetMax = new Vector2(-4f, -4f);
			ApplyRounded(cardObj.GetComponent<Image>(), new Color(0.11f, 0.09f, 0.14f, 0.98f));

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
			string targetWord = ActiveBank.GetWordAt(_targetIndex);
			if (_dictModalObj == null || string.IsNullOrEmpty(targetWord)) return;

			_dictCts?.Cancel();
			_dictCts?.Dispose();
			_dictCts = new CancellationTokenSource();
			CancellationToken token = _dictCts.Token;

			_dictModalObj.SetActive(true);
			_dictWordTitle.text = targetWord;
			_dictBodyText.text = _currentLanguage == WordleLanguage.TR ? "Sözlükten getiriliyor..." : "Fetching definition...";

			string meaning = await _dictionaryService.GetDefinitionAsync(targetWord, _currentLanguage, token);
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

			ApplyRounded(btnObj.GetComponent<Image>(), new Color(0.91f, 0.72f, 0.43f, 0.85f));
			btnObj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

			GameObject innerObj = new GameObject("Inner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			innerObj.transform.SetParent(btnObj.transform, false);
			RectTransform innerRect = innerObj.GetComponent<RectTransform>();
			innerRect.anchorMin = Vector2.zero;
			innerRect.anchorMax = Vector2.one;
			innerRect.offsetMin = new Vector2(2.5f, 2.5f);
			innerRect.offsetMax = new Vector2(-2.5f, -2.5f);
			ApplyRounded(innerObj.GetComponent<Image>(), new Color(0.165f, 0.137f, 0.188f, 1f));
			innerObj.GetComponent<Image>().raycastTarget = false;

			GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			textObj.transform.SetParent(btnObj.transform, false);
			StretchFull(textObj.GetComponent<RectTransform>());

			TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
			if (_sharedFont != null) tmp.font = _sharedFont;
			tmp.text = label;
			tmp.fontSize = 30f;
			tmp.fontStyle = FontStyles.Bold;
			tmp.alignment = TextAlignmentOptions.Center;
			tmp.color = new Color(0.96f, 0.94f, 0.90f, 1f);
			tmp.raycastTarget = false;

			return btnObj;
		}

		private void ApplyRounded(Image img, Color color)
		{
			if (img == null) return;
			if (_roundedSprite != null)
			{
				img.sprite = _roundedSprite;
				img.type = Image.Type.Sliced;
			}
			img.color = color;
		}

		private static Sprite CreateRoundedSprite(int size, int radius)
		{
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			tex.wrapMode = TextureWrapMode.Clamp;
			tex.filterMode = FilterMode.Bilinear;

			Color[] pixels = new Color[size * size];
			float r = radius;
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float dx = Mathf.Max(0f, Mathf.Max(r - x - 0.5f, x + 0.5f - (size - r)));
					float dy = Mathf.Max(0f, Mathf.Max(r - y - 0.5f, y + 0.5f - (size - r)));
					float dist = Mathf.Sqrt(dx * dx + dy * dy);
					float alpha = Mathf.Clamp01(r - dist + 0.5f);
					pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
				}
			}

			tex.SetPixels(pixels);
			tex.Apply();

			Vector4 border = new Vector4(radius, radius, radius, radius);
			return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
		}

		private static void ClearContainer(Transform container)
		{
			if (container == null) return;
			for (int i = container.childCount - 1; i >= 0; i--)
				Destroy(container.GetChild(i).gameObject);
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
