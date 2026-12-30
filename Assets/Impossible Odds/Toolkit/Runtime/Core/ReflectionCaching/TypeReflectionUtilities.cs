using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ImpossibleOdds.ReflectionCaching
{
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: caches of type information, which only changes with a domain reload.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public static class TypeReflectionUtilities
	{
		/// <summary>
		/// Default: instance, public, and non-public.
		/// </summary>
		public const BindingFlags DefaultBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

		/// <summary>
		/// Default: fields, properties and methods.
		/// </summary>
		public const MemberTypes DefaultMemberTypes = MemberTypes.Field | MemberTypes.Property | MemberTypes.Method;

		private static readonly ConcurrentDictionary<Type, TypeDefinedAttribute[]> TypesWithAttributeCache = new ConcurrentDictionary<Type, TypeDefinedAttribute[]>();

		/// <summary>
		/// Finds the attributes of the given type defined on the target type and its base types. Optionally also includes those defined on the implemented interfaces.
		/// The returned set matches each attribute to the type that has it defined.
		/// </summary>
		/// <param name="targetType">The type on which to search for attributes.</param>
		/// <param name="attributeType">The type of attribute to search for.</param>
		/// <param name="includeInterfaces">Should implemented interfaces also be searched for the attribute?</param>
		/// <returns>The set of attributes defined on the type, its base types and its implemented interfaces.</returns>
		public static IEnumerable<TypeDefinedAttribute> FindAllTypeDefinedAttributes(Type targetType, Type attributeType, bool includeInterfaces)
		{
			targetType.ThrowIfNull(nameof(targetType));
			attributeType.ThrowIfNull(nameof(attributeType));

			List<TypeDefinedAttribute> result = new List<TypeDefinedAttribute>();
			for (Type type = targetType; type != null; type = type.BaseType)
			{
				AddTypeDefinedAttributes(type, attributeType, result);
			}

			if (includeInterfaces)
			{
				foreach (Type interfaceType in targetType.GetInterfaces())
				{
					AddTypeDefinedAttributes(interfaceType, attributeType, result);
				}
			}

			return result;
		}

		/// <summary>
		/// Finds all types, across all loaded assemblies, that have the given attribute defined on them.
		/// The result is computed once per attribute type and cached: only assemblies that are loaded at that moment are searched.
		/// </summary>
		/// <param name="attributeType">The type of attribute to search for.</param>
		/// <returns>The set of attributes matched to the type that has it defined.</returns>
		public static IReadOnlyList<TypeDefinedAttribute> FindAllTypesWithAttribute(Type attributeType)
		{
			attributeType.ThrowIfNull(nameof(attributeType));

			if (!TypesWithAttributeCache.TryGetValue(attributeType, out TypeDefinedAttribute[] result))
			{
				result = TypesWithAttributeCache.GetOrAdd(attributeType, ScanAssembliesForAttribute(attributeType));
			}

			return result;
		}

		/// <summary>
		/// Clears the cached results of <see cref="FindAllTypesWithAttribute"/>.
		/// Call this after loading additional assemblies at runtime, so that their types are found as well.
		/// </summary>
		public static void ClearCache()
		{
			TypesWithAttributeCache.Clear();
		}

		/// <summary>
		/// Finds all members with the given attribute across the type chain.
		/// Members that are overridden are only returned once, as their most concrete implementation.
		/// </summary>
		/// <param name="targetType">The type on which to search for members.</param>
		/// <param name="attributeType">The attribute that should be present on the members of the type.</param>
		/// <param name="includeInterfaces">Include members found on the implemented interfaces.</param>
		/// <param name="memberFilter">What members should be included in the result.</param>
		/// <param name="bindingFlags">What binding flags should be used for the members.</param>
		/// <returns>The set of members that have the attribute defined.</returns>
		public static IEnumerable<MemberInfo> FindAllMembersWithAttribute(Type targetType, Type attributeType, bool includeInterfaces, MemberTypes memberFilter = DefaultMemberTypes, BindingFlags bindingFlags = DefaultBindingFlags)
		{
			targetType.ThrowIfNull(nameof(targetType));
			attributeType.ThrowIfNull(nameof(attributeType));

			List<MemberInfo> result = new List<MemberInfo>();
			HashSet<object> foundOverrides = new HashSet<object>();

			// Go from the most concrete type to its base types, so that the most concrete implementation of an overridden member is found first.
			// Each level only returns what it declares itself, which includes its private members.
			for (Type type = targetType; (type != null) && (type != typeof(object)); type = type.BaseType)
			{
				foreach (MemberInfo member in type.GetMembers(bindingFlags | BindingFlags.DeclaredOnly))
				{
					if (IsMatch(member, attributeType, memberFilter) && foundOverrides.Add(GetOverrideKey(member)))
					{
						result.Add(member);
					}
				}
			}

			if (includeInterfaces)
			{
				foreach (Type interfaceType in targetType.GetInterfaces())
				{
					result.AddRange(interfaceType.GetMembers(bindingFlags).Where(m => IsMatch(m, attributeType, memberFilter)));
				}
			}

			return result;
		}

		/// <summary>
		/// Filters out members that are overridden by another member in the set. This applies to methods, properties and events.
		/// Only the most concrete implementation is kept in the final result set.
		/// </summary>
		/// <param name="members">The members to filter.</param>
		/// <returns>A filtered list of members.</returns>
		public static IEnumerable<MemberInfo> FilterBaseMethods(IEnumerable<MemberInfo> members)
		{
			members.ThrowIfNull(nameof(members));

			// Of each set of members that override each other, keep only the one declared on the most concrete type.
			return members
				.GroupBy(GetOverrideKey)
				.Select(overrides => overrides.Aggregate((a, b) => a.DeclaringType.IsAssignableFrom(b.DeclaringType) ? b : a));
		}

		private static bool IsMatch(MemberInfo member, Type attributeType, MemberTypes memberFilter)
		{
			return ((memberFilter & member.MemberType) == member.MemberType) && Attribute.IsDefined(member, attributeType, true);
		}

		/// <summary>
		/// Gets a key that is the same for a virtual member and all of its overrides, and unique for any other member.
		/// </summary>
		private static object GetOverrideKey(MemberInfo member)
		{
			MethodInfo method = member switch
			{
				MethodInfo m => m,
				PropertyInfo p => p.GetMethod ?? p.SetMethod,
				EventInfo e => e.AddMethod,
				_ => null
			};

			if ((method == null) || !method.IsVirtual)
			{
				return member;
			}

			// The base definition of an overridden accessor is the same for the getter and setter on each level, so use the declaring type of that one.
			MethodInfo baseDefinition = method.GetBaseDefinition();
			return (member.MemberType, baseDefinition.DeclaringType, (member is MethodInfo) ? baseDefinition.MetadataToken : 0, member.Name);
		}

		private static void AddTypeDefinedAttributes(Type type, Type attributeType, List<TypeDefinedAttribute> result)
		{
			foreach (Attribute attribute in Attribute.GetCustomAttributes(type, attributeType, false))
			{
				result.Add(new TypeDefinedAttribute(type, attribute));
			}
		}

		private static TypeDefinedAttribute[] ScanAssembliesForAttribute(Type attributeType)
		{
			Assembly attributeAssembly = attributeType.Assembly;
			string attributeAssemblyName = attributeAssembly.GetName().Name;
			List<TypeDefinedAttribute> result = new List<TypeDefinedAttribute>();

			foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				// Only the assembly that defines the attribute, and those referencing it, can use the attribute.
				if ((assembly != attributeAssembly) && !assembly.GetReferencedAssemblies().Any(a => a.Name == attributeAssemblyName))
				{
					continue;
				}

				foreach (Type type in GetLoadableTypes(assembly))
				{
					AddTypeDefinedAttributes(type, attributeType, result);
				}
			}

			return result.ToArray();
		}

		/// <summary>
		/// Gets the types defined in the assembly that could be loaded.
		/// An assembly that references a missing assembly throws on <see cref="Assembly.GetTypes"/>, so those types are left out instead.
		/// </summary>
		/// <param name="assembly">The assembly to get the types of.</param>
		/// <returns>The types of the assembly that could be loaded.</returns>
		public static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
		{
			assembly.ThrowIfNull(nameof(assembly));

			try
			{
				return assembly.GetTypes();
			}
			catch (ReflectionTypeLoadException e)
			{
				return e.Types.Where(t => t != null);
			}
		}
	}
}
