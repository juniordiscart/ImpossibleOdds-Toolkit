namespace ImpossibleOdds.Settings
{
	using System;
	using System.Collections.Generic;
	using UnityEngine.UIElements;

	/// <summary>
	/// A setting that is a single scripting define symbol, displayed as a toggle with a description below it.
	/// </summary>
	public abstract class AbstractSingleSetting : IProjectSetting
	{
		protected readonly HashSet<string> loadedSymbols;
		protected bool isSet;

		public event Action Changed;

		public AbstractSingleSetting(HashSet<string> loadedSymbols)
		{
			this.loadedSymbols = loadedSymbols;
			isSet = loadedSymbols.Contains(Symbol);
		}

		public bool IsChanged => isSet != loadedSymbols.Contains(Symbol);

		public bool IsSet
		{
			get => isSet;
			set
			{
				if (isSet == value)
				{
					return;
				}

				isSet = value;
				Changed?.Invoke();
			}
		}

		public abstract string SettingName
		{
			get;
		}

		public abstract string Symbol
		{
			get;
		}

		public virtual IEnumerable<string> Keywords => new string[] { SettingName, ToggleLabel };

		/// <summary>
		/// The text displayed next to the toggle.
		/// </summary>
		protected abstract string ToggleLabel
		{
			get;
		}

		/// <summary>
		/// The text displayed below the toggle, describing the effect of the given state.
		/// </summary>
		protected abstract string GetDescription(bool isSet);

		public virtual VisualElement CreateUI()
		{
			VisualElement container = new VisualElement();
			Toggle toggle = new Toggle()
			{
				value = isSet,
				text = ProjectSettings.MarkChanged(ToggleLabel, IsChanged)
			};
			HelpBox description = new HelpBox(GetDescription(isSet), HelpBoxMessageType.None);
			// Keep the indentation of multi-line examples in the description.
			description.Q<Label>().style.whiteSpace = WhiteSpace.PreWrap;

			toggle.RegisterValueChangedCallback(evt =>
			{
				IsSet = evt.newValue;
				toggle.text = ProjectSettings.MarkChanged(ToggleLabel, IsChanged);
				description.text = GetDescription(isSet);
			});

			container.Add(toggle);
			container.Add(description);
			return container;
		}

		public virtual void ApplyChanges()
		{
			if (!IsChanged)
			{
				return;
			}

			switch (isSet)
			{
				case true when !loadedSymbols.Contains(Symbol):
					loadedSymbols.Add(Symbol);
					break;
				case false when loadedSymbols.Contains(Symbol):
					loadedSymbols.Remove(Symbol);
					break;
			}
		}
	}
}
