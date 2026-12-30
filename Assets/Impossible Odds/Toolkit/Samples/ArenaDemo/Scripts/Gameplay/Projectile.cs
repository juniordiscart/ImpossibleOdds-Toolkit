using System.Collections.Generic;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// A projectile in flight. This component only holds the projectile's values and shows it:
	/// the ProjectileSystem moves it and checks what it hits.
	/// </summary>
	public class Projectile : MonoBehaviour
	{
		[SerializeField, Min(0.01f)]
		private float radius = 0.2f;

		private readonly HashSet<EnemyBrain> enemiesHit = new HashSet<EnemyBrain>();

		public float Radius
		{
			get => radius;
		}

		public Vector3 Velocity
		{
			get;
			private set;
		}

		public float Damage
		{
			get;
			private set;
		}

		/// <summary>
		/// Enemies it can still hit before it's spent.
		/// </summary>
		public int HitsLeft
		{
			get;
			set;
		}

		public float LifeLeft
		{
			get;
			set;
		}

		public void Launch(Vector3 velocity, float damage, int hits, float lifetime)
		{
			Velocity = velocity;
			Damage = damage;
			HitsLeft = hits;
			LifeLeft = lifetime;
			enemiesHit.Clear();

			if (velocity.sqrMagnitude > 0f)
			{
				transform.rotation = Quaternion.LookRotation(velocity);
			}
		}

		/// <summary>
		/// Registers a hit on an enemy, and tells whether it's the first hit on that enemy,
		/// so a piercing projectile doesn't hit the same enemy on every frame it passes through it.
		/// </summary>
		public bool RegisterHit(EnemyBrain enemy)
		{
			return enemiesHit.Add(enemy);
		}
	}
}
