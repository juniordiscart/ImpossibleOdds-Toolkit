using ImpossibleOdds.Json;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// How the game keeps going after the last authored wave: the last wave is repeated
	/// with tougher and more numerous enemies each time.
	/// </summary>
	[JsonObject]
	public class EndlessConfig
	{
		[JsonField]
		private float healthGrowthPerWave = 0.12f;
		[JsonField]
		private int extraSpawnsPerWave = 2;

		/// <summary>
		/// Extra enemy health per wave past the last authored one, as a fraction (0.12 = +12%).
		/// </summary>
		public float HealthGrowthPerWave
		{
			get => healthGrowthPerWave;
		}

		/// <summary>
		/// Extra enemies added to each spawn group per wave past the last authored one.
		/// </summary>
		public int ExtraSpawnsPerWave
		{
			get => extraSpawnsPerWave;
		}
	}
}
