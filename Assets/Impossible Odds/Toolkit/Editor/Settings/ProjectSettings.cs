using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Settings
{
	public class ProjectSettings : SettingsProvider
	{
		[SettingsProvider]
		public static SettingsProvider CreateProvider()
		{
			return new ProjectSettings();
		}

		public static HashSet<string> GetProjectSymbols(BuildTargetGroup targetGroup)
		{
			PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(targetGroup), out string[] symbols);
			return new HashSet<string>(symbols);
		}

		/// <summary>
		/// Appends an asterisk to the label when its value differs from what is applied to the project.
		/// </summary>
		public static string MarkChanged(string label, bool isChanged)
		{
			return isChanged ? $"{label}*" : label;
		}

		/// <summary>
		/// The build target groups that can hold scripting define symbols, without obsolete or unknown ones.
		/// </summary>
		private static List<BuildTargetGroup> GetSupportedTargetGroups()
		{
			List<BuildTargetGroup> groups = new List<BuildTargetGroup>();
			foreach (FieldInfo field in typeof(BuildTargetGroup).GetFields(BindingFlags.Public | BindingFlags.Static))
			{
				if (field.IsDefined(typeof(ObsoleteAttribute), false))
				{
					continue;
				}

				BuildTargetGroup group = (BuildTargetGroup)field.GetValue(null);
				if ((group == BuildTargetGroup.Unknown) || groups.Contains(group))
				{
					continue;
				}

				try
				{
					NamedBuildTarget.FromBuildTargetGroup(group);
					groups.Add(group);
				}
				catch (ArgumentException)
				{
					// Not a group that scripting define symbols can be set for.
				}
			}

			return groups;
		}

		public const float DefaultSettingSpacing = 20f;
		private const string ProjectSettingsPath = "Project/Impossible Odds";

		private readonly List<BuildTargetGroup> targetGroups = null;
		private BuildTargetGroup loadedSettingsGroup = BuildTargetGroup.Unknown;
		private HashSet<string> currentSymbols = null;
		private List<IProjectSetting> settings = null;

		private VisualElement settingsContainer = null;
		private Button applyButton = null;

		public ProjectSettings()
		: base(ProjectSettingsPath, SettingsScope.Project)
		{
			targetGroups = GetSupportedTargetGroups();
			loadedSettingsGroup = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
			if (!targetGroups.Contains(loadedSettingsGroup))
			{
				loadedSettingsGroup = BuildTargetGroup.Standalone;
			}

			LoadSettingsForGroup(loadedSettingsGroup);
			keywords = new HashSet<string>(settings.SelectMany(setting => setting.Keywords));
		}

		public override void OnActivate(string searchContext, VisualElement rootElement)
		{
			// The symbols may have been changed elsewhere since the panel was last shown.
			LoadSettingsForGroup(loadedSettingsGroup);

			ScrollView scrollView = new ScrollView(ScrollViewMode.Vertical);
			scrollView.style.flexGrow = 1f;
			scrollView.contentContainer.style.paddingLeft = 10f;
			scrollView.contentContainer.style.paddingRight = 10f;
			scrollView.contentContainer.style.paddingBottom = 10f;
			rootElement.Add(scrollView);

			Label title = new Label("Impossible Odds");
			title.style.fontSize = 19f;
			title.style.unityFontStyleAndWeight = FontStyle.Bold;
			title.style.marginTop = 1f;
			title.style.marginBottom = 10f;
			scrollView.Add(title);

			PopupField<BuildTargetGroup> targetGroupField = new PopupField<BuildTargetGroup>("Target group", targetGroups, loadedSettingsGroup);
			targetGroupField.RegisterValueChangedCallback(evt =>
			{
				LoadSettingsForGroup(evt.newValue);
				RebuildSettings();
			});
			scrollView.Add(targetGroupField);
			scrollView.Add(new HelpBox("These settings all apply for the selected build target. Please review these settings per desired platform.", HelpBoxMessageType.None));

			settingsContainer = new VisualElement();
			scrollView.Add(settingsContainer);

			applyButton = new Button(ApplySettings)
			{
				text = "Apply"
			};
			applyButton.style.width = 150f;
			applyButton.style.marginTop = DefaultSettingSpacing * 1.5f;
			applyButton.style.marginLeft = 0f;
			scrollView.Add(applyButton);

			RebuildSettings();
		}

		public override void OnDeactivate()
		{
			settingsContainer = null;
			applyButton = null;
		}

		private void RebuildSettings()
		{
			settingsContainer.Clear();
			foreach (IProjectSetting setting in settings)
			{
				VisualElement section = new VisualElement();
				section.style.marginTop = DefaultSettingSpacing;

				Label header = new Label(setting.SettingName);
				header.style.unityFontStyleAndWeight = FontStyle.Bold;
				header.style.marginBottom = 2f;
				section.Add(header);
				section.Add(setting.CreateUI());

				setting.Changed += UpdateApplyButton;
				settingsContainer.Add(section);
			}

			UpdateApplyButton();
		}

		private void UpdateApplyButton()
		{
			applyButton?.SetEnabled(settings.Any(setting => setting.IsChanged));
		}

		private void LoadSettingsForGroup(BuildTargetGroup targetGroup)
		{
			currentSymbols = GetProjectSymbols(targetGroup);

			settings = new List<IProjectSetting>()
			{
				new LoggingSettings(currentSymbols),
				new DependencyInjectionSettings(currentSymbols),
				new JsonProjectSettings(currentSymbols),
				new XmlProjectSettings(currentSymbols),
			};

			loadedSettingsGroup = targetGroup;
		}

		private void ApplySettings()
		{
			foreach (IProjectSetting setting in settings)
			{
				setting.ApplyChanges();
			}

			// Apply these to the project for the current group
			PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(loadedSettingsGroup), currentSymbols.ToArray());

			// Reload, so the change markers reflect what is now applied.
			LoadSettingsForGroup(loadedSettingsGroup);
			RebuildSettings();
		}
	}
}
