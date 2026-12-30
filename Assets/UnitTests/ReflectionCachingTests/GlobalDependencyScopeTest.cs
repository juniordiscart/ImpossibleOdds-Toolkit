using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ImpossibleOdds.DependencyInjection;
using NUnit.Framework;
using UnityEngine.SceneManagement;

namespace Tests
{
	/// <summary>
	/// Tests the creation of the global dependency scope. Each test starts and ends without a global scope,
	/// using the same reset that runs at the start of every Play Mode session.
	/// </summary>
	public class GlobalDependencyScopeTest
	{
		private static void ResetGlobalScope()
		{
			MethodInfo reset = typeof(GlobalDependencyScope).GetMethod("ResetGlobalScope", BindingFlags.Static | BindingFlags.NonPublic);
			Assert.IsNotNull(reset, "The global scope's reset method wasn't found.");
			reset.Invoke(null, null);
		}

		/// <summary>
		/// The number of global scopes listening for loaded scenes.
		/// </summary>
		private static int CountSceneLoadedListeners()
		{
			FieldInfo eventField = typeof(SceneManager).GetField("sceneLoaded", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
			if (eventField == null)
			{
				Assert.Inconclusive("The backing field of SceneManager.sceneLoaded wasn't found in this Unity version.");
			}

			Delegate listeners = (Delegate)eventField.GetValue(null);
			return (listeners == null) ? 0 : listeners.GetInvocationList().Count(listener => listener.Target is GlobalDependencyScope);
		}

		// The installers below are found by every global scope that is created, also in Play Mode. They only record while a test asks for it.
		private static volatile bool recordInstallers = false;
		private static readonly List<(string name, IDependencyContainer container)> installerCalls = new List<(string, IDependencyContainer)>();

		// Declared before the one with the lower priority, so that the order can't come from the declaration order.
		[GlobalScopeInstaller(10)]
		private static void HighPriorityInstaller(IDependencyContainer container)
		{
			if (recordInstallers)
			{
				installerCalls.Add(("high", container));
			}
		}

		[GlobalScopeInstaller(-10)]
		private static void LowPriorityInstaller(IDependencyContainer container)
		{
			if (recordInstallers)
			{
				installerCalls.Add(("low", container));
			}
		}

		[SetUp]
		public void SetUp()
		{
			ResetGlobalScope();
		}

		[TearDown]
		public void TearDown()
		{
			ResetGlobalScope();
		}

		[Test]
		public void ExistsDoesNotCreateTheScope()
		{
			Assert.IsFalse(GlobalDependencyScope.Exists);
			Assert.IsFalse(GlobalDependencyScope.Exists);
		}

		[Test]
		public void AccessingGlobalScopeCreatesIt()
		{
			IDependencyScope scope = GlobalDependencyScope.GlobalScope;

			Assert.IsNotNull(scope);
			Assert.IsTrue(GlobalDependencyScope.Exists);
			Assert.IsNotNull(scope.DependencyContainer);
		}

		[Test]
		public void InitializeCreatesTheScopeOnce()
		{
			IDependencyScope first = GlobalDependencyScope.Initialize();
			IDependencyScope second = GlobalDependencyScope.Initialize();

			Assert.IsNotNull(first);
			Assert.AreSame(first, second);
			Assert.AreSame(first, GlobalDependencyScope.GlobalScope);
		}

		[Test]
		public void ConcurrentInitializationCreatesASingleScope()
		{
			IDependencyScope[] scopes = new IDependencyScope[16];
			Parallel.For(0, scopes.Length, i => scopes[i] = GlobalDependencyScope.Initialize());

			Assert.IsTrue(scopes.All(scope => ReferenceEquals(scope, scopes[0])));
			Assert.AreEqual(1, CountSceneLoadedListeners());
		}

		[Test]
		public void ResetDiscardsTheScopeAndStopsItListeningForScenes()
		{
			IDependencyScope first = GlobalDependencyScope.Initialize();
			Assert.AreEqual(1, CountSceneLoadedListeners());

			ResetGlobalScope();
			Assert.IsFalse(GlobalDependencyScope.Exists);
			Assert.AreEqual(0, CountSceneLoadedListeners());

			IDependencyScope second = GlobalDependencyScope.Initialize();
			Assert.AreNotSame(first, second);
			Assert.AreEqual(1, CountSceneLoadedListeners());
		}

		[Test]
		public void ResetRestoresTheDefaultAutoInjectSetting()
		{
			// Without a domain reload, a value set during one Play session would otherwise carry into the next.
			FieldInfo defaultField = typeof(GlobalDependencyScope).GetField("DefaultAutoInjectLoadedScenes", BindingFlags.Static | BindingFlags.NonPublic);
			Assert.IsNotNull(defaultField, "The default auto-inject setting wasn't found.");
			bool defaultValue = (bool)defaultField.GetValue(null);

			GlobalDependencyScope.AutoInjectLoadedScenes = !defaultValue;
			ResetGlobalScope();

			Assert.AreEqual(defaultValue, GlobalDependencyScope.AutoInjectLoadedScenes);
		}

		[Test]
		public void InstallersReceiveTheGlobalContainerInPriorityOrder()
		{
			installerCalls.Clear();
			recordInstallers = true;
			try
			{
				IDependencyScope scope = GlobalDependencyScope.Initialize();

				CollectionAssert.AreEqual(new[] { "low", "high" }, installerCalls.Select(call => call.name));
				Assert.IsTrue(installerCalls.All(call => ReferenceEquals(call.container, scope.DependencyContainer)));
			}
			finally
			{
				recordInstallers = false;
				installerCalls.Clear();
			}
		}

		[Test]
		public void GlobalContainerIsNamed()
		{
			Assert.IsInstanceOf<DependencyContainer>(GlobalDependencyScope.GlobalScope.DependencyContainer);
			Assert.AreEqual("Global", ((DependencyContainer)GlobalDependencyScope.GlobalScope.DependencyContainer).Name);
		}
	}
}
