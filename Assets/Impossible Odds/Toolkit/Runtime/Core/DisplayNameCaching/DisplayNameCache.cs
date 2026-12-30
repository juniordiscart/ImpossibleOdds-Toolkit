using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using ImpossibleOdds.ReflectionCaching;

namespace ImpossibleOdds
{
	/// <summary>
	/// Caching system for enum display names.
	/// </summary>
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: caches of type information, which only changes with a domain reload.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	internal static class DisplayNameCache
	{
		private static readonly ConcurrentDictionary<Type, Dictionary<Enum, DisplayNameAttribute>> Cache = new ConcurrentDictionary<Type, Dictionary<Enum, DisplayNameAttribute>>();

		internal static DisplayNameAttribute GetAttributeFromEnum(Enum e)
		{
			e.ThrowIfNull(nameof(e));

			Type enumType = e.GetType();
			if (!Cache.TryGetValue(enumType, out Dictionary<Enum, DisplayNameAttribute> displayNames))
			{
				displayNames = Cache.GetOrAdd(enumType, FindDisplayNames(enumType));
			}

			return displayNames.TryGetValue(e, out DisplayNameAttribute attribute) ? attribute : null;
		}

		internal static void Clear()
		{
			Cache.Clear();
		}

		private static Dictionary<Enum, DisplayNameAttribute> FindDisplayNames(Type enumType)
		{
			if (!enumType.IsEnum)
			{
				throw new ReflectionCachingException($"The provided type {enumType.Name} is not an enum.");
			}

			// The dictionary is only read from once it is cached, which is safe across threads.
			Dictionary<Enum, DisplayNameAttribute> displayNames = new Dictionary<Enum, DisplayNameAttribute>();
			foreach (Enum enumValue in Enum.GetValues(enumType))
			{
				DisplayNameAttribute attribute = enumType.GetField(enumValue.ToString())?.GetCustomAttribute<DisplayNameAttribute>();
				if (attribute != null)
				{
					displayNames[enumValue] = attribute;
				}
			}

			return displayNames;
		}
	}
}
