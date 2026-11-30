using System;
using System.Collections.Generic;
using DG.Tweening;
using Queens.Wordle.Model;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Queens.Wordle.View
{
	public class WordleKeyboardView : MonoBehaviour
	{
		private static readonly string[] TurkishRows =
		{
			"E R T Y U I O P Ğ Ü",
			"A S D F G H J K L Ş İ",
			"ENTER Z C V B N M Ö Ç DEL"
		};

		private static readonly string[] EnglishRows =
		{
			"Q W E R T Y U I O P",
			"A S D F G H J K L",
			"ENTER Z X C V B N M DEL"
		};

		private readonly Dictionary<char, Image> _keyImages = new Dictionary<char, Image>();
		private readonly Dictionary<char, LetterStatus> _keyStatuses = new Dictionary<char, LetterStatus>();

		private Action<char> _onLetter;
		private Action _onBackspace;
		private Action _onEnter;
		private TMP_FontAsset _font;
		private WordleLanguage _language;
		private Sprite _keySprite;
		private float _keyMinHeight = 82f;

		public void BuildKeyboard(
			WordleLanguage language,
			TMP_FontAsset font,
			Action<char> onLetter,
			Action onBackspace,
			Action onEnter,
			Sprite keySprite = null,
			bool includeSpaceKey = false)
		{
			_language = language;
			_font = font;
			_onLetter = onLetter;
			_onBackspace = onBackspace;
			_onEnter = onEnter;
			_keySprite = keySprite != null ? keySprite : Queens.UI.RoundedSpriteProvider.Get(12);
			_keyMinHeight = includeSpaceKey ? 72f : 96f;

			_keyImages.Clear();
			_keyStatuses.Clear();

			for (int i = transform.childCount - 1; i >= 0; i--)
			{
				Destroy(transform.GetChild(i).gameObject);
			}

			VerticalLayoutGroup vLayout = GetComponent<VerticalLayoutGroup>();
			if (vLayout == null) vLayout = gameObject.AddComponent<VerticalLayoutGroup>();
			vLayout.spacing = 8f;
			vLayout.childAlignment = TextAnchor.MiddleCenter;
			vLayout.childControlWidth = true;
			vLayout.childControlHeight = true;
			vLayout.childForceExpandWidth = true;
			vLayout.childForceExpandHeight = true;

			string[] rows = language == WordleLanguage.TR ? TurkishRows : EnglishRows;

			foreach (string rowStr in rows)
			{
				GameObject rowObj = new GameObject("KeyRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
				rowObj.transform.SetParent(transform, false);

				HorizontalLayoutGroup hLayout = rowObj.GetComponent<HorizontalLayoutGroup>();
				hLayout.spacing = 6f;
				hLayout.childAlignment = TextAnchor.MiddleCenter;
				hLayout.childControlWidth = true;
				hLayout.childControlHeight = true;
				hLayout.childForceExpandWidth = true;
				hLayout.childForceExpandHeight = true;

				string[] tokens = rowStr.Split(' ');
				foreach (string token in tokens)
				{
					CreateKeyButton(rowObj.transform, token);
				}
			}

			if (includeSpaceKey)
			{
				GameObject spaceRow = new GameObject("SpaceRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
				spaceRow.transform.SetParent(transform, false);
				HorizontalLayoutGroup sLayout = spaceRow.GetComponent<HorizontalLayoutGroup>();
				sLayout.spacing = 8f;
				sLayout.childAlignment = TextAnchor.MiddleCenter;
				sLayout.childControlWidth = true;
				sLayout.childControlHeight = true;
				sLayout.childForceExpandWidth = true;
				sLayout.childForceExpandHeight = true;

				CreateKeyButton(spaceRow.transform, "SPACE");
			}
		}

		private void CreateKeyButton(Transform parent, string token)
		{
			bool isAction = token == "ENTER" || token == "DEL";
			bool isSpace = token == "SPACE";

			GameObject btnObj = new GameObject($"Key_{token}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
			btnObj.transform.SetParent(parent, false);

			LayoutElement le = btnObj.GetComponent<LayoutElement>();
			le.flexibleWidth = isSpace ? 5f : (isAction ? 1.6f : 1f);
			le.minHeight = isSpace ? 64f : _keyMinHeight;

			btnObj.AddComponent<KeyPressFeedback>();

			Image img = btnObj.GetComponent<Image>();
			if (_keySprite != null)
			{
				img.sprite = _keySprite;
				img.type = Image.Type.Sliced;
			}
			img.color = WordleTileView.GetColorForStatus(LetterStatus.None);

			GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			textObj.transform.SetParent(btnObj.transform, false);

			RectTransform textRect = textObj.GetComponent<RectTransform>();
			textRect.anchorMin = Vector2.zero;
			textRect.anchorMax = Vector2.one;
			textRect.offsetMin = Vector2.zero;
			textRect.offsetMax = Vector2.zero;

			TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
			if (_font != null) tmp.font = _font;
			string delLabel = _language == WordleLanguage.TR ? "SİL" : "DEL";
			string spaceLabel = _language == WordleLanguage.TR ? "BOŞLUK" : "SPACE";
			tmp.text = token == "DEL" ? delLabel : (token == "ENTER" ? "OK" : (isSpace ? spaceLabel : token));
			tmp.fontSize = (isAction || isSpace) ? 26f : 36f;
			tmp.fontStyle = FontStyles.Bold;
			tmp.alignment = TextAlignmentOptions.Center;
			tmp.color = new Color(0.96f, 0.97f, 0.99f, 1f);
			tmp.raycastTarget = false;

			Button btn = btnObj.GetComponent<Button>();
			if (token == "ENTER")
			{
				btn.onClick.AddListener(() => _onEnter?.Invoke());
			}
			else if (token == "DEL")
			{
				btn.onClick.AddListener(() => _onBackspace?.Invoke());
			}
			else if (isSpace)
			{
				btn.onClick.AddListener(() => _onLetter?.Invoke(' '));
			}
			else
			{
				char letter = token[0];
				_keyImages[letter] = img;
				_keyStatuses[letter] = LetterStatus.None;
				btn.onClick.AddListener(() => _onLetter?.Invoke(letter));
			}
		}

		public void UpdateKeyStatus(char letter, LetterStatus newStatus)
		{
			if (!_keyStatuses.TryGetValue(letter, out LetterStatus current)) return;

			// Öncelik kuralı: Correct (3) > Present (2) > Absent (1) > None (0)
			if ((int)newStatus > (int)current)
			{
				_keyStatuses[letter] = newStatus;
				if (_keyImages.TryGetValue(letter, out Image img) && img != null)
				{
					img.color = WordleTileView.GetColorForStatus(newStatus);
				}
			}
		}

		public void ResetAllKeys()
		{
			List<char> keys = new List<char>(_keyStatuses.Keys);
			foreach (char k in keys)
			{
				_keyStatuses[k] = LetterStatus.None;
				if (_keyImages.TryGetValue(k, out Image img) && img != null)
				{
					img.color = WordleTileView.GetColorForStatus(LetterStatus.None);
				}
			}
		}
	}

	/// <summary>
	/// Sanal klavye tuşlarına basıldığında hafif içine çökme animasyonu ve mobilde kısa dokunsal titreşim verir.
	/// </summary>
	public class KeyPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
	{
		private bool _isPressed;

		public void OnPointerDown(PointerEventData eventData)
		{
			_isPressed = true;
			transform.DOKill();
			transform.DOScale(0.89f, 0.05f).SetEase(Ease.OutQuad);
			TriggerMicroHaptic();
		}

		public void OnPointerUp(PointerEventData eventData)
		{
			Release();
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			if (_isPressed) Release();
		}

		private void Release()
		{
			_isPressed = false;
			transform.DOKill();
			transform.DOScale(1f, 0.10f).SetEase(Ease.OutBack);
		}

		private void OnDestroy()
		{
			transform.DOKill();
		}

		private static void TriggerMicroHaptic()
		{
#if UNITY_ANDROID && !UNITY_EDITOR
			// Unity build aracının android.permission.VIBRATE iznini kesin eklemesi için
			if (Time.frameCount < 0) Handheld.Vibrate();

			try
			{
				using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
				using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
				{
					// 1. Öncelik: Android'in kendi klavye dokunma haptiği (FLAG_IGNORE_GLOBAL_SETTING = 2)
					bool performed = false;
					try
					{
						using (var window = activity.Call<AndroidJavaObject>("getWindow"))
						using (var decorView = window.Call<AndroidJavaObject>("getDecorView"))
						{
							performed = decorView.Call<bool>("performHapticFeedback", 3, 2);
						}
					}
					catch { }

					// 2. Yedek: Doğrudan Vibrator servisi (28ms kısa titreşim)
					if (!performed)
					{
						using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
						{
							if (vibrator != null)
							{
								using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
								{
									int sdk = version.GetStatic<int>("SDK_INT");
									if (sdk >= 26)
									{
										using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
										using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", 28L, -1))
										{
											vibrator.Call("vibrate", effect);
										}
									}
									else
									{
										vibrator.Call("vibrate", 28L);
									}
								}
							}
						}
					}
				}
			}
			catch
			{
				// Titreşim donanımı yoksa sessizce yoksay
			}
#endif
		}
	}
}
