using System.Collections.Generic;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The playable area: a square on the ground plane, centred on the origin, with spawn gates in its walls.
	/// Everything in the demo moves on the XZ plane, which keeps movement and hit checks simple without physics.
	/// </summary>
	public class ArenaBounds
	{
		private readonly float halfSize;
		private readonly List<Vector3> spawnGates = new List<Vector3>();

		/// <summary>
		/// Half the length of a side of the playable area.
		/// </summary>
		public float HalfSize
		{
			get => halfSize;
		}

		public IReadOnlyList<Vector3> SpawnGates
		{
			get => spawnGates;
		}

		public ArenaBounds(float halfSize)
		{
			this.halfSize = halfSize;

			// A gate halfway along each wall, just inside the arena.
			float gate = halfSize - 1f;
			spawnGates.Add(new Vector3(0f, 0f, gate));
			spawnGates.Add(new Vector3(gate, 0f, 0f));
			spawnGates.Add(new Vector3(0f, 0f, -gate));
			spawnGates.Add(new Vector3(-gate, 0f, 0f));
		}

		/// <summary>
		/// Keeps a position, with the given radius, inside the arena.
		/// </summary>
		public Vector3 Clamp(Vector3 position, float radius)
		{
			float limit = halfSize - radius;
			return new Vector3(Mathf.Clamp(position.x, -limit, limit), 0f, Mathf.Clamp(position.z, -limit, limit));
		}

		public bool Contains(Vector3 position, float margin = 0f)
		{
			float limit = halfSize + margin;
			return (Mathf.Abs(position.x) <= limit) && (Mathf.Abs(position.z) <= limit);
		}
	}
}
