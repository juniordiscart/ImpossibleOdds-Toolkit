using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Reflection;
using ImpossibleOdds.ReflectionCaching;

namespace ImpossibleOdds.DependencyInjection
{
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: caches of type information, and the tracer, a setting that editor tools assign outside of Play Mode.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public static class DependencyInjector
	{
		private static readonly ConcurrentDictionary<Type, bool> InjectableTypeCache = new ConcurrentDictionary<Type, bool>();
		private static readonly ConcurrentDictionary<Type, TypeInjectionCache> TypeInjectionCache = new ConcurrentDictionary<Type, TypeInjectionCache>();
		private static volatile IInjectionTracer tracer = null;

		/// <summary>
		/// Receives every decision the injector makes: which members got which value and from where, and which members
		/// were skipped and why. Null by default, in which case tracing costs a single null check per member.
		/// </summary>
		public static IInjectionTracer Tracer
		{
			get => tracer;
			set => tracer = value;
		}

		/// <summary>
		/// Clears the caches used by the dependency injector.
		/// </summary>
		public static void ClearCaches()
		{
			InjectableTypeCache.Clear();
			TypeInjectionCache.Clear();
		}

		/// <summary>
		/// Creates an instance of the target type and injects the newly create object.
		/// Note: a suitable constructor is necessary to create the instance. Either a constructor marked
		/// with the 'Inject' attribute, or a public parameterless constructor.
		/// </summary>
		/// <param name="container">Container with resources to inject.</param>
		/// <typeparam name="T">The type of object to create an instance of.</typeparam>
		/// <returns>An instance of the target type, injected with resources found in the container.</returns>
		public static T CreateAndInject<T>(IReadOnlyDependencyContainer container)
		{
			return CreateAndInject<T>(container, string.Empty);
		}

		/// <summary>
		/// Creates an instance of the target type and injects the newly create object.
		/// Note: a suitable constructor is necessary to create the instance. Either a constructor marked
		/// with the 'Inject' attribute, or a public parameterless constructor.
		/// </summary>
		/// <param name="targetType">The type of object to create an instance of.</param>
		/// <param name="container">Container with resources to inject.</param>
		/// <returns>An instance of the target type, injected with resources found in the container.</returns>
		public static object CreateAndInject(Type targetType, IReadOnlyDependencyContainer container)
		{
			return CreateAndInject(targetType, container, string.Empty);
		}

		/// <summary>
		/// Creates an instance of the target type and injects the newly create object.
		/// Note: a suitable constructor is necessary to create the instance. Either a constructor marked
		/// with the 'Inject' attribute (with matching injection identifier), or a public parameterless constructor.
		/// </summary>
		/// <param name="container">Container with resources to inject.</param>
		/// <param name="injectionId">Only injects members with the same injection identifier.</param>
		/// <typeparam name="T">The type of object to create an instance of.</typeparam>
		/// <returns>An instance of the target type, injected with resources found in the container.</returns>
		public static T CreateAndInject<T>(IReadOnlyDependencyContainer container, string injectionId)
		{
			return (T)CreateAndInject(typeof(T), container, injectionId);
		}

		/// <summary>
		/// Creates an instance of the target type and injects the newly create object.
		/// Note: a suitable constructor is necessary to create the instance. Either a constructor marked
		/// with the 'Inject' attribute (with matching injection identifier), or a public parameterless constructor.
		/// </summary>
		/// <param name="targetType">The type of object to create an instance of.</param>
		/// <param name="container">Container with resources to inject.</param>
		/// <param name="injectionId">Only injects members with the same injection identifier.</param>
		/// <returns>An instance of the target type, injected with resources found in the container.</returns>
		public static object CreateAndInject(Type targetType, IReadOnlyDependencyContainer container, string injectionId)
		{
			targetType.ThrowIfNull(nameof(targetType));
			container.ThrowIfNull(nameof(container));

			if (targetType.IsInterface || targetType.IsAbstract)
			{
				throw new DependencyInjectionException($"Cannot create an instance of type {targetType.Name} because it is either an interface or declared abstract.");
			}

			if (targetType.ContainsGenericParameters)
			{
				throw new DependencyInjectionException($"Cannot create an instance of type {targetType.Name} because it has open generic parameters.");
			}

			object instance;
			if (TryGetTypeInjectionInfo(targetType, out TypeInjectionCache typeInfo) && TryFindInjectableConstructor(typeInfo, injectionId, out ConstructorInfo constructor))
			{
				ParameterInfo[] parameterInfo = constructor.GetParameters();
				object[] parameters = new object[parameterInfo.Length];
				FillParameterInjectionList(constructor, parameterInfo, parameters, container, Tracer, null);
				instance = constructor.Invoke(parameters);
			}
			else if (targetType.IsValueType || (targetType.GetConstructor(Type.EmptyTypes) != null))
			{
				instance = Activator.CreateInstance(targetType, false);
			}
			else
			{
				throw new DependencyInjectionException($"Cannot create an instance of type {targetType.Name} because it has no injectable constructor for the injection identifier, nor a public parameterless constructor.");
			}

			// Inject the instance as well for fields, properties and other methods.
			ResolveDependenciesForObject(instance, container, injectionId);
			return instance;
		}

		/// <summary>
		/// Injects the static members of a type.
		/// </summary>
		/// <param name="container">Container with resources to inject.</param>
		/// <param name="type">The type for which to inject its static members.</param>
		public static void InjectStatic(IReadOnlyDependencyContainer container, Type type)
		{
			container.ThrowIfNull(nameof(container));
			type.ThrowIfNull(nameof(type));

			ResolveDependenciesForObject(type, container);
		}

		/// <summary>
		/// Injects the static members of a type.
		/// </summary>
		/// <param name="container">Container with resources to inject.</param>
		/// <param name="type">The type for which to inject its static members.</param>
		/// <param name="injectionId">Only injects members with this injection identifier defined.</param>
		public static void InjectStatic(IReadOnlyDependencyContainer container, string injectionId, Type type)
		{
			container.ThrowIfNull(nameof(container));
			injectionId.ThrowIfNullOrWhitespace(nameof(injectionId));
			type.ThrowIfNull(nameof(type));

			ResolveDependenciesForObject(type, container, injectionId);
		}

		/// <summary>
		/// Inject all static members using the resources found in the provided container.
		/// </summary>
		/// <param name="container">Container with resources to inject.</param>
		public static void InjectStaticAll(IReadOnlyDependencyContainer container)
		{
			container.ThrowIfNull(nameof(container));
			InjectStaticAllTypes(container, null);
		}

		/// <summary>
		/// Inject all static members using the resources found in the provided container.
		/// </summary>
		/// <param name="container">Container with resources to inject.</param>
		/// <param name="injectionId">Only injects members with this injection identifier defined.</param>
		public static void InjectStaticAll(IReadOnlyDependencyContainer container, string injectionId)
		{
			container.ThrowIfNull(nameof(container));
			injectionId.ThrowIfNullOrWhitespace(nameof(injectionId));
			InjectStaticAllTypes(container, injectionId);
		}

		/// <summary>
		/// Inject the target object using the resources found in the provided container.
		/// Note: if the target is of type Type, then it's static members will be injected.
		/// </summary>
		/// <param name="container">Container with dependency resources.</param>
		/// <param name="target">Target to be injected.</param>
		public static void Inject(IReadOnlyDependencyContainer container, object target)
		{
			container.ThrowIfNull(nameof(container));
			target.ThrowIfNull(nameof(target));

			ResolveDependenciesForObject(target, container);
		}

		/// <summary>
		/// Inject the target object using the resources found in the provided container.
		/// Note: if the target is of type Type, then it's static members will be injected.
		/// </summary>
		/// <param name="container">Container with dependency resources.</param>
		/// <param name="injectionId">Only injects members with the injection identifier.</param>
		/// <param name="target">Target to be injected.</param>
		public static void Inject(IReadOnlyDependencyContainer container, string injectionId, object target)
		{
			container.ThrowIfNull(nameof(container));
			injectionId.ThrowIfNullOrWhitespace(nameof(injectionId));
			target.ThrowIfNull(nameof(target));

			ResolveDependenciesForObject(target, container, injectionId);
		}

		/// <summary>
		/// Inject each of the target objects using the resources found in the provided container.
		/// The targets themselves are not injected as a whole: use Inject for an injectable object that also happens to be a collection.
		/// </summary>
		/// <param name="container">Container with dependency resources.</param>
		/// <param name="targets">Targets to be injected.</param>
		public static void InjectAll(IReadOnlyDependencyContainer container, IEnumerable targets)
		{
			container.ThrowIfNull(nameof(container));
			targets.ThrowIfNull(nameof(targets));

			foreach (object target in targets)
			{
				if (target != null)
				{
					ResolveDependenciesForObject(target, container);
				}
			}
		}

		/// <summary>
		/// Inject each of the target objects using the resources found in the provided container.
		/// The targets themselves are not injected as a whole: use Inject for an injectable object that also happens to be a collection.
		/// </summary>
		/// <param name="container">Container with dependency resources.</param>
		/// <param name="injectionId">Only injects members with the injection ID.</param>
		/// <param name="targets">Targets to be injected.</param>
		public static void InjectAll(IReadOnlyDependencyContainer container, string injectionId, IEnumerable targets)
		{
			container.ThrowIfNull(nameof(container));
			injectionId.ThrowIfNullOrWhitespace(nameof(injectionId));
			targets.ThrowIfNull(nameof(targets));

			foreach (object target in targets)
			{
				if (target != null)
				{
					ResolveDependenciesForObject(target, container, injectionId);
				}
			}
		}

		/// <summary>
		/// Inject each of the target objects using the resources found in the provided container.
		/// The targets themselves are not injected as a whole: use Inject for an injectable object that also happens to be a collection.
		/// </summary>
		/// <param name="container">Container with dependency resources.</param>
		/// <param name="targets">Targets to be injected.</param>
		public static void InjectAll(IReadOnlyDependencyContainer container, params object[] targets)
		{
			container.ThrowIfNull(nameof(container));

			if (targets.IsNullOrEmpty())
			{
				return;
			}

			foreach (object target in targets)
			{
				if (target != null)
				{
					ResolveDependenciesForObject(target, container);
				}
			}
		}

		/// <summary>
		/// Inject each of the target objects using the resources found in the provided container.
		/// The targets themselves are not injected as a whole: use Inject for an injectable object that also happens to be a collection.
		/// </summary>
		/// <param name="container">Container with dependency resources.</param>
		/// <param name="injectionId">Only injects members with the injection ID.</param>
		/// <param name="targets">Targets to be injected.</param>
		public static void InjectAll(IReadOnlyDependencyContainer container, string injectionId, params object[] targets)
		{
			container.ThrowIfNull(nameof(container));
			injectionId.ThrowIfNullOrWhitespace(nameof(injectionId));

			if (targets.IsNullOrEmpty())
			{
				return;
			}

			foreach (object target in targets)
			{
				if (target != null)
				{
					ResolveDependenciesForObject(target, container, injectionId);
				}
			}
		}

		/// <summary>
		/// Injects the static members of every injectable type in the loaded assemblies.
		/// A static member inherited by several injectable types is only injected once, through the first type that is visited.
		/// </summary>
		private static void InjectStaticAllTypes(IReadOnlyDependencyContainer container, string injectionId)
		{
			HashSet<(Type, int)> injectedStaticMembers = new HashSet<(Type, int)>();
			foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				foreach (Type type in TypeReflectionUtilities.GetLoadableTypes(assembly))
				{
					// The static members of an open generic type can't be set or invoked.
					if (!type.ContainsGenericParameters && IsInjectableType(type))
					{
						ResolveDependenciesForObject(type, container, injectionId, injectedStaticMembers);
					}
				}
			}
		}

		/// <summary>
		/// Resolve the dependencies of the object using the resources found in the given container.
		/// </summary>
		/// <param name="objToInject">The object to inject with resources. If it is a type, its static members are injected.</param>
		/// <param name="container">The resources to inject into the object.</param>
		/// <param name="injectionId">An identifier to restrict to specifically defined scopes.</param>
		/// <param name="injectedStaticMembers">When set, static members already in this set are skipped, and injected ones are added to it.</param>
		private static void ResolveDependenciesForObject(object objToInject, IReadOnlyDependencyContainer container, string injectionId = null, HashSet<(Type, int)> injectedStaticMembers = null)
		{
			Type type = (objToInject is Type injectType) ? injectType : objToInject.GetType();
			bool isStaticInjection = objToInject is Type;

			if (isStaticInjection && type.ContainsGenericParameters)
			{
				throw new ArgumentException($"Cannot inject the static members of type {type.Name} because it has open generic parameters.", nameof(objToInject));
			}

			if (!TryGetTypeInjectionInfo(type, out TypeInjectionCache cache))
			{
				return;
			}

			IInjectionTracer currentTracer = Tracer;
			currentTracer?.OnInjectionStarted(objToInject, container, injectionId);

			try
			{
				object target = isStaticInjection ? null : objToInject;
				ResolveFieldDependencies(cache, target, objToInject, isStaticInjection, container, injectionId, injectedStaticMembers, currentTracer);
				ResolvePropertyDependencies(cache, target, objToInject, isStaticInjection, container, injectionId, injectedStaticMembers, currentTracer);
				ResolveMethodDependencies(cache, target, objToInject, isStaticInjection, container, injectionId, injectedStaticMembers, currentTracer);
			}
			finally
			{
				// Always reported, so that a tracer that keeps track of nested injections stays balanced when a member throws.
				currentTracer?.OnInjectionCompleted(objToInject, container, injectionId);
			}
		}

		/// <summary>
		/// Resolve all injectable fields across the type-chain.
		/// </summary>
		/// <param name="target">The instance to set the fields on, or null for static injection.</param>
		/// <param name="traceTarget">The object reported to the tracer: the instance, or the type for static injection.</param>
		private static void ResolveFieldDependencies(TypeInjectionCache cache, object target, object traceTarget, bool isStaticInjection, IReadOnlyDependencyContainer container, string injectionId, HashSet<(Type, int)> injectedStaticMembers, IInjectionTracer currentTracer)
		{
			foreach (MemberInjectionValue<FieldInfo> field in cache.InjectableFields)
			{
				if (field.Member.IsStatic != isStaticInjection)
				{
					continue;
				}

				Type fieldType = field.Member.FieldType;
				if (!CanInjectMember(field.Member, field.IsInjectionIdDefined(injectionId), fieldType, traceTarget, isStaticInjection, container, injectedStaticMembers, currentTracer))
				{
					continue;
				}

				object value = container.GetBinding(fieldType).GetInstance();
				field.Member.SetValue(target, value);
				TraceMemberInjected(currentTracer, traceTarget, field.Member, fieldType, value, container);
			}
		}

		/// <summary>
		/// Resolve all injectable properties across the type-chain.
		/// </summary>
		/// <param name="target">The instance to set the properties on, or null for static injection.</param>
		/// <param name="traceTarget">The object reported to the tracer: the instance, or the type for static injection.</param>
		private static void ResolvePropertyDependencies(TypeInjectionCache cache, object target, object traceTarget, bool isStaticInjection, IReadOnlyDependencyContainer container, string injectionId, HashSet<(Type, int)> injectedStaticMembers, IInjectionTracer currentTracer)
		{
			foreach (MemberInjectionValue<PropertyInfo> property in cache.InjectableProperties)
			{
				if (property.Member.SetMethod.IsStatic != isStaticInjection)
				{
					continue;
				}

				Type propertyType = property.Member.PropertyType;
				if (!CanInjectMember(property.Member, property.IsInjectionIdDefined(injectionId), propertyType, traceTarget, isStaticInjection, container, injectedStaticMembers, currentTracer))
				{
					continue;
				}

				object value = container.GetBinding(propertyType).GetInstance();
				property.Member.SetValue(target, value);
				TraceMemberInjected(currentTracer, traceTarget, property.Member, propertyType, value, container);
			}
		}

		/// <summary>
		/// Resolve all injectable methods across the type-chain.
		/// </summary>
		/// <param name="target">The instance to invoke the methods on, or null for static injection.</param>
		/// <param name="traceTarget">The object reported to the tracer: the instance, or the type for static injection.</param>
		private static void ResolveMethodDependencies(TypeInjectionCache cache, object target, object traceTarget, bool isStaticInjection, IReadOnlyDependencyContainer container, string injectionId, HashSet<(Type, int)> injectedStaticMembers, IInjectionTracer currentTracer)
		{
			foreach (MemberInjectionValue<MethodInfo> method in cache.InjectableMethods)
			{
				if (method.Member.IsStatic != isStaticInjection)
				{
					continue;
				}

				// A method is invoked even when some of its parameters have no binding: those get a default value instead.
				if (!CanInjectMember(method.Member, method.IsInjectionIdDefined(injectionId), null, traceTarget, isStaticInjection, container, injectedStaticMembers, currentTracer))
				{
					continue;
				}

				ParameterInfo[] parameterInfo = method.Member.GetParameters();
				object[] parameters = new object[parameterInfo.Length];
				FillParameterInjectionList(method.Member, parameterInfo, parameters, container, currentTracer, traceTarget);
				method.Member.Invoke(target, parameters);
			}
		}

		/// <summary>
		/// Checks whether a member should be injected, and reports to the tracer why when it shouldn't.
		/// </summary>
		/// <param name="requiredBinding">The type that needs a binding in the container, or null when none is required.</param>
		private static bool CanInjectMember(MemberInfo member, bool isInjectionIdDefined, Type requiredBinding, object traceTarget, bool isStaticInjection, IReadOnlyDependencyContainer container, HashSet<(Type, int)> injectedStaticMembers, IInjectionTracer currentTracer)
		{
			if (!isInjectionIdDefined)
			{
				currentTracer?.OnMemberSkipped(traceTarget, member, container, InjectionSkipReason.InjectionIdMismatch);
				return false;
			}

			if ((requiredBinding != null) && !container.BindingExists(requiredBinding))
			{
				currentTracer?.OnMemberSkipped(traceTarget, member, container, InjectionSkipReason.NoBinding);
				return false;
			}

			// Checked last, as this marks the static member as injected.
			if (!ShouldInjectStaticMember(member, isStaticInjection, injectedStaticMembers))
			{
				currentTracer?.OnMemberSkipped(traceTarget, member, container, InjectionSkipReason.StaticMemberAlreadyInjected);
				return false;
			}

			return true;
		}

		private static void TraceMemberInjected(IInjectionTracer currentTracer, object traceTarget, MemberInfo member, Type bindingType, object value, IReadOnlyDependencyContainer container)
		{
			if (currentTracer != null)
			{
				container.TryGetBindingOrigin(bindingType, out BindingOrigin origin);
				currentTracer.OnMemberInjected(traceTarget, member, value, origin);
			}
		}

		/// <summary>
		/// Checks whether a static member still needs to be injected, and marks it as injected.
		/// The member is identified by its declaring type, so that the static members of each constructed generic type are told apart.
		/// </summary>
		private static bool ShouldInjectStaticMember(MemberInfo member, bool isStaticInjection, HashSet<(Type, int)> injectedStaticMembers)
		{
			return !isStaticInjection || (injectedStaticMembers == null) || injectedStaticMembers.Add((member.DeclaringType, member.MetadataToken));
		}

		private static bool TryFindInjectableConstructor(TypeInjectionCache cache, string injectionId, out ConstructorInfo constructor)
		{
			foreach (MemberInjectionValue<ConstructorInfo> injectableConstructor in cache.InjectableConstructors)
			{
				if (injectableConstructor.IsInjectionIdDefined(injectionId))
				{
					constructor = injectableConstructor.Member;
					return true;
				}
			}

			constructor = null;
			return false;
		}

		/// <summary>
		/// Resolve the dependencies for the parameters of a method or constructor.
		/// A parameter without a binding in the container gets its declared default value, or the default value of its type otherwise.
		/// </summary>
		/// <param name="traceTarget">The object reported to the tracer: the instance, the type for static methods, or null for a constructor.</param>
		private static void FillParameterInjectionList(MethodBase method, ParameterInfo[] parameterInfo, object[] parameters, IReadOnlyDependencyContainer container, IInjectionTracer currentTracer, object traceTarget)
		{
			for (int i = 0; i < parameterInfo.Length; ++i)
			{
				ParameterInfo p = parameterInfo[i];
				Type parameterType = p.ParameterType;

				if (container.BindingExists(parameterType))
				{
					parameters[i] = container.GetBinding(parameterType).GetInstance();
					if (currentTracer != null)
					{
						container.TryGetBindingOrigin(parameterType, out BindingOrigin origin);
						currentTracer.OnParameterInjected(traceTarget, method, p, parameters[i], origin);
					}

					continue;
				}

				if (p.HasDefaultValue)
				{
					// A default value of a struct parameter is stored as null, which invoking the member turns into the default of the struct.
					parameters[i] = p.DefaultValue;
				}
				else
				{
					parameters[i] = parameterType.IsValueType ? Activator.CreateInstance(parameterType, true) : null;
				}

				currentTracer?.OnParameterDefaulted(traceTarget, method, p, container, parameters[i]);
			}
		}

		private static bool IsInjectableType(Type type)
		{
			return InjectableTypeCache.GetOrAdd(type, (t) => Attribute.IsDefined(t, typeof(InjectableAttribute), true));
		}

		private static bool TryGetTypeInjectionInfo(Type type, out TypeInjectionCache typeInjection)
		{
			if (!IsInjectableType(type))
			{
				typeInjection = null;
				return false;
			}

			typeInjection = TypeInjectionCache.GetOrAdd(type, (t) => new TypeInjectionCache(t));
			return true;
		}
	}
}