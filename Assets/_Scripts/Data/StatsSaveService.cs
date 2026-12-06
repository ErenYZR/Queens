using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Queens.Data
{
	[Serializable]
	public class WordleModeStats
	{
		public string modeKey; // Örn: "TR_5", "TR_6", "TR_7", "EN_5", "EN_6", "EN_7"
		public int played = 0;
		public int won = 0;
		public int currentStreak = 0;
		public int bestStreak = 0;
		public int[] guessDistribution = new int[6];
	}

	[Serializable]
	public class MiddleWordModeStats
	{
		public string modeKey; // Örn: "TR", "EN"
		public int played = 0;
		public int won = 0;
		public int currentStreak = 0;
		public int bestStreak = 0;
		public int[] guessDistribution = new int[10];
	}

	[Serializable]
	public class PlayerStatsData
	{
		// Genel İstatistikler
		public float totalPlayTimeSeconds = 0f;

		// Queens İstatistikleri
		public int queens6Solved = 0;
		public float queens6BestTime = 0f;
		public int queens7Solved = 0;
		public float queens7BestTime = 0f;

		// Patches İstatistikleri
		public int patches6Solved = 0;
		public float patches6BestTime = 0f;
		public int patches7Solved = 0;
		public float patches7BestTime = 0f;

		// Wordle Genel İstatistikleri
		public int wordlePlayed = 0;
		public int wordleWon = 0;
		public int wordleCurrentStreak = 0;
		public int wordleBestStreak = 0;
		public int[] wordleGuessDistribution = new int[6];
		public List<string> solvedWords = new List<string>();

		// Wordle Mod Bazlı İstatistikler (TR 5/6/7, EN 5/6/7)
		public List<WordleModeStats> wordleModes = new List<WordleModeStats>();

		// Middle Word Genel ve Mod Bazlı İstatistikler
		public int middlePlayed = 0;
		public int middleWon = 0;
		public int middleCurrentStreak = 0;
		public int middleBestStreak = 0;
		public int[] middleGuessDistribution = new int[10];
		public List<MiddleWordModeStats> middleModes = new List<MiddleWordModeStats>();

		// Kelime Merdiveni İstatistikleri
		public int ladderPlayed = 0;
		public int ladderWon = 0;
		public int ladderCurrentStreak = 0;
		public int ladderBestStreak = 0;
		public int ladderTotalSteps = 0;

		// Kelime Çarkı (Word of Wonders) İstatistikleri
		public int wheelPlayed = 0;
		public int wheelWon = 0;
		public int wheelCurrentStreak = 0;
		public int wheelBestStreak = 0;
		public int wheelWordsFound = 0;
		public int wheelBonusWords = 0;
		public int wheelBestBonus = 0;
		public List<string> recentBonusWords = new List<string>();
		public List<string> recentWheelRoots = new List<string>();

		// Ayarlar
		public bool autoCrossEnabled = false;
		public bool vibrationEnabled = true;
		public bool soundEnabled = true;
		public float soundVolume = 0.75f;
		public string selectedThemeId = "espresso";
		public string selectedBackgroundId = "bg_meadow";
		public string selectedQueensPaletteId = "classic";
		public string selectedPatchesPaletteId = "vivid";
		public int targetFps = 60;
		public string appLanguage = "tr";
	}

	/// <summary>
	/// Oyuncu istatistiklerini ve ayarlarını JSON formatında diske (Application.persistentDataPath) kaydeder.
	/// </summary>
	public static class StatsSaveService
	{
		private static readonly string SavePath = Path.Combine(Application.persistentDataPath, "player_stats.json");
		private static PlayerStatsData _data;

		public static PlayerStatsData Data
		{
			get
			{
				if (_data == null) Load();
				return _data;
			}
		}

		public static void Load()
		{
			try
			{
				if (File.Exists(SavePath))
				{
					string json = File.ReadAllText(SavePath);
					_data = JsonUtility.FromJson<PlayerStatsData>(json);
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"[StatsSaveService] Kayıt okunamadı: {ex.Message}");
			}

			if (_data == null)
				_data = new PlayerStatsData();

			if (_data.wordleGuessDistribution == null || _data.wordleGuessDistribution.Length != 6)
				_data.wordleGuessDistribution = new int[6];

			if (_data.solvedWords == null)
				_data.solvedWords = new List<string>();

			if (_data.wordleModes == null)
				_data.wordleModes = new List<WordleModeStats>();

			if (_data.middleGuessDistribution == null || _data.middleGuessDistribution.Length != 10)
				_data.middleGuessDistribution = new int[10];

			if (_data.middleModes == null)
				_data.middleModes = new List<MiddleWordModeStats>();

			if (_data.targetFps != 30 && _data.targetFps != 60 && _data.targetFps != 120)
				_data.targetFps = 60;

			if (_data.appLanguage != "tr" && _data.appLanguage != "en")
				_data.appLanguage = "tr";
		}

		public static void Save()
		{
			try
			{
				string json = JsonUtility.ToJson(Data, true);
				File.WriteAllText(SavePath, json);
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"[StatsSaveService] Kayıt yazılamadı: {ex.Message}");
			}
		}

		public static WordleModeStats GetOrCreateWordleMode(string modeKey)
		{
			for (int i = 0; i < Data.wordleModes.Count; i++)
			{
				if (Data.wordleModes[i].modeKey == modeKey)
				{
					if (Data.wordleModes[i].guessDistribution == null || Data.wordleModes[i].guessDistribution.Length != 6)
						Data.wordleModes[i].guessDistribution = new int[6];
					return Data.wordleModes[i];
				}
			}

			var created = new WordleModeStats { modeKey = modeKey };
			Data.wordleModes.Add(created);
			return created;
		}

		public static void AddPlayTime(float seconds)
		{
			if (seconds <= 0f) return;
			Data.totalPlayTimeSeconds += seconds;
		}

		public static void RecordQueensWin(int boardSize, float clearSeconds)
		{
			if (boardSize == 6)
			{
				Data.queens6Solved++;
				if (Data.queens6BestTime <= 0f || clearSeconds < Data.queens6BestTime)
					Data.queens6BestTime = clearSeconds;
			}
			else if (boardSize == 7)
			{
				Data.queens7Solved++;
				if (Data.queens7BestTime <= 0f || clearSeconds < Data.queens7BestTime)
					Data.queens7BestTime = clearSeconds;
			}
			Save();
		}

		public static void RecordPatchesWin(int boardSize, float clearSeconds)
		{
			if (boardSize == 6)
			{
				Data.patches6Solved++;
				if (Data.patches6BestTime <= 0f || clearSeconds < Data.patches6BestTime)
					Data.patches6BestTime = clearSeconds;
			}
			else if (boardSize == 7)
			{
				Data.patches7Solved++;
				if (Data.patches7BestTime <= 0f || clearSeconds < Data.patches7BestTime)
					Data.patches7BestTime = clearSeconds;
			}
			Save();
		}

		public static void RecordWordleWin(int attemptNumber, string word, string langTag, int wordLength)
		{
			int idx = Mathf.Clamp(attemptNumber - 1, 0, 5);

			// Genel Wordle güncelle
			Data.wordlePlayed++;
			Data.wordleWon++;
			Data.wordleCurrentStreak++;
			if (Data.wordleCurrentStreak > Data.wordleBestStreak)
				Data.wordleBestStreak = Data.wordleCurrentStreak;
			Data.wordleGuessDistribution[idx]++;

			// Mod bazlı güncelle (ör. TR_5, EN_6)
			WordleModeStats mode = GetOrCreateWordleMode($"{langTag}_{wordLength}");
			mode.played++;
			mode.won++;
			mode.currentStreak++;
			if (mode.currentStreak > mode.bestStreak)
				mode.bestStreak = mode.currentStreak;
			mode.guessDistribution[idx]++;

			if (!string.IsNullOrEmpty(word))
			{
				string entry = $"{word} ({langTag} {wordLength}H, {attemptNumber}/6)";
				Data.solvedWords.Insert(0, entry);
				if (Data.solvedWords.Count > 30)
					Data.solvedWords.RemoveAt(Data.solvedWords.Count - 1);
			}

			Save();
		}

		public static void RecordWordleLoss(string langTag, int wordLength)
		{
			Data.wordlePlayed++;
			Data.wordleCurrentStreak = 0;

			WordleModeStats mode = GetOrCreateWordleMode($"{langTag}_{wordLength}");
			mode.played++;
			mode.currentStreak = 0;

			Save();
		}

		public static MiddleWordModeStats GetOrCreateMiddleWordMode(string modeKey)
		{
			for (int i = 0; i < Data.middleModes.Count; i++)
			{
				if (Data.middleModes[i].modeKey == modeKey)
				{
					if (Data.middleModes[i].guessDistribution == null || Data.middleModes[i].guessDistribution.Length != 10)
						Data.middleModes[i].guessDistribution = new int[10];
					return Data.middleModes[i];
				}
			}

			var created = new MiddleWordModeStats { modeKey = modeKey };
			Data.middleModes.Add(created);
			return created;
		}

		public static void RecordMiddleWordWin(int attemptNumber, string word, string langTag)
		{
			int idx = Mathf.Clamp(attemptNumber - 1, 0, 9);

			Data.middlePlayed++;
			Data.middleWon++;
			Data.middleCurrentStreak++;
			if (Data.middleCurrentStreak > Data.middleBestStreak)
				Data.middleBestStreak = Data.middleCurrentStreak;
			Data.middleGuessDistribution[idx]++;

			MiddleWordModeStats mode = GetOrCreateMiddleWordMode(langTag);
			mode.played++;
			mode.won++;
			mode.currentStreak++;
			if (mode.currentStreak > mode.bestStreak)
				mode.bestStreak = mode.currentStreak;
			mode.guessDistribution[idx]++;

			if (!string.IsNullOrEmpty(word))
			{
				string entry = $"{word} (Middle {langTag}, {attemptNumber}/10)";
				Data.solvedWords.Insert(0, entry);
				if (Data.solvedWords.Count > 30)
					Data.solvedWords.RemoveAt(Data.solvedWords.Count - 1);
			}

			Save();
		}

		public static void RecordMiddleWordLoss(string langTag)
		{
			Data.middlePlayed++;
			Data.middleCurrentStreak = 0;

			MiddleWordModeStats mode = GetOrCreateMiddleWordMode(langTag);
			mode.played++;
			mode.currentStreak = 0;

			Save();
		}

		public static void RecordWordWheelWordFound()
		{
			Data.wheelWordsFound++;
			Save();
		}

		public static void RecordWordWheelBonusWord(string word, string langTag)
		{
			Data.wheelBonusWords++;
			if (!string.IsNullOrEmpty(word))
			{
				if (Data.recentBonusWords == null)
					Data.recentBonusWords = new List<string>();
				string entry = $"{word} ({langTag})";
				Data.recentBonusWords.Remove(entry);
				Data.recentBonusWords.Insert(0, entry);
				if (Data.recentBonusWords.Count > 24)
					Data.recentBonusWords.RemoveAt(Data.recentBonusWords.Count - 1);
			}
			Save();
		}

		public static void RecordWordWheelWin(string rootWord, string langTag, int bonusCount)
		{
			Data.wheelPlayed++;
			Data.wheelWon++;
			Data.wheelCurrentStreak++;
			if (Data.wheelCurrentStreak > Data.wheelBestStreak)
				Data.wheelBestStreak = Data.wheelCurrentStreak;
			if (bonusCount > Data.wheelBestBonus)
				Data.wheelBestBonus = bonusCount;

			if (!string.IsNullOrEmpty(rootWord))
			{
				string entry = $"{rootWord} (Çark {langTag})";
				Data.solvedWords.Insert(0, entry);
				if (Data.solvedWords.Count > 30)
					Data.solvedWords.RemoveAt(Data.solvedWords.Count - 1);
			}

			Save();
		}

		public static void RecordWheelRootUsed(string rootWord)
		{
			if (string.IsNullOrEmpty(rootWord)) return;
			if (Data.recentWheelRoots == null)
				Data.recentWheelRoots = new List<string>();
			Data.recentWheelRoots.Remove(rootWord);
			Data.recentWheelRoots.Insert(0, rootWord);
			if (Data.recentWheelRoots.Count > 50)
				Data.recentWheelRoots.RemoveAt(Data.recentWheelRoots.Count - 1);
			Save();
		}

		public static void RecordWordWheelLoss()
		{
			Data.wheelPlayed++;
			Data.wheelCurrentStreak = 0;
			Save();
		}

		public static void RecordWordLadderWin(int steps, string targetWord, string langTag)
		{
			Data.ladderPlayed++;
			Data.ladderWon++;
			Data.ladderCurrentStreak++;
			if (Data.ladderCurrentStreak > Data.ladderBestStreak)
				Data.ladderBestStreak = Data.ladderCurrentStreak;
			Data.ladderTotalSteps += Mathf.Max(1, steps);

			if (!string.IsNullOrEmpty(targetWord))
			{
				string entry = $"{targetWord} (Merdiven {langTag}, {steps} adım)";
				Data.solvedWords.Insert(0, entry);
				if (Data.solvedWords.Count > 30)
					Data.solvedWords.RemoveAt(Data.solvedWords.Count - 1);
			}

			Save();
		}

		public static void RecordWordLadderLoss()
		{
			Data.ladderPlayed++;
			Data.ladderCurrentStreak = 0;
			Save();
		}

		public static void ResetAll()
		{
			bool keepAutoCross = Data.autoCrossEnabled;
			_data = new PlayerStatsData { autoCrossEnabled = keepAutoCross };
			Save();
		}

		public static string FormatDuration(float totalSeconds)
		{
			if (totalSeconds <= 0f) return "-";
			int mins = Mathf.FloorToInt(totalSeconds / 60f);
			int secs = Mathf.FloorToInt(totalSeconds % 60f);
			if (mins >= 60)
			{
				int hours = mins / 60;
				mins %= 60;
				return $"{hours}sa {mins:00}dk {secs:00}sn";
			}
			return $"{mins:00}:{secs:00}";
		}
	}
}
