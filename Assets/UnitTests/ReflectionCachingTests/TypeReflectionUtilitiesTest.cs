using System;
using System.Linq;
using System.Reflection;
using ImpossibleOdds.ReflectionCaching;
using NUnit.Framework;

namespace Tests
{
	public class TypeReflectionUtilitiesTest
	{
		[AttributeUsage(AttributeTargets.All, Inherited = true, AllowMultiple = false)]
		private sealed class MarkerAttribute : Attribute
		{ }

		private class BaseClass
		{
			public static int UnmarkedStatic = 0;

			[Marker]
			public static int markedStaticField = 0;

			[Marker]
			private int basePrivateField = 0;

			[Marker]
			public int hiddenField = 0;

			public int unmarkedField = 0;

			[Marker]
			public virtual int VirtualProperty { get; set; }

			[Marker]
			public virtual int GetterOnlyOverride { get; set; }

			[Marker]
			public virtual void VirtualMethod()
			{ }

			[Marker]
			private void BasePrivateMethod()
			{ }

			public int BasePrivateFieldValue => basePrivateField;
		}

		private class DerivedClass : BaseClass
		{
			[Marker]
			public new int hiddenField = 0;

			[Marker]
			public int derivedField = 0;

			// Attribute is inherited from the base definition.
			public override int VirtualProperty { get; set; }

			public override int GetterOnlyOverride => base.GetterOnlyOverride;

			public override void VirtualMethod()
			{ }
		}

		private class MostDerivedClass : DerivedClass
		{
			public override void VirtualMethod()
			{ }
		}

		private static MemberInfo[] Find(Type type, MemberTypes memberTypes = TypeReflectionUtilities.DefaultMemberTypes, BindingFlags bindingFlags = TypeReflectionUtilities.DefaultBindingFlags)
		{
			return TypeReflectionUtilities.FindAllMembersWithAttribute(type, typeof(MarkerAttribute), false, memberTypes, bindingFlags).ToArray();
		}

		private static string[] Describe(MemberInfo[] members)
		{
			return members.Select(m => $"{m.DeclaringType.Name}.{m.Name}").OrderBy(s => s).ToArray();
		}

		[Test]
		public void OverriddenMembersAreOnlyReturnedOnceAsTheMostDerivedImplementation()
		{
			MemberInfo[] members = Find(typeof(MostDerivedClass));
			MemberInfo[] virtualMethods = members.Where(m => m.Name == nameof(BaseClass.VirtualMethod)).ToArray();
			Assert.AreEqual(1, virtualMethods.Length);
			Assert.AreEqual(typeof(MostDerivedClass), virtualMethods[0].DeclaringType);

			Assert.AreEqual(1, members.Count(m => m.Name == nameof(BaseClass.VirtualProperty)));
			Assert.AreEqual(1, members.Count(m => m.Name == nameof(BaseClass.GetterOnlyOverride)));
		}

		// Private members of base types are included, hidden fields are both kept, and unmarked members are left out.
		[TestCase(TypeReflectionUtilities.DefaultMemberTypes, new[]
		{
			"BaseClass.basePrivateField", "BaseClass.hiddenField", "DerivedClass.derivedField", "DerivedClass.hiddenField",
			"DerivedClass.GetterOnlyOverride", "DerivedClass.VirtualProperty",
			"BaseClass.BasePrivateMethod", "DerivedClass.VirtualMethod"
		})]
		[TestCase(MemberTypes.Field, new[] { "BaseClass.basePrivateField", "BaseClass.hiddenField", "DerivedClass.derivedField", "DerivedClass.hiddenField" })]
		[TestCase(MemberTypes.Property, new[] { "DerivedClass.GetterOnlyOverride", "DerivedClass.VirtualProperty" })]
		[TestCase(MemberTypes.Method, new[] { "BaseClass.BasePrivateMethod", "DerivedClass.VirtualMethod" })]
		public void FindsMarkedMembersOfTheRequestedKindsAcrossTheTypeChain(MemberTypes memberTypes, string[] expected)
		{
			CollectionAssert.AreEquivalent(expected, Describe(Find(typeof(DerivedClass), memberTypes)));
		}

		[Test]
		public void StaticMembersOnlyWithStaticBindingFlag()
		{
			Assert.IsFalse(Find(typeof(DerivedClass)).Any(m => m.Name == nameof(BaseClass.markedStaticField)));
			Assert.IsTrue(Find(typeof(BaseClass), bindingFlags: TypeReflectionUtilities.DefaultBindingFlags | BindingFlags.Static).Any(m => m.Name == nameof(BaseClass.markedStaticField)));
		}
	}
}
