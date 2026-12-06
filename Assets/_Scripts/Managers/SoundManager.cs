using System;
using Queens.Data;
using UnityEngine;

namespace Queens.Managers
{
	/// <summary>
	/// Tüm oyunlar ve menüler için harici ses dosyası gerektirmeyen yumuşak prosedürel ses efektleri üretir ve çalar.
	/// </summary>
	public class SoundManager : MonoBehaviour
	{
		private static SoundManager _instance;
		private AudioSource _source;

		private AudioClip _tapClip;
		private AudioClip _placeClip;
		private AudioClip _eraseClip;
		private AudioClip _submitClip;
		private AudioClip _newPuzzleClip;
		private AudioClip _errorClip;
		private AudioClip _hintClip;
		private AudioClip _winClip;

		private static void EnsureInstance()
		{
			if (_instance != null) return;
			GameObject go = new GameObject("SoundManager");
			DontDestroyOnLoad(go);
			_instance = go.AddComponent<SoundManager>();
			_instance.Init();
		}

		private void Init()
		{
			_source = gameObject.AddComponent<AudioSource>();
			_source.playOnAwake = false;
			_source.spatialBlend = 0f;

			_tapClip = CreateToneClip("Sfx_Tap", 540f, 410f, 0.042f, 0.24f);
			_placeClip = CreateToneClip("Sfx_Place", 440f, 660f, 0.075f, 0.28f);
			_eraseClip = CreateToneClip("Sfx_Erase", 360f, 240f, 0.055f, 0.22f);
			_submitClip = CreateChordClip("Sfx_Submit", new[] { 440f, 587.33f }, 0.045f, 0.26f);
			_newPuzzleClip = CreateChordClip("Sfx_NewPuzzle", new[] { 440f, 554.37f, 659.25f }, 0.055f, 0.24f);
			_errorClip = CreateToneClip("Sfx_Error", 190f, 130f, 0.14f, 0.30f);
			_hintClip = CreateChordClip("Sfx_Hint", new[] { 587.33f, 880f }, 0.10f, 0.24f);
			_winClip = CreateChordClip("Sfx_Win", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.11f, 0.30f);
		}

		public static void PlayTap() => PlayClip(s => s._tapClip, varyPitch: true);
		public static void PlayPlace() => PlayClip(s => s._placeClip, varyPitch: true);
		public static void PlayErase() => PlayClip(s => s._eraseClip, varyPitch: true);
		public static void PlaySubmit() => PlayClip(s => s._submitClip, varyPitch: false);
		public static void PlayNewPuzzle() => PlayClip(s => s._newPuzzleClip, varyPitch: false);
		public static void PlayError() => PlayClip(s => s._errorClip, varyPitch: false);
		public static void PlayHint() => PlayClip(s => s._hintClip, varyPitch: false);
		public static void PlayWin() => PlayClip(s => s._winClip, varyPitch: false);

		private static void PlayClip(Func<SoundManager, AudioClip> selector, bool varyPitch)
		{
			if (!StatsSaveService.Data.soundEnabled) return;
			float vol = Mathf.Clamp01(StatsSaveService.Data.soundVolume);
			if (vol <= 0.01f) return;

			EnsureInstance();
			AudioClip clip = selector(_instance);
			if (_instance._source != null && clip != null)
			{
				_instance._source.pitch = varyPitch ? UnityEngine.Random.Range(0.92f, 1.09f) : 1f;
				_instance._source.PlayOneShot(clip, vol);
			}
		}

		private static AudioClip CreateToneClip(string name, float startFreq, float endFreq, float duration, float volume)
		{
			const int sampleRate = 22050;
			int samples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * duration));
			float[] data = new float[samples];
			double phase = 0;

			for (int i = 0; i < samples; i++)
			{
				float t = i / (float)samples;
				float freq = Mathf.Lerp(startFreq, endFreq, t);
				phase += 2.0 * Math.PI * freq / sampleRate;
				float env = Mathf.Sin(Mathf.Min(1f, t * 12f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 2.2f);
				data[i] = (float)Math.Sin(phase) * env * volume;
			}

			AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
			clip.SetData(data, 0);
			return clip;
		}

		private static AudioClip CreateChordClip(string name, float[] notes, float noteStepSec, float volume)
		{
			const int sampleRate = 22050;
			float totalSec = noteStepSec * notes.Length + 0.18f;
			int samples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * totalSec));
			float[] data = new float[samples];

			for (int n = 0; n < notes.Length; n++)
			{
				int startSample = Mathf.RoundToInt(n * noteStepSec * sampleRate);
				int noteSamples = samples - startSample;
				double phase = 0;
				float freq = notes[n];
				for (int i = 0; i < noteSamples; i++)
				{
					float t = i / (float)noteSamples;
					phase += 2.0 * Math.PI * freq / sampleRate;
					float env = Mathf.Sin(Mathf.Min(1f, t * 20f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 2.4f);
					data[startSample + i] += (float)Math.Sin(phase) * env * (volume * 0.65f);
				}
			}

			AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
			clip.SetData(data, 0);
			return clip;
		}
	}
}
