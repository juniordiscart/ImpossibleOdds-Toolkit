using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using ImpossibleOdds.StateMachines;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The F1 overlay. It shows the toolkit features behind the game while it runs:
	/// the live JSON configuration, the XML files, the state machines, the runnables and the dependency containers.
	/// </summary>
	[Injectable]
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public class UnderTheHood : IRunnable
	{
		private const float LiveRefreshInterval = 0.25f;
		private const int TransitionLogSize = 12;

		private enum Tab
		{
			Config,
			SavedData,
			StateMachines,
			Runnables,
			Dependencies
		}

		private static readonly Tab[] Tabs = (Tab[])Enum.GetValues(typeof(Tab));

		private static readonly Dictionary<Tab, string> TabTitles = new Dictionary<Tab, string>
		{
			{ Tab.Config, "Config (JSON)" },
			{ Tab.SavedData, "Saved data (XML)" },
			{ Tab.StateMachines, "State machines" },
			{ Tab.Runnables, "Runnables" },
			{ Tab.Dependencies, "Dependencies" },
		};

		private static readonly Dictionary<Tab, string> TabDescriptions = new Dictionary<Tab, string>
		{
			{ Tab.Config, "The live GameConfig, written back to JSON by the JsonProcessor. Edit game-config.json and press F5 to reload it. Export writes this text to an override file, which takes precedence from then on. See Docs/Json.md." },
			{ Tab.SavedData, "The settings are saved as XML attributes, the high scores as XML elements, both by the XmlProcessor. A damaged file is set aside and replaced by defaults. See Docs/Xml.md." },
			{ Tab.StateMachines, "The game flow is one StateMachine; every enemy has a small one of its own. Both are read here through the non-generic IStateMachine interface. See Docs/StateMachines.md." },
			{ Tab.Runnables, "Plain C# objects updated by a Runner instead of being MonoBehaviours. Pausing stops the gameplay runner only, so the menus and this overlay keep running. See Docs/Runnables.md." },
			{ Tab.Dependencies, "The bindings in the scene's container, and in the container of the current run, stacked on top of it. Each binding shows where in the code it was registered. See Docs/DependencyInjection.md." },
		};

		private readonly IReadOnlyDependencyContainer sceneContainer;
		private readonly Queue<string> transitionLog = new Queue<string>();
		private readonly Dictionary<Tab, Button> tabButtons = new Dictionary<Tab, Button>();
		private readonly StringBuilder text = new StringBuilder();

		[Inject]
		private UiRoot ui = null;
		[Inject]
		private GameFlow flow = null;
		[Inject]
		private IConfigService config = null;
		[Inject]
		private ISettingsService settings = null;
		[Inject]
		private IHighScoreService highScores = null;
		[Inject]
		private GameplayRunner gameplayRunner = null;
		[Inject]
		private IGameCommands commands = null;
		[Inject]
		private ConfigHotReload hotReload = null;

		private VisualElement panel = null;
		private Label description = null;
		private Label content = null;
		private Button reload = null;
		private Button export = null;
		private Button recorder = null;
		private Tab currentTab = Tab.Config;
		private bool isOpen = false;
		private float refreshTimeLeft = 0f;

		public bool IsOpen
		{
			get => isOpen;
		}

		/// <param name="sceneContainer">The scene's container, to list its bindings.</param>
		public UnderTheHood(IReadOnlyDependencyContainer sceneContainer)
		{
			sceneContainer.ThrowIfNull(nameof(sceneContainer));
			this.sceneContainer = sceneContainer;
		}

		[Inject]
		private void Initialize()
		{
			ui.onReloaded += OnUiReloaded;
			if (ui.IsReady)
			{
				OnUiReloaded(ui.Root);
			}

			// Events through the non-generic interface work without knowing the state key type.
			flow.StateMachine.onTransitionTriggered += OnFlowTransition;
			config.onConfigLoaded += OnConfigLoaded;
			settings.onSettingsChanged += OnSettingsChanged;
		}

		public void Toggle()
		{
			isOpen = !isOpen;
			panel.EnableInClassList(UiRoot.HiddenClass, !isOpen);
			if (isOpen)
			{
				ShowTab(currentTab);
			}
		}

		public void Update()
		{
			if (commands.ToggleOverlay)
			{
				Toggle();
			}

			if (!isOpen || !IsLiveTab(currentTab))
			{
				return;
			}

			refreshTimeLeft -= Time.unscaledDeltaTime;
			if (refreshTimeLeft <= 0f)
			{
				Refresh();
			}
		}

		private void OnUiReloaded(VisualElement root)
		{
			panel = ui.GetPanel(UiNames.HoodPanel);
			description = UiRoot.Find<Label>(panel, UiNames.HoodDescription);
			content = UiRoot.Find<Label>(panel, UiNames.HoodText);
			content.selection.isSelectable = true;
			reload = UiRoot.Find<Button>(panel, UiNames.HoodReload);
			export = UiRoot.Find<Button>(panel, UiNames.HoodExport);
			recorder = UiRoot.Find<Button>(panel, UiNames.HoodRecorder);

			reload.clicked += () => hotReload.Reload();
			export.clicked += OnExport;
			recorder.clicked += OnOpenRecorder;
			UiRoot.Find<Button>(panel, UiNames.HoodClose).clicked += Toggle;

			VisualElement tabs = UiRoot.Find<VisualElement>(panel, UiNames.HoodTabs);
			tabs.Clear();
			tabButtons.Clear();
			foreach (Tab tab in Tabs)
			{
				Button button = new Button(() => ShowTab(tab)) { text = TabTitles[tab] };
				button.AddToClassList("button");
				button.AddToClassList("hood__tab");
				tabs.Add(button);
				tabButtons.Add(tab, button);
			}

			panel.EnableInClassList(UiRoot.HiddenClass, !isOpen);
			if (isOpen)
			{
				ShowTab(currentTab);
			}
		}

		private void ShowTab(Tab tab)
		{
			currentTab = tab;
			foreach (KeyValuePair<Tab, Button> pair in tabButtons)
			{
				pair.Value.EnableInClassList("hood__tab--active", pair.Key == tab);
			}

			description.text = TabDescriptions[tab];
			reload.EnableInClassList(UiRoot.HiddenClass, tab != Tab.Config);
			export.EnableInClassList(UiRoot.HiddenClass, tab != Tab.Config);
			recorder.EnableInClassList(UiRoot.HiddenClass, (tab != Tab.Dependencies) || !Application.isEditor);
			Refresh();
		}

		private static bool IsLiveTab(Tab tab)
		{
			return (tab == Tab.StateMachines) || (tab == Tab.Runnables) || (tab == Tab.Dependencies);
		}

		private void Refresh()
		{
			refreshTimeLeft = LiveRefreshInterval;
			text.Clear();
			switch (currentTab)
			{
				case Tab.Config:
					WriteConfig();
					break;
				case Tab.SavedData:
					WriteSavedData();
					break;
				case Tab.StateMachines:
					WriteStateMachines();
					break;
				case Tab.Runnables:
					WriteRunnables();
					break;
				case Tab.Dependencies:
					WriteDependencies();
					break;
			}

			string newText = text.ToString();
			if (content.text != newText)
			{
				content.text = newText;
			}
		}

		private void WriteConfig()
		{
			text.AppendLine($"Read from: {config.Source}");
			text.AppendLine($"Override file: {config.OverridePath}{(File.Exists(config.OverridePath) ? "" : " (doesn't exist)")}");
			text.AppendLine();
			text.Append(config.SerializeCurrent());
		}

		private void WriteSavedData()
		{
			WriteXmlFile("Settings", settings.FilePath, settings.SerializeCurrent());
			text.AppendLine();
			WriteXmlFile("High scores", highScores.FilePath, highScores.SerializeCurrent());
		}

		private void WriteXmlFile(string title, string path, string inMemory)
		{
			string fileText = XmlFileStore.ReadText(path);
			text.AppendLine($"{title}: {path}");
			if (string.IsNullOrEmpty(fileText))
			{
				text.AppendLine("Not saved yet. This is what would be written:");
				text.AppendLine(inMemory);
			}
			else
			{
				text.AppendLine(fileText);
			}
		}

		private void WriteStateMachines()
		{
			IStateMachine flowMachine = flow.StateMachine;
			text.AppendLine($"Game flow: {flowMachine.CurrentState}");
			text.AppendLine();
			text.AppendLine("Recent transitions:");
			foreach (string entry in transitionLog.Reverse())
			{
				text.AppendLine($"  {entry}");
			}

			text.AppendLine();
			GameplayScope gameplay = flow.Gameplay;
			if (gameplay == null)
			{
				text.AppendLine("Enemies: no game running.");
				return;
			}

			IReadOnlyList<EnemyBrain> enemies = gameplay.Enemies.Active;
			text.AppendLine($"Enemies: {enemies.Count}");
			text.AppendLine("  By state:");
			foreach (IGrouping<object, EnemyBrain> group in enemies.GroupBy(e => e.StateMachine.CurrentState).OrderBy(g => g.Key.ToString()))
			{
				text.AppendLine($"    {group.Key}: {group.Count()}");
			}

			text.AppendLine("  By type:");
			foreach (IGrouping<string, EnemyBrain> group in enemies.GroupBy(e => e.Definition.Id).OrderBy(g => g.Key))
			{
				text.AppendLine($"    {group.Key}: {group.Count()}");
			}
		}

		private void WriteRunnables()
		{
			if (SceneRunner.Exists)
			{
				Runner sceneRunner = SceneRunner.Get;
				text.AppendLine($"Scene runner: always running, {RunnerCounts(sceneRunner)}");
				text.AppendLine($"  the game flow's StateMachine<{nameof(GameFlowState)}>, {nameof(UiRoot)} (toasts), {nameof(ConfigHotReload)} (F5), {nameof(UnderTheHood)} (this overlay)");
				text.AppendLine();
			}

			text.AppendLine($"Gameplay runner: {(gameplayRunner.IsRunning ? "running" : "paused")}, {RunnerCounts(gameplayRunner)}");
			GameplayScope gameplay = flow.Gameplay;
			if (gameplay == null)
			{
				text.AppendLine("  no game running");
				return;
			}

			text.AppendLine($"  Update: {nameof(PlayerController)}, {nameof(Weapon)}, {nameof(ProjectileSystem)} ({gameplay.Projectiles.ActiveCount} projectiles), {nameof(WaveSpawner)}, {nameof(ScoreService)}");
			text.AppendLine($"          and {gameplay.Enemies.Active.Count} x {nameof(EnemyBrain)}, each with its own state machine");
			text.AppendLine($"  LateUpdate: {nameof(CameraFollow)}");
		}

		private static string RunnerCounts(Runner runner)
		{
			return $"{runner.UpdateCount} in Update, {runner.FixedUpdateCount} in FixedUpdate, {runner.LateUpdateCount} in LateUpdate";
		}

		private void WriteDependencies()
		{
			GameplayScope gameplay = flow.Gameplay;
			if (gameplay != null)
			{
				CompositeDependencyContainer composite = (CompositeDependencyContainer)gameplay.Container;
				foreach (IReadOnlyDependencyContainer child in composite.ChildContainers)
				{
					if (child != sceneContainer)
					{
						WriteContainer(child);
					}
				}
			}
			else
			{
				text.AppendLine("Run container: no game running.");
				text.AppendLine();
			}

			WriteContainer(sceneContainer);
		}

		private void WriteContainer(IReadOnlyDependencyContainer container)
		{
			string name = string.IsNullOrEmpty(container.Name) ? "Scene" : container.Name;
			List<KeyValuePair<Type, IDependencyBinding>> bindings = container.OrderBy(b => b.Key.Name).ToList();
			text.AppendLine($"{name} container: {bindings.Count} bindings");
			foreach (KeyValuePair<Type, IDependencyBinding> binding in bindings)
			{
				string source = container.TryGetBindingOrigin(binding.Key, out BindingOrigin origin) ? origin.Source.ToString() : "unknown source";
				text.AppendLine($"  {binding.Key.Name}  <-  {BindingKind(binding.Value)}  ({source})");
			}

			text.AppendLine();
		}

		private static string BindingKind(IDependencyBinding binding)
		{
			string typeName = binding.GetType().Name;
			int genericMark = typeName.IndexOf('`');
			return (genericMark >= 0) ? typeName.Substring(0, genericMark) : typeName;
		}

		private void OnExport()
		{
			try
			{
				config.ExportCurrent();
				ui.ShowToast($"Exported to {config.OverridePath}. It's used instead of the built-in config from now on.");
			}
			catch (Exception e) when ((e is IOException) || (e is UnauthorizedAccessException))
			{
				ui.ShowToast($"Export failed: {e.Message}", true, 6f);
			}

			Refresh();
		}

		private void OnOpenRecorder()
		{
#if UNITY_EDITOR
			UnityEditor.EditorApplication.ExecuteMenuItem("Window/Impossible Odds/Injection Recorder");
#endif
		}

		private void OnFlowTransition(IStateTransition transition)
		{
			transitionLog.Enqueue($"{Time.realtimeSinceStartup,7:0.0}s  {transition.From} -> {transition.To}");
			while (transitionLog.Count > TransitionLogSize)
			{
				transitionLog.Dequeue();
			}
		}

		private void OnConfigLoaded(GameConfig loaded)
		{
			if (isOpen && (currentTab == Tab.Config))
			{
				Refresh();
			}
		}

		private void OnSettingsChanged(GameSettings changed)
		{
			if (isOpen && (currentTab == Tab.SavedData))
			{
				Refresh();
			}
		}
	}
}
