namespace ImpossibleOdds.Settings
{
	using System;
	using System.Collections.Generic;
	using UnityEngine.UIElements;

	public interface IProjectSetting
	{
		/// <summary>
		/// Invoked when the user changes a value of this setting in the settings panel.
		/// </summary>
		event Action Changed;

		bool IsChanged
		{
			get;
		}

		string SettingName
		{
			get;
		}

		/// <summary>
		/// Words that make the Impossible Odds page show up when searching in the Project Settings window.
		/// </summary>
		IEnumerable<string> Keywords
		{
			get;
		}

		/// <summary>
		/// Create the controls of this setting. The setting's name is displayed above it by the settings panel.
		/// </summary>
		VisualElement CreateUI();

		void ApplyChanges();
	}
}
