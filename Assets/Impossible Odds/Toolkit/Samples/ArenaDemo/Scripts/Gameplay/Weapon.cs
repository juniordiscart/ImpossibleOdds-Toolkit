using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The tank's gun: fires at the rate of the player's stats, with extra projectiles in a spread
	/// once the multi-shot upgrade has been picked.
	/// </summary>
	[Injectable]
	public class Weapon : IRunnable
	{
		[Inject]
		private IPlayerInput input = null;
		[Inject]
		private PlayerAvatar avatar = null;
		[Inject]
		private GameSession session = null;
		[Inject]
		private ProjectileSystem projectiles = null;
		[Inject]
		private IAudioService audio = null;

		private float cooldown = 0f;

		public void Update()
		{
			cooldown -= Time.deltaTime;
			if (!input.Fire || (cooldown > 0f) || session.Player.IsDead)
			{
				return;
			}

			PlayerStats stats = session.Player;
			cooldown = 1f / Mathf.Max(0.1f, stats.FireRate);

			int count = 1 + stats.ExtraProjectiles;
			float firstAngle = -0.5f * stats.SpreadAngle * (count - 1);
			Vector3 forward = avatar.Turret.forward;
			for (int i = 0; i < count; ++i)
			{
				Vector3 direction = Quaternion.Euler(0f, firstAngle + (i * stats.SpreadAngle), 0f) * forward;
				projectiles.FirePlayerProjectile(avatar.MuzzlePosition, direction * stats.ProjectileSpeed, stats.Damage, 1 + stats.Pierce);
			}

			audio.Play(SoundEffect.PlayerShot);
		}
	}
}
