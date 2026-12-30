using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// How an active enemy moves and attacks. Each enemy gets its own instance, created from the
	/// behaviour in the configuration, so it can keep state such as timers.
	/// </summary>
	public interface IEnemyBehaviour
	{
		void Tick(EnemyBrain brain, float deltaTime);
	}

	/// <summary>
	/// Turns towards the player and runs into it.
	/// </summary>
	public class ChaseBehaviour : IEnemyBehaviour
	{
		private readonly ChaseBehaviourConfig config;

		public ChaseBehaviour(ChaseBehaviourConfig config)
		{
			this.config = config;
		}

		public void Tick(EnemyBrain brain, float deltaTime)
		{
			brain.TurnTowards(brain.Player.Position - brain.Position, config.TurnRate * deltaTime);
			brain.Move(brain.Forward * (brain.Definition.Speed * deltaTime));
		}
	}

	/// <summary>
	/// Keeps its distance, circles the player and fires at it.
	/// </summary>
	public class OrbitBehaviour : IEnemyBehaviour
	{
		private readonly OrbitBehaviourConfig config;
		private readonly float direction;
		private float fireTimer;

		public OrbitBehaviour(OrbitBehaviourConfig config)
		{
			this.config = config;
			direction = (Random.value < 0.5f) ? -1f : 1f;
			fireTimer = config.FireInterval * Random.Range(0.5f, 1f);
		}

		public void Tick(EnemyBrain brain, float deltaTime)
		{
			Vector3 toPlayer = brain.Player.Position - brain.Position;
			toPlayer.y = 0f;
			float distance = toPlayer.magnitude;
			Vector3 towards = (distance > 0.01f) ? (toPlayer / distance) : Vector3.forward;

			// Move along the circle, and in or out to stay at the orbit radius.
			Vector3 tangent = Vector3.Cross(Vector3.up, towards) * direction;
			Vector3 radial = towards * Mathf.Clamp(distance - config.Radius, -1f, 1f);
			brain.Move((tangent + radial).normalized * (brain.Definition.Speed * deltaTime));
			brain.TurnTowards(towards, 360f * deltaTime);

			fireTimer -= deltaTime;
			if (fireTimer <= 0f)
			{
				fireTimer = config.FireInterval;
				Vector3 muzzle = brain.Position + (towards * (brain.Radius + 0.2f));
				brain.Projectiles.FireEnemyProjectile(muzzle, towards * config.ProjectileSpeed, brain.ContactDamage);
			}
		}
	}

	/// <summary>
	/// Approaches slowly, stops to wind up, then charges in a straight line.
	/// </summary>
	public class DashBehaviour : IEnemyBehaviour
	{
		private const float DashDuration = 0.6f;
		private const float WindUpRange = 9f;

		private enum Phase
		{
			Approach,
			WindUp,
			Dash,
			Cooldown
		}

		private readonly DashBehaviourConfig config;
		private Phase phase = Phase.Approach;
		private float timer = 0f;
		private Vector3 dashDirection = Vector3.forward;

		public DashBehaviour(DashBehaviourConfig config)
		{
			this.config = config;
		}

		public void Tick(EnemyBrain brain, float deltaTime)
		{
			Vector3 toPlayer = brain.Player.Position - brain.Position;
			toPlayer.y = 0f;
			timer -= deltaTime;

			switch (phase)
			{
				case Phase.Approach:
				case Phase.Cooldown:
					brain.TurnTowards(toPlayer, 180f * deltaTime);
					brain.Move(brain.Forward * (brain.Definition.Speed * deltaTime));
					if ((timer <= 0f) && (toPlayer.magnitude <= WindUpRange))
					{
						phase = Phase.WindUp;
						timer = config.WindUp;
						brain.Agent.SetTelegraph(true);
					}

					break;
				case Phase.WindUp:
					// Pulse in place while aiming, as a warning.
					brain.TurnTowards(toPlayer, 360f * deltaTime);
					brain.Agent.SetScale(1f + (0.12f * Mathf.Abs(Mathf.Sin(timer * 25f))));
					if (timer <= 0f)
					{
						brain.Agent.SetScale(1f);
						brain.Agent.SetTelegraph(false);
						phase = Phase.Dash;
						timer = DashDuration;
						dashDirection = brain.Forward;
					}

					break;
				case Phase.Dash:
					brain.Move(dashDirection * (config.DashSpeed * deltaTime));
					if (timer <= 0f)
					{
						phase = Phase.Cooldown;
						timer = config.Cooldown;
					}

					break;
			}
		}
	}
}
