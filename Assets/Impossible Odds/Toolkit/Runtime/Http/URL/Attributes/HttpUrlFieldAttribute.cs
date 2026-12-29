using System;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Http
{
	[AttributeUsage(AttributeTargets.Field)]
	public sealed class HttpUrlFieldAttribute : Attribute, ILookupParameter<string>
	{
		object ILookupParameter.Key => Key;

		public string Key { get; set; }

		public HttpUrlFieldAttribute()
		{ }

		public HttpUrlFieldAttribute(string key)
		{
			Key = key;
		}
	}
}