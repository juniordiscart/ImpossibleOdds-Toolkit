using ImpossibleOdds.Json;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// How an enemy moves and attacks. The config picks a concrete behaviour by its "type" value:
	///
	/// "behaviour": { "type": "orbit", "radius": 6, "fireInterval": 1.5 }
	///
	/// Each JsonType attribute links a subtype to its value. The KeyOverride replaces the default
	/// "jsi:type" key with the friendlier "type", which is easier to write by hand.
	/// See Docs/Json.md#type-information.
	/// </summary>
	[JsonObject,
	JsonType(typeof(ChaseBehaviourConfig), KeyOverride = TypeKey, Value = "chase"),
	JsonType(typeof(OrbitBehaviourConfig), KeyOverride = TypeKey, Value = "orbit"),
	JsonType(typeof(DashBehaviourConfig), KeyOverride = TypeKey, Value = "dash")]
	public abstract class EnemyBehaviourConfig
	{
		public const string TypeKey = "type";

		/// <summary>
		/// Creates the runtime behaviour for one enemy. The config only holds data;
		/// the behaviour holds the state of that one enemy, such as its dash timer.
		/// </summary>
		public abstract IEnemyBehaviour CreateBehaviour();
	}

	/// <summary>
	/// Runs straight at the player.
	/// </summary>
	[JsonObject]
	public class ChaseBehaviourConfig : EnemyBehaviourConfig
	{
		[JsonField]
		private float turnRate = 240f;

		/// <summary>
		/// Degrees per second the enemy can turn towards the player.
		/// </summary>
		public float TurnRate
		{
			get => turnRate;
		}

		public override IEnemyBehaviour CreateBehaviour()
		{
			return new ChaseBehaviour(this);
		}
	}

	/// <summary>
	/// Circles the player at a distance and fires projectiles at it.
	/// </summary>
	[JsonObject]
	public class OrbitBehaviourConfig : EnemyBehaviourConfig
	{
		[JsonField]
		private float radius = 6f;
		[JsonField]
		private float fireInterval = 1.5f;
		[JsonField]
		private float projectileSpeed = 10f;

		public float Radius
		{
			get => radius;
		}

		public float FireInterval
		{
			get => fireInterval;
		}

		public float ProjectileSpeed
		{
			get => projectileSpeed;
		}

		public override IEnemyBehaviour CreateBehaviour()
		{
			return new OrbitBehaviour(this);
		}
	}

	/// <summary>
	/// Winds up, then charges at the player's position in a straight line.
	/// </summary>
	[JsonObject]
	public class DashBehaviourConfig : EnemyBehaviourConfig
	{
		[JsonField]
		private float windUp = 0.8f;
		[JsonField]
		private float dashSpeed = 18f;
		[JsonField]
		private float cooldown = 2.5f;

		public float WindUp
		{
			get => windUp;
		}

		public float DashSpeed
		{
			get => dashSpeed;
		}

		public float Cooldown
		{
			get => cooldown;
		}

		public override IEnemyBehaviour CreateBehaviour()
		{
			return new DashBehaviour(this);
		}
	}
}
