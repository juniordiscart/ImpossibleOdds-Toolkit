namespace ImpossibleOdds.Tests
{
	using System;
	using System.Collections.Generic;
	using System.Text.RegularExpressions;
	using NUnit.Framework;
	using UnityEngine;
	using UnityEngine.TestTools;

	public class ScriptOrderAttributeTests
	{
		private class Target : MonoBehaviour { }

		[ExecuteAt(5), ExecuteBefore(typeof(Target)), ExecuteAfter(typeof(Target))]
		private class Base : MonoBehaviour { }

		private class Derived : Base { }

		private class Plain : MonoBehaviour { }

		private class First : MonoBehaviour { }

		private class Second : MonoBehaviour { }

		[ExecuteBefore(typeof(First), typeof(SelfReference), typeof(Second))]
		private class SelfReference : MonoBehaviour { }

		[ExecuteAfter(typeof(First), typeof(string), typeof(Second))]
		private class NonMonoBehaviourTarget : MonoBehaviour { }

		[Test]
		public void AttributesOnBaseClass_AreReadForDerivedClass()
		{
			Assert.AreEqual(5, ScriptOrderManager.GetFixedOrder(typeof(Derived)));
			CollectionAssert.AreEqual(new[] { typeof(Target) }, ScriptOrderManager.GetExecuteBefore(typeof(Derived)));
			CollectionAssert.AreEqual(new[] { typeof(Target) }, ScriptOrderManager.GetExecuteAfter(typeof(Derived)));
		}

		[Test]
		public void NoAttributes_ReturnsNothing()
		{
			Assert.IsNull(ScriptOrderManager.GetFixedOrder(typeof(Plain)));
			Assert.IsEmpty(ScriptOrderManager.GetExecuteBefore(typeof(Plain)));
			Assert.IsEmpty(ScriptOrderManager.GetExecuteAfter(typeof(Plain)));
		}

		[Test]
		public void RuleTargets_Null_ThrowArgumentNullException()
		{
			Assert.Throws<ArgumentNullException>(() => new ExecuteBeforeAttribute((Type[])null));
			Assert.Throws<ArgumentNullException>(() => new ExecuteBeforeAttribute(typeof(Target), null));
			Assert.Throws<ArgumentNullException>(() => new ExecuteAfterAttribute((Type[])null));
			Assert.Throws<ArgumentNullException>(() => new ExecuteAfterAttribute(typeof(Target), null));
		}

		[Test]
		public void RuleTargets_NotAMonoBehaviour_AreAcceptedByTheAttribute()
		{
			// Checked per rule when the order is applied, so that one invalid target doesn't take the other rules down with it.
			CollectionAssert.AreEqual(new[] { typeof(First), typeof(string), typeof(Second) }, ScriptOrderManager.GetExecuteAfter(typeof(NonMonoBehaviourTarget)));
		}

		[Test]
		public void AddRules_SelfReference_IsIgnoredAndTheOtherRulesApply()
		{
			Dictionary<Type, ScriptExecutionInfo> scripts = CreateScripts(typeof(First), typeof(Second), typeof(SelfReference));

			LogAssert.Expect(LogType.Warning, new Regex("SelfReference that refers to itself is ignored"));
			ScriptOrderManager.AddRules(scripts[typeof(SelfReference)], scripts);

			CollectionAssert.AreEquivalent(new[] { scripts[typeof(First)], scripts[typeof(Second)] }, scripts[typeof(SelfReference)].ExecuteBefore);
		}

		[Test]
		public void AddRules_TargetThatIsNotAMonoBehaviour_IsIgnoredAndTheOtherRulesApply()
		{
			Dictionary<Type, ScriptExecutionInfo> scripts = CreateScripts(typeof(First), typeof(Second), typeof(NonMonoBehaviourTarget));

			LogAssert.Expect(LogType.Warning, new Regex("refers to String is ignored"));
			ScriptOrderManager.AddRules(scripts[typeof(NonMonoBehaviourTarget)], scripts);

			CollectionAssert.AreEquivalent(new[] { scripts[typeof(First)], scripts[typeof(Second)] }, scripts[typeof(NonMonoBehaviourTarget)].ExecuteAfter);
		}

		private static Dictionary<Type, ScriptExecutionInfo> CreateScripts(params Type[] types)
		{
			Dictionary<Type, ScriptExecutionInfo> scripts = new Dictionary<Type, ScriptExecutionInfo>();
			foreach (Type type in types)
			{
				scripts[type] = new ScriptExecutionInfo(null, type, 0);
			}

			return scripts;
		}
	}
}
