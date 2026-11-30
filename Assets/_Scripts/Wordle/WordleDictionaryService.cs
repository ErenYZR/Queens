using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Queens.Wordle.Model
{
	/// <summary>
	/// Kelime anlamlarını TDK (TR) ve Free Dictionary API (EN) üzerinden asenkron çeker
	/// ve aynı kelimeye tekrar basıldığında ağ isteği atmamak için bellekte cache'ler.
	/// </summary>
	public class WordleDictionaryService
	{
		private readonly Dictionary<(WordleLanguage, string), string> _cache =
			new Dictionary<(WordleLanguage, string), string>();

		public async Task<string> GetDefinitionAsync(string word, WordleLanguage language, CancellationToken token)
		{
			string upperWord = WordleCulture.ToUpper(word, language);
			if (string.IsNullOrEmpty(upperWord))
				return string.Empty;

			if (_cache.TryGetValue((language, upperWord), out string cached))
				return cached;

			string queryWord = upperWord.ToLower(WordleCulture.GetCulture(language));
			string url = language == WordleLanguage.TR
				? $"https://sozluk.gov.tr/gts?ara={UnityWebRequest.EscapeURL(queryWord)}"
				: $"https://api.dictionaryapi.dev/api/v2/entries/en/{UnityWebRequest.EscapeURL(queryWord)}";

			using (UnityWebRequest req = UnityWebRequest.Get(url))
			{
				req.timeout = 12;
				req.SetRequestHeader("User-Agent", "Mozilla/5.0 (Linux; Android 13) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Mobile Safari/537.36");
				req.SetRequestHeader("Accept", "application/json");
				var op = req.SendWebRequest();

				while (!op.isDone)
				{
					if (token.IsCancellationRequested)
					{
						req.Abort();
						return string.Empty;
					}
					await Task.Yield();
				}

				if (req.result != UnityWebRequest.Result.Success)
				{
					Debug.LogWarning($"[WordleDictionaryService] Request failed ({req.responseCode}): {req.error} | {url}");
					return language == WordleLanguage.TR
						? $"Sözlük bağlantısı kurulamadı ({req.responseCode}). İnternet bağlantını kontrol et."
						: $"Could not reach dictionary service ({req.responseCode}). Check your connection.";
				}

				string json = req.downloadHandler.text;
				string parsed = language == WordleLanguage.TR
					? ParseTdkResponse(json)
					: ParseEnglishResponse(json);

				if (!string.IsNullOrEmpty(parsed))
				{
					_cache[(language, upperWord)] = parsed;
					return parsed;
				}

				return language == WordleLanguage.TR
					? "Bu kelime için TDK anlamı bulunamadı."
					: "No dictionary definition found for this word.";
			}
		}

		private static string ParseTdkResponse(string json)
		{
			if (string.IsNullOrEmpty(json) || !json.TrimStart().StartsWith("["))
				return null;

			try
			{
				var wrapper = JsonUtility.FromJson<TdkListWrapper>("{\"items\":" + json + "}");
				if (wrapper?.items == null || wrapper.items.Length == 0) return null;

				var meanings = wrapper.items[0].anlamlarListe;
				if (meanings == null || meanings.Length == 0) return null;

				int count = Mathf.Min(3, meanings.Length);
				System.Text.StringBuilder sb = new System.Text.StringBuilder();
				for (int i = 0; i < count; i++)
				{
					if (!string.IsNullOrEmpty(meanings[i].anlam))
					{
						sb.Append($"{i + 1}. {meanings[i].anlam}\n\n");
					}
				}
				return sb.ToString().TrimEnd();
			}
			catch
			{
				return null;
			}
		}

		private static string ParseEnglishResponse(string json)
		{
			if (string.IsNullOrEmpty(json) || !json.TrimStart().StartsWith("["))
				return null;

			try
			{
				var wrapper = JsonUtility.FromJson<DictApiWrapper>("{\"items\":" + json + "}");
				if (wrapper?.items == null || wrapper.items.Length == 0) return null;

				var meanings = wrapper.items[0].meanings;
				if (meanings == null || meanings.Length == 0) return null;

				System.Text.StringBuilder sb = new System.Text.StringBuilder();
				int shown = 0;
				for (int m = 0; m < meanings.Length && shown < 3; m++)
				{
					var defs = meanings[m].definitions;
					if (defs == null || defs.Length == 0) continue;

					string pos = string.IsNullOrEmpty(meanings[m].partOfSpeech) ? "" : $"[{meanings[m].partOfSpeech}] ";
					sb.Append($"{shown + 1}. {pos}{defs[0].definition}\n\n");
					shown++;
				}
				return sb.ToString().TrimEnd();
			}
			catch
			{
				return null;
			}
		}

		[Serializable] private class TdkListWrapper { public TdkEntry[] items; }
		[Serializable] private class TdkEntry { public TdkMeaning[] anlamlarListe; }
		[Serializable] private class TdkMeaning { public string anlam; }

		[Serializable] private class DictApiWrapper { public DictApiEntry[] items; }
		[Serializable] private class DictApiEntry { public DictMeaning[] meanings; }
		[Serializable] private class DictMeaning { public string partOfSpeech; public DictDef[] definitions; }
		[Serializable] private class DictDef { public string definition; }
	}
}
