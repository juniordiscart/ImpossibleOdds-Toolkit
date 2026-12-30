using System.Collections.Generic;
using ImpossibleOdds.DependencyInjection;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The player's projectiles. A type of its own, so it can be bound in a container next to the
	/// enemies' projectile pool: bindings are looked up by type.
	/// </summary>
	public class PlayerProjectilePool : ComponentPool<Projectile>
	{
		public PlayerProjectilePool(Projectile prefab, Transform parent, IReadOnlyDependencyContainer container)
			: base(prefab, parent, container)
		{ }
	}

	/// <summary>
	/// The enemies' projectiles.
	/// </summary>
	public class EnemyProjectilePool : ComponentPool<Projectile>
	{
		public EnemyProjectilePool(Projectile prefab, Transform parent, IReadOnlyDependencyContainer container)
			: base(prefab, parent, container)
		{ }
	}

	/// <summary>
	/// Enemy models, with a pool per model name.
	/// </summary>
	public class EnemyPool
	{
		private readonly PrefabCatalog catalog;
		private readonly Transform parent;
		private readonly IReadOnlyDependencyContainer container;
		private readonly Dictionary<string, ComponentPool<EnemyAgent>> pools = new Dictionary<string, ComponentPool<EnemyAgent>>();

		public EnemyPool(PrefabCatalog catalog, Transform parent, IReadOnlyDependencyContainer container)
		{
			catalog.ThrowIfNull(nameof(catalog));
			container.ThrowIfNull(nameof(container));

			this.catalog = catalog;
			this.parent = parent;
			this.container = container;
		}

		public EnemyAgent Get(string modelName, Vector3 position, Quaternion rotation)
		{
			if (!pools.TryGetValue(modelName, out ComponentPool<EnemyAgent> pool))
			{
				pool = new ComponentPool<EnemyAgent>(catalog.GetEnemyModel(modelName), parent, container);
				pools.Add(modelName, pool);
			}

			EnemyAgent agent = pool.Get(position, rotation);
			agent.ModelName = modelName;
			return agent;
		}

		public void Release(EnemyAgent agent)
		{
			if ((agent != null) && pools.TryGetValue(agent.ModelName, out ComponentPool<EnemyAgent> pool))
			{
				pool.Release(agent);
			}
		}

		public void Clear()
		{
			foreach (ComponentPool<EnemyAgent> pool in pools.Values)
			{
				pool.Clear();
			}

			pools.Clear();
		}
	}
}
