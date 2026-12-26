using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Caching;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	public class SerializationReflectionMapTest
	{
		[XmlObject]
		public class XmlKeylessProbe
		{
			[XmlElement]
			public int a;

			[XmlElement]
			public int b;

			[XmlElement("C")]
			public int c;

			[XmlAttribute]
			public int d;

			[XmlAttribute]
			public int e;
		}

		[XmlObject]
		public class XmlSameKeyDifferentKind
		{
			[XmlElement("N")]
			public int element;

			[XmlAttribute("N")]
			public int attribute;
		}

		[XmlObject]
		public class XmlHidingBase
		{
			[XmlElement("Value")]
			public int value;
		}

		[XmlObject]
		public class XmlHidingDerived : XmlHidingBase
		{
			[XmlElement("Value")]
			public new string value;
		}

		[JsonObject]
		public class JsonKeylessProbe
		{
			[JsonField]
			public int a;

			[JsonField]
			public int b;

			[JsonField("x")]
			public int c;
		}

		[JsonObject]
		public class CallbackBase
		{
			// Deserialization does not run constructors or field initializers.
			private List<string> calls;

			public List<string> Calls => calls ?? (calls = new List<string>());

			[OnJsonDeserialized]
			protected virtual void OnDeserialized()
			{
				Calls.Add("Base");
			}

			[OnJsonDeserialized]
			private void BasePrivateCallback()
			{
				Calls.Add("BasePrivate");
			}
		}

		[JsonObject]
		public class CallbackDerived : CallbackBase
		{
			protected override void OnDeserialized()
			{
				Calls.Add("Derived");
			}
		}

		[JsonObject]
		public class RequiredProbe
		{
			[JsonField, JsonRequired]
			public string required;

			[JsonField, JsonRequired(NullCheck = true)]
			public string requiredNotNull;

			[JsonField]
			public string optional;
		}

		[JsonObject]
		public class PropertyBase
		{
			[JsonField]
			public virtual int Value { get; set; }
		}

		[JsonObject]
		public class PropertyGetterOverride : PropertyBase
		{
			public override int Value => base.Value + 0;
		}

		[JsonObject]
		public class ComputedProperty
		{
			[JsonField]
			public int Computed => 42;
		}

		private static string[] Names(IEnumerable<ISerializableMember> members)
		{
			return members.Select(m => m.Member.Name).OrderBy(n => n).ToArray();
		}

		[Test]
		public void SerializableMembersMatchAbstractAttributeType()
		{
			ISerializableMember[] members = SerializationUtilities.GetTypeMap(typeof(XmlKeylessProbe)).GetSerializableMembers(typeof(AbstractXmlMemberAttribute));
			CollectionAssert.AreEqual(new[] { "a", "b", "c", "d", "e" }, Names(members));
		}

		[Test]
		public void UniqueMembersKeepKeylessXmlMembers()
		{
			ISerializableMember[] members = SerializationUtilities.GetTypeMap(typeof(XmlKeylessProbe)).GetUniqueSerializableMembers(typeof(AbstractXmlMemberAttribute));
			CollectionAssert.AreEqual(new[] { "a", "b", "c", "d", "e" }, Names(members));
		}

		[Test]
		public void UniqueMembersKeepKeylessJsonMembers()
		{
			ISerializableMember[] members = SerializationUtilities.GetTypeMap(typeof(JsonKeylessProbe)).GetUniqueSerializableMembers(typeof(JsonFieldAttribute));
			CollectionAssert.AreEqual(new[] { "a", "b", "c" }, Names(members));
		}

		[Test]
		public void UniqueMembersKeepSameKeyOfDifferentKind()
		{
			ISerializableMember[] members = SerializationUtilities.GetTypeMap(typeof(XmlSameKeyDifferentKind)).GetUniqueSerializableMembers(typeof(AbstractXmlMemberAttribute));
			Assert.AreEqual(2, members.Length);
		}

		[Test]
		public void UniqueMembersPreferMostDerivedMemberWithSameKey()
		{
			ISerializationReflectionMap map = SerializationUtilities.GetTypeMap(typeof(XmlHidingDerived));
			Assert.AreEqual(2, map.GetSerializableMembers(typeof(AbstractXmlMemberAttribute)).Length);

			ISerializableMember[] unique = map.GetUniqueSerializableMembers(typeof(AbstractXmlMemberAttribute));
			Assert.AreEqual(1, unique.Length);
			Assert.AreEqual(typeof(XmlHidingDerived), unique[0].Member.DeclaringType);
			Assert.AreEqual(typeof(string), unique[0].MemberType);
		}

		[Test]
		public void MapResultsAreCached()
		{
			Assert.AreSame(SerializationUtilities.GetTypeMap(typeof(XmlKeylessProbe)), SerializationUtilities.GetTypeMap(typeof(XmlKeylessProbe)));

			ISerializationReflectionMap map = SerializationUtilities.GetTypeMap(typeof(XmlKeylessProbe));
			Assert.AreSame(map.GetSerializableMembers(typeof(AbstractXmlMemberAttribute)), map.GetSerializableMembers(typeof(AbstractXmlMemberAttribute)));
			Assert.AreSame(map.GetUniqueSerializableMembers(typeof(AbstractXmlMemberAttribute)), map.GetUniqueSerializableMembers(typeof(AbstractXmlMemberAttribute)));
		}

		[Test]
		public void ClearingCachesRebuildsMaps()
		{
			ISerializationReflectionMap before = SerializationUtilities.GetTypeMap(typeof(XmlKeylessProbe));
			bool cleared = false;
			Action onCleared = () => cleared = true;
			SerializationUtilities.CachesCleared += onCleared;

			try
			{
				SerializationUtilities.ClearCaches();
			}
			finally
			{
				SerializationUtilities.CachesCleared -= onCleared;
			}

			ISerializationReflectionMap after = SerializationUtilities.GetTypeMap(typeof(XmlKeylessProbe));
			Assert.IsTrue(cleared);
			Assert.AreNotSame(before, after);
			Assert.AreEqual(before.GetUniqueSerializableMembers(typeof(AbstractXmlMemberAttribute)).Count(), after.GetUniqueSerializableMembers(typeof(AbstractXmlMemberAttribute)).Count());
		}

		[Test]
		public void SerializableFieldGetAndSet()
		{
			ISerializableMember member = SerializationUtilities.GetTypeMap(typeof(JsonKeylessProbe)).GetSerializableMembers(typeof(JsonFieldAttribute)).Single(m => m.Member.Name == "b");
			JsonKeylessProbe probe = new JsonKeylessProbe();
			member.SetValue(probe, 7);
			Assert.AreEqual(7, probe.b);
			Assert.AreEqual(7, member.GetValue(probe));
			Assert.AreEqual(typeof(int), member.MemberType);
			Assert.IsInstanceOf<JsonFieldAttribute>(member.Attribute);
		}

		[Test]
		public void OverriddenPropertyWithOnlyGetterCanStillBeSet()
		{
			ISerializableMember[] members = SerializationUtilities.GetTypeMap(typeof(PropertyGetterOverride)).GetSerializableMembers(typeof(JsonFieldAttribute));
			Assert.AreEqual(1, members.Length);

			PropertyGetterOverride target = new PropertyGetterOverride();
			members[0].SetValue(target, 5);
			Assert.AreEqual(5, target.Value);
			Assert.AreEqual(5, members[0].GetValue(target));
		}

		[Test]
		public void GetterOnlyPropertyIsSerialized()
		{
			string json = JsonProcessor.Serialize(new ComputedProperty());
			StringAssert.Contains("\"Computed\":42", json);
		}

		[Test]
		public void CallbacksIncludePrivateBaseMethodsAndOverridesOnce()
		{
			ISerializationCallback[] callbacks = SerializationUtilities.GetTypeMap(typeof(CallbackDerived)).GetSerializationCallbackMethods(typeof(OnJsonDeserializedAttribute));
			Assert.AreEqual(2, callbacks.Length);

			CallbackDerived result = JsonProcessor.Deserialize<CallbackDerived>("{}");
			CollectionAssert.AreEquivalent(new[] { "Derived", "BasePrivate" }, result.Calls);
		}

		[Test]
		public void RequiredMembersAreDetected()
		{
			ISerializationReflectionMap map = SerializationUtilities.GetTypeMap(typeof(RequiredProbe));
			FieldInfo required = typeof(RequiredProbe).GetField(nameof(RequiredProbe.required));
			FieldInfo requiredNotNull = typeof(RequiredProbe).GetField(nameof(RequiredProbe.requiredNotNull));
			FieldInfo optional = typeof(RequiredProbe).GetField(nameof(RequiredProbe.optional));

			Assert.IsTrue(map.IsMemberRequired(required, typeof(JsonRequiredAttribute)));
			Assert.IsTrue(map.IsMemberRequired(requiredNotNull, typeof(JsonRequiredAttribute)));
			Assert.IsFalse(map.IsMemberRequired(optional, typeof(JsonRequiredAttribute)));

			Assert.IsTrue(map.TryGetRequiredMemberInfo(requiredNotNull, typeof(JsonRequiredAttribute), out IRequiredSerializableMember info));
			Assert.IsTrue(info.RequiredParameterAttribute.NullCheck);
			Assert.IsFalse(map.TryGetRequiredMemberInfo(optional, typeof(JsonRequiredAttribute), out _));
		}

		[Test]
		public void RequiredMembersAreEnforcedWhenDeserializing()
		{
			Assert.Catch(() => JsonProcessor.Deserialize<RequiredProbe>("{\"requiredNotNull\":\"x\"}"));
			Assert.Catch(() => JsonProcessor.Deserialize<RequiredProbe>("{\"required\":\"a\",\"requiredNotNull\":null}"));

			RequiredProbe result = JsonProcessor.Deserialize<RequiredProbe>("{\"required\":null,\"requiredNotNull\":\"x\"}");
			Assert.AreEqual("x", result.requiredNotNull);
		}

		[Test]
		public void XmlRoundTripKeepsKeylessMembers()
		{
			XmlKeylessProbe source = new XmlKeylessProbe() { a = 1, b = 2, c = 3, d = 4, e = 5 };
			string xml = XmlProcessor.Serialize(source);
			StringAssert.Contains("<b>2</b>", xml);
			StringAssert.Contains("e=\"5\"", xml);

			XmlKeylessProbe result = XmlProcessor.Deserialize<XmlKeylessProbe>(xml);
			Assert.AreEqual(new[] { 1, 2, 3, 4, 5 }, new[] { result.a, result.b, result.c, result.d, result.e });
		}
	}
}
