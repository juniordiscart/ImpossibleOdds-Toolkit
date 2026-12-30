using System.Collections.Generic;
using ImpossibleOdds.Json;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// One wave of enemies: a short delay, followed by its spawn groups.
	/// </summary>
	[JsonObject]
	public class WaveDefinition
	{
		[JsonField]
		private float delay = 2f;
		[JsonField, JsonRequired]
		private List<SpawnGroup> spawns = new List<SpawnGroup>();

		/// <summary>
		/// Seconds before the first enemy of the wave appears.
		/// </summary>
		public float Delay
		{
			get => delay;
		}

		public IReadOnlyList<SpawnGroup> Spawns
		{
			get => spawns;
		}
	}

	/// <summary>
	/// A group of identical enemies spawned one after the other.
	/// It's saved as a JSON array instead of an object, which keeps wave lists short:
	///
	/// ["chaser", 6, 0.4]  =  6 chasers, one every 0.4 seconds.
	///
	/// See Docs/Json.md#setup for JsonArray and JsonIndex.
	/// </summary>
	[JsonArray]
	public class SpawnGroup
	{
		[JsonIndex(0)]
		private string enemyId = string.Empty;
		[JsonIndex(1)]
		private int count = 1;
		[JsonIndex(2)]
		private float interval = 0.5f;

		public string EnemyId
		{
			get => enemyId;
		}

		public int Count
		{
			get => count;
		}

		/// <summary>
		/// Seconds between two spawns of this group.
		/// </summary>
		public float Interval
		{
			get => interval;
		}
	}
}
