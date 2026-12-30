using ImpossibleOdds.Json;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The player values an upgrade can improve. The config names them by their JSON string value, and the UI
	/// shows their display name. See Docs/Json.md#enum-string-values--aliases and Docs/CoreUtilities.md#enums.
	/// </summary>
	[JsonEnumString]
	public enum PlayerStat
	{
		[DisplayName(Name = "Damage")]
		Damage,
		[DisplayName(Name = "Move speed")]
		MoveSpeed,
		[DisplayName(Name = "Fire rate")]
		FireRate,
		[DisplayName(Name = "Max health")]
		MaxHealth,
		[DisplayName(Name = "Projectile speed")]
		ProjectileSpeed
	}
}
