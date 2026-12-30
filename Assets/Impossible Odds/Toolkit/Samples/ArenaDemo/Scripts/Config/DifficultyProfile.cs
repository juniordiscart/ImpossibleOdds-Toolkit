using ImpossibleOdds.Json;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Multipliers applied to enemies and score for one difficulty level.
	/// </summary>
	[JsonObject]
	public class DifficultyProfile
	{
		[JsonField, JsonRequired]
		private Difficulty difficulty = Difficulty.Normal;
		[JsonField]
		private float enemyHealth = 1f;
		[JsonField]
		private float enemyDamage = 1f;
		[JsonField]
		private float scoreMultiplier = 1f;

		public Difficulty Difficulty
		{
			get => difficulty;
		}

		public float EnemyHealth
		{
			get => enemyHealth;
		}

		public float EnemyDamage
		{
			get => enemyDamage;
		}

		public float ScoreMultiplier
		{
			get => scoreMultiplier;
		}
	}
}
