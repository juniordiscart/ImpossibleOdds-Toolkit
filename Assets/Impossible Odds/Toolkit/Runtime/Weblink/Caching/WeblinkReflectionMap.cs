using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using ImpossibleOdds.ReflectionCaching;

namespace ImpossibleOdds.Weblink.Caching
{
	public sealed class WeblinkReflectionMap : IWeblinkReflectionMap
	{
		private readonly ConcurrentDictionary<Type, ITargetedCallback[]> targetedCallbacks = new ConcurrentDictionary<Type, ITargetedCallback[]>();

		public WeblinkReflectionMap(Type type)
		{
			type.ThrowIfNull(nameof(type));
			Type = type;
		}

		/// <summary>
		/// The type the reflection map applies to.
		/// </summary>
		public Type Type { get; }

		/// <inheritdoc />
		public ITargetedCallback[] GetTargetedCallbacks(Type attributeType)
		{
			attributeType.ThrowIfNull(nameof(attributeType));
			if (!targetedCallbacks.TryGetValue(attributeType, out ITargetedCallback[] result))
			{
				result = targetedCallbacks.GetOrAdd(attributeType, FindTargetedCallbacks(attributeType));
			}

			return result;
		}

		private ITargetedCallback[] FindTargetedCallbacks(Type attributeType)
		{
			List<ITargetedCallback> result = new List<ITargetedCallback>();
			foreach (MemberInfo method in TypeReflectionUtilities.FindAllMembersWithAttribute(Type, attributeType, false, MemberTypes.Method))
			{
				foreach (Attribute attribute in Attribute.GetCustomAttributes(method, attributeType, true))
				{
					result.Add(new WeblinkTargetedCallbackMethod((MethodInfo)method, attribute));
				}
			}

			return result.ToArray();
		}
	}
}
