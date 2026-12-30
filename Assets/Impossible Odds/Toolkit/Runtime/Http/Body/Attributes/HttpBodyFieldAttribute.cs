using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Http
{
	[AttributeUsage(AttributeTargets.Field)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class HttpBodyFieldAttribute : PreserveAttribute, ILookupParameter<string>, INullValueHandlingParameter
	{
		object ILookupParameter.Key => Key;

		public string Key { get; }

		/// <summary>
		/// How a null value of this member is written. <see cref="NullValueHandling.Default"/> uses the handling of the serialization definition.
		/// A member marked as required is always written.
		/// </summary>
		public NullValueHandling NullValueHandling { get; set; } = NullValueHandling.Default;

		public HttpBodyFieldAttribute()
		{ }

		public HttpBodyFieldAttribute(string key)
		{
			Key = key;
		}
	}
}