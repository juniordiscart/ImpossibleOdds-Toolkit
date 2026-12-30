using System.Collections.Generic;
using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Moves every projectile and checks what it hits. One runnable for all projectiles,
	/// instead of an Update method on each of them. See Docs/Runnables.md#runnables.
	/// </summary>
	[Injectable]
	public class ProjectileSystem : IRunnable
	{
		private const float Lifetime = 3f;
		private const float EnemyKnockback = 0.4f;

		[Inject]
		private PlayerProjectilePool playerPool = null;
		[Inject]
		private EnemyProjectilePool enemyPool = null;
		[Inject]
		private EnemyDirector enemies = null;
		[Inject]
		private PlayerController player = null;
		[Inject]
		private ArenaBounds bounds = null;
		[Inject]
		private IAudioService audio = null;

		private readonly List<Projectile> playerProjectiles = new List<Projectile>();
		private readonly List<Projectile> enemyProjectiles = new List<Projectile>();

		public int ActiveCount
		{
			get => playerProjectiles.Count + enemyProjectiles.Count;
		}

		public void FirePlayerProjectile(Vector3 position, Vector3 velocity, float damage, int hits)
		{
			Projectile projectile = playerPool.Get(position, Quaternion.identity);
			projectile.Launch(velocity, damage, hits, Lifetime);
			playerProjectiles.Add(projectile);
		}

		public void FireEnemyProjectile(Vector3 position, Vector3 velocity, float damage)
		{
			Projectile projectile = enemyPool.Get(position, Quaternion.identity);
			projectile.Launch(velocity, damage, 1, Lifetime);
			enemyProjectiles.Add(projectile);
			audio.Play(SoundEffect.EnemyShot);
		}

		public void Update()
		{
			float deltaTime = Time.deltaTime;

			// Backwards, so that spent projectiles can be removed while looping.
			for (int i = playerProjectiles.Count - 1; i >= 0; --i)
			{
				Projectile projectile = playerProjectiles[i];
				if (!Move(projectile, deltaTime) || !HitEnemies(projectile))
				{
					playerPool.Release(projectile);
					playerProjectiles.RemoveAt(i);
				}
			}

			for (int i = enemyProjectiles.Count - 1; i >= 0; --i)
			{
				Projectile projectile = enemyProjectiles[i];
				if (!Move(projectile, deltaTime) || HitPlayer(projectile))
				{
					enemyPool.Release(projectile);
					enemyProjectiles.RemoveAt(i);
				}
			}
		}

		/// <summary>
		/// Returns every projectile to its pool.
		/// </summary>
		public void Clear()
		{
			foreach (Projectile projectile in playerProjectiles)
			{
				playerPool.Release(projectile);
			}

			foreach (Projectile projectile in enemyProjectiles)
			{
				enemyPool.Release(projectile);
			}

			playerProjectiles.Clear();
			enemyProjectiles.Clear();
		}

		/// <returns>False when the projectile left the arena or burnt out.</returns>
		private bool Move(Projectile projectile, float deltaTime)
		{
			projectile.LifeLeft -= deltaTime;
			projectile.transform.position += projectile.Velocity * deltaTime;
			return (projectile.LifeLeft > 0f) && bounds.Contains(projectile.transform.position);
		}

		/// <returns>False when the projectile is spent.</returns>
		private bool HitEnemies(Projectile projectile)
		{
			Vector3 position = projectile.transform.position;
			IReadOnlyList<EnemyBrain> active = enemies.Active;
			for (int i = 0; i < active.Count; ++i)
			{
				EnemyBrain enemy = active[i];
				if (!enemy.CanBeHit || !Overlaps(position, projectile.Radius, enemy.Position, enemy.Radius) || !projectile.RegisterHit(enemy))
				{
					continue;
				}

				enemy.TakeHit(projectile.Damage, projectile.Velocity.normalized * EnemyKnockback);
				if (--projectile.HitsLeft <= 0)
				{
					return false;
				}
			}

			return true;
		}

		/// <returns>True when the projectile hit the player.</returns>
		private bool HitPlayer(Projectile projectile)
		{
			if (!player.IsAlive || !Overlaps(projectile.transform.position, projectile.Radius, player.Position, player.Radius))
			{
				return false;
			}

			player.TakeDamage(projectile.Damage);
			return true;
		}

		private static bool Overlaps(Vector3 a, float radiusA, Vector3 b, float radiusB)
		{
			float x = a.x - b.x;
			float z = a.z - b.z;
			float r = radiusA + radiusB;
			return ((x * x) + (z * z)) <= (r * r);
		}
	}
}
