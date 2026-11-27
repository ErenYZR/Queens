using System;
using System.Collections.Generic;
using UnityEngine;

namespace Queens.Wordle.Model
{
	/// <summary>
	/// 2 Listeli Wordle Sözlük Sistemi:
	/// 1) targetWordAsset: Soru olarak çıkabilecek yaygın kelimeler (List -> O(1) rastgele seçim)
	/// 2) allowedGuessesAsset (opsiyonel): Tahmin olarak kabul edilen ekstra nadir kelimeler (HashSet -> O(1) doğrulama)
	/// </summary>
	public class WordleWordBank
	{
		private readonly List<string> _targetWords = new List<string>();
		private readonly HashSet<string> _validGuesses = new HashSet<string>();
		private readonly WordleLanguage _language;
		private readonly System.Random _rng = new System.Random();

		public int TargetCount => _targetWords.Count;
		public int AllowedCount => _validGuesses.Count;

		public WordleWordBank(
			TextAsset targetWordAsset,
			WordleLanguage language,
			int wordLength = 5,
			TextAsset allowedGuessesAsset = null)
		{
			_language = language;

			// 1. Cevap havuzunu yükle (hem soru olabilir hem geçerli tahmindir)
			LoadWordsInto(targetWordAsset, wordLength, addToTargets: true);

			// 2. Ekstra izin verilen tahmin sözlüğü varsa sadece _validGuesses kümesine ekle
			if (allowedGuessesAsset != null)
			{
				LoadWordsInto(allowedGuessesAsset, wordLength, addToTargets: false);
			}
		}

		private void LoadWordsInto(TextAsset asset, int wordLength, bool addToTargets)
		{
			if (asset == null || string.IsNullOrEmpty(asset.text)) return;

			string[] lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < lines.Length; i++)
			{
				string word = WordleCulture.ToUpper(lines[i], _language);
				if (word.Length == wordLength && _validGuesses.Add(word))
				{
					if (addToTargets)
						_targetWords.Add(word);
				}
			}
		}

		public bool IsValidWord(string guess)
		{
			string normalized = WordleCulture.ToUpper(guess, _language);
			return _validGuesses.Contains(normalized);
		}

		public string GetRandomTargetWord()
		{
			if (_targetWords.Count == 0) return string.Empty;
			return _targetWords[_rng.Next(0, _targetWords.Count)];
		}
	}
}
