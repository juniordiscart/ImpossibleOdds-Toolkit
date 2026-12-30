using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using ImpossibleOdds.StateMachines;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The game's top-level flow, from booting to the menus, playing and game over.
	///
	/// Some transitions trigger by themselves when their condition holds (wave cleared, player dead),
	/// others are triggered by the player through the UI. Both kinds live in the same state machine.
	/// See Docs/StateMachines.md.
	/// </summary>
	public class GameFlow
	{
		private readonly IReadOnlyDependencyContainer container;
		private readonly GameplayRunner gameplayRunner;
		private readonly StateMachine<GameFlowState> stateMachine = new StateMachine<GameFlowState>();

		// Transitions triggered by the player.
		private readonly StateTransition<GameFlowState> play = new StateTransition<GameFlowState>(GameFlowState.MainMenu, GameFlowState.Playing);
		private readonly StateTransition<GameFlowState> openSettings = new StateTransition<GameFlowState>(GameFlowState.MainMenu, GameFlowState.Settings);
		private readonly StateTransition<GameFlowState> closeSettings = new StateTransition<GameFlowState>(GameFlowState.Settings, GameFlowState.MainMenu);
		private readonly StateTransition<GameFlowState> pause = new StateTransition<GameFlowState>(GameFlowState.Playing, GameFlowState.Paused);
		private readonly StateTransition<GameFlowState> resume = new StateTransition<GameFlowState>(GameFlowState.Paused, GameFlowState.Playing);
		private readonly StateTransition<GameFlowState> quitToMenu = new StateTransition<GameFlowState>(GameFlowState.Paused, GameFlowState.MainMenu);
		private readonly StateTransition<GameFlowState> pickUpgrade = new StateTransition<GameFlowState>(GameFlowState.WaveCleared, GameFlowState.Playing);
		private readonly StateTransition<GameFlowState> enterHighScore = new StateTransition<GameFlowState>(GameFlowState.GameOver, GameFlowState.EnterHighScore);
		private readonly StateTransition<GameFlowState> skipHighScore = new StateTransition<GameFlowState>(GameFlowState.GameOver, GameFlowState.MainMenu);
		private readonly StateTransition<GameFlowState> submitHighScore = new StateTransition<GameFlowState>(GameFlowState.EnterHighScore, GameFlowState.MainMenu);

		/// <summary>
		/// The objects of the current run, or null while no game is being played.
		/// </summary>
		public GameplayScope Gameplay
		{
			get;
			private set;
		}

		/// <summary>
		/// The current run, or null while no game is being played.
		/// </summary>
		public GameSession Session
		{
			get => Gameplay?.Session;
		}

		public GameFlowState CurrentState
		{
			get => stateMachine.CurrentState;
		}

		/// <summary>
		/// The state machine through its non-generic interface, for tools that don't know the key type.
		/// See Docs/StateMachines.md#the-non-generic-interface.
		/// </summary>
		public IStateMachine StateMachine
		{
			get => stateMachine;
		}

		public GameFlow(IReadOnlyDependencyContainer container, GameplayRunner gameplayRunner)
		{
			container.ThrowIfNull(nameof(container));
			gameplayRunner.ThrowIfNull(nameof(gameplayRunner));

			this.container = container;
			this.gameplayRunner = gameplayRunner;
		}

		/// <summary>
		/// Builds the state machine and enters the boot state.
		/// </summary>
		public void Start()
		{
			// The states are created and injected from the scene's container, so they get their services
			// without the game flow having to pass them along.
			BootState boot = DependencyInjector.CreateAndInject<BootState>(container);
			stateMachine.AddState(GameFlowState.Boot, boot);
			stateMachine.AddState(GameFlowState.MainMenu, DependencyInjector.CreateAndInject<MainMenuState>(container));
			stateMachine.AddState(GameFlowState.Settings, DependencyInjector.CreateAndInject<SettingsState>(container));
			stateMachine.AddState(GameFlowState.Playing, DependencyInjector.CreateAndInject<PlayingState>(container));
			stateMachine.AddState(GameFlowState.Paused, DependencyInjector.CreateAndInject<PausedState>(container));
			stateMachine.AddState(GameFlowState.WaveCleared, DependencyInjector.CreateAndInject<WaveClearedState>(container));
			stateMachine.AddState(GameFlowState.GameOver, DependencyInjector.CreateAndInject<GameOverState>(container));
			stateMachine.AddState(GameFlowState.EnterHighScore, DependencyInjector.CreateAndInject<EnterHighScoreState>(container));

			// Transitions that trigger by themselves. When several can trigger in the same update,
			// the one added first wins: dying beats clearing the wave.
			stateMachine.AddTransition(new StateTransition<GameFlowState>(GameFlowState.Boot, GameFlowState.MainMenu, () => boot.IsReady));
			stateMachine.AddTransition(new StateTransition<GameFlowState>(GameFlowState.Playing, GameFlowState.GameOver, () => (Session != null) && Session.IsPlayerDead));
			stateMachine.AddTransition(new StateTransition<GameFlowState>(GameFlowState.Playing, GameFlowState.WaveCleared, () => (Session != null) && Session.IsWaveCleared));

			stateMachine.AddTransitions(new IStateTransition<GameFlowState>[]
			{
				play, openSettings, closeSettings, pause, resume, quitToMenu, pickUpgrade, enterHighScore, skipHighScore, submitHighScore
			});

			stateMachine.onStateChanged += OnStateChanged;

			// The state machine is a runnable itself. The scene runner keeps updating it while the
			// gameplay runner is paused. See Docs/StateMachines.md#transitions-and-updating.
			SceneRunner.Get.AddUpdate(stateMachine);
			stateMachine.MoveToState(GameFlowState.Boot);
		}

		/// <summary>
		/// Stops updating the state machine.
		/// </summary>
		public void Stop()
		{
			if (SceneRunner.Exists)
			{
				SceneRunner.Get.RemoveUpdate(stateMachine);
			}

			EndSession();
		}

		/// <summary>
		/// Starts a new run and moves to the playing state.
		/// </summary>
		public void StartGame(Difficulty difficulty)
		{
			EndSession();
			Gameplay = new GameplayScope(container, difficulty);
			Gameplay.StartWave();
			play.Trigger();
		}

		/// <summary>
		/// Ends the current run, if any, and removes everything it put in the scene.
		/// </summary>
		public void EndSession()
		{
			if (Gameplay != null)
			{
				Gameplay.Dispose();
				Gameplay = null;
			}
		}

		public void OpenSettings()
		{
			openSettings.Trigger();
		}

		public void CloseSettings()
		{
			closeSettings.Trigger();
		}

		public void Pause()
		{
			pause.Trigger();
		}

		public void Resume()
		{
			resume.Trigger();
		}

		public void QuitToMenu()
		{
			quitToMenu.Trigger();
		}

		/// <summary>
		/// Applies the upgrade, and starts the next wave.
		/// </summary>
		public void PickUpgrade(UpgradeConfig upgrade)
		{
			upgrade.ThrowIfNull(nameof(upgrade));

			Session.ApplyUpgrade(upgrade);
			Session.AdvanceWave();
			Gameplay.StartWave();
			pickUpgrade.Trigger();
		}

		public void ContinueAfterGameOver(bool hasHighScore)
		{
			if (hasHighScore)
			{
				enterHighScore.Trigger();
			}
			else
			{
				skipHighScore.Trigger();
			}
		}

		public void SubmitHighScore()
		{
			submitHighScore.Trigger();
		}

		private void OnStateChanged(GameFlowState state)
		{
			Log.Info($"Game flow moved to {state}.");
		}
	}
}
