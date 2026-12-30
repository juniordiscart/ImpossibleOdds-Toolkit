using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Http
{
	[AttributeUsage(AttributeTargets.Field)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class HttpUrlFieldAttribute : PreserveAttribute, ILookupParameter<string>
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