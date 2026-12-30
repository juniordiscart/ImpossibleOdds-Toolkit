using ImpossibleOdds.Json;
using ImpossibleOdds.Samples.ArenaDemo;
using ImpossibleOdds.Serialization;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo.Tests
{
	public class GameConfigTest
	{
		private const string ShippedConfigPath = "Assets/Impossible Odds/Toolkit/Samples/ArenaDemo/Config/game-config.json";

		private const string MinimalPlayer = "\"player\": { \"maxHealth\": 100, \"moveSpeed\": 7, \"fireRate\": 4, \"projectileSpeed\": 20, \"damage\": 10 }";
		private const string MinimalDifficulties = "\"difficulties\": [ { \"difficulty\": \"Easy\" }, { \"difficulty\": \"Normal\" }, { \"difficulty\": \"Hard\" } ]";
		private const string MinimalEnemies = "\"enemies\": [ { \"id\": \"chaser\", \"behaviour\": { \"type\": \"chase\" } } ]";
		private const string MinimalWaves = "\"waves\": [ { \"spawns\": [ [\"chaser\", 3, 0.5] ] } ]";
		private const string MinimalUpgrades = "\"upgrades\": [ { \"type\": \"heal\", \"id\": \"a\" }, { \"type\": \"pierce\", \"id\": \"b\" }, { \"type\": \"multiShot\", \"id\": \"c\" } ]";

		private static string ShippedJson
		{
			get
			{
				TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ShippedConfigPath);
				Assert.That(asset, Is.Not.Null, $"The shipped config wasn't found at {ShippedConfigPath}.");
				return asset.text;
			}
		}

		private static string BuildJson(string player = MinimalPlayer, string difficulties = MinimalDifficulties, string enemies = MinimalEnemies, string waves = MinimalWaves, string upgrades = MinimalUpgrades)
		{
			return $"{{ {player}, {difficulties}, {enemies}, {waves}, {upgrades} }}";
		}

		[Test]
		public void ShippedConfig_ParsesAndValidates()
		{
			GameConfig config = GameConfig.Parse(ShippedJson);

			Assert.That(config.Player.MaxHealth, Is.EqualTo(100f));
			Assert.That(config.Difficulties, Has.Count.EqualTo(3));
			Assert.That(config.Enemies, Has.Count.EqualTo(3));
			Assert.That(config.Waves, Has.Count.GreaterThanOrEqualTo(1));
			Assert.That(config.Upgrades, Has.Count.GreaterThanOrEqualTo(3));
		}

		[Test]
		public void ShippedConfig_CreatesBehaviourSubtypesFromTheirTypeValue()
		{
			GameConfig config = GameConfig.Parse(ShippedJson);

			Assert.That(config.TryGetEnemy("chaser", out EnemyDefinition chaser), Is.True);
			Assert.That(config.TryGetEnemy("orbiter", out EnemyDefinition orbiter), Is.True);
			Assert.That(config.TryGetEnemy("rammer", out EnemyDefinition rammer), Is.True);
			Assert.That(chaser.Behaviour, Is.TypeOf<ChaseBehaviourConfig>());
			Assert.That(orbiter.Behaviour, Is.TypeOf<OrbitBehaviourConfig>());
			Assert.That(rammer.Behaviour, Is.TypeOf<DashBehaviourConfig>());
			Assert.That(((OrbitBehaviourConfig)orbiter.Behaviour).Radius, Is.EqualTo(6f));
		}

		[Test]
		public void ShippedConfig_CreatesUpgradeSubtypesFromTheirTypeValue()
		{
			GameConfig config = GameConfig.Parse(ShippedJson);

			Assert.That(config.Upgrades, Has.Some.TypeOf<StatUpgradeConfig>());
			Assert.That(config.Upgrades, Has.Some.TypeOf<MultiShotUpgradeConfig>());
			Assert.That(config.Upgrades, Has.Some.TypeOf<PierceUpgradeConfig>());
			Assert.That(config.Upgrades, Has.Some.TypeOf<HealUpgradeConfig>());
		}

		[Test]
		public void SpawnGroup_ReadsFromJsonArray()
		{
			GameConfig config = GameConfig.Parse(BuildJson());
			SpawnGroup group = config.Waves[0].Spawns[0];

			Assert.That(group.EnemyId, Is.EqualTo("chaser"));
			Assert.That(group.Count, Is.EqualTo(3));
			Assert.That(group.Interval, Is.EqualTo(0.5f));
		}

		[Test]
		public void Parse_MissingOptionalValues_KeepTheirDefaults()
		{
			GameConfig config = GameConfig.Parse(BuildJson());

			Assert.That(config.Waves[0].Delay, Is.EqualTo(2f));
			Assert.That(config.Endless, Is.Not.Null);
			Assert.That(config.Endless.ExtraSpawnsPerWave, Is.EqualTo(2));
			Assert.That(config.GetDifficulty(Difficulty.Easy).EnemyHealth, Is.EqualTo(1f));
			Assert.That(((ChaseBehaviourConfig)config.Enemies[0].Behaviour).TurnRate, Is.EqualTo(240f));
		}

		[Test]
		public void ShippedConfig_RoundTrips()
		{
			JsonOptions options = new JsonOptions() { CompactOutput = false };
			string first = JsonProcessor.Serialize(GameConfig.Parse(ShippedJson), options);
			string second = JsonProcessor.Serialize(GameConfig.Parse(first), options);

			Assert.That(second, Is.EqualTo(first));
		}

		[Test]
		public void Serialize_WritesTypeValuesUnderTheTypeKey()
		{
			string json = JsonProcessor.Serialize(GameConfig.Parse(BuildJson()));

			Assert.That(json, Does.Contain("\"type\":\"chase\""));
			Assert.That(json, Does.Contain("\"type\":\"heal\""));
			Assert.That(json, Does.Not.Contain("jsi:type"));
		}

		[Test]
		public void GetDifficulty_ReturnsTheMatchingProfile()
		{
			GameConfig config = GameConfig.Parse(ShippedJson);

			Assert.That(config.GetDifficulty(Difficulty.Hard).ScoreMultiplier, Is.EqualTo(2f));
		}

		[Test]
		public void Parse_UnknownEnemyInWave_ThrowsGameConfigException()
		{
			string json = BuildJson(waves: "\"waves\": [ { \"spawns\": [ [\"ghost\", 3, 0.5] ] } ]");

			GameConfigException e = Assert.Throws<GameConfigException>(() => GameConfig.Parse(json));
			Assert.That(e.Message, Does.Contain("ghost"));
		}

		[Test]
		public void Parse_DuplicateEnemyId_ThrowsGameConfigException()
		{
			string json = BuildJson(enemies: "\"enemies\": [ { \"id\": \"chaser\", \"behaviour\": { \"type\": \"chase\" } }, { \"id\": \"chaser\", \"behaviour\": { \"type\": \"dash\" } } ]");

			Assert.Throws<GameConfigException>(() => GameConfig.Parse(json));
		}

		[Test]
		public void Parse_DuplicateUpgradeId_ThrowsGameConfigException()
		{
			string json = BuildJson(upgrades: "\"upgrades\": [ { \"type\": \"heal\", \"id\": \"a\" }, { \"type\": \"pierce\", \"id\": \"a\" }, { \"type\": \"multiShot\", \"id\": \"c\" } ]");

			Assert.Throws<GameConfigException>(() => GameConfig.Parse(json));
		}

		[Test]
		public void Parse_NoWaves_ThrowsGameConfigException()
		{
			Assert.Throws<GameConfigException>(() => GameConfig.Parse(BuildJson(waves: "\"waves\": []")));
		}

		[Test]
		public void Parse_WaveWithoutSpawns_ThrowsGameConfigException()
		{
			Assert.Throws<GameConfigException>(() => GameConfig.Parse(BuildJson(waves: "\"waves\": [ { \"spawns\": [] } ]")));
		}

		[Test]
		public void Parse_NonPositiveSpawnCount_ThrowsGameConfigException()
		{
			Assert.Throws<GameConfigException>(() => GameConfig.Parse(BuildJson(waves: "\"waves\": [ { \"spawns\": [ [\"chaser\", 0, 0.5] ] } ]")));
		}

		[Test]
		public void Parse_TooFewUpgrades_ThrowsGameConfigException()
		{
			string json = BuildJson(upgrades: "\"upgrades\": [ { \"type\": \"heal\", \"id\": \"a\" }, { \"type\": \"pierce\", \"id\": \"b\" } ]");

			Assert.Throws<GameConfigException>(() => GameConfig.Parse(json));
		}

		[Test]
		public void Parse_MissingDifficultyProfile_ThrowsGameConfigException()
		{
			string json = BuildJson(difficulties: "\"difficulties\": [ { \"difficulty\": \"Easy\" }, { \"difficulty\": \"Normal\" } ]");

			GameConfigException e = Assert.Throws<GameConfigException>(() => GameConfig.Parse(json));
			Assert.That(e.Message, Does.Contain("Hard"));
		}

		[Test]
		public void Parse_UnknownBehaviourType_ThrowsSerializationException()
		{
			string json = BuildJson(enemies: "\"enemies\": [ { \"id\": \"chaser\", \"behaviour\": { \"type\": \"teleport\" } } ]");

			Assert.Throws<SerializationException>(() => GameConfig.Parse(json));
		}

		[Test]
		public void Parse_MissingRequiredValue_ThrowsSerializationException()
		{
			string json = BuildJson(player: "\"player\": { \"maxHealth\": 100, \"moveSpeed\": 7, \"fireRate\": 4, \"projectileSpeed\": 20 }");

			Assert.Throws<SerializationException>(() => GameConfig.Parse(json));
		}

		[Test]
		public void Parse_UnknownEnumValue_ThrowsSerializationException()
		{
			string json = BuildJson(difficulties: "\"difficulties\": [ { \"difficulty\": \"Easy\" }, { \"difficulty\": \"Normal\" }, { \"difficulty\": \"Nightmare\" } ]");

			Assert.Throws<SerializationException>(() => GameConfig.Parse(json));
		}

		[Test]
		public void Parse_MalformedJson_ThrowsJsonException()
		{
			Assert.Throws<JsonException>(() => GameConfig.Parse("{ \"player\": "));
		}

		[Test]
		public void StatUpgrade_UsesTheStatDisplayName()
		{
			string json = BuildJson(upgrades: "\"upgrades\": [ { \"type\": \"stat\", \"id\": \"a\", \"stat\": \"MoveSpeed\", \"amount\": 0.15 }, { \"type\": \"pierce\", \"id\": \"b\" }, { \"type\": \"multiShot\", \"id\": \"c\" } ]");
			UpgradeConfig upgrade = GameConfig.Parse(json).Upgrades[0];

			Assert.That(upgrade.Title, Is.EqualTo("Move speed"));
			Assert.That(upgrade.Description, Is.EqualTo("+15% move speed"));
		}
	}
}
