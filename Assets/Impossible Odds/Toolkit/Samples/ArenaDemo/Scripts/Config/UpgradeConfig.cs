using ImpossibleOdds.Json;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// An upgrade the player can pick between waves. Like the enemy behaviours, the concrete
	/// upgrade is chosen by the "type" value in the config. See Docs/Json.md#type-information.
	/// </summary>
	[JsonObject,
	JsonType(typeof(StatUpgradeConfig), KeyOverride = TypeKey, Value = "stat"),
	JsonType(typeof(MultiShotUpgradeConfig), KeyOverride = TypeKey, Value = "multiShot"),
	JsonType(typeof(PierceUpgradeConfig), KeyOverride = TypeKey, Value = "pierce"),
	JsonType(typeof(HealUpgradeConfig), KeyOverride = TypeKey, Value = "heal")]
	public abstract class UpgradeConfig
	{
		public const string TypeKey = "type";

		[JsonField, JsonRequired]
		private string id = string.Empty;

		public string Id
		{
			get => id;
		}

		/// <summary>
		/// Short title shown on the upgrade card.
		/// </summary>
		public abstract string Title
		{
			get;
		}

		/// <summary>
		/// One-line description shown on the upgrade card.
		/// </summary>
		public abstract string Description
		{
			get;
		}

		/// <summary>
		/// Applies the upgrade to the player.
		/// </summary>
		public abstract void Apply(PlayerStats stats);
	}

	/// <summary>
	/// Raises one of the player's stats by a fraction of its base value.
	/// </summary>
	[JsonObject]
	public class StatUpgradeConfig : UpgradeConfig
	{
		[JsonField, JsonRequired]
		private PlayerStat stat = PlayerStat.Damage;
		[JsonField]
		private float amount = 0.2f;

		public PlayerStat Stat
		{
			get => stat;
		}

		/// <summary>
		/// The increase as a fraction of the base value (0.25 = +25%).
		/// </summary>
		public float Amount
		{
			get => amount;
		}

		// The enum's DisplayName attribute provides the UI text. See Docs/CoreUtilities.md#enums.
		public override string Title
		{
			get => stat.DisplayName();
		}

		public override string Description
		{
			get => $"+{amount * 100f:0}% {stat.DisplayName().ToLowerInvariant()}";
		}

		public override void Apply(PlayerStats stats)
		{
			stats.AddBonus(stat, amount);
		}
	}

	/// <summary>
	/// Fires extra projectiles in a spread.
	/// </summary>
	[JsonObject]
	public class MultiShotUpgradeConfig : UpgradeConfig
	{
		[JsonField]
		private int extraProjectiles = 2;
		[JsonField]
		private float spreadAngle = 15f;

		public int ExtraProjectiles
		{
			get => extraProjectiles;
		}

		/// <summary>
		/// Degrees between two neighbouring projectiles.
		/// </summary>
		public float SpreadAngle
		{
			get => spreadAngle;
		}

		public override string Title
		{
			get => "Multi-shot";
		}

		public override string Description
		{
			get => $"+{extraProjectiles} projectiles per shot";
		}

		public override void Apply(PlayerStats stats)
		{
			stats.AddProjectiles(extraProjectiles, spreadAngle);
		}
	}

	/// <summary>
	/// Lets projectiles pass through extra enemies.
	/// </summary>
	[JsonObject]
	public class PierceUpgradeConfig : UpgradeConfig
	{
		[JsonField]
		private int extraHits = 1;

		public int ExtraHits
		{
			get => extraHits;
		}

		public override string Title
		{
			get => "Piercing rounds";
		}

		public override string Description
		{
			get => $"Projectiles pass through {extraHits} more {(extraHits == 1 ? "enemy" : "enemies")}";
		}

		public override void Apply(PlayerStats stats)
		{
			stats.AddPierce(extraHits);
		}
	}

	/// <summary>
	/// Restores health right away.
	/// </summary>
	[JsonObject]
	public class HealUpgradeConfig : UpgradeConfig
	{
		[JsonField]
		private float amount = 40f;

		public float Amount
		{
			get => amount;
		}

		public override string Title
		{
			get => "Repair kit";
		}

		public override string Description
		{
			get => $"Restore {amount:0} health";
		}

		public override void Apply(PlayerStats stats)
		{
			stats.Heal(amount);
		}
	}
}
