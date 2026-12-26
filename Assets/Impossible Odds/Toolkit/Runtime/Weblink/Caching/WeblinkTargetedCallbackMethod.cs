using System;
using System.Reflection;
using ImpossibleOdds.ReflectionCaching;

namespace ImpossibleOdds.Weblink.Caching
{
	public sealed class WeblinkTargetedCallbackMethod : ITargetedCallback
	{
		public WeblinkTargetedCallbackMethod(MethodInfo callbackMethod, Attribute callbackAttribute)
		{
			callbackMethod.ThrowIfNull(nameof(callbackMethod));
			callbackAttribute.ThrowIfNull(nameof(callbackAttribute));

			if (callbackAttribute is IWeblinkResponseTypeAssociation responseAssociation)
			{
				ResponseType = responseAssociation.ResponseType;
			}
			else
			{
				throw new ReflectionCachingException($"The attribute defining a targeted callback does not implement the {callbackAttribute.GetType().Name} interface.");
			}

			Method = callbackMethod;
			Attribute = callbackAttribute;
			Parameters = callbackMethod.GetParameters();
		}

		/// <inheritdoc />
		public MethodInfo Method { get; }

		/// <inheritdoc />
		public ParameterInfo[] Parameters { get; }

		/// <summary>
		/// The callback attribute applied on the method.
		/// </summary>
		public Attribute Attribute { get; }

		/// <inheritdoc />
		public Type ResponseType { get; }
	}
}