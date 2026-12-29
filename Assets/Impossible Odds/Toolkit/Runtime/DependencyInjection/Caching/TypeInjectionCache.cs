using System;
using System.Linq;
using System.Reflection;
using ImpossibleOdds.ReflectionCaching;

namespace ImpossibleOdds.DependencyInjection
{

	using InjectableField = MemberInjectionValue<FieldInfo>;
	using InjectableProperty = MemberInjectionValue<PropertyInfo>;
	using InjectableMethod = MemberInjectionValue<MethodInfo>;
	using InjectableConstructor = MemberInjectionValue<ConstructorInfo>;

	/// <summary>
	/// Caching system for injectable members of a type.
	/// </summary>
	internal sealed class TypeInjectionCache
	{
		public TypeInjectionCache(Type type)
		{
			type.ThrowIfNull(nameof(type));
			Type = type;
			ScanType();
		}

		/// <summary>
		/// The type the cache applies to.
		/// </summary>
		public Type Type { get; }

		/// <summary>
		/// Injectable constructors.
		/// </summary>
		public InjectableConstructor[] InjectableConstructors { get; private set; }

		/// <summary>
		/// Injectable fields.
		/// </summary>
		public InjectableField[] InjectableFields { get; private set; }

		/// <summary>
		/// Injectable properties.
		/// </summary>
		public InjectableProperty[] InjectableProperties { get; private set; }

		/// <summary>
		/// Injectable methods.
		/// </summary>
		public InjectableMethod[] InjectableMethods { get; private set; }

		/// <summary>
		/// The declaration of the property that has a setter. An override that only defines a getter keeps the setter of the property it overrides,
		/// which is found on the base type that declares it. A property without a setter anywhere can't be injected.
		/// </summary>
		/// <returns>The property itself if it has a setter, the overridden declaration that has one, or null.</returns>
		private static PropertyInfo FindWritableDeclaration(PropertyInfo property)
		{
			if (property.CanWrite)
			{
				return property;
			}

			// Only an override shares its setter with a base declaration. A property that hides one with the new keyword is a different property.
			MethodInfo getter = property.GetMethod;
			if ((getter == null) || (getter.GetBaseDefinition().DeclaringType == getter.DeclaringType))
			{
				return null;
			}

			const BindingFlags declaredFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
			Type[] indexTypes = property.GetIndexParameters().Select(p => p.ParameterType).ToArray();
			for (Type type = property.DeclaringType?.BaseType; type != null; type = type.BaseType)
			{
				PropertyInfo declaration = type.GetProperty(property.Name, declaredFlags, null, property.PropertyType, indexTypes, null);
				if ((declaration != null) && declaration.CanWrite)
				{
					return declaration;
				}
			}

			return null;
		}

		private void ScanType()
		{
			const MemberTypes requestedMembers = MemberTypes.Constructor | MemberTypes.Field | MemberTypes.Property | MemberTypes.Method;
			const BindingFlags bindingFlags = TypeReflectionUtilities.DefaultBindingFlags | BindingFlags.Static;    // Include static bindings as well.
			// Overridden methods and properties are only returned once, as their most concrete implementation, so they are only injected once.
			MemberInfo[] injectableMembers = TypeReflectionUtilities.FindAllMembersWithAttribute(Type, typeof(InjectAttribute), false, requestedMembers, bindingFlags).ToArray();

			InjectableFields =
				injectableMembers
				.Where(m => m is FieldInfo { IsLiteral: false })   // Exclude constants.
				.Cast<FieldInfo>()
				.Select(f => new InjectableField(f, f.GetCustomAttributes<InjectAttribute>(true).ToArray()))
				.ToArray();

			InjectableProperties =
				injectableMembers
				.OfType<PropertyInfo>()
				.Select(p => (property: p, writable: FindWritableDeclaration(p)))
				.Where(p => p.writable != null)  // Exclude properties we can't write to.
				.Select(p => new InjectableProperty(p.writable, p.property.GetCustomAttributes<InjectAttribute>(true).ToArray()))
				.ToArray();

			InjectableMethods =
				injectableMembers
				.Where(m => m is MethodInfo)
				.Cast<MethodInfo>()
				.Select(m => new InjectableMethod(m, m.GetCustomAttributes<InjectAttribute>(true).ToArray()))
				.ToArray();

			InjectableConstructors =
				injectableMembers
				.Where(m => (m is ConstructorInfo c) && (c.DeclaringType == Type))
				.Cast<ConstructorInfo>()
				.Select(c => new InjectableConstructor(c, c.GetCustomAttributes<InjectAttribute>(true).ToArray()))
				.ToArray();
		}
	}
}