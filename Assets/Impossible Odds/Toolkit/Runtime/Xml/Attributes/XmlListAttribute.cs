using System;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Xml
{
	/// <summary>
	/// Marks a custom list type, i.e. a class or struct that implements IList, to be (de)serialized as an XML list.
	/// Its entries are written as child elements, and its members marked with XmlAttribute as attributes of the list element.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class XmlListAttribute : PreserveAttribute
	{
		public const string DefaultListEntryName = "Entry";

		/// <summary>
		/// The name each entry in the list should have.
		/// </summary>
		public string EntryName { get; set; } = DefaultListEntryName;
	}
}
