using ImpossibleOdds.Json;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// One kind of enemy: its stats, the model it uses, and its behaviour.
	/// The behaviour field is declared as the abstract base type: the JSON processor creates
	/// the right subtype from the "type" value in the data.
	/// </summary>
	[JsonObject]
	public class EnemyDefinition
	{
		[JsonField, JsonRequired]
		private string id = string.Empty;
		[JsonField]
		private string model = string.Empty;
		[JsonField]
		private float health = 20f;
		[JsonField]
		private float speed = 4f;
		[JsonField]
		private float contactDamage = 10f;
		[JsonField]
		private int score = 10;
		[JsonField, JsonRequired]
		private EnemyBehaviourConfig behaviour = null;

		public string Id
		{
			get => id;
		}

		/// <summary>
		/// Name of the model (prefab) the enemy is displayed with.
		/// </summary>
		public string Model
		{
			get => model;
		}

		public float Health
		{
			get => health;
		}

		public float Speed
		{
			get => speed;
		}

		public float ContactDamage
		{
			get => contactDamage;
		}

		public int Score
		{
			get => score;
		}

		public EnemyBehaviourConfig Behaviour
		{
			get => behaviour;
		}
	}
}
