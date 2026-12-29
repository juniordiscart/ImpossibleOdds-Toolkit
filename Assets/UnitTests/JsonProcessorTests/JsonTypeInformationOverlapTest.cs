using System;
using System.Collections;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Type information may only share its index or key with a member when it's set explicitly, so that the member holds it.
	/// </summary>
	public class JsonTypeInformationOverlapTest
	{
		/// <summary>
		/// The type information is stored at the default index 0, where a member is stored as well.
		/// </summary>
		[JsonArray, JsonTypeIndex(typeof(AccidentalSequenceDerived), Value = "derived")]
		public class AccidentalSequenceBase
		{
			[JsonIndex(0)]
			public string Kind;

			[JsonIndex(1)]
			public int Value;
		}

		[JsonArray]
		public class AccidentalSequenceDerived : AccidentalSequenceBase
		{ }

		/// <summary>
		/// The member at the default index is only defined on a sub-type.
		/// </summary>
		[JsonArray, JsonTypeIndex(typeof(SequenceCat), Value = "cat")]
		public class SequenceAnimal
		{
			[JsonIndex(1)]
			public int Legs;
		}

		[JsonArray]
		public class SequenceCat : SequenceAnimal
		{ }

		[JsonArray]
		public class SequenceDog : SequenceAnimal
		{
			[JsonIndex(0)]
			public string Name;
		}

		/// <summary>
		/// The type information is explicitly stored at the index of the member, which holds the type information.
		/// </summary>
		[JsonArray, JsonTypeIndex(typeof(DeliberateSequenceDerived), Value = "derived", IndexOverride = 0)]
		public class DeliberateSequenceBase
		{
			[JsonIndex(0)]
			public string Kind;

			[JsonIndex(1)]
			public int Value;
		}

		[JsonArray]
		public class DeliberateSequenceDerived : DeliberateSequenceBase
		{ }

		[JsonObject, JsonType(typeof(AccidentalLookupDerived), Value = "derived")]
		public class AccidentalLookupBase
		{
			[JsonField(JsonSerializationDefinition.JsonDefaultTypeKey)]
			public string Kind;
		}

		[JsonObject]
		public class AccidentalLookupDerived : AccidentalLookupBase
		{ }

		[JsonObject, JsonType(typeof(DeliberateLookupDerived), Value = "derived", KeyOverride = "kind")]
		public class DeliberateLookupBase
		{
			[JsonField("kind")]
			public string Kind;
		}

		[JsonObject]
		public class DeliberateLookupDerived : DeliberateLookupBase
		{ }

		[Test]
		public void MemberAtTheDefaultTypeIndexThrowsWhenSerializing()
		{
			TestDelegate serialize = () => JsonProcessor.Serialize(new AccidentalSequenceBase { Kind = "derived", Value = 1 });

			JsonTestAssert.ThrowsMentioning<SerializationException>(serialize, nameof(AccidentalSequenceBase.Kind));
			JsonTestAssert.ThrowsMentioning<SerializationException>(serialize, nameof(JsonTypeIndexAttribute.IndexOverride));
		}

		[Test]
		public void MemberAtTheDefaultTypeIndexThrowsWhenDeserializing()
		{
			JsonTestAssert.ThrowsMentioning<SerializationException>(() => JsonProcessor.Deserialize<AccidentalSequenceBase>("[\"derived\",1]"), nameof(AccidentalSequenceBase.Kind));
		}

		[Test]
		public void SubTypeMemberAtTheDefaultTypeIndexThrows()
		{
			JsonTestAssert.ThrowsMentioning<SerializationException>(() => JsonProcessor.Serialize(new SequenceDog { Name = "cat" }), nameof(SequenceDog.Name));
			Assert.DoesNotThrow(() => JsonProcessor.Serialize(new SequenceCat()), "Types without an overlapping member are unaffected.");
		}

		[Test]
		public void MemberAtAnOverriddenTypeIndexHoldsTheTypeInformation()
		{
			string derivedJson = JsonProcessor.Serialize(new DeliberateSequenceDerived { Kind = "derived", Value = 1 });
			string baseJson = JsonProcessor.Serialize(new DeliberateSequenceBase { Kind = "other", Value = 2 });

			Assert.IsInstanceOf<DeliberateSequenceDerived>(JsonProcessor.Deserialize<DeliberateSequenceBase>(derivedJson));
			Assert.AreEqual(typeof(DeliberateSequenceBase), JsonProcessor.Deserialize<DeliberateSequenceBase>(baseJson).GetType());
			Assert.AreEqual("derived", ((IList)JsonProcessor.Deserialize(derivedJson))[0]);
		}

		[Test]
		public void MemberWithTheDefaultTypeKeyThrows()
		{
			JsonTestAssert.ThrowsMentioning<SerializationException>(() => JsonProcessor.Serialize(new AccidentalLookupBase { Kind = "derived" }), nameof(JsonTypeAttribute.KeyOverride));
			JsonTestAssert.ThrowsMentioning<SerializationException>(() => JsonProcessor.Deserialize<AccidentalLookupBase>($"{{\"{JsonSerializationDefinition.JsonDefaultTypeKey}\":\"derived\"}}"), nameof(AccidentalLookupBase.Kind));
		}

		[Test]
		public void MemberWithAnOverriddenTypeKeyHoldsTheTypeInformation()
		{
			string json = JsonProcessor.Serialize(new DeliberateLookupDerived { Kind = "derived" });

			Assert.IsInstanceOf<DeliberateLookupDerived>(JsonProcessor.Deserialize<DeliberateLookupBase>(json));
		}
	}
}
