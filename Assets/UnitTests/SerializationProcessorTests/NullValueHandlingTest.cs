using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Caching;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Tests the null value handling feature on its own, and the rules the custom object processors apply with it.
	/// </summary>
	public class NullValueHandlingTest
	{
		[JsonObject]
		public class Members
		{
			[JsonField]
			public string Plain;

			[JsonField(NullValueHandling = NullValueHandling.Include)]
			public string Included;

			[JsonField(NullValueHandling = NullValueHandling.Ignore)]
			public string Ignored;
		}

		[JsonArray]
		public class Indexed
		{
			// JsonIndex doesn't implement INullValueHandlingParameter.
			[JsonIndex(0)]
			public string Value;
		}

		/// <summary>
		/// A value that a processor serializes to null.
		/// </summary>
		public class Sentinel
		{ }

		[JsonObject]
		public class SentinelHolder
		{
			[JsonField]
			public Sentinel Value;
		}

		private class SentinelProcessor : ISerializationProcessor
		{
			public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
			{
				result = null;
				return objectToSerialize is Sentinel;
			}
		}

		/// <summary>
		/// The JSON definition, ignoring null values, with a processor in front that serializes a <see cref="Sentinel"/> to null.
		/// </summary>
		private class SentinelDefinition : ISerializationDefinition
		{
			private readonly JsonSerializationDefinition inner = new JsonSerializationDefinition { NullValueHandling = NullValueHandling.Ignore };

			public IReadOnlyList<ISerializationProcessor> SerializationProcessors { get; }
			public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors => inner.DeserializationProcessors;
			public HashSet<Type> SupportedTypes => inner.SupportedTypes;

			public SentinelDefinition()
			{
				SerializationProcessors = new ISerializationProcessor[] { new SentinelProcessor() }.Concat(inner.SerializationProcessors).ToArray();
			}
		}

		private static ISerializableMember GetMember(Type type, Type attributeType, string name)
		{
			return SerializationUtilities.GetTypeMap(type).GetSerializableMembers(attributeType).Single(member => member.Member.Name == name);
		}

		#region Feature
		[Test]
		public void DefaultHandlingIsInclude()
		{
			Assert.AreEqual(NullValueHandling.Include, new NullValueHandlingFeature().DefaultHandling);
			Assert.AreEqual(NullValueHandling.Ignore, new NullValueHandlingFeature(NullValueHandling.Ignore).DefaultHandling);
		}

		[Test]
		public void DefaultHandlingRejectsDefaultAndUndefinedValues()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new NullValueHandlingFeature(NullValueHandling.Default));

			NullValueHandlingFeature feature = new NullValueHandlingFeature();
			Assert.Throws<ArgumentOutOfRangeException>(() => feature.DefaultHandling = NullValueHandling.Default);
			Assert.Throws<ArgumentOutOfRangeException>(() => feature.DefaultHandling = (NullValueHandling)99);
			Assert.AreEqual(NullValueHandling.Include, feature.DefaultHandling);
		}

		[TestCase(NullValueHandling.Include)]
		[TestCase(NullValueHandling.Ignore)]
		public void MemberWithoutOverrideUsesTheDefault(NullValueHandling defaultHandling)
		{
			NullValueHandlingFeature feature = new NullValueHandlingFeature(defaultHandling);

			Assert.AreEqual(defaultHandling, feature.GetHandling(GetMember(typeof(Members), typeof(JsonFieldAttribute), nameof(Members.Plain))));
			Assert.AreEqual(defaultHandling, feature.GetHandling(GetMember(typeof(Indexed), typeof(JsonIndexAttribute), nameof(Indexed.Value))));
		}

		[TestCase(NullValueHandling.Include)]
		[TestCase(NullValueHandling.Ignore)]
		public void MemberOverrideTakesPrecedence(NullValueHandling defaultHandling)
		{
			NullValueHandlingFeature feature = new NullValueHandlingFeature(defaultHandling);

			Assert.AreEqual(NullValueHandling.Include, feature.GetHandling(GetMember(typeof(Members), typeof(JsonFieldAttribute), nameof(Members.Included))));
			Assert.AreEqual(NullValueHandling.Ignore, feature.GetHandling(GetMember(typeof(Members), typeof(JsonFieldAttribute), nameof(Members.Ignored))));
		}

		[Test]
		public void GetHandlingRejectsNull()
		{
			Assert.Throws<ArgumentNullException>(() => new NullValueHandlingFeature().GetHandling(null));
		}
		#endregion

		#region Processor rules
		[Test]
		public void ProcessorWithoutFeatureWritesAllNulls()
		{
			CustomObjectLookupProcessor processor = new CustomObjectLookupProcessor(new JsonLookupConfiguration());
			Assert.IsTrue(processor.TrySerialize(new Members(), new SerializationContext(new JsonSerializationDefinition()), out object result));

			IDictionary data = (IDictionary)result;
			Assert.AreEqual(3, data.Count);
			Assert.IsTrue(data.Contains(nameof(Members.Ignored)), "Member overrides are read by the feature, so without it they don't apply.");
		}

		[Test]
		public void ProcessorWithFeatureAppliesItsHandling()
		{
			CustomObjectLookupProcessor processor = new CustomObjectLookupProcessor(new JsonLookupConfiguration())
			{
				NullValueHandlingFeature = new NullValueHandlingFeature(NullValueHandling.Ignore)
			};

			Assert.IsTrue(processor.TrySerialize(new Members(), new SerializationContext(new JsonSerializationDefinition()), out object result));
			CollectionAssert.AreEquivalent(new[] { nameof(Members.Included) }, ((IDictionary)result).Keys);
		}

		[Test]
		public void TheMembersOwnValueDecides()
		{
			SerializationContext context = new SerializationContext(new SentinelDefinition());

			// A non-null value that is serialized to null is written, as the member has a value.
			IDictionary written = (IDictionary)Serializer.Serialize(new SentinelHolder { Value = new Sentinel() }, context);
			Assert.IsTrue(written.Contains(nameof(SentinelHolder.Value)));
			Assert.IsNull(written[nameof(SentinelHolder.Value)]);

			// A null value is left out, as the definition ignores null values.
			IDictionary ignored = (IDictionary)Serializer.Serialize(new SentinelHolder(), context);
			Assert.IsFalse(ignored.Contains(nameof(SentinelHolder.Value)));
		}
		#endregion
	}
}
