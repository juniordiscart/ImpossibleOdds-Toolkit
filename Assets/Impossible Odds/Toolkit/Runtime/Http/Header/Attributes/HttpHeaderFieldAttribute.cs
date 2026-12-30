using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Http
{
	[AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class HttpHeaderFieldAttribute : PreserveAttribute, ILookupParameter<string>
	{
		/// <inheritdoc />
		object ILookupParameter.Key => Key;

		public string Key { get; set; }

		public HttpHeaderFieldAttribute()
		{ }

		public HttpHeaderFieldAttribute(string key)
		{
			Key = key;
		}
	}
}