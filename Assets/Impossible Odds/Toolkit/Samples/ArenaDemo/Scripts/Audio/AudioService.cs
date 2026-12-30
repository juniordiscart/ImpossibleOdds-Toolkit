using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	public interface IAudioService
	{
		/// <summary>
		/// Plays a sound effect at the volume of the player's settings.
		/// </summary>
		void Play(SoundEffect effect);
	}

	/// <summary>
	/// Plays the sound effects of the SoundBank on a small set of audio sources. The volume comes from the
	/// settings stored in XML. Buttons of the UI click by themselves: the service listens for clicks on the
	/// UI's root, so the states don't need to know about sound.
	/// </summary>
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public class AudioService : IAudioService, IDisposable
	{
		private const int SourceCount = 12;
		// Sounds played often, such as shots, play softer and are pitched a little differently each time.
		private static readonly Dictionary<SoundEffect, float> Volumes = new Dictionary<SoundEffect, float>()
		{
			{ SoundEffect.PlayerShot, 0.25f },
			{ SoundEffect.EnemyShot, 0.35f },
			{ SoundEffect.EnemyHit, 0.45f },
			{ SoundEffect.EnemyDestroyed, 0.7f },
			{ SoundEffect.PlayerHurt, 0.8f },
			{ SoundEffect.WaveStart, 0.6f },
			{ SoundEffect.Upgrade, 0.6f },
			{ SoundEffect.GameOver, 0.7f },
			{ SoundEffect.Click, 0.5f },
		};

		private readonly SoundBank sounds;
		private readonly ISettingsService settings;
		private readonly GameObject owner;
		private readonly AudioSource[] sources = new AudioSource[SourceCount];
		private int nextSource = 0;

		public AudioService(SoundBank sounds, ISettingsService settings, UiRoot ui, Transform parent)
		{
			sounds.ThrowIfNull(nameof(sounds));
			settings.ThrowIfNull(nameof(settings));
			ui.ThrowIfNull(nameof(ui));

			this.sounds = sounds;
			this.settings = settings;

			owner = new GameObject("Audio");
			owner.transform.SetParent(parent, false);
			for (int i = 0; i < SourceCount; ++i)
			{
				AudioSource source = owner.AddComponent<AudioSource>();
				source.playOnAwake = false;
				source.spatialBlend = 0f;
				sources[i] = source;
			}

			ui.onReloaded += OnUiReloaded;
			if (ui.IsReady)
			{
				OnUiReloaded(ui.Root);
			}
		}

		public void Play(SoundEffect effect)
		{
			GameSettings current = settings.Settings;
			float volume = current.MasterVolume * current.SfxVolume * Volumes[effect];
			if (volume <= 0f)
			{
				return;
			}

			AudioSource source = sources[nextSource];
			nextSource = (nextSource + 1) % SourceCount;

			bool isFrequent = (effect == SoundEffect.PlayerShot) || (effect == SoundEffect.EnemyShot) || (effect == SoundEffect.EnemyHit);
			source.pitch = isFrequent ? UnityEngine.Random.Range(0.92f, 1.08f) : 1f;
			source.PlayOneShot(sounds.Get(effect), volume);
		}

		public void Dispose()
		{
			if (owner != null)
			{
				Object.Destroy(owner);
			}
		}

		private void OnUiReloaded(VisualElement root)
		{
			// Listen on the way down, so a click is heard even if the button stops the event.
			root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
			root.RegisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
		}

		private void OnClick(ClickEvent evt)
		{
			if (evt.target is Button)
			{
				Play(SoundEffect.Click);
			}
		}

		private void OnSubmit(NavigationSubmitEvent evt)
		{
			if (evt.target is Button)
			{
				Play(SoundEffect.Click);
			}
		}
	}
}
