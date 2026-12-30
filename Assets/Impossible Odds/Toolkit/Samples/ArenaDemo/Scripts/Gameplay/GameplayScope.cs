using System;
using ImpossibleOdds.DependencyInjection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Everything that exists for one run only: the player's tank, its gun, the projectiles, the enemies and the waves.
	///
	/// A run gets a container of its own, stacked on top of the scene's container in a composite container.
	/// Objects created during the run, such as enemy brains, are injected from the composite one,
	/// so they get both the run's objects and the scene's services. When the run ends, the run's container
	/// is simply dropped. See Docs/DependencyInjection.md#composite-containers.
	/// </summary>
	public class GameplayScope : IDisposable
	{
		private readonly DependencyContainer runContainer = new DependencyContainer("Run");
		private readonly CompositeDependencyContainer container;
		private readonly GameplayRunner runner;
		private readonly GameObject root;
		private readonly PlayerAvatar avatar;
		private readonly PlayerProjectilePool playerProjectilePool;
		private readonly EnemyProjectilePool enemyProjectilePool;
		private readonly EnemyPool enemyPool;
		private bool isDisposed = false;

		public GameSession Session
		{
			get;
		}

		public PlayerController Player
		{
			get;
		}

		public Weapon Weapon
		{
			get;
		}

		public ProjectileSystem Projectiles
		{
			get;
		}

		public EnemyDirector Enemies
		{
			get;
		}

		public WaveSpawner Waves
		{
			get;
		}

		public ScoreService Score
		{
			get;
		}

		public CameraFollow Camera
		{
			get;
		}

		/// <summary>
		/// The container of the run, on top of the scene's container.
		/// </summary>
		public IReadOnlyDependencyContainer Container
		{
			get => container;
		}

		public GameplayScope(IReadOnlyDependencyContainer sceneContainer, Difficulty difficulty)
		{
			sceneContainer.ThrowIfNull(nameof(sceneContainer));

			container = new CompositeDependencyContainer(runContainer, sceneContainer)
			{
				Name = "Run + Scene"
			};

			GameConfig config = Resolve<IConfigService>().Current;
			PrefabCatalog prefabs = Resolve<PrefabCatalog>();
			runner = Resolve<GameplayRunner>();

			Session = new GameSession(difficulty, config.GetDifficulty(difficulty), new PlayerStats(config.Player));

			// The run's objects in the scene go under one root, so they're easy to clean up.
			root = new GameObject("Run");
			Transform projectileRoot = new GameObject("Projectiles").transform;
			projectileRoot.SetParent(root.transform);
			Transform enemyRoot = new GameObject("Enemies").transform;
			enemyRoot.SetParent(root.transform);

			avatar = Object.Instantiate(prefabs.Player, Vector3.zero, Quaternion.identity, root.transform);
			playerProjectilePool = new PlayerProjectilePool(prefabs.PlayerProjectile, projectileRoot, container);
			enemyProjectilePool = new EnemyProjectilePool(prefabs.EnemyProjectile, projectileRoot, container);
			enemyPool = new EnemyPool(prefabs, enemyRoot, container);

			// The run's systems are created first and bound next, before any of them gets injected:
			// several of them depend on each other, e.g. the projectiles hit enemies and enemies fire projectiles.
			Player = new PlayerController();
			Weapon = new Weapon();
			Projectiles = new ProjectileSystem();
			Enemies = new EnemyDirector(container);
			Waves = new WaveSpawner();
			Score = new ScoreService();
			Camera = new CameraFollow();

			Bind(Session);
			Bind(avatar);
			Bind(playerProjectilePool);
			Bind(enemyProjectilePool);
			Bind(enemyPool);
			Bind(Player);
			Bind(Weapon);
			Bind(Projectiles);
			Bind(Enemies);
			Bind(Waves);
			Bind(Score);
			Bind(Camera);

			DependencyInjector.InjectAll(container, Player, Weapon, Projectiles, Enemies, Waves, Score, Camera);
			avatar.gameObject.Inject(container, true);

			// The order the runner updates them in: move the player, fire, move projectiles,
			// spawn enemies. Enemy brains are added as they spawn, and so update after these.
			runner.AddUpdate(Player);
			runner.AddUpdate(Weapon);
			runner.AddUpdate(Projectiles);
			runner.AddUpdate(Waves);
			runner.AddUpdate(Score);
			runner.AddLateUpdate(Camera);
		}

		/// <summary>
		/// Starts the current wave of the session.
		/// </summary>
		public void StartWave()
		{
			Projectiles.Clear();
			Waves.StartWave(Session.Wave);
		}

		public void Dispose()
		{
			if (isDisposed)
			{
				return;
			}

			isDisposed = true;

			if (runner != null)
			{
				runner.RemoveUpdate(Player);
				runner.RemoveUpdate(Weapon);
				runner.RemoveUpdate(Projectiles);
				runner.RemoveUpdate(Waves);
				runner.RemoveUpdate(Score);
				runner.RemoveLateUpdate(Camera);
			}

			Enemies.ReleaseAll();
			Projectiles.Clear();
			Camera.Reset();

			playerProjectilePool.Clear();
			enemyProjectilePool.Clear();
			enemyPool.Clear();

			if (root != null)
			{
				Object.Destroy(root);
			}
		}

		private T Resolve<T>()
		{
			IDependencyBinding binding = container.GetBinding<T>();
			if (binding == null)
			{
				throw new InvalidOperationException($"No binding for {typeof(T).Name} found. Check the scene's installer.");
			}

			return (T)binding.GetInstance();
		}

		private void Bind<T>(T instance)
		{
			runContainer.Register<T>(new InstanceBinding<T>(instance));
		}
	}
}
