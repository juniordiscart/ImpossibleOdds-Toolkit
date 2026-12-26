namespace ImpossibleOdds.Tests
{
	using NUnit.Framework;
	using UnityEngine;

	public class ScriptOrderAttributeTests
	{
		private class Target : MonoBehaviour { }

		[ExecuteAt(5), ExecuteBefore(typeof(Target)), ExecuteAfter(typeof(Target))]
		private class Base : MonoBehaviour { }

		private class Derived : Base { }

		private class Plain : MonoBehaviour { }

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
	}
}
