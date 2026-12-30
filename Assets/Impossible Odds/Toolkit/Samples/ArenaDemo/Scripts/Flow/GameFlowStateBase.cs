using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.StateMachines;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Base class of the game flow states. A state is a plain C# object, created and injected by the game flow,
	/// so it receives the services it needs instead of looking them up. It shows its UI panel while it's active.
	/// See Docs/StateMachines.md#states and Docs/DependencyInjection.md#custom-dependency-injection.
	/// </summary>
	[Injectable]
	public abstract class GameFlowStateBase : IState
	{
		[Inject]
		protected GameFlow flow = null;
		[Inject]
		protected UiRoot ui = null;
		[Inject]
		protected IGameCommands commands = null;

		/// <summary>
		/// The name of the UI panel shown while this state is active.
		/// </summary>
		protected abstract string PanelName
		{
			get;
		}

		protected bool IsActive
		{
			get;
			private set;
		}

		public virtual void Enter()
		{
			IsActive = true;
			ui.ShowPanel(PanelName);
			Refresh();
		}

		public virtual void Exit()
		{
			IsActive = false;
			ui.HidePanel(PanelName);
		}

		public virtual void Update()
		{ }

		/// <summary>
		/// Looks up the panel's elements and hooks up its buttons. Called once for each UI tree:
		/// after a live reload of the UXML, the elements are new, and the old ones are gone along with their handlers.
		/// A hidden panel can't be clicked, so the handlers stay hooked up while the state isn't active.
		/// </summary>
		protected abstract void BindUi(VisualElement panel);

		/// <summary>
		/// Fills the panel with the current values. Called when entering the state, and after a UI reload while active.
		/// </summary>
		protected virtual void Refresh()
		{ }

		/// <summary>
		/// Methods marked with Inject are called after the fields are injected. See Docs/DependencyInjection.md#injection.
		/// </summary>
		[Inject]
		protected void InitializeUi()
		{
			ui.onReloaded += OnUiReloaded;
			if (ui.IsReady)
			{
				OnUiReloaded(ui.Root);
			}
		}

		private void OnUiReloaded(VisualElement root)
		{
			BindUi(ui.GetPanel(PanelName));
			if (IsActive)
			{
				ui.ShowPanel(PanelName);
				Refresh();
			}
		}
	}
}
