using System;
using System.Collections.Generic;
using System.IO;
using Queens.Wordle.Model;
using UnityEngine;

namespace Queens.Data
{
	[Serializable]
	public class ActiveQueensSession
	{
		public bool hasActiveGame;
		public string dateKey;
		public int boardSize;
		public int[] regionGrid;
		public List<Vector2Int> solutionQueens = new List<Vector2Int>();
		public int[] cellStates;
		public float elapsedSeconds;
	}

	[Serializable]
	public class ActiveWordleSession
	{
		public bool hasActiveGame;
		public WordleLanguage language;
		public int wordLength;
		public string targetWord;
		public List<string> submittedGuesses = new List<string>();
		public float elapsedSeconds;
	}

	[Serializable]
	public class ActiveMiddleWordSession
	{
		public bool hasActiveGame;
		public WordleLanguage language;
		public string targetWord;
		public int initialDistance;
		public int lowerBoundIndex;
		public int upperBoundIndex;
		public int guessCount;
		public List<string> beforeWords = new List<string>();
		public List<string> afterWords = new List<string>();
		public float elapsedSeconds;
	}

	[Serializable]
	public class CachedQueensLevel
	{
		public int boardSize;
		public int[] regionGrid;
		public List<Vector2Int> solutionQueens = new List<Vector2Int>();
	}

	[Serializable]
	public class ActiveSessionsData
	{
		public ActiveQueensSession queens6 = new ActiveQueensSession();
		public ActiveQueensSession queens7 = new ActiveQueensSession();
		public ActiveQueensSession dailyQueens6 = new ActiveQueensSession();
		public ActiveQueensSession dailyQueens7 = new ActiveQueensSession();
		public List<CachedQueensLevel> cachedLevels6 = new List<CachedQueensLevel>();
		public List<CachedQueensLevel> cachedLevels7 = new List<CachedQueensLevel>();
		public ActiveWordleSession wordleTR = new ActiveWordleSession();
		public ActiveWordleSession wordleEN = new ActiveWordleSession();
		public ActiveMiddleWordSession middleTR = new ActiveMiddleWordSession();
		public ActiveMiddleWordSession middleEN = new ActiveMiddleWordSession();
	}

	/// <summary>
	/// Yarım kalan Queens ve Wordle oyunlarını diske kaydeder; ana menüye dönünce
	/// veya oyun kapatılıp açılınca kalınan yerden devam edilmesini sağlar.
	/// </summary>
	public static class SessionSaveService
	{
		private static readonly string SavePath = Path.Combine(Application.persistentDataPath, "active_sessions.json");
		private static ActiveSessionsData _data;

		public static ActiveSessionsData Data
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
					_data = JsonUtility.FromJson<ActiveSessionsData>(json);
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"[SessionSaveService] Oturum okunamadı: {ex.Message}");
			}

			if (_data == null) _data = new ActiveSessionsData();
			if (_data.queens6 == null) _data.queens6 = new ActiveQueensSession();
			if (_data.queens7 == null) _data.queens7 = new ActiveQueensSession();
			if (_data.dailyQueens6 == null) _data.dailyQueens6 = new ActiveQueensSession();
			if (_data.dailyQueens7 == null) _data.dailyQueens7 = new ActiveQueensSession();
			if (_data.cachedLevels6 == null) _data.cachedLevels6 = new List<CachedQueensLevel>();
			if (_data.cachedLevels7 == null) _data.cachedLevels7 = new List<CachedQueensLevel>();
			if (_data.wordleTR == null) _data.wordleTR = new ActiveWordleSession();
			if (_data.wordleEN == null) _data.wordleEN = new ActiveWordleSession();
			if (_data.middleTR == null) _data.middleTR = new ActiveMiddleWordSession();
			if (_data.middleEN == null) _data.middleEN = new ActiveMiddleWordSession();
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
				Debug.LogWarning($"[SessionSaveService] Oturum yazılamadı: {ex.Message}");
			}
		}

		public static ActiveQueensSession GetQueensSession(int boardSize, bool isDaily = false)
		{
			if (isDaily)
				return boardSize == 6 ? Data.dailyQueens6 : Data.dailyQueens7;
			return boardSize == 6 ? Data.queens6 : Data.queens7;
		}

		public static List<CachedQueensLevel> GetCachedQueensList(int boardSize)
		{
			return boardSize == 6 ? Data.cachedLevels6 : Data.cachedLevels7;
		}

		public static void ClearQueensSession(int boardSize, bool isDaily = false)
		{
			var s = GetQueensSession(boardSize, isDaily);
			s.hasActiveGame = false;
			s.dateKey = string.Empty;
			s.regionGrid = null;
			s.cellStates = null;
			s.solutionQueens?.Clear();
			s.elapsedSeconds = 0f;
			Save();
		}

		public static ActiveWordleSession GetWordleSession(WordleLanguage language)
		{
			return language == WordleLanguage.TR ? Data.wordleTR : Data.wordleEN;
		}

		public static void ClearWordleSession(WordleLanguage language)
		{
			var s = GetWordleSession(language);
			s.hasActiveGame = false;
			s.targetWord = string.Empty;
			s.submittedGuesses?.Clear();
			s.elapsedSeconds = 0f;
			Save();
		}

		public static ActiveMiddleWordSession GetMiddleWordSession(WordleLanguage language)
		{
			return language == WordleLanguage.TR ? Data.middleTR : Data.middleEN;
		}

		public static void ClearMiddleWordSession(WordleLanguage language)
		{
			var s = GetMiddleWordSession(language);
			s.hasActiveGame = false;
			s.targetWord = string.Empty;
			s.beforeWords?.Clear();
			s.afterWords?.Clear();
			s.guessCount = 0;
			s.elapsedSeconds = 0f;
			Save();
		}
	}
}
