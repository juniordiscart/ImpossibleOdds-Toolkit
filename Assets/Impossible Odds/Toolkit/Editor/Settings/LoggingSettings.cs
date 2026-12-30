using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Settings
{
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: caches of type information, which only changes with a domain reload.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public class LoggingSettings : IProjectSetting
	{
		private static readonly string[] EditorLoggingLevelSymbols = new string[]
		{
			"IMPOSSIBLE_ODDS_LOGGING_EDITOR_INFO",
			"IMPOSSIBLE_ODDS_LOGGING_EDITOR_WARNING",
			"IMPOSSIBLE_ODDS_LOGGING_EDITOR_ERROR"
		};

		private static readonly string[] PlayerLoggingLevelSymbols = new string[]
		{
			"IMPOSSIBLE_ODDS_LOGGING_INFO",
			"IMPOSSIBLE_ODDS_LOGGING_WARNING",
			"IMPOSSIBLE_ODDS_LOGGING_ERROR"
		};

		/// <summary>
		/// Marks that the logging levels of a build target were set up. Without it, the absence of
		/// level symbols can't be told apart from the Exceptions level, which defines none of them.
		/// </summary>
		private const string LoggingConfiguredSymbol = "IMPOSSIBLE_ODDS_LOGGING_CONFIGURED";

		private static readonly string[] LoggingLevelNames = new string[]
		{
			"Information",
			"Warnings",
			"Errors",
			"Exceptions"
		};

		private static readonly string[] EditorLoggingLevelDescriptions = new string[]
		{
			"Info, warning, error and exception messages are logged in the editor's console.",
			"Warning, error and exception messages are logged in the editor's console. Info messages are suppressed.",
			"Error and exception messages are logged in the editor's console. Info and warning messages are suppressed.",
			"Exception messages are logged in the editor console. Info, warning and error messages are suppressed."
		};

		private static readonly string[] BuildLoggingLevelDescriptions = new string[]
		{
			"Info, warning, error and exception messages are logged in the player's log file.",
			"Warning, error and exception messages are logged in the player's log file. Info messages are suppressed.",
			"Error and exception messages are logged in the player's log file. Info and warning messages are suppressed.",
			"Exception messages are logged in the player's log file. Info, warning and error messages are suppressed."
		};


		[InitializeOnLoadMethod]
		private static void ApplyDefaultLogLevel()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				return;
			}

			BuildTargetGroup currentTargetGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
			if (currentTargetGroup == BuildTargetGroup.Unknown)
			{
				// No named build target exists for it, so there are no symbols to check.
				return;
			}

			NamedBuildTarget currentTarget = NamedBuildTarget.FromBuildTargetGroup(currentTargetGroup);
			PlayerSettings.GetScriptingDefineSymbols(currentTarget, out string[] projectSymbols);
			List<string> currentSymbols = new List<string>(projectSymbols);

			// Already set up: no level symbols then means the Exceptions level was chosen.
			if (currentSymbols.Contains(LoggingConfiguredSymbol))
			{
				return;
			}

			currentSymbols.Add(LoggingConfiguredSymbol);

			// Check the editor logging level
			if (!EditorLoggingLevelSymbols.Join(currentSymbols, key1 => key1, key2 => key2, (key1, key2) => key1).Any())
			{
				currentSymbols.Add(EditorLoggingLevelSymbols[0]);
			}

			// Check the player logging level
			if (!PlayerLoggingLevelSymbols.Join(currentSymbols, key1 => key1, key2 => key2, (key1, key2) => key1).Any())
			{
				currentSymbols.Add(PlayerLoggingLevelSymbols[0]);
			}

			PlayerSettings.SetScriptingDefineSymbols(currentTarget, currentSymbols.ToArray());
		}

		/// <summary>
		/// The console's internal flag for stripping methods marked with HideInCallstack (ConsoleWindow.ConsoleFlags.StripLoggingCallstack).
		/// </summary>
		private const int StripLoggingCallstackFlag = 1 << 14;
		private const string StripLoggingCallstackFieldName = "s_StripLoggingCallstack";

		private static readonly Type LogEntriesType = typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntries");
		private static readonly Type ConsoleWindowType = typeof(EditorWindow).Assembly.GetType("UnityEditor.ConsoleWindow");

		/// <summary>
		/// Whether the console's strip logging callstack option can be read and set on this version of Unity.
		/// </summary>
		private static bool IsStripLoggingCallstackSupported
		{
			get
			{
				return
					(LogEntriesType?.GetProperty("consoleFlags", BindingFlags.Public | BindingFlags.Static) != null) &&
					(LogEntriesType?.GetMethod("SetConsoleFlag", BindingFlags.Public | BindingFlags.Static) != null);
			}
		}

		/// <summary>
		/// Whether the console strips methods marked with HideInCallstack, such as those of Log, from its callstacks.
		/// </summary>
		private static bool IsStripLoggingCallstackEnabled
		{
			get
			{
				int flags = (int)LogEntriesType.GetProperty("consoleFlags", BindingFlags.Public | BindingFlags.Static).GetValue(null);
				return (flags & StripLoggingCallstackFlag) != 0;
			}
		}

		private static void SetStripLoggingCallstack(bool enabled)
		{
			// The flag is what the console stores in the editor's preferences.
			LogEntriesType.GetMethod("SetConsoleFlag", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { StripLoggingCallstackFlag, enabled });

			// The console window caches the flag and only reads it again after a domain reload.
			FieldInfo cachedField = ConsoleWindowType?.GetField(StripLoggingCallstackFieldName, BindingFlags.NonPublic | BindingFlags.Static);
			if ((cachedField != null) && (cachedField.FieldType == typeof(bool)))
			{
				cachedField.SetValue(null, enabled);
			}

			if (ConsoleWindowType != null)
			{
				foreach (UnityEngine.Object consoleWindow in UnityEngine.Resources.FindObjectsOfTypeAll(ConsoleWindowType))
				{
					((EditorWindow)consoleWindow).Repaint();
				}
			}
		}

		private const string EditorLevelLabel = "Editor logging level.";
		private const string StripCallstackLabel = "Strip logging callstack.";
		private const string PlayerLevelLabel = "Player logging level.";

		public event Action Changed;

		private readonly HashSet<string> loadedSymbols;

		private int currentBuildLogLevel = 0;
		private int currentEditorLogLevel = 0;

		public bool IsChanged => IsEditorSymbolChanged || IsBuildSymbolChanged || !loadedSymbols.Contains(LoggingConfiguredSymbol);

		public bool IsEditorSymbolChanged
		{
			get
			{
				if (currentEditorLogLevel < EditorLoggingLevelSymbols.Length)
				{
					return !loadedSymbols.Contains(EditorLoggingLevelSymbols[currentEditorLogLevel]);
				}

				return EditorLoggingLevelSymbols.Any(editorLoggingSymbol => loadedSymbols.Contains(editorLoggingSymbol));
			}
		}

		public bool IsBuildSymbolChanged
		{
			get
			{
				if (currentBuildLogLevel < PlayerLoggingLevelSymbols.Length)
				{
					return !loadedSymbols.Contains(PlayerLoggingLevelSymbols[currentBuildLogLevel]);
				}

				return PlayerLoggingLevelSymbols.Any(buildLoggingSymbol => loadedSymbols.Contains(buildLoggingSymbol));
			}
		}

		public string SettingName => "Logging Settings";

		public IEnumerable<string> Keywords => new string[] { SettingName, EditorLevelLabel, PlayerLevelLabel, StripCallstackLabel, "Log", "Callstack", "Console" }.Concat(LoggingLevelNames);

		public LoggingSettings(HashSet<string> loadedSymbols)
		{
			this.loadedSymbols = loadedSymbols;

			// Check current editor logging level
			for (; currentEditorLogLevel < EditorLoggingLevelSymbols.Length; ++currentEditorLogLevel)
			{
				if (loadedSymbols.Contains(EditorLoggingLevelSymbols[currentEditorLogLevel]))
				{
					break;
				}
			}

			// Check current build logging level
			for (; currentBuildLogLevel < PlayerLoggingLevelSymbols.Length; ++currentBuildLogLevel)
			{
				if (loadedSymbols.Contains(PlayerLoggingLevelSymbols[currentBuildLogLevel]))
				{
					break;
				}
			}

			// A build target that wasn't set up yet gets the default level once it is, so show that one.
			if (!loadedSymbols.Contains(LoggingConfiguredSymbol))
			{
				if (currentEditorLogLevel == EditorLoggingLevelSymbols.Length)
				{
					currentEditorLogLevel = 0;
				}

				if (currentBuildLogLevel == PlayerLoggingLevelSymbols.Length)
				{
					currentBuildLogLevel = 0;
				}
			}
		}

		public void ApplyChanges()
		{
			loadedSymbols.Add(LoggingConfiguredSymbol);

			// Remove any editor and player symbols first
			foreach (string editorLoggingSymbol in EditorLoggingLevelSymbols)
			{
				loadedSymbols.Remove(editorLoggingSymbol);
			}

			foreach (string buildLoggingSymbol in PlayerLoggingLevelSymbols)
			{
				loadedSymbols.Remove(buildLoggingSymbol);
			}

			// Add the selected symbols
			if (currentEditorLogLevel < EditorLoggingLevelSymbols.Length)
			{
				loadedSymbols.Add(EditorLoggingLevelSymbols[currentEditorLogLevel]);
			}

			if (currentBuildLogLevel < PlayerLoggingLevelSymbols.Length)
			{
				loadedSymbols.Add(PlayerLoggingLevelSymbols[currentBuildLogLevel]);
			}
		}

		public VisualElement CreateUI()
		{
			VisualElement container = new VisualElement();

			DropdownField editorLevelField = new DropdownField(ProjectSettings.MarkChanged(EditorLevelLabel, IsEditorSymbolChanged), new List<string>(LoggingLevelNames), currentEditorLogLevel);
			HelpBox editorLevelDescription = new HelpBox(EditorLoggingLevelDescriptions[currentEditorLogLevel], HelpBoxMessageType.None);
			editorLevelField.RegisterValueChangedCallback(evt =>
			{
				currentEditorLogLevel = editorLevelField.index;
				editorLevelField.label = ProjectSettings.MarkChanged(EditorLevelLabel, IsEditorSymbolChanged);
				editorLevelDescription.text = EditorLoggingLevelDescriptions[currentEditorLogLevel];
				Changed?.Invoke();
			});

			DropdownField playerLevelField = new DropdownField(ProjectSettings.MarkChanged(PlayerLevelLabel, IsBuildSymbolChanged), new List<string>(LoggingLevelNames), currentBuildLogLevel);
			HelpBox playerLevelDescription = new HelpBox(BuildLoggingLevelDescriptions[currentBuildLogLevel], HelpBoxMessageType.None);
			playerLevelField.style.marginTop = ProjectSettings.DefaultSettingSpacing;
			playerLevelField.RegisterValueChangedCallback(evt =>
			{
				currentBuildLogLevel = playerLevelField.index;
				playerLevelField.label = ProjectSettings.MarkChanged(PlayerLevelLabel, IsBuildSymbolChanged);
				playerLevelDescription.text = BuildLoggingLevelDescriptions[currentBuildLogLevel];
				Changed?.Invoke();
			});

			container.Add(editorLevelField);
			container.Add(editorLevelDescription);
			container.Add(playerLevelField);
			container.Add(playerLevelDescription);
			container.Add(CreateStripLoggingCallstackUI());
			return container;
		}

		private static VisualElement CreateStripLoggingCallstackUI()
		{
			VisualElement container = new VisualElement();
			container.style.marginTop = ProjectSettings.DefaultSettingSpacing;

			if (!IsStripLoggingCallstackSupported)
			{
				container.Add(new HelpBox("The console's strip logging callstack option could not be found in this version of Unity. Look for it in the Console window's menu instead.", HelpBoxMessageType.Warning));
				return container;
			}

			// Applied immediately: this is a personal preference of the Console window, not a setting of the project or target group.
			Toggle stripCallstackField = new Toggle(StripCallstackLabel);
			stripCallstackField.SetValueWithoutNotify(IsStripLoggingCallstackEnabled);
			stripCallstackField.RegisterValueChangedCallback(evt =>
			{
				SetStripLoggingCallstack(evt.newValue);
			});

			// The option can also be changed from the Console window while this panel is open.
			stripCallstackField.schedule.Execute(() =>
			{
				stripCallstackField.SetValueWithoutNotify(IsStripLoggingCallstackEnabled);
			}).Every(500);

			container.Add(stripCallstackField);
			container.Add(new HelpBox("Hides the methods of Log from the Console window's callstacks, so that double-clicking a message opens the code that logged it. This is the same option as in the Console window's menu: it applies immediately, is stored in your own editor preferences and is not shared with the project.", HelpBoxMessageType.None));
			return container;
		}
	}
}