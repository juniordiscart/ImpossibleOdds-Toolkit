using System.Collections.Generic;
using ImpossibleOdds.DependencyInjection;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Between two waves: the player picks one of three random upgrades from the configuration,
	/// with the mouse or the number keys.
	/// </summary>
	public class WaveClearedState : GameFlowStateBase
	{
		public const int ChoiceCount = 3;

		[Inject]
		private IConfigService config = null;
		[Inject]
		private IAudioService audio = null;

		private readonly List<UpgradeConfig> candidates = new List<UpgradeConfig>();
		private readonly List<UpgradeConfig> choices = new List<UpgradeConfig>();
		private Label title = null;
		private VisualElement cards = null;

		protected override string PanelName
		{
			get => UiNames.WaveClearedPanel;
		}

		public override void Enter()
		{
			// The toolkit's Shuffle extension picks the choices. See Docs/CoreUtilities.md#shuffling.
			// They're picked here rather than in Refresh, so a UI reload doesn't reshuffle them.
			candidates.Clear();
			candidates.AddRange(config.Current.Upgrades);
			candidates.Shuffle();

			choices.Clear();
			for (int i = 0; (i < ChoiceCount) && (i < candidates.Count); ++i)
			{
				choices.Add(candidates[i]);
			}

			base.Enter();
		}

		public override void Exit()
		{
			cards.Clear();
			base.Exit();
		}

		public override void Update()
		{
			if (commands.TryGetChoice(choices.Count, out int choice))
			{
				OnPick(choices[choice]);
			}
		}

		protected override void BindUi(VisualElement panel)
		{
			title = UiRoot.Find<Label>(panel, UiNames.WaveClearedTitle);
			cards = UiRoot.Find<VisualElement>(panel, UiNames.WaveClearedChoices);
		}

		protected override void Refresh()
		{
			title.text = $"Wave {flow.Session.Wave} cleared!";

			cards.Clear();
			for (int i = 0; i < choices.Count; ++i)
			{
				UpgradeConfig upgrade = choices[i];
				Button card = new Button(() => OnPick(upgrade));
				card.AddToClassList("upgrade-card");
				card.Add(UiElements.Label((i + 1).ToString(), "upgrade-card__key"));
				card.Add(UiElements.Label(upgrade.Title, "upgrade-card__title"));
				card.Add(UiElements.Label(upgrade.Description, "upgrade-card__description"));
				cards.Add(card);
			}
		}

		private void OnPick(UpgradeConfig upgrade)
		{
			Log.Info($"Picked upgrade '{upgrade.Id}'.");
			flow.PickUpgrade(upgrade);
			audio.Play(SoundEffect.Upgrade);
		}
	}
}
