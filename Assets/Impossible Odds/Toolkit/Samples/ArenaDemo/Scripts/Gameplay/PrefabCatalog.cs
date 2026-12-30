using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The prefabs of the demo, in one asset. Enemy models are looked up by the name the configuration uses,
	/// so a new enemy type in game-config.json only needs a matching entry here.
	/// </summary>
	[CreateAssetMenu(menuName = "Impossible Odds/Arena Demo/Prefab Catalog", fileName = "PrefabCatalog")]
	public class PrefabCatalog : ScriptableObject
	{
		[SerializeField]
		private PlayerAvatar player = null;
		[SerializeField]
		private Projectile playerProjectile = null;
		[SerializeField]
		private Projectile enemyProjectile = null;
		[SerializeField]
		private List<EnemyModel> enemyModels = new List<EnemyModel>();

		public PlayerAvatar Player
		{
			get => player;
		}

		public Projectile PlayerProjectile
		{
			get => playerProjectile;
		}

		public Projectile EnemyProjectile
		{
			get => enemyProjectile;
		}

		public EnemyAgent GetEnemyModel(string modelName)
		{
			foreach (EnemyModel model in enemyModels)
			{
				if (model.name == modelName)
				{
					return model.prefab;
				}
			}

			throw new KeyNotFoundException($"The prefab catalog has no enemy model named '{modelName}'.");
		}

		[Serializable]
		private struct EnemyModel
		{
			public string name;
			public EnemyAgent prefab;
		}
	}
}
