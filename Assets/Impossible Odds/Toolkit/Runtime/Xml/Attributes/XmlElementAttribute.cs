using System;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Xml
{
	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class XmlElementAttribute : AbstractXmlMemberAttribute, INullValueHandlingParameter
	{
		/// <summary>
		/// How a null value of this member is written. <see cref="NullValueHandling.Default"/> uses the handling of the serialization definition.
		/// A member marked as required is always written.
		/// </summary>
		public NullValueHandling NullValueHandling { get; set; } = NullValueHandling.Default;

		public XmlElementAttribute()
		{ }

		public XmlElementAttribute(string key)
		: base(key)
		{ }
	}
}