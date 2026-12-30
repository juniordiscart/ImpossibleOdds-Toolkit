using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Follows the player with the camera, and shakes it when the player gets hit.
	/// It runs in LateUpdate, after everything has moved. See Docs/Runnables.md#runnables.
	/// </summary>
	[Injectable]
	public class CameraFollow : ILateRunnable
	{
		private const float FollowSharpness = 6f;
		private const float FollowFraction = 0.6f;
		private const float ShakeDuration = 0.25f;
		private const float ShakeStrength = 0.35f;

		[Inject]
		private Camera camera = null;
		[Inject]
		private PlayerAvatar avatar = null;
		[Inject]
		private ISettingsService settings = null;

		private Vector3 startPosition;
		private float lastHealth;
		private float shakeTimeLeft = 0f;
		private bool initialized = false;

		/// <summary>
		/// Called once all dependencies are injected. See Docs/DependencyInjection.md#injection.
		/// </summary>
		[Inject]
		private void Initialize(GameSession session)
		{
			startPosition = camera.transform.position;
			lastHealth = session.Player.Health;
			session.Player.onHealthChanged += OnHealthChanged;
			initialized = true;
		}

		public void LateUpdate()
		{
			if (!initialized)
			{
				return;
			}

			// Follow part of the player's movement, so the arena stays mostly in view.
			Vector3 target = startPosition + (avatar.Position * FollowFraction);
			Vector3 position = Vector3.Lerp(camera.transform.position, target, 1f - Mathf.Exp(-FollowSharpness * Time.deltaTime));

			if (shakeTimeLeft > 0f)
			{
				shakeTimeLeft -= Time.deltaTime;
				position += Random.insideUnitSphere * (ShakeStrength * (shakeTimeLeft / ShakeDuration));
			}

			camera.transform.position = position;
		}

		/// <summary>
		/// Puts the camera back where it started.
		/// </summary>
		public void Reset()
		{
			// The camera may already be gone when the scene unloads during a run.
			if (initialized && (camera != null))
			{
				camera.transform.position = startPosition;
			}
		}

		private void OnHealthChanged(float health)
		{
			if ((health < lastHealth) && settings.Settings.ScreenShake)
			{
				shakeTimeLeft = ShakeDuration;
			}

			lastHealth = health;
		}
	}
}
