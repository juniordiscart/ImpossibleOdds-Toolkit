using System;

namespace ImpossibleOdds.Xml
{
	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class XmlAttributeAttribute : AbstractXmlMemberAttribute
	{
		public XmlAttributeAttribute()
		{ }

		public XmlAttributeAttribute(string key)
		: base(key)
		{ }
	}
}