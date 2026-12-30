using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Xml
{
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class XmlObjectAttribute : PreserveAttribute, ILookupTypeObject
	{
		/// <summary>
		/// Name of the XML root element.
		/// </summary>
		public string RootName { get; set; } = string.Empty;
	}
}