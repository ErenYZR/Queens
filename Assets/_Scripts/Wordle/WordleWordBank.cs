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
		private static readonly Dictionary<WordleLanguage, HashSet<string>> CommonFreqCache =
			new Dictionary<WordleLanguage, HashSet<string>>();

		private readonly List<string> _targetWords = new List<string>();
		private readonly HashSet<string> _validGuesses = new HashSet<string>();
		private readonly WordleLanguage _language;
		private readonly System.Random _rng = new System.Random();

		public int TargetCount => _targetWords.Count;
		public int AllowedCount => _validGuesses.Count;

		private static HashSet<string> GetCommonFrequencySet(WordleLanguage language)
		{
			if (CommonFreqCache.TryGetValue(language, out var cached))
				return cached;

			var set = new HashSet<string>();
			TextAsset freqAsset = Resources.Load<TextAsset>(language == WordleLanguage.TR ? "WordLists/middle_tr" : "WordLists/middle_en");
			if (freqAsset != null && !string.IsNullOrEmpty(freqAsset.text))
			{
				string[] lines = freqAsset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
				int limit = Mathf.Min(lines.Length, 15000);
				for (int i = 0; i < limit; i++)
				{
					string w = WordleCulture.ToUpper(lines[i], language);
					if (w.Length >= 5 && w.Length <= 7)
						set.Add(w);
				}
			}
			CommonFreqCache[language] = set;
			return set;
		}

		public WordleWordBank(
			TextAsset targetWordAsset,
			WordleLanguage language,
			int wordLength = 5,
			TextAsset allowedGuessesAsset = null)
		{
			_language = language;

			// 1. Cevap havuzunu yükle (hem soru olabilir hem geçerli tahmindir)
			LoadWordsInto(targetWordAsset, wordLength, addToTargets: true);

			// Çok nadir/eski kelimeleri (ör. NESİÇ) hedef kelime havuzundan ele
			var commonSet = GetCommonFrequencySet(language);
			if (commonSet.Count > 0)
			{
				List<string> filtered = new List<string>();
				for (int i = 0; i < _targetWords.Count; i++)
				{
					if (commonSet.Contains(_targetWords[i]))
						filtered.Add(_targetWords[i]);
				}
				if (filtered.Count >= 50)
				{
					_targetWords.Clear();
					_targetWords.AddRange(filtered);
				}
			}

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
					if (addToTargets && WordContentFilter.IsAppropriateForPuzzle(word, _language))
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

		public string GetDeterministicWord(int seed)
		{
			if (_targetWords.Count == 0) return string.Empty;
			int idx = Math.Abs(seed) % _targetWords.Count;
			return _targetWords[idx];
		}
	}
}
