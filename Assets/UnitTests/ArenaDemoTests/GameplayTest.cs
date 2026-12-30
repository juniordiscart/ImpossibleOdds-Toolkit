using System;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.DependencyInjection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo.Tests
{
	public class GameplayTest
	{
		private const string ShippedConfigPath = "Assets/Impossible Odds/Toolkit/Samples/ArenaDemo/Config/game-config.json";
		private const string CatalogPath = "Assets/Impossible Odds/Toolkit/Samples/ArenaDemo/Prefabs/PrefabCatalog.asset";

		private static GameConfig LoadShippedConfig()
		{
			TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ShippedConfigPath);
			Assert.That(asset, Is.Not.Null, $"The shipped config wasn't found at {ShippedConfigPath}.");
			return GameConfig.Parse(asset.text);
		}

		private static PlayerStats CreateStats()
		{
			return new PlayerStats(LoadShippedConfig().Player);
		}

		private static T GetUpgrade<T>(string id)
			where T : UpgradeConfig
		{
			return (T)LoadShippedConfig().Upgrades.Single(u => u.Id == id);
		}

		[Test]
		public void PlayerStats_StartFromTheConfigAtFullHealth()
		{
			PlayerConfig config = LoadShippedConfig().Player;
			PlayerStats stats = new PlayerStats(config);

			Assert.That(stats.MaxHealth, Is.EqualTo(config.MaxHealth));
			Assert.That(stats.Health, Is.EqualTo(config.MaxHealth));
			Assert.That(stats.MoveSpeed, Is.EqualTo(config.MoveSpeed));
			Assert.That(stats.FireRate, Is.EqualTo(config.FireRate));
			Assert.That(stats.ProjectileSpeed, Is.EqualTo(config.ProjectileSpeed));
			Assert.That(stats.Damage, Is.EqualTo(config.Damage));
			Assert.That(stats.ExtraProjectiles, Is.Zero);
			Assert.That(stats.Pierce, Is.Zero);
			Assert.That(stats.IsDead, Is.False);
		}

		[Test]
		public void PlayerStats_NullConfig_Throws()
		{
			Assert.Throws<ArgumentNullException>(() => new PlayerStats(null));
		}

		[Test]
		public void PlayerStats_BonusesAddUpOnTheBaseValue()
		{
			PlayerStats stats = CreateStats();
			float baseDamage = stats.Damage;

			stats.AddBonus(PlayerStat.Damage, 0.25f);
			stats.AddBonus(PlayerStat.Damage, 0.25f);

			Assert.That(stats.Damage, Is.EqualTo(baseDamage * 1.5f).Within(0.0001f));
		}

		[Test]
		public void PlayerStats_MaxHealthBonus_AlsoRaisesTheCurrentHealth()
		{
			PlayerStats stats = CreateStats();
			stats.TakeDamage(30f);
			float healthBefore = stats.Health;
			float maxBefore = stats.MaxHealth;

			stats.AddBonus(PlayerStat.MaxHealth, 0.5f);

			Assert.That(stats.MaxHealth, Is.EqualTo(maxBefore * 1.5f).Within(0.0001f));
			Assert.That(stats.Health, Is.EqualTo(healthBefore + (maxBefore * 0.5f)).Within(0.0001f));
		}

		[Test]
		public void PlayerStats_UnknownStat_Throws()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => CreateStats().AddBonus((PlayerStat)999, 1f));
		}

		[Test]
		public void PlayerStats_HealthStaysBetweenZeroAndMax()
		{
			PlayerStats stats = CreateStats();
			List<float> changes = new List<float>();
			stats.onHealthChanged += changes.Add;

			stats.Heal(50f);
			Assert.That(stats.Health, Is.EqualTo(stats.MaxHealth));
			Assert.That(changes, Is.Empty, "Healing at full health is no change.");

			stats.TakeDamage(stats.MaxHealth * 3f);
			Assert.That(stats.Health, Is.Zero);
			Assert.That(stats.IsDead, Is.True);
			Assert.That(changes, Is.EqualTo(new[] { 0f }));
		}

		[Test]
		public void StatUpgrade_RaisesItsStat()
		{
			PlayerStats stats = CreateStats();
			float before = stats.FireRate;
			StatUpgradeConfig upgrade = GetUpgrade<StatUpgradeConfig>("fireRate");

			upgrade.Apply(stats);

			Assert.That(stats.FireRate, Is.EqualTo(before * (1f + upgrade.Amount)).Within(0.0001f));
		}

		[Test]
		public void MultiShotUpgrade_AddsProjectilesAndSpread()
		{
			PlayerStats stats = CreateStats();
			MultiShotUpgradeConfig upgrade = GetUpgrade<MultiShotUpgradeConfig>("spread");

			upgrade.Apply(stats);
			upgrade.Apply(stats);

			Assert.That(stats.ExtraProjectiles, Is.EqualTo(upgrade.ExtraProjectiles * 2));
			Assert.That(stats.SpreadAngle, Is.EqualTo(upgrade.SpreadAngle));
		}

		[Test]
		public void PierceUpgrade_AddsHits()
		{
			PlayerStats stats = CreateStats();
			PierceUpgradeConfig upgrade = GetUpgrade<PierceUpgradeConfig>("pierce");

			upgrade.Apply(stats);

			Assert.That(stats.Pierce, Is.EqualTo(upgrade.ExtraHits));
		}

		[Test]
		public void HealUpgrade_RestoresHealthUpToMax()
		{
			PlayerStats stats = CreateStats();
			HealUpgradeConfig upgrade = GetUpgrade<HealUpgradeConfig>("repair");
			stats.TakeDamage(upgrade.Amount + 10f);

			upgrade.Apply(stats);
			Assert.That(stats.Health, Is.EqualTo(stats.MaxHealth - 10f).Within(0.0001f));

			upgrade.Apply(stats);
			Assert.That(stats.Health, Is.EqualTo(stats.MaxHealth));
		}

		[Test]
		public void EveryEnemyBehaviour_CreatesItsOwnRuntimeBehaviour()
		{
			Dictionary<string, Type> expected = new Dictionary<string, Type>
			{
				{ "chaser", typeof(ChaseBehaviour) },
				{ "orbiter", typeof(OrbitBehaviour) },
				{ "rammer", typeof(DashBehaviour) },
			};

			GameConfig config = LoadShippedConfig();
			foreach (KeyValuePair<string, Type> pair in expected)
			{
				Assert.That(config.TryGetEnemy(pair.Key, out EnemyDefinition enemy), Is.True, pair.Key);
				IEnemyBehaviour first = enemy.Behaviour.CreateBehaviour();
				IEnemyBehaviour second = enemy.Behaviour.CreateBehaviour();
				Assert.That(first, Is.TypeOf(pair.Value), pair.Key);
				Assert.That(first, Is.Not.SameAs(second), $"Each {pair.Key} needs a behaviour of its own, to keep its own timers.");
			}
		}

		[Test]
		public void PrefabCatalog_HasAModelForEveryEnemyInTheShippedConfig()
		{
			PrefabCatalog catalog = AssetDatabase.LoadAssetAtPath<PrefabCatalog>(CatalogPath);
			Assert.That(catalog, Is.Not.Null, $"The prefab catalog wasn't found at {CatalogPath}.");
			Assert.That(catalog.Player, Is.Not.Null);
			Assert.That(catalog.PlayerProjectile, Is.Not.Null);
			Assert.That(catalog.EnemyProjectile, Is.Not.Null);

			foreach (EnemyDefinition enemy in LoadShippedConfig().Enemies)
			{
				Assert.That(catalog.GetEnemyModel(enemy.Model), Is.Not.Null, enemy.Id);
			}
		}

		[Test]
		public void PrefabCatalog_UnknownModel_Throws()
		{
			PrefabCatalog catalog = AssetDatabase.LoadAssetAtPath<PrefabCatalog>(CatalogPath);
			Assert.Throws<KeyNotFoundException>(() => catalog.GetEnemyModel("DoesNotExist"));
		}

		[Test]
		public void ScoreService_CombosGrowWithKillsAndAreCapped()
		{
			GameConfig config = LoadShippedConfig();
			GameSession session = new GameSession(Difficulty.Normal, config.GetDifficulty(Difficulty.Normal), new PlayerStats(config.Player));
			DependencyContainer container = new DependencyContainer();
			container.Register<GameSession>(new InstanceBinding<GameSession>(session));
			ScoreService score = DependencyInjector.CreateAndInject<ScoreService>(container);
			float multiplier = session.Profile.ScoreMultiplier;

			int expected = 0;
			for (int kill = 0; kill < (ScoreService.KillsPerComboStep * (ScoreService.MaxCombo + 2)); ++kill)
			{
				int combo = Math.Min(ScoreService.MaxCombo, 1 + (kill / ScoreService.KillsPerComboStep));
				Assert.That(score.Combo, Is.EqualTo(combo), $"kill {kill}");
				expected += Mathf.RoundToInt(10 * multiplier * combo);
				score.RegisterKill(10);
			}

			Assert.That(session.Score, Is.EqualTo(expected));
			Assert.That(session.BestCombo, Is.EqualTo(ScoreService.MaxCombo));
		}

		[Test]
		public void GameSession_AddKill_CountsKillsAndScore()
		{
			GameConfig config = LoadShippedConfig();
			GameSession session = new GameSession(Difficulty.Normal, config.GetDifficulty(Difficulty.Normal), new PlayerStats(config.Player));

			session.AddKill(10, 1);
			session.AddKill(40, 3);
			session.AddKill(20, 2);

			Assert.That(session.Kills, Is.EqualTo(3));
			Assert.That(session.Score, Is.EqualTo(70));
			Assert.That(session.BestCombo, Is.EqualTo(3));
		}

		[Test]
		public void GameSession_ApplyUpgrade_AppliesAndRemembersIt()
		{
			GameConfig config = LoadShippedConfig();
			GameSession session = new GameSession(Difficulty.Normal, config.GetDifficulty(Difficulty.Normal), new PlayerStats(config.Player));
			PierceUpgradeConfig pierce = (PierceUpgradeConfig)config.Upgrades.Single(u => u.Id == "pierce");

			session.ApplyUpgrade(pierce);
			session.ApplyUpgrade(pierce);

			Assert.That(session.Player.Pierce, Is.EqualTo(pierce.ExtraHits * 2));
			Assert.That(session.PickedUpgrades, Is.EqualTo(new UpgradeConfig[] { pierce, pierce }));
			Assert.Throws<ArgumentNullException>(() => session.ApplyUpgrade(null));
		}

		[Test]
		public void GameSession_PlayerDeathIsRaisedOnce()
		{
			GameConfig config = LoadShippedConfig();
			GameSession session = new GameSession(Difficulty.Hard, config.GetDifficulty(Difficulty.Hard), new PlayerStats(config.Player));
			int raised = 0;
			session.onPlayerDied += () => ++raised;

			session.EndWithPlayerDeath();
			session.EndWithPlayerDeath();

			Assert.That(session.IsPlayerDead, Is.True);
			Assert.That(raised, Is.EqualTo(1));
		}

		[Test]
		public void GameSession_AdvanceWave_ResetsTheClearedFlag()
		{
			GameConfig config = LoadShippedConfig();
			GameSession session = new GameSession(Difficulty.Easy, config.GetDifficulty(Difficulty.Easy), new PlayerStats(config.Player));
			session.IsWaveCleared = true;

			session.AdvanceWave();

			Assert.That(session.Wave, Is.EqualTo(2));
			Assert.That(session.IsWaveCleared, Is.False);
		}

		[Test]
		public void ArenaBounds_ClampKeepsRadiusInside()
		{
			ArenaBounds bounds = new ArenaBounds(10f);

			Vector3 clamped = bounds.Clamp(new Vector3(50f, 3f, -50f), 1f);

			Assert.That(clamped, Is.EqualTo(new Vector3(9f, 0f, -9f)));
			Assert.That(bounds.SpawnGates.Count, Is.EqualTo(4));
			Assert.That(bounds.SpawnGates.All(g => bounds.Contains(g)), Is.True);
		}
	}
}
