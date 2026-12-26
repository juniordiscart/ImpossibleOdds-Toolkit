using System;
using System.Reflection;

namespace ImpossibleOdds.Serialization.Caching
{
	public sealed class SerializationCallbackMethod : ISerializationCallback
	{
		public SerializationCallbackMethod(MethodInfo callbackMethod, Attribute callbackAttribute)
		{
			callbackMethod.ThrowIfNull(nameof(callbackMethod));
			callbackAttribute.ThrowIfNull(nameof(callbackAttribute));

			Method = callbackMethod;
			Attribute = callbackAttribute;
			Parameters = callbackMethod.GetParameters();
		}

		/// <inheritdoc />
		public MethodInfo Method { get; }

		/// <inheritdoc />
		public Attribute Attribute { get; }

		/// <inheritdoc />
		public ParameterInfo[] Parameters { get; }
	}
}
