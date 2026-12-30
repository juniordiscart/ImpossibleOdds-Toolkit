using ImpossibleOdds.Json;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The player's starting values.
	/// Private fields are mapped with JsonField; JsonRequired makes a missing value an error
	/// instead of silently leaving it at zero. See Docs/Json.md#required-values.
	/// </summary>
	[JsonObject]
	public class PlayerConfig
	{
		[JsonField, JsonRequired]
		private float maxHealth = 100f;
		[JsonField, JsonRequired]
		private float moveSpeed = 7.5f;
		[JsonField, JsonRequired]
		private float fireRate = 4f;
		[JsonField, JsonRequired]
		private float projectileSpeed = 22f;
		[JsonField, JsonRequired]
		private float damage = 10f;

		public float MaxHealth
		{
			get => maxHealth;
		}

		public float MoveSpeed
		{
			get => moveSpeed;
		}

		/// <summary>
		/// Shots per second.
		/// </summary>
		public float FireRate
		{
			get => fireRate;
		}

		public float ProjectileSpeed
		{
			get => projectileSpeed;
		}

		public float Damage
		{
			get => damage;
		}
	}
}
