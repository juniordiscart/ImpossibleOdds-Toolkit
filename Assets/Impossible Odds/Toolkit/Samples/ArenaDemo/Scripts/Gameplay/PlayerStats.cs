using System;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The player's values during one run: the base values from the configuration, improved by upgrades.
	/// </summary>
	public class PlayerStats
	{
		private readonly PlayerConfig baseValues;

		private float damageBonus = 0f;
		private float moveSpeedBonus = 0f;
		private float fireRateBonus = 0f;
		private float maxHealthBonus = 0f;
		private float projectileSpeedBonus = 0f;

		/// <summary>
		/// Raised when the health changes, with the new health.
		/// </summary>
		public event Action<float> onHealthChanged;

		public float Health
		{
			get;
			private set;
		}

		public bool IsDead
		{
			get => Health <= 0f;
		}

		public float MaxHealth
		{
			get => baseValues.MaxHealth * (1f + maxHealthBonus);
		}

		public float MoveSpeed
		{
			get => baseValues.MoveSpeed * (1f + moveSpeedBonus);
		}

		/// <summary>
		/// Shots per second.
		/// </summary>
		public float FireRate
		{
			get => baseValues.FireRate * (1f + fireRateBonus);
		}

		public float ProjectileSpeed
		{
			get => baseValues.ProjectileSpeed * (1f + projectileSpeedBonus);
		}

		public float Damage
		{
			get => baseValues.Damage * (1f + damageBonus);
		}

		/// <summary>
		/// Projectiles fired per shot, on top of the first one.
		/// </summary>
		public int ExtraProjectiles
		{
			get;
			private set;
		}

		/// <summary>
		/// Degrees between two neighbouring projectiles of one shot.
		/// </summary>
		public float SpreadAngle
		{
			get;
			private set;
		}

		/// <summary>
		/// Enemies a projectile passes through before it's spent.
		/// </summary>
		public int Pierce
		{
			get;
			private set;
		}

		public PlayerStats(PlayerConfig baseValues)
		{
			baseValues.ThrowIfNull(nameof(baseValues));
			this.baseValues = baseValues;
			Health = MaxHealth;
		}

		public void AddBonus(PlayerStat stat, float amount)
		{
			switch (stat)
			{
				case PlayerStat.Damage:
					damageBonus += amount;
					break;
				case PlayerStat.MoveSpeed:
					moveSpeedBonus += amount;
					break;
				case PlayerStat.FireRate:
					fireRateBonus += amount;
					break;
				case PlayerStat.MaxHealth:
					// The extra maximum health is added to the current health as well.
					float previousMax = MaxHealth;
					maxHealthBonus += amount;
					SetHealth(Health + (MaxHealth - previousMax));
					break;
				case PlayerStat.ProjectileSpeed:
					projectileSpeedBonus += amount;
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
			}
		}

		public void AddProjectiles(int count, float spreadAngle)
		{
			ExtraProjectiles += count;
			SpreadAngle = Mathf.Max(SpreadAngle, spreadAngle);
		}

		public void AddPierce(int extraHits)
		{
			Pierce += extraHits;
		}

		public void Heal(float amount)
		{
			SetHealth(Health + amount);
		}

		public void TakeDamage(float amount)
		{
			SetHealth(Health - amount);
		}

		private void SetHealth(float value)
		{
			float clamped = Mathf.Clamp(value, 0f, MaxHealth);
			if (Mathf.Approximately(clamped, Health))
			{
				return;
			}

			Health = clamped;
			onHealthChanged.InvokeIfNotNull(Health);
		}
	}
}
