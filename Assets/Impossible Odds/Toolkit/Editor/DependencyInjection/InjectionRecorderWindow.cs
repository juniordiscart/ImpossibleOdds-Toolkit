using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using MultiColumnHeader = UnityEditor.IMGUI.Controls.MultiColumnHeader;
using MultiColumnHeaderState = UnityEditor.IMGUI.Controls.MultiColumnHeaderState;
using SearchField = UnityEditor.IMGUI.Controls.SearchField;
#if UNITY_6000_3_OR_NEWER
using TreeViewState = UnityEditor.IMGUI.Controls.TreeViewState<int>;
#else
using TreeViewState = UnityEditor.IMGUI.Controls.TreeViewState;
#endif

namespace ImpossibleOdds.DependencyInjection.Editor
{
	/// <summary>
	/// Shows the injections recorded by the <see cref="InjectionRecorderSession"/>: one row per injected object,
	/// with the members it received, where each value came from, and which members were left empty and why.
	/// </summary>
	public class InjectionRecorderWindow : EditorWindow
	{
		private const float SplitterHeight = 4f;
		private const float MinDetailsHeight = 60f;
		private const float MinListHeight = 60f;

		[SerializeField]
		private TreeViewState treeViewState = null;
		[SerializeField]
		private MultiColumnHeaderState headerState = null;
		[SerializeField]
		private bool showInjected = true;
		[SerializeField]
		private bool showMissing = true;
		[SerializeField]
		private bool showDefaulted = true;
		[SerializeField]
		private bool showOtherSkips = true;
		[SerializeField]
		private bool problemsOnly = false;
		[SerializeField]
		private bool selectionOnly = false;
		[SerializeField]
		private float detailsHeight = 160f;

		private InjectionRecordTreeView treeView = null;
		private SearchField searchField = null;
		private RecordingInjectionTracer shownRecorder = null;
		private int shownVersion = -1;
		private bool draggingSplitter = false;
		private Vector2 detailsScroll = Vector2.zero;
		private GUIStyle emptyListStyle = null;

		[MenuItem("Window/Impossible Odds/Injection Recorder")]
		public static void Open()
		{
			GetWindow<InjectionRecorderWindow>("Injection Recorder");
		}

		private void OnEnable()
		{
			titleContent = new GUIContent("Injection Recorder");

			if (treeViewState == null)
			{
				treeViewState = new TreeViewState();
			}

			// Keep the column widths and visibility the user chose, as long as the columns themselves didn't change.
			MultiColumnHeaderState newHeaderState = InjectionRecordTreeView.CreateHeaderState();
			if (MultiColumnHeaderState.CanOverwriteSerializedFields(headerState, newHeaderState))
			{
				MultiColumnHeaderState.OverwriteSerializedFields(headerState, newHeaderState);
			}

			headerState = newHeaderState;

			MultiColumnHeader header = new MultiColumnHeader(headerState);
			treeView = new InjectionRecordTreeView(treeViewState, header);
			treeView.RecordActivated += ActivateRecord;
			treeView.RecordContextClicked += ShowRecordContextMenu;
			ApplyFilters();

			searchField = new SearchField();
			searchField.downOrUpArrowKeyPressed += treeView.SetFocusAndEnsureSelectedItem;

			shownRecorder = null;
			shownVersion = -1;
			Selection.selectionChanged += OnSelectionChanged;
		}

		private void OnDisable()
		{
			Selection.selectionChanged -= OnSelectionChanged;
		}

		private void OnSelectionChanged()
		{
			if (selectionOnly)
			{
				treeView.Reload();
				Repaint();
			}
		}

		private void OnInspectorUpdate()
		{
			// Polled about 10 times per second: injections can happen on any thread, so the window doesn't subscribe to them.
			RecordingInjectionTracer recorder = InjectionRecorderSession.Recorder;
			if ((recorder != shownRecorder) || ((recorder != null) && (recorder.Version != shownVersion)))
			{
				Repaint();
			}
		}

		private void OnGUI()
		{
			RefreshRecords();
			DrawToolbar();
			DrawNotices();

			Rect treeRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
			treeView.OnGUI(treeRect);
			DrawEmptyMessage(treeRect);

			DrawSplitter();
			DrawDetails();
			DrawStatusBar();
		}

		private void RefreshRecords()
		{
			RecordingInjectionTracer recorder = InjectionRecorderSession.Recorder;
			int version = (recorder != null) ? recorder.Version : -1;
			if ((recorder == shownRecorder) && (version == shownVersion))
			{
				return;
			}

			shownRecorder = recorder;
			shownVersion = version;
			treeView.SetRecords(recorder?.GetRecords());
		}

		private void ApplyFilters()
		{
			treeView.ShowInjected = showInjected;
			treeView.ShowMissing = showMissing;
			treeView.ShowDefaulted = showDefaulted;
			treeView.ShowOtherSkips = showOtherSkips;
			treeView.ProblemsOnly = problemsOnly;
			treeView.SelectionOnly = selectionOnly;
			treeView.Reload();
		}

		#region Toolbar and notices
		private void DrawToolbar()
		{
			EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

			bool recording = InjectionRecorderSession.IsRecording;
			GUIContent recordContent = new GUIContent(recording ? "\u25CF Recording" : "\u25CB Record", recording ? "Stop recording injections." : "Record injections, also after entering Play Mode.");
			if (GUILayout.Toggle(recording, recordContent, EditorStyles.toolbarButton, GUILayout.Width(90f)) != recording)
			{
				if (recording)
				{
					InjectionRecorderSession.StopRecording();
				}
				else
				{
					InjectionRecorderSession.StartRecording();
				}
			}

			using (new EditorGUI.DisabledScope(InjectionRecorderSession.Recorder == null))
			{
				if (GUILayout.Button("Clear", EditorStyles.toolbarButton))
				{
					InjectionRecorderSession.Recorder.Clear();
				}
			}

			GUILayout.Space(8f);

			EditorGUI.BeginChangeCheck();
			showInjected = GUILayout.Toggle(showInjected, new GUIContent("Injected", "Show fields, properties and parameters that got a value."), EditorStyles.toolbarButton);
			showMissing = GUILayout.Toggle(showMissing, new GUIContent("Missing", "Show members without a binding in the container."), EditorStyles.toolbarButton);
			showDefaulted = GUILayout.Toggle(showDefaulted, new GUIContent("Defaulted", "Show parameters that got a default value because there was no binding."), EditorStyles.toolbarButton);
			showOtherSkips = GUILayout.Toggle(showOtherSkips, new GUIContent("Other skips", "Show members skipped for another reason than a missing binding."), EditorStyles.toolbarButton);
			GUILayout.Space(8f);
			problemsOnly = GUILayout.Toggle(problemsOnly, new GUIContent("Problems only", "Only show missing bindings, and parameters without a binding nor a declared default value."), EditorStyles.toolbarButton);
			selectionOnly = GUILayout.Toggle(selectionOnly, new GUIContent("Selection only", "Only show injections of the selected GameObjects and their components."), EditorStyles.toolbarButton);
			if (EditorGUI.EndChangeCheck())
			{
				ApplyFilters();
			}

			GUILayout.FlexibleSpace();
			treeView.searchString = searchField.OnToolbarGUI(treeView.searchString, GUILayout.MaxWidth(250f));

			if (GUILayout.Button("Options", EditorStyles.toolbarDropDown))
			{
				ShowOptionsMenu();
			}

			EditorGUILayout.EndHorizontal();
		}

		private void ShowOptionsMenu()
		{
			GenericMenu menu = new GenericMenu();
			menu.AddItem(new GUIContent("Clear on Play"), InjectionRecorderSession.ClearOnPlay, () => InjectionRecorderSession.ClearOnPlay = !InjectionRecorderSession.ClearOnPlay);
			menu.AddItem(new GUIContent("Record Injection Id Mismatches"), InjectionRecorderSession.RecordInjectionIdMismatches, () => InjectionRecorderSession.RecordInjectionIdMismatches = !InjectionRecorderSession.RecordInjectionIdMismatches);
			menu.AddSeparator(string.Empty);
			menu.AddItem(new GUIContent("Expand All"), false, () => treeView.ExpandAll());
			menu.AddItem(new GUIContent("Collapse All"), false, () => treeView.CollapseAll());
			menu.AddItem(new GUIContent("Reset Sorting"), false, () => treeView.multiColumnHeader.sortedColumnIndex = -1);
			menu.ShowAsContext();
		}

		private void DrawNotices()
		{
			if (InjectionRecorderSession.IsRecording && !InjectionRecorderSession.IsAttached)
			{
				EditorGUILayout.BeginHorizontal();
				EditorGUILayout.HelpBox("Other code replaced DependencyInjector.Tracer, so injections are not being recorded. Re-attach to record next to that tracer.", MessageType.Warning);
				if (GUILayout.Button("Re-attach", GUILayout.Width(80f), GUILayout.ExpandHeight(true)))
				{
					InjectionRecorderSession.Attach();
				}

				EditorGUILayout.EndHorizontal();
			}
		}

		private void DrawEmptyMessage(Rect treeRect)
		{
			if ((Event.current.type != EventType.Repaint) || (treeView.VisibleRowCount > 0))
			{
				return;
			}

			if (emptyListStyle == null)
			{
				emptyListStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
				{
					wordWrap = true
				};
			}

			string message;
			if (treeView.hasSearch || treeView.IsEverythingFiltered)
			{
				message = "No recorded injections pass the current filters.";
			}
			else if (InjectionRecorderSession.IsRecording)
			{
				message = "No injections recorded yet. Enter Play Mode or run an injection.";
			}
			else
			{
				message = "Press Record, then enter Play Mode or run an injection.";
			}

			// Below the column header.
			Rect messageRect = new Rect(treeRect.x, treeRect.y + treeView.multiColumnHeader.height, treeRect.width, treeRect.height - treeView.multiColumnHeader.height);
			GUI.Label(messageRect, message, emptyListStyle);
		}
		#endregion

		#region Actions
		/// <summary>
		/// Double-click or Enter: a group selects its target, a record opens the place where its binding was registered.
		/// </summary>
		private void ActivateRecord(InjectionRecord record)
		{
			if (record.Kind == InjectionRecordKind.InjectionStarted)
			{
				if (record.Target is UnityEngine.Object target && (target != null))
				{
					SelectObject(target);
				}
				else
				{
					int id = unchecked((int)record.Sequence);
					treeView.SetExpanded(id, !treeView.IsExpanded(id));
				}
			}
			else if (CanOpenSource(record))
			{
				OpenSource(record);
			}
		}

		private void ShowRecordContextMenu(InjectionRecord record)
		{
			GenericMenu menu = new GenericMenu();
			UnityEngine.Object target = record.Target as UnityEngine.Object;

			if (target != null)
			{
				menu.AddItem(new GUIContent("Select Target"), false, () => SelectObject(target));
			}
			else
			{
				menu.AddDisabledItem(new GUIContent("Select Target"));
			}

			UnityEngine.Object value = record.UnityValue;
			if (value != null)
			{
				menu.AddItem(new GUIContent("Select Value"), false, () => SelectObject(value));
			}

			if (CanOpenSource(record))
			{
				menu.AddItem(new GUIContent("Open Registration Site"), false, () => OpenSource(record));
			}
			else
			{
				menu.AddDisabledItem(new GUIContent("Open Registration Site"));
			}

			menu.AddItem(new GUIContent("Search for This Target"), false, () => treeView.searchString = record.TargetLabel);
			menu.ShowAsContext();
		}

		private static void SelectObject(UnityEngine.Object obj)
		{
			if (obj == null)
			{
				return;
			}

			Selection.activeObject = (obj is Component component) ? component.gameObject : obj;
			EditorGUIUtility.PingObject(obj);
		}

		private static bool CanOpenSource(InjectionRecord record)
		{
			return record.Source.IsKnown && File.Exists(record.Source.FilePath);
		}

		private static void OpenSource(InjectionRecord record)
		{
			InternalEditorUtility.OpenFileAtLineExternal(record.Source.FilePath, record.Source.LineNumber);
		}
		#endregion

		#region Details
		private void DrawSplitter()
		{
			Rect splitterRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.ExpandWidth(true), GUILayout.Height(SplitterHeight));
			EditorGUIUtility.AddCursorRect(splitterRect, MouseCursor.ResizeVertical);

			Event current = Event.current;
			switch (current.type)
			{
				case EventType.Repaint:
					EditorGUI.DrawRect(new Rect(splitterRect.x, splitterRect.center.y - 0.5f, splitterRect.width, 1f), EditorGUIUtility.isProSkin ? new Color(0.1f, 0.1f, 0.1f) : new Color(0.6f, 0.6f, 0.6f));
					break;
				case EventType.MouseDown:
					if (splitterRect.Contains(current.mousePosition))
					{
						draggingSplitter = true;
						current.Use();
					}
					break;
				case EventType.MouseDrag:
					if (draggingSplitter)
					{
						float maxDetailsHeight = Mathf.Max(MinDetailsHeight, position.height - MinListHeight - 60f);
						detailsHeight = Mathf.Clamp(detailsHeight - current.delta.y, MinDetailsHeight, maxDetailsHeight);
						current.Use();
						Repaint();
					}
					break;
				case EventType.MouseUp:
					if (draggingSplitter)
					{
						draggingSplitter = false;
						current.Use();
					}
					break;
			}
		}

		private void DrawDetails()
		{
			detailsScroll = EditorGUILayout.BeginScrollView(detailsScroll, GUILayout.Height(detailsHeight));

			InjectionRecordItem item = treeView.GetSelectedItem();
			if (item == null)
			{
				EditorGUILayout.LabelField("Select a row to see its details. Double-click an injected object to select it, or a member to open where its binding was registered.", EditorStyles.wordWrappedMiniLabel);
				EditorGUILayout.EndScrollView();
				return;
			}

			InjectionRecord record = item.Record;
			EditorGUILayout.BeginHorizontal();
			EditorGUILayout.BeginVertical();

			if (item.IsGroup)
			{
				DetailField("Target", record.TargetLabel);
				DetailField("Type", record.TargetType?.FullName);
				if (record.IsStaticInjection)
				{
					DetailField("Injection", "Static members");
				}

				DetailField("Container", record.ContainerName);
				DetailField("Injection id", string.IsNullOrEmpty(record.InjectionId) ? "none" : record.InjectionId);
				DetailField("Members", InjectionRecordTreeView.GetGroupSummary(item));
				if (record.ParentGroupId != 0)
				{
					DetailField("Nested in", (item.Group != null) ? item.Group.Record.TargetLabel : "an injection no longer in the buffer");
				}
			}
			else
			{
				DetailField("Target", record.TargetLabel);
				DetailField("Member", (record.Member != null) ? $"{record.Member.DeclaringType?.Name}.{record.Member.Name}" : null);
				if (record.Parameter != null)
				{
					DetailField("Parameter", $"{record.Parameter.Name}{(record.ParameterHasDefaultValue ? " (has a default value)" : string.Empty)}");
				}

				DetailField("Needs", record.RequiredType?.FullName);
				DetailField("Result", InjectionRecordTreeView.GetResultText(record));
				if (!string.IsNullOrEmpty(record.ValueLabel))
				{
					DetailField("Value", record.ValueLabel);
				}

				DetailField("Container", record.ContainerName);
				if (record.BindingType != null)
				{
					DetailField("Binding", record.BindingType.Name);
				}

				if ((record.Kind == InjectionRecordKind.MemberInjected) || (record.Kind == InjectionRecordKind.ParameterInjected))
				{
					DetailField("Registered at", record.Source.IsKnown ? $"{record.Source.FilePath}:{record.Source.LineNumber}" : "unknown: the binding was not registered through Register");
				}
			}

			DetailField("When", $"{(record.Frame >= 0 ? $"frame {record.Frame}, " : string.Empty)}{record.TimeUtc.ToLocalTime():HH:mm:ss.fff}, thread {record.ThreadId}");
			EditorGUILayout.EndVertical();

			EditorGUILayout.BeginVertical(GUILayout.Width(170f));
			UnityEngine.Object target = record.Target as UnityEngine.Object;
			using (new EditorGUI.DisabledScope(target == null))
			{
				if (GUILayout.Button("Select Target"))
				{
					SelectObject(target);
				}
			}

			UnityEngine.Object value = record.UnityValue;
			using (new EditorGUI.DisabledScope(value == null))
			{
				if (GUILayout.Button("Select Value"))
				{
					SelectObject(value);
				}
			}

			using (new EditorGUI.DisabledScope(!CanOpenSource(record)))
			{
				if (GUILayout.Button("Open Registration Site"))
				{
					OpenSource(record);
				}
			}

			EditorGUILayout.EndVertical();
			EditorGUILayout.EndHorizontal();
			EditorGUILayout.EndScrollView();
		}

		private static void DetailField(string label, string value)
		{
			EditorGUILayout.BeginHorizontal();
			EditorGUILayout.LabelField(label, GUILayout.Width(90f));
			EditorGUILayout.SelectableLabel(value ?? "-", GUILayout.Height(EditorGUIUtility.singleLineHeight));
			EditorGUILayout.EndHorizontal();
		}

		private void DrawStatusBar()
		{
			RecordingInjectionTracer recorder = InjectionRecorderSession.Recorder;
			string status = (recorder != null) ? $"{recorder.Count} of {recorder.Capacity} records" : "No records";
			if (InjectionRecorderSession.IsRecording)
			{
				status += InjectionRecorderSession.IsAttached ? " \u00B7 recording" : " \u00B7 not attached";
			}

			EditorGUILayout.LabelField(status, EditorStyles.miniLabel);
		}
		#endregion
	}
}
