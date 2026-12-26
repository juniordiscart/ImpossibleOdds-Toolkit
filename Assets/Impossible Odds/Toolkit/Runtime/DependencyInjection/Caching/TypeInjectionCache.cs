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
				.Where(m => m is PropertyInfo { CanWrite: true })  // Exclude properties we can't write to.
				.Cast<PropertyInfo>()
				.Select(p => new InjectableProperty(p, p.GetCustomAttributes<InjectAttribute>(true).ToArray()))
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