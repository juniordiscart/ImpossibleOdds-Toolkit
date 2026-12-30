using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Moves and aims the player's tank, and handles the damage it takes.
	/// A plain C# object: the gameplay runner calls its Update, and its dependencies are injected.
	/// See Docs/Runnables.md.
	/// </summary>
	[Injectable]
	public class PlayerController : IRunnable
	{
		private const float InvulnerableTime = 0.6f;

		[Inject]
		private IPlayerInput input = null;
		[Inject]
		private PlayerAvatar avatar = null;
		[Inject]
		private GameSession session = null;
		[Inject]
		private ArenaBounds bounds = null;
		[Inject]
		private IAudioService audio = null;

		private float invulnerableTimeLeft = 0f;

		public Vector3 Position
		{
			get => avatar.Position;
		}

		public float Radius
		{
			get => avatar.Radius;
		}

		public bool IsAlive
		{
			get => !session.Player.IsDead;
		}

		public void Update()
		{
			if (!IsAlive)
			{
				return;
			}

			float deltaTime = Time.deltaTime;
			invulnerableTimeLeft -= deltaTime;

			Vector3 move = input.Move;
			if (move.sqrMagnitude > 0f)
			{
				avatar.Position = bounds.Clamp(avatar.Position + (move * (session.Player.MoveSpeed * deltaTime)), avatar.Radius);
				avatar.transform.rotation = Quaternion.RotateTowards(avatar.transform.rotation, Quaternion.LookRotation(move), 720f * deltaTime);
			}

			if (input.TryGetAimPoint(out Vector3 aimPoint))
			{
				Vector3 aim = aimPoint - avatar.Position;
				aim.y = 0f;
				if (aim.sqrMagnitude > 0.01f)
				{
					avatar.Turret.rotation = Quaternion.LookRotation(aim);
				}
			}
		}

		/// <summary>
		/// Damages the player, unless it was hit very recently.
		/// </summary>
		/// <returns>True when the damage was taken.</returns>
		public bool TakeDamage(float amount)
		{
			if (!IsAlive || (invulnerableTimeLeft > 0f))
			{
				return false;
			}

			invulnerableTimeLeft = InvulnerableTime;
			session.Player.TakeDamage(amount);
			avatar.Flash();
			audio.Play(SoundEffect.PlayerHurt);

			if (session.Player.IsDead)
			{
				audio.Play(SoundEffect.EnemyDestroyed);
				avatar.SetVisible(false);
				session.EndWithPlayerDeath();
			}

			return true;
		}
	}
}
