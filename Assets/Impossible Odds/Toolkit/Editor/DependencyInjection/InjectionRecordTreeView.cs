using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using MultiColumnHeader = UnityEditor.IMGUI.Controls.MultiColumnHeader;
using MultiColumnHeaderState = UnityEditor.IMGUI.Controls.MultiColumnHeaderState;
#if UNITY_6000_3_OR_NEWER
// The non-generic tree view types are obsolete as errors in newer versions, while the generic ones don't exist in Unity 6.0 to 6.2.
using TreeView = UnityEditor.IMGUI.Controls.TreeView<int>;
using TreeViewItem = UnityEditor.IMGUI.Controls.TreeViewItem<int>;
using TreeViewState = UnityEditor.IMGUI.Controls.TreeViewState<int>;
#else
using TreeView = UnityEditor.IMGUI.Controls.TreeView;
using TreeViewItem = UnityEditor.IMGUI.Controls.TreeViewItem;
using TreeViewState = UnityEditor.IMGUI.Controls.TreeViewState;
#endif

namespace ImpossibleOdds.DependencyInjection.Editor
{
	/// <summary>
	/// A row in the injection recorder: one injection of an object (a group), or a single record within it.
	/// </summary>
	internal sealed class InjectionRecordItem : TreeViewItem
	{
		public InjectionRecordItem(InjectionRecord record)
		: base(unchecked((int)record.Sequence))
		{
			Record = record;
		}

		public InjectionRecord Record { get; }

		/// <summary>
		/// All records and nested injections of a group, also those hidden by the filters.
		/// </summary>
		public List<InjectionRecordItem> AllChildren { get; } = new List<InjectionRecordItem>();

		public InjectionRecordItem Group { get; set; }
		public int InjectedCount { get; set; }
		public int ProblemCount { get; set; }
		public int DefaultedCount { get; set; }
		public int SkippedCount { get; set; }

		/// <summary>
		/// True when this record, or any record in this group or a nested one, is a problem.
		/// </summary>
		public bool ContainsProblem { get; set; }

		public bool IsGroup => Record.Kind == InjectionRecordKind.InjectionStarted;
	}

	/// <summary>
	/// Shows recorded injections as a tree with columns: one row per injected object, with its members as children.
	/// </summary>
	internal class InjectionRecordTreeView : TreeView
	{
		public enum Column
		{
			Injection,
			Result,
			Container,
			RegisteredAt,
			Frame,
		}

		private readonly Dictionary<int, InjectionRecordItem> itemsById = new Dictionary<int, InjectionRecordItem>();
		private readonly HashSet<GameObject> selectedGameObjects = new HashSet<GameObject>();
		private InjectionRecord[] records = Array.Empty<InjectionRecord>();

		private GUIStyle problemStyle = null;
		private GUIContent warningIcon = null;
		private GUIContent infoIcon = null;

		public bool ShowInjected { get; set; } = true;
		public bool ShowMissing { get; set; } = true;
		public bool ShowDefaulted { get; set; } = true;
		public bool ShowOtherSkips { get; set; } = true;
		public bool ProblemsOnly { get; set; } = false;
		public bool SelectionOnly { get; set; } = false;

		/// <summary>
		/// Called with the record that was double-clicked or activated with the keyboard.
		/// </summary>
		public event Action<InjectionRecord> RecordActivated;

		/// <summary>
		/// Called with the record that was right-clicked.
		/// </summary>
		public event Action<InjectionRecord> RecordContextClicked;

		public InjectionRecordTreeView(TreeViewState state, MultiColumnHeader header)
		: base(state, header)
		{
			showAlternatingRowBackgrounds = true;
			showBorder = false;
			columnIndexForTreeFoldouts = (int)Column.Injection;
			rowHeight = EditorGUIUtility.singleLineHeight + 2f;
			header.sortingChanged += _ => Reload();
			Reload();
		}

		/// <summary>
		/// The number of records shown, excluding the ones hidden by the filters or a collapsed group.
		/// </summary>
		public int VisibleRowCount => GetRows().Count;

		/// <summary>
		/// True when there are records, but none pass the filters.
		/// </summary>
		public bool IsEverythingFiltered => (records.Length > 0) && (rootItem != null) && !rootItem.hasChildren;

		public static MultiColumnHeaderState CreateHeaderState()
		{
			MultiColumnHeaderState.Column[] columns =
			{
				CreateColumn("Injection", "The injected object, and below it the members it received.", 420f, 150f, true),
				CreateColumn("Result", "What happened to the member, or a summary for an injected object.", 150f, 80f, true),
				CreateColumn("Container", "The container that supplied the value, or that was searched for it.", 200f, 80f, true),
				CreateColumn("Registered At", "Where the binding that supplied the value was registered.", 160f, 80f, false),
				CreateColumn("Frame", "The frame in which the injection happened. Empty when it happened on another thread.", 60f, 40f, true),
			};

			return new MultiColumnHeaderState(columns);
		}

		private static MultiColumnHeaderState.Column CreateColumn(string name, string tooltip, float width, float minWidth, bool canSort)
		{
			return new MultiColumnHeaderState.Column()
			{
				headerContent = new GUIContent(name, tooltip),
				width = width,
				minWidth = minWidth,
				canSort = canSort,
				sortedAscending = true,
				allowToggleVisibility = true,
				autoResize = false,
			};
		}

		/// <summary>
		/// Shows these records, and rebuilds the rows.
		/// </summary>
		public void SetRecords(InjectionRecord[] newRecords)
		{
			records = newRecords ?? Array.Empty<InjectionRecord>();
			Reload();
		}

		public bool TryGetItem(int id, out InjectionRecordItem item)
		{
			return itemsById.TryGetValue(id, out item);
		}

		public InjectionRecordItem GetSelectedItem()
		{
			IList<int> selection = GetSelection();
			return ((selection.Count > 0) && itemsById.TryGetValue(selection[0], out InjectionRecordItem item)) ? item : null;
		}

		protected override TreeViewItem BuildRoot()
		{
			TreeViewItem root = new TreeViewItem(0, -1, "Root")
			{
				children = new List<TreeViewItem>()
			};

			List<InjectionRecordItem> topLevel = BuildItems();

			selectedGameObjects.Clear();
			if (SelectionOnly)
			{
				selectedGameObjects.UnionWith(Selection.gameObjects);
			}

			foreach (InjectionRecordItem item in topLevel)
			{
				if (item.IsGroup ? ApplyFilters(item) : IsLeafVisible(item, true))
				{
					root.AddChild(item);
				}
			}

			SortTopLevel(root.children);
			SetupDepthsFromParentsAndChildren(root);
			return root;
		}

		/// <summary>
		/// Makes an item for every record and puts them in their groups. Counts are taken over all records, before filtering.
		/// </summary>
		private List<InjectionRecordItem> BuildItems()
		{
			itemsById.Clear();
			List<InjectionRecordItem> topLevel = new List<InjectionRecordItem>();

			foreach (InjectionRecord record in records)
			{
				InjectionRecordItem item = new InjectionRecordItem(record)
				{
					displayName = record.TargetLabel
				};

				itemsById[item.id] = item;

				// The group's record may have been dropped from the buffer already, in which case the record goes to the top level.
				long groupId = (record.Kind == InjectionRecordKind.InjectionStarted) ? record.ParentGroupId : record.GroupId;
				InjectionRecordItem group = ((groupId != 0) && itemsById.TryGetValue(unchecked((int)groupId), out InjectionRecordItem g) && g.IsGroup) ? g : null;
				item.Group = group;

				if (group != null)
				{
					group.AllChildren.Add(item);
				}
				else
				{
					topLevel.Add(item);
				}

				if (item.IsGroup)
				{
					continue;
				}

				if (record.IsProblem)
				{
					for (InjectionRecordItem i = item; i != null; i = i.Group)
					{
						i.ContainsProblem = true;
					}
				}

				if (group == null)
				{
					continue;
				}

				if (record.IsProblem)
				{
					group.ProblemCount++;
				}
				else if ((record.Kind == InjectionRecordKind.MemberInjected) || (record.Kind == InjectionRecordKind.ParameterInjected))
				{
					group.InjectedCount++;
				}
				else if (record.Kind == InjectionRecordKind.ParameterDefaulted)
				{
					group.DefaultedCount++;
				}
				else
				{
					group.SkippedCount++;
				}
			}

			return topLevel;
		}

		/// <summary>
		/// Puts the children of a group that pass the filters under it.
		/// </summary>
		/// <returns>True when the group passes the filters.</returns>
		private bool ApplyFilters(InjectionRecordItem group)
		{
			group.children = null;
			if (ProblemsOnly && !group.ContainsProblem)
			{
				return false;
			}

			bool selectionMatches = !SelectionOnly || MatchesSelection(group.Record);
			foreach (InjectionRecordItem child in group.AllChildren)
			{
				bool visible = child.IsGroup ? ApplyFilters(child) : (selectionMatches && IsLeafVisible(child, false));
				if (visible)
				{
					group.AddChild(child);
				}
			}

			return selectionMatches || group.hasChildren;
		}

		private bool IsLeafVisible(InjectionRecordItem item, bool checkSelection)
		{
			InjectionRecord record = item.Record;
			bool kindShown;
			switch (record.Kind)
			{
				case InjectionRecordKind.MemberInjected:
				case InjectionRecordKind.ParameterInjected:
					kindShown = ShowInjected;
					break;
				case InjectionRecordKind.ParameterDefaulted:
					kindShown = ShowDefaulted;
					break;
				case InjectionRecordKind.MemberSkipped:
					kindShown = (record.SkipReason == InjectionSkipReason.NoBinding) ? ShowMissing : ShowOtherSkips;
					break;
				default:
					kindShown = true;
					break;
			}

			return kindShown && (!ProblemsOnly || record.IsProblem) && (!checkSelection || !SelectionOnly || MatchesSelection(record));
		}

		private bool MatchesSelection(InjectionRecord record)
		{
			GameObject gameObject = GetGameObject(record.Target);
			return (gameObject != null) && selectedGameObjects.Contains(gameObject);
		}

		internal static GameObject GetGameObject(object target)
		{
			switch (target)
			{
				case GameObject gameObject when gameObject != null:
					return gameObject;
				case Component component when component != null:
					return component.gameObject;
				default:
					return null;
			}
		}

		/// <summary>
		/// Sorts the top-level rows on the sorted column. Records inside a group keep the order in which they happened.
		/// </summary>
		private void SortTopLevel(List<TreeViewItem> items)
		{
			int sortedColumn = multiColumnHeader.sortedColumnIndex;
			if ((sortedColumn < 0) || (items.Count <= 1))
			{
				return;
			}

			bool ascending = multiColumnHeader.IsSortedAscending(sortedColumn);
			IEnumerable<InjectionRecordItem> typed = items.Cast<InjectionRecordItem>();
			IOrderedEnumerable<InjectionRecordItem> sorted;
			switch ((Column)sortedColumn)
			{
				case Column.Injection:
					sorted = Order(typed, i => i.Record.TargetLabel ?? string.Empty, ascending, StringComparer.OrdinalIgnoreCase);
					break;
				case Column.Result:
					// Most problems first when ascending: that's what this column is sorted for.
					sorted = Order(typed, i => -((i.ProblemCount * 2) + (i.ContainsProblem ? 1 : 0)), ascending, Comparer<int>.Default);
					break;
				case Column.Container:
					sorted = Order(typed, i => i.Record.ContainerName ?? string.Empty, ascending, StringComparer.OrdinalIgnoreCase);
					break;
				default:
					sorted = Order(typed, i => i.Record.Sequence, ascending, Comparer<long>.Default);
					break;
			}

			// Ties keep the order in which they happened.
			List<TreeViewItem> result = sorted.ThenBy(i => i.Record.Sequence).Cast<TreeViewItem>().ToList();
			items.Clear();
			items.AddRange(result);
		}

		private static IOrderedEnumerable<InjectionRecordItem> Order<TKey>(IEnumerable<InjectionRecordItem> items, Func<InjectionRecordItem, TKey> key, bool ascending, IComparer<TKey> comparer)
		{
			return ascending ? items.OrderBy(key, comparer) : items.OrderByDescending(key, comparer);
		}

		protected override bool DoesItemMatchSearch(TreeViewItem item, string search)
		{
			InjectionRecord record = ((InjectionRecordItem)item).Record;
			return Contains(record.TargetLabel, search) ||
				Contains(record.MemberLabel, search) ||
				Contains(record.ValueLabel, search) ||
				Contains(record.ContainerName, search) ||
				Contains(record.InjectionId, search) ||
				Contains(record.Source.FileName, search) ||
				Contains(record.RequiredType?.Name, search) ||
				Contains(record.TargetType?.Name, search);
		}

		private static bool Contains(string text, string search)
		{
			return !string.IsNullOrEmpty(text) && (text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
		}

		protected override void DoubleClickedItem(int id)
		{
			if (itemsById.TryGetValue(id, out InjectionRecordItem item))
			{
				RecordActivated?.Invoke(item.Record);
			}
		}

		protected override void ContextClickedItem(int id)
		{
			if (itemsById.TryGetValue(id, out InjectionRecordItem item))
			{
				RecordContextClicked?.Invoke(item.Record);
			}
		}

		protected override void KeyEvent()
		{
			Event current = Event.current;
			if ((current.type == EventType.KeyDown) && ((current.keyCode == KeyCode.Return) || (current.keyCode == KeyCode.KeypadEnter)))
			{
				InjectionRecordItem item = GetSelectedItem();
				if (item != null)
				{
					RecordActivated?.Invoke(item.Record);
					current.Use();
				}
			}
		}

		protected override void RowGUI(RowGUIArgs args)
		{
			InitializeStyles();
			InjectionRecordItem item = (InjectionRecordItem)args.item;
			for (int i = 0; i < args.GetNumVisibleColumns(); ++i)
			{
				Rect cellRect = args.GetCellRect(i);
				CenterRectUsingSingleLineHeight(ref cellRect);
				DrawCell(cellRect, item, (Column)args.GetColumn(i));
			}
		}

		private void InitializeStyles()
		{
			if (problemStyle != null)
			{
				return;
			}

			problemStyle = new GUIStyle(EditorStyles.label);
			problemStyle.normal.textColor = EditorGUIUtility.isProSkin ? new Color(1f, 0.76f, 0.3f) : new Color(0.65f, 0.4f, 0f);
			warningIcon = EditorGUIUtility.IconContent("console.warnicon.sml");
			infoIcon = EditorGUIUtility.IconContent("console.infoicon.sml");
		}

		private void DrawCell(Rect rect, InjectionRecordItem item, Column column)
		{
			InjectionRecord record = item.Record;
			switch (column)
			{
				case Column.Injection:
					rect.xMin += GetContentIndent(item);
					if (!item.IsGroup)
					{
						GUIContent icon = GetIcon(record);
						if (icon != null)
						{
							GUI.Label(new Rect(rect.x, rect.y, 18f, rect.height), icon);
						}

						rect.xMin += 18f;
					}

					GUI.Label(rect, GetInjectionText(item, hasSearch));
					break;
				case Column.Result:
					GUI.Label(rect, item.IsGroup ? new GUIContent(GetGroupSummary(item)) : new GUIContent(GetResultShortText(record), GetResultText(record)), (item.IsGroup ? (item.ProblemCount > 0) : record.IsProblem) ? problemStyle : EditorStyles.label);
					break;
				case Column.Container:
					string container = (item.IsGroup && !string.IsNullOrEmpty(record.InjectionId)) ? $"{record.ContainerName} (id '{record.InjectionId}')" : record.ContainerName;
					GUI.Label(rect, new GUIContent(container, container));
					break;
				case Column.RegisteredAt:
					if (record.Source.IsKnown)
					{
						GUI.Label(rect, new GUIContent(record.Source.ToString(), $"{record.Source.FilePath}:{record.Source.LineNumber}"));
					}
					break;
				case Column.Frame:
					if (record.Frame >= 0)
					{
						GUI.Label(rect, record.Frame.ToString());
					}
					break;
			}
		}

		private GUIContent GetIcon(InjectionRecord record)
		{
			if (record.IsProblem)
			{
				return warningIcon;
			}

			return ((record.Kind == InjectionRecordKind.MemberSkipped) || (record.Kind == InjectionRecordKind.ParameterDefaulted)) ? infoIcon : null;
		}

		/// <summary>
		/// The text in the tree column. When the row is shown without its group, as at the top level or in search results,
		/// the target is added so the row can be understood on its own.
		/// </summary>
		internal static string GetInjectionText(InjectionRecordItem item, bool isSearching)
		{
			InjectionRecord record = item.Record;
			if (item.IsGroup)
			{
				return record.TargetLabel;
			}

			string text;
			switch (record.Kind)
			{
				case InjectionRecordKind.MemberInjected:
				case InjectionRecordKind.ParameterInjected:
					text = $"{record.MemberLabel} \u2190 {record.ValueLabel}";
					break;
				case InjectionRecordKind.ParameterDefaulted:
					text = $"{record.MemberLabel} = {record.ValueLabel}";
					break;
				default:
					text = record.MemberLabel;
					break;
			}

			bool namesTarget = record.Member is System.Reflection.ConstructorInfo;
			return (((item.Group == null) || isSearching) && !namesTarget) ? $"{record.TargetLabel}.{text}" : text;
		}

		internal static string GetGroupSummary(InjectionRecordItem group)
		{
			List<string> parts = new List<string>();
			if (group.ProblemCount > 0)
			{
				parts.Add($"{group.ProblemCount} missing");
			}

			parts.Add($"{group.InjectedCount} injected");

			if (group.DefaultedCount > 0)
			{
				parts.Add($"{group.DefaultedCount} defaulted");
			}

			if (group.SkippedCount > 0)
			{
				parts.Add($"{group.SkippedCount} skipped");
			}

			return string.Join(" \u00B7 ", parts);
		}

		private static string GetResultShortText(InjectionRecord record)
		{
			switch (record.Kind)
			{
				case InjectionRecordKind.MemberInjected:
				case InjectionRecordKind.ParameterInjected:
					return "Injected";
				case InjectionRecordKind.ParameterDefaulted:
					return record.ParameterHasDefaultValue ? "Default value" : "No binding (defaulted)";
				case InjectionRecordKind.MemberSkipped:
					switch (record.SkipReason)
					{
						case InjectionSkipReason.NoBinding:
							return $"No binding for {record.RequiredType?.Name ?? "parameters"}";
						case InjectionSkipReason.InjectionIdMismatch:
							return "Other injection id";
						case InjectionSkipReason.StaticMemberAlreadyInjected:
							return "Already injected";
						default:
							return record.SkipReason.ToString();
					}
				default:
					return string.Empty;
			}
		}

		internal static string GetResultText(InjectionRecord record)
		{
			switch (record.Kind)
			{
				case InjectionRecordKind.MemberInjected:
				case InjectionRecordKind.ParameterInjected:
					return "Injected";
				case InjectionRecordKind.ParameterDefaulted:
					return (record.ParameterHasDefaultValue ? "No binding: got its declared default value" : "No binding: got the default value of its type") + $" (searched '{record.ContainerName}')";
				case InjectionRecordKind.MemberSkipped:
					switch (record.SkipReason)
					{
						case InjectionSkipReason.NoBinding:
							return (record.RequiredType != null) ?
								$"Skipped: no binding for {record.RequiredType.Name} in '{record.ContainerName}'" :
								$"Skipped: no binding in '{record.ContainerName}'";
						case InjectionSkipReason.InjectionIdMismatch:
							return "Skipped: not marked for the injection id in use";
						case InjectionSkipReason.StaticMemberAlreadyInjected:
							return "Skipped: static member already injected through another type";
						default:
							return $"Skipped: {record.SkipReason}";
					}
				default:
					return record.Kind.ToString();
			}
		}
	}
}
