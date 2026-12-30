using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Http
{
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct, AllowMultiple = true)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class HttpTypeAttribute : PreserveAttribute, ILookupTypeResolutionParameter
	{
		/// <inheritdoc />
		public Type Target { get; }

		/// <inheritdoc />
		public object Value { get; set; }

		/// <inheritdoc />
		object ILookupTypeResolutionParameter.KeyOverride => KeyOverride;

		/// <inheritdoc />
		public string KeyOverride { get; set; }

		public HttpTypeAttribute(Type target)
		{
			target.ThrowIfNull(nameof(target));
			Target = target;
		}
	}
}