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
	public class ActiveSessionsData
	{
		public ActiveQueensSession queens6 = new ActiveQueensSession();
		public ActiveQueensSession queens7 = new ActiveQueensSession();
		public ActiveWordleSession wordleTR = new ActiveWordleSession();
		public ActiveWordleSession wordleEN = new ActiveWordleSession();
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
			if (_data.wordleTR == null) _data.wordleTR = new ActiveWordleSession();
			if (_data.wordleEN == null) _data.wordleEN = new ActiveWordleSession();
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

		public static ActiveQueensSession GetQueensSession(int boardSize)
		{
			return boardSize == 6 ? Data.queens6 : Data.queens7;
		}

		public static void ClearQueensSession(int boardSize)
		{
			var s = GetQueensSession(boardSize);
			s.hasActiveGame = false;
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
	}
}
