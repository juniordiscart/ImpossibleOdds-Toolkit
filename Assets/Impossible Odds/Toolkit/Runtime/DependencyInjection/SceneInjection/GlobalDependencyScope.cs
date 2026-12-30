using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ImpossibleOdds.ReflectionCaching;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImpossibleOdds.DependencyInjection
{

	/// <summary>
	/// A dependency injection scope that manages resources that are global to the project.
	/// </summary>
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: reset by ResetGlobalScope at the start of every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public class GlobalDependencyScope : IDependencyScope
	{
		#region Static
		private static readonly object InitializationLock = new object();
		private static GlobalDependencyScope globalScope = null;

		/// <summary>
		/// The global dependency scope. It is created when accessed for the first time, if it doesn't exist yet.
		/// By default, it is created before the first scene is loaded, unless automatic initialization is disabled in the project settings.
		/// </summary>
		public static IDependencyScope GlobalScope => Initialize();

		/// <summary>
		/// Does the global dependency scope exist already? Checking this doesn't create it.
		/// </summary>
		public static bool Exists => globalScope != null;

		/// <summary>
		/// Defines whether the global scope should inject its resources when a scene has been loaded.
		/// It's set back to its default at the start of every Play session.
		/// </summary>
		public static bool AutoInjectLoadedScenes { get; set; } = DefaultAutoInjectLoadedScenes;

#if IMPOSSIBLE_ODDS_DEPENDENCY_INJECTION_DISABLE_GLOBAL_AUTO_INJECT
		private const bool DefaultAutoInjectLoadedScenes = false;
#else
		private const bool DefaultAutoInjectLoadedScenes = true;
#endif

		/// <summary>
		/// Creates the global dependency scope, if it doesn't exist yet.
		/// Call this to control when the global scope is created, when its automatic initialization is disabled in the project settings.
		/// </summary>
		/// <returns>The global dependency scope.</returns>
		public static IDependencyScope Initialize()
		{
			if (globalScope != null)
			{
				return globalScope;
			}

			lock (InitializationLock)
			{
				if (globalScope == null)
				{
					globalScope = new GlobalDependencyScope();
				}

				return globalScope;
			}
		}

#if !IMPOSSIBLE_ODDS_DEPENDENCY_INJECTION_DISABLE_GLOBAL_SCOPE_INITIALIZATION
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void InitializeBeforeSceneLoad()
		{
			Initialize();
		}
#endif

		/// <summary>
		/// Starts every Play Mode session without a global scope and with the default auto-inject setting, also when domain reloading is disabled.
		/// </summary>
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetGlobalScope()
		{
			AutoInjectLoadedScenes = DefaultAutoInjectLoadedScenes;
			if (globalScope != null)
			{
				SceneManager.sceneLoaded -= globalScope.OnSceneLoaded;
				globalScope = null;
			}
		}
		#endregion

		/// <inheritdoc />
		public IDependencyContainer DependencyContainer { get; private set; } = new DependencyContainer(GlobalContainerName);

		private const string GlobalContainerName = "Global";

		private GlobalDependencyScope()
		{
			InitializeGlobalContainer();
			this.InitializeGlobalScope();
			SceneManager.sceneLoaded += OnSceneLoaded;
		}

		/// <summary>
		/// Injects the currently active scene with the global resources.
		/// </summary>
		public void Inject()
		{
			SceneManager.GetActiveScene().GetRootGameObjects().Inject(DependencyContainer, true);
		}

		private void InitializeGlobalContainer()
		{
			IEnumerable<MethodInfo> containerProviderMethods = FindStaticMethods(typeof(GlobalContainerProviderAttribute));

			if (containerProviderMethods.Any())
			{
				containerProviderMethods = containerProviderMethods.OrderByDescending(m => m.GetCustomAttribute<GlobalContainerProviderAttribute>(false).Priority);
				MethodInfo containerProviderMethod = containerProviderMethods.First();

				if (containerProviderMethod.ReturnType == null)
				{
					throw new DependencyInjectionException($"The method '{containerProviderMethod.Name}' defined on type '{containerProviderMethod.DeclaringType.FullName}' is marked as a dependency container provider for the global dependency scope, but does has no return value defined.");
				}
				else if (!typeof(IDependencyContainer).IsAssignableFrom(containerProviderMethod.ReturnType))
				{
					throw new DependencyInjectionException($"The method '{containerProviderMethod.Name}' defined on type '{containerProviderMethod.DeclaringType.FullName}' is marked as a dependency container provider for the global dependency scope, but the return type is not assignable from type '{typeof(IDependencyContainer).Name}'.");
				}

				DependencyContainer = containerProviderMethod.Invoke(null, null) as IDependencyContainer;
				if ((DependencyContainer is DependencyContainer container) && string.IsNullOrEmpty(container.Name))
				{
					container.Name = GlobalContainerName;
				}
			}
			else
			{
				DependencyContainer = new DependencyContainer(GlobalContainerName);
			}
		}

		private void InitializeGlobalScope()
		{
			// Find all global scope initialization methods.
			IEnumerable<MethodInfo> scopeInitMethods = FindStaticMethods(typeof(GlobalScopeInstallerAttribute));
			scopeInitMethods = scopeInitMethods.OrderBy(m => m.GetCustomAttribute<GlobalScopeInstallerAttribute>(false).InstallPriority);

			// Parameter list used to invoke the global scope installers.
			object[] paramList = new object[] { DependencyContainer };

			Type currentContainerType = DependencyContainer.GetType();
			foreach (MethodInfo scopeInitMethod in scopeInitMethods)
			{
				ParameterInfo[] parameters = scopeInitMethod.GetParameters();

				// Perform final check on scope installer method parameters.
				if ((parameters.Length == 1) && parameters[0].ParameterType.IsAssignableFrom(currentContainerType))
				{
					scopeInitMethod.Invoke(null, paramList);
				}
			}
		}

		private IEnumerable<MethodInfo> FindStaticMethods(Type attributeType)
		{
			List<MethodInfo> methods = new List<MethodInfo>();
			foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				foreach (Type type in TypeReflectionUtilities.GetLoadableTypes(assembly))
				{
					foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
					{
						if (Attribute.IsDefined(method, attributeType, false))
						{
							methods.Add(method);
						}
					}
				}
			}

			return methods;
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode sceneLoadMode)
		{
			if (AutoInjectLoadedScenes)
			{
				scene.GetRootGameObjects().Inject(DependencyContainer, true);
			}
		}
	}
}