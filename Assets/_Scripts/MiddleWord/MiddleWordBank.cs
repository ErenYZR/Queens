using System;
using System.Collections.Generic;
using Queens.Wordle.Model;
using UnityEngine;

namespace Queens.MiddleWord.Model
{
	/// <summary>
	/// Alfabetik olarak sıralı tam sözlüğü (O(1) indeks arama) ve yaygın hedef kelime havuzunu yönetir.
	/// </summary>
	public class MiddleWordBank
	{
		private readonly List<string> _sortedAllWords = new List<string>();
		private readonly Dictionary<string, int> _wordToIndex = new Dictionary<string, int>();
		private readonly List<string> _commonTargets = new List<string>();
		private readonly WordleLanguage _language;
		private readonly System.Random _rng = new System.Random();

		public int TotalWords => _sortedAllWords.Count;

		public MiddleWordBank(WordleLanguage language)
		{
			_language = language;
			HashSet<string> allSet = new HashSet<string>();
			HashSet<string> commonSet = new HashSet<string>();

			string[] commonPaths = language == WordleLanguage.TR
				? new[] { "WordLists/words_tr", "WordLists/words_tr_6", "WordLists/words_tr_7" }
				: new[] { "WordLists/words_en", "WordLists/words_en_6", "WordLists/words_en_7" };

			string[] allowedPaths = language == WordleLanguage.TR
				? new[] { "WordLists/allowed_tr_5", "WordLists/allowed_tr_6", "WordLists/allowed_tr_7" }
				: new[] { "WordLists/allowed_en_5", "WordLists/allowed_en_6", "WordLists/allowed_en_7" };

			string middleGeneralPath = language == WordleLanguage.TR
				? "WordLists/middle_tr"
				: "WordLists/middle_en";

			string middleDictPath = language == WordleLanguage.TR
				? "WordLists/middle_dict_tr"
				: "WordLists/middle_dict_en";

			LoadGeneralWords(Resources.Load<TextAsset>(middleGeneralPath), allSet, commonSet);
			LoadAssetInto(Resources.Load<TextAsset>(middleDictPath), allSet, null);

			foreach (string path in commonPaths)
				LoadAssetInto(Resources.Load<TextAsset>(path), allSet, commonSet);

			foreach (string path in allowedPaths)
				LoadAssetInto(Resources.Load<TextAsset>(path), allSet, null);

			_sortedAllWords.AddRange(allSet);
			_sortedAllWords.Sort(StringComparer.Create(WordleCulture.GetCulture(_language), false));

			for (int i = 0; i < _sortedAllWords.Count; i++)
			{
				_wordToIndex[_sortedAllWords[i]] = i;
			}

			// Hedef kelime olarak sadece uçlarda kalmayan yaygın kelimeleri seç
			int minMargin = Mathf.Min(1500, _sortedAllWords.Count / 6);
			foreach (string w in commonSet)
			{
				if (_wordToIndex.TryGetValue(w, out int idx) &&
					idx >= minMargin &&
					idx < _sortedAllWords.Count - minMargin)
				{
					_commonTargets.Add(w);
				}
			}
		}

		private void LoadGeneralWords(TextAsset asset, HashSet<string> allSet, HashSet<string> commonSet)
		{
			if (asset == null || string.IsNullOrEmpty(asset.text)) return;

			string[] lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			int commonLimit = Mathf.Min(lines.Length, 4000);
			for (int i = 0; i < lines.Length; i++)
			{
				string w = WordleCulture.ToUpper(lines[i], _language);
				if (w.Length >= 2)
				{
					allSet.Add(w);
					if (commonSet != null && i < commonLimit && w.Length >= 3)
						commonSet.Add(w);
				}
			}
		}

		private void LoadAssetInto(TextAsset asset, HashSet<string> allSet, HashSet<string> commonSet)
		{
			if (asset == null || string.IsNullOrEmpty(asset.text)) return;

			string[] lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < lines.Length; i++)
			{
				string w = WordleCulture.ToUpper(lines[i], _language);
				if (w.Length >= 2)
				{
					allSet.Add(w);
					commonSet?.Add(w);
				}
			}
		}

		public bool TryGetIndex(string word, out int index)
		{
			string normalized = WordleCulture.ToUpper(word, _language);
			return _wordToIndex.TryGetValue(normalized, out index);
		}

		public string GetWordAt(int index)
		{
			if (index < 0 || index >= _sortedAllWords.Count) return string.Empty;
			return _sortedAllWords[index];
		}

		public (int targetIndex, int lowerIndex, int upperIndex) CreatePuzzle()
		{
			if (_commonTargets.Count == 0 || _sortedAllWords.Count < 10)
				return (0, 0, 0);

			string target = _commonTargets[_rng.Next(0, _commonTargets.Count)];
			int targetIdx = _wordToIndex[target];

			int desiredOffset = _language == WordleLanguage.TR ? 4000 : 10000;
			int maxPossible = Mathf.Min(targetIdx, _sortedAllWords.Count - 1 - targetIdx);
			int offset = Mathf.Min(desiredOffset, maxPossible);

			return (targetIdx, targetIdx - offset, targetIdx + offset);
		}
	}
}
