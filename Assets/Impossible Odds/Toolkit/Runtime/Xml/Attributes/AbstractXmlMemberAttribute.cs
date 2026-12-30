using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Xml
{
	[UnityEngine.Scripting.RequireAttributeUsages]
	public abstract class AbstractXmlMemberAttribute : PreserveAttribute, ILookupParameter<string>
	{
		public string Key { get; set; } = string.Empty;

		object ILookupParameter.Key => Key;

		public AbstractXmlMemberAttribute()
		{ }

		public AbstractXmlMemberAttribute(string key)
		{
			Key = key;
		}
	}
}