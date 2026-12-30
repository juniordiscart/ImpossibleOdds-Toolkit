using System;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Xml
{
	/// <summary>
	/// Marks a member holding a list or array to be serialized as an XML element with a child element per entry.
	/// The entries can be named, and so can those of nested lists, e.g. List&lt;List&lt;int&gt;&gt;, on each level of nesting.
	/// A level without a name keeps the element names its entries are serialized with, and accepts entries of any name when reading.
	/// </summary>
	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class XmlListElementAttribute : AbstractXmlMemberAttribute, INullValueHandlingParameter
	{
		public const string DefaultListEntryName = "Entry";

		/// <summary>
		/// How a null value of this member is written. <see cref="NullValueHandling.Default"/> uses the handling of the serialization definition.
		/// A member marked as required is always written.
		/// </summary>
		public NullValueHandling NullValueHandling { get; set; } = NullValueHandling.Default;

		private string entryName = DefaultListEntryName;
		private string[] nestedEntryNames = null;
		private XName[] entryNamePath = null;

		/// <summary>
		/// The name each entry in the list should have.
		/// </summary>
		public string EntryName
		{
			get => entryName;
			set
			{
				entryName = value;
				entryNamePath = null;
			}
		}

		/// <summary>
		/// For lists of lists: the names of the entries of the nested lists, one per level of nesting below the entries named by <see cref="EntryName"/>.
		/// The first name is used for the entries of the lists inside the list, the second for the entries of the lists inside those, and so on.
		/// </summary>
		public string[] NestedEntryNames
		{
			get => nestedEntryNames;
			set
			{
				nestedEntryNames = value;
				entryNamePath = null;
			}
		}

		/// <summary>
		/// The names of the entries per level of nesting, starting with <see cref="EntryName"/>. A level without a name is null.
		/// </summary>
		internal XName[] EntryNamePath
		{
			get
			{
				// Built once, as it's needed every time the member is (de)serialized. Building it twice concurrently gives an equal result.
				if (entryNamePath == null)
				{
					XName[] path = new XName[1 + (nestedEntryNames?.Length ?? 0)];
					path[0] = ToEntryName(entryName);
					for (int i = 1; i < path.Length; ++i)
					{
						path[i] = ToEntryName(nestedEntryNames[i - 1]);
					}

					entryNamePath = path;
				}

				return entryNamePath;
			}
		}

		public XmlListElementAttribute()
		{ }

		public XmlListElementAttribute(string key)
		: base(key)
		{ }

		/// <param name="key">The name of the list element.</param>
		/// <param name="entryName">The name of the entries of the list.</param>
		/// <param name="nestedEntryNames">The names of the entries of nested lists, one per level of nesting.</param>
		public XmlListElementAttribute(string key, string entryName, params string[] nestedEntryNames)
		: base(key)
		{
			EntryName = entryName;
			NestedEntryNames = nestedEntryNames;
		}

		private static XName ToEntryName(string name)
		{
			return !string.IsNullOrWhiteSpace(name) ? XName.Get(name) : null;
		}
	}
}
