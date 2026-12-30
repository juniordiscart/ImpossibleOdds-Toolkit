using System;
using System.Collections.Generic;
using ImpossibleOdds.DependencyInjection;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Edits the player's preferences. Save writes them to settings.xml, Cancel drops the changes.
	/// </summary>
	public class SettingsState : GameFlowStateBase
	{
		private static readonly Difficulty[] Difficulties = (Difficulty[])Enum.GetValues(typeof(Difficulty));

		[Inject]
		private ISettingsService settings = null;

		private DropdownField difficulty = null;
		private Slider masterVolume = null;
		private Slider sfxVolume = null;
		private Toggle showFps = null;
		private Toggle screenShake = null;
		private Label path = null;

		protected override string PanelName
		{
			get => UiNames.SettingsPanel;
		}

		public override void Update()
		{
			if (commands.Back)
			{
				OnCancel();
			}
		}

		protected override void BindUi(VisualElement panel)
		{
			difficulty = UiRoot.Find<DropdownField>(panel, UiNames.SettingsDifficulty);
			masterVolume = UiRoot.Find<Slider>(panel, UiNames.SettingsMasterVolume);
			sfxVolume = UiRoot.Find<Slider>(panel, UiNames.SettingsSfxVolume);
			showFps = UiRoot.Find<Toggle>(panel, UiNames.SettingsShowFps);
			screenShake = UiRoot.Find<Toggle>(panel, UiNames.SettingsScreenShake);
			path = UiRoot.Find<Label>(panel, UiNames.SettingsPath);

			// The dropdown shows the DisplayName of each difficulty instead of its code name.
			List<string> choices = new List<string>();
			foreach (Difficulty d in Difficulties)
			{
				choices.Add(d.DisplayName());
			}

			difficulty.choices = choices;

			UiRoot.Find<Button>(panel, UiNames.SettingsBack).clicked += OnSave;
			UiRoot.Find<Button>(panel, UiNames.SettingsCancel).clicked += OnCancel;
		}

		protected override void Refresh()
		{
			GameSettings values = settings.Settings;
			difficulty.index = Array.IndexOf(Difficulties, values.Difficulty);
			masterVolume.value = values.MasterVolume;
			sfxVolume.value = values.SfxVolume;
			showFps.value = values.ShowFps;
			screenShake.value = values.ScreenShake;
			path.text = $"Saved as XML to {settings.FilePath}";
		}

		private void OnSave()
		{
			GameSettings values = settings.Settings;
			if ((difficulty.index >= 0) && (difficulty.index < Difficulties.Length))
			{
				values.Difficulty = Difficulties[difficulty.index];
			}

			values.MasterVolume = masterVolume.value;
			values.SfxVolume = sfxVolume.value;
			values.ShowFps = showFps.value;
			values.ScreenShake = screenShake.value;
			settings.Save();

			flow.CloseSettings();
		}

		private void OnCancel()
		{
			flow.CloseSettings();
		}
	}
}
