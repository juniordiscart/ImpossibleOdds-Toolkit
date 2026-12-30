using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Generates the demo's sound effects in code: short tones and noise bursts with simple envelopes.
	/// No audio files to ship, and no licences to worry about.
	/// </summary>
	public class SoundBank : IDisposable
	{
		private const int SampleRate = 22050;

		private readonly Dictionary<SoundEffect, AudioClip> clips = new Dictionary<SoundEffect, AudioClip>();
		// A fixed seed, so the noise sounds the same every time.
		private readonly Random noise = new Random(1234);

		public SoundBank()
		{
			clips.Add(SoundEffect.PlayerShot, Create("PlayerShot", 0.09f, (t, d) => Square(Sweep(t, d, 950f, 320f), t) * Decay(t, d, 5f) * 0.5f));
			clips.Add(SoundEffect.EnemyShot, Create("EnemyShot", 0.12f, (t, d) => Sine(Sweep(t, d, 420f, 760f), t) * Decay(t, d, 3f) * 0.6f));
			clips.Add(SoundEffect.EnemyHit, Create("EnemyHit", 0.07f, (t, d) => ((Noise() * 0.6f) + (Sine(190f, t) * 0.8f)) * Decay(t, d, 6f)));
			clips.Add(SoundEffect.EnemyDestroyed, Create("EnemyDestroyed", 0.5f, Explosion()));
			clips.Add(SoundEffect.PlayerHurt, Create("PlayerHurt", 0.28f, (t, d) => ((Saw(Sweep(t, d, 240f, 90f), t) * 0.7f) + (Noise() * 0.3f)) * Decay(t, d, 3f)));
			clips.Add(SoundEffect.WaveStart, Create("WaveStart", 0.36f, Notes(0.12f, 330f, 440f, 660f)));
			clips.Add(SoundEffect.Upgrade, Create("Upgrade", 0.3f, Notes(0.075f, 523f, 659f, 784f, 1047f)));
			clips.Add(SoundEffect.GameOver, Create("GameOver", 0.9f, Notes(0.3f, 392f, 311f, 233f)));
			clips.Add(SoundEffect.Click, Create("Click", 0.035f, (t, d) => Square(1250f, t) * Decay(t, d, 4f) * 0.4f));
		}

		public AudioClip Get(SoundEffect effect)
		{
			return clips[effect];
		}

		public void Dispose()
		{
			foreach (AudioClip clip in clips.Values)
			{
				UnityEngine.Object.Destroy(clip);
			}

			clips.Clear();
		}

		/// <summary>
		/// Creates a clip from a function that gives the sample at time t of a sound that lasts d seconds.
		/// </summary>
		private static AudioClip Create(string name, float duration, Func<float, float, float> sample)
		{
			int length = Mathf.CeilToInt(duration * SampleRate);
			float[] data = new float[length];
			for (int i = 0; i < length; ++i)
			{
				float t = (float)i / SampleRate;
				// A few milliseconds of fade in and out avoid clicks.
				float edge = Mathf.Clamp01(Mathf.Min(t, duration - t) / 0.004f);
				data[i] = Mathf.Clamp(sample(t, duration) * edge, -1f, 1f);
			}

			AudioClip clip = AudioClip.Create(name, length, 1, SampleRate, false);
			clip.SetData(data, 0);
			return clip;
		}

		private Func<float, float, float> Explosion()
		{
			// Low-pass filtered noise that gets darker as it fades, over a falling rumble.
			float filtered = 0f;
			return (t, d) =>
			{
				float cutoff = Mathf.Lerp(0.5f, 0.04f, t / d);
				filtered += (Noise() - filtered) * cutoff;
				float rumble = Sine(Sweep(t, d, 120f, 35f), t);
				return ((filtered * 1.6f) + (rumble * 0.6f)) * Decay(t, d, 2.5f);
			};
		}

		private static Func<float, float, float> Notes(float noteLength, params float[] frequencies)
		{
			return (t, d) =>
			{
				int index = Mathf.Min((int)(t / noteLength), frequencies.Length - 1);
				float local = t - (index * noteLength);
				float length = (index == frequencies.Length - 1) ? (d - (index * noteLength)) : noteLength;
				return ((Sine(frequencies[index], t) * 0.7f) + (Square(frequencies[index], t) * 0.15f)) * Decay(local, length, 2f) * 0.6f;
			};
		}

		private float Noise()
		{
			return ((float)noise.NextDouble() * 2f) - 1f;
		}

		private static float Sweep(float t, float duration, float from, float to)
		{
			// A frequency going linearly from 'from' to 'to' has the phase from * t + rate * t² / 2. Sine and Square
			// multiply the frequency they get by t, so this returns that phase divided by t.
			float rate = (to - from) / duration;
			return from + (0.5f * rate * t);
		}

		private static float Decay(float t, float duration, float sharpness)
		{
			return Mathf.Exp(-sharpness * t / duration);
		}

		private static float Sine(float frequency, float t)
		{
			return Mathf.Sin(2f * Mathf.PI * frequency * t);
		}

		private static float Square(float frequency, float t)
		{
			return (Sine(frequency, t) >= 0f) ? 1f : -1f;
		}

		private static float Saw(float frequency, float t)
		{
			float phase = frequency * t;
			return 2f * (phase - Mathf.Floor(phase + 0.5f));
		}
	}
}
