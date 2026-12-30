using System.IO;
using ImpossibleOdds.DependencyInjection;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Binds every service of the demo in one place. It sits next to the SceneDependencyScope,
	/// which calls Install during Awake and injects the scene during Start.
	///
	/// Services are bound by interface where it makes sense (RegisterWithInterfaces), so that
	/// their users don't depend on a specific implementation.
	/// See Docs/DependencyInjection.md#scene-scope.
	///
	/// Note: this sample deliberately uses no global scope installers. A sample gets imported into
	/// other projects, where a global installer would run in their game as well.
	/// </summary>
	public class ArenaInstaller : MonoBehaviour, IDependencyScopeInstaller
	{
		/// <summary>
		/// The demo keeps its files in its own folder, apart from those of the project it's imported in.
		/// </summary>
		public const string DataFolderName = "ArenaDemo";

		[SerializeField, Tooltip("The built-in game configuration.")]
		private TextAsset gameConfig = null;
		[SerializeField]
		private PanelRenderer panelRenderer = null;
		[SerializeField]
		private GameplayRunner gameplayRunner = null;
		[SerializeField]
		private PrefabCatalog prefabCatalog = null;
		[SerializeField, Tooltip("Every material of the demo, adapted when the project uses URP or HDRP.")]
		private MaterialPalette materialPalette = null;
		[SerializeField, Tooltip("The camera that looks at the arena, also used to aim with the mouse.")]
		private Camera arenaCamera = null;
		[SerializeField, Min(5f), Tooltip("Half the length of a side of the arena's floor.")]
		private float arenaHalfSize = 14f;

		private PipelineMaterialAdapter materialAdapter = null;
		private SoundBank sounds = null;
		private AudioService audio = null;

		public static string DataDirectory
		{
			get => Path.Combine(Application.persistentDataPath, DataFolderName);
		}

		public void Install(IDependencyContainer container)
		{
			string dataDirectory = DataDirectory;

			ConfigService config = new ConfigService(gameConfig, Path.Combine(dataDirectory, ConfigService.OverrideFileName));
			container.RegisterWithInterfaces<ConfigService>(new InstanceBinding<ConfigService>(config));

			SettingsService settings = new SettingsService(dataDirectory);
			container.RegisterWithInterfaces<SettingsService>(new InstanceBinding<SettingsService>(settings));

			HighScoreService highScores = new HighScoreService(dataDirectory);
			container.RegisterWithInterfaces<HighScoreService>(new InstanceBinding<HighScoreService>(highScores));

			// The gameplay runner starts stopped: the playing state starts it.
			gameplayRunner.IsRunning = false;
			container.Register<GameplayRunner>(new InstanceBinding<GameplayRunner>(gameplayRunner));

			// Scene-wide gameplay resources. The objects of a single run are bound in a container of
			// their own, on top of this one, by the GameplayScope.
			container.Register<PrefabCatalog>(new InstanceBinding<PrefabCatalog>(prefabCatalog));
			materialAdapter = new PipelineMaterialAdapter(materialPalette);
			container.Register<PipelineMaterialAdapter>(new InstanceBinding<PipelineMaterialAdapter>(materialAdapter));
			container.Register<Camera>(new InstanceBinding<Camera>(arenaCamera));
			container.Register<ArenaBounds>(new InstanceBinding<ArenaBounds>(new ArenaBounds(arenaHalfSize)));

			UiRoot ui = new UiRoot(panelRenderer);
			container.Register<UiRoot>(new InstanceBinding<UiRoot>(ui));

			// The sound effects are generated when the scene starts. See SoundBank.
			sounds = new SoundBank();
			audio = new AudioService(sounds, settings, ui, transform);
			container.Register<IAudioService>(new InstanceBinding<IAudioService>(audio));

			// The tank only knows IPlayerInput, and the screens only IGameCommands. Which input system reads the
			// keyboard and mouse is decided here, once, and nothing else in the demo needs to know.
			// Bind another implementation here to swap the controls.
#if ARENA_DEMO_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
			InputSystemControls controls = new InputSystemControls(arenaCamera, ui);
#else
			InputManagerControls controls = new InputManagerControls(arenaCamera, ui);
#endif
			container.Register<IPlayerInput>(new InstanceBinding<IPlayerInput>(controls));
			container.Register<IGameCommands>(new InstanceBinding<IGameCommands>(controls));

			// A generator binding creates a new value each time it's injected, here an injected hot reload helper.
			// See Docs/DependencyInjection.md#bindings.
			container.Register<ConfigHotReload>(new GeneratorBinding<ConfigHotReload>(() => DependencyInjector.CreateAndInject<ConfigHotReload>(container)));

			// The game flow gets the container to create and inject its states when it starts.
			container.Register<GameFlow>(new InstanceBinding<GameFlow>(new GameFlow(container, gameplayRunner)));

			// The overlay lists the bindings of this container, so it gets the container itself.
			UnderTheHood underTheHood = new UnderTheHood(container);
			container.Register<UnderTheHood>(new InstanceBinding<UnderTheHood>(underTheHood));

			// The scope injects the scene's components, not the objects bound here. This one has dependencies
			// of its own, so it's injected now that every binding is in place.
			DependencyInjector.Inject(container, underTheHood);
		}

		private void OnDestroy()
		{
			materialAdapter.DisposeIfNotNull();
			audio.DisposeIfNotNull();
			sounds.DisposeIfNotNull();
		}
	}
}
