using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Settings
{
	public class DependencyInjectionSettings : IProjectSetting
	{
		private const string GlobalScopeInitializationDisabled = "IMPOSSIBLE_ODDS_DEPENDENCY_INJECTION_DISABLE_GLOBAL_SCOPE_INITIALIZATION";
		private const string GlobalDependencyInjectionDisabled = "IMPOSSIBLE_ODDS_DEPENDENCY_INJECTION_DISABLE_GLOBAL_AUTO_INJECT";

		private readonly AbstractSingleSetting[] settings;

		public event Action Changed;

		public DependencyInjectionSettings(HashSet<string> loadedSymbols)
		{
			settings = new AbstractSingleSetting[]
			{
				new GlobalScopeInitializationSetting(loadedSymbols),
				new GlobalScopeInjectionSetting(loadedSymbols)
			};

			foreach (AbstractSingleSetting setting in settings)
			{
				setting.Changed += () => Changed?.Invoke();
			}
		}

		public bool IsChanged => settings.Any(s => s.IsChanged);

		public string SettingName => "Dependency Injection Settings";

		public IEnumerable<string> Keywords => settings.SelectMany(s => s.Keywords).Distinct();

		public VisualElement CreateUI()
		{
			VisualElement container = new VisualElement();
			for (int i = 0; i < settings.Length; ++i)
			{
				VisualElement settingUI = settings[i].CreateUI();
				if (i > 0)
				{
					settingUI.style.marginTop = 10f;
				}

				container.Add(settingUI);
			}

			return container;
		}

		public void ApplyChanges()
		{
			foreach (AbstractSingleSetting setting in settings)
			{
				setting.ApplyChanges();
			}
		}

		private class GlobalScopeInitializationSetting : AbstractSingleSetting
		{
			public GlobalScopeInitializationSetting(HashSet<string> loadedSymbols)
				: base(loadedSymbols)
			{ }

			public override string SettingName => "Dependency Injection Settings";

			public override string Symbol => GlobalScopeInitializationDisabled;

			protected override string ToggleLabel => "Disable automatic initialization of the global dependency injection scope.";

			protected override string GetDescription(bool isSet)
			{
				return isSet ?
					"The global dependency injection scope is not created before the first scene is loaded. It is created when calling GlobalDependencyScope.Initialize(), or when accessing GlobalDependencyScope.GlobalScope for the first time." :
					"The global dependency injection scope is created before the first scene is loaded.";
			}
		}

		private class GlobalScopeInjectionSetting : AbstractSingleSetting
		{
			public GlobalScopeInjectionSetting(HashSet<string> loadedSymbols)
				: base(loadedSymbols)
			{ }

			public override string SettingName => "Dependency Injection Settings";

			public override string Symbol => GlobalDependencyInjectionDisabled;

			protected override string ToggleLabel => "Disable automatic injection of the global dependency injection scope.";

			protected override string GetDescription(bool isSet)
			{
				return isSet ?
					"The global dependency injection scope will not be injected automatically." :
					"The global dependency injection scope will be injected for each newly loaded scene.";
			}
		}
	}
}
