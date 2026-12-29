using System;
using System.Collections;
using System.Collections.Generic;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Type information of objects serialized as JSON arrays, stored at an index of the array.
	/// </summary>
	public class JsonSequenceTypeResolutionTest
	{
		// Both orders of the type attributes, as the most derived type should win whichever is found first.
		[JsonArray]
		[JsonTypeIndex(typeof(Derived))]
		[JsonTypeIndex(typeof(MoreDerived))]
		public class Base
		{
			[JsonIndex(1)]
			public int A;
		}

		[JsonArray]
		public class Derived : Base
		{
			[JsonIndex(2)]
			public int B;
		}

		[JsonArray]
		public class MoreDerived : Derived
		{
			[JsonIndex(3)]
			public int C;
		}

		[JsonArray]
		[JsonTypeIndex(typeof(ReversedMoreDerived))]
		[JsonTypeIndex(typeof(ReversedDerived))]
		public class ReversedBase
		{
			[JsonIndex(1)]
			public int A;
		}

		[JsonArray]
		public class ReversedDerived : ReversedBase
		{
			[JsonIndex(2)]
			public int B;
		}

		[JsonArray]
		public class ReversedMoreDerived : ReversedDerived
		{
			[JsonIndex(3)]
			public int C;
		}

		/// <summary>
		/// Stores its type information at index 2, rather than at the default index 0 used by the JSON definition.
		/// </summary>
		[JsonArray]
		[JsonTypeIndex(typeof(OverriddenDerived), IndexOverride = 2)]
		public class OverriddenBase
		{
			[JsonIndex(0)]
			public int A;

			[JsonIndex(1)]
			public int B;
		}

		[JsonArray]
		public class OverriddenDerived : OverriddenBase
		{
			[JsonIndex(3)]
			public int C;
		}

		[Test]
		public void TheMostDerivedTypeIsWritten()
		{
			IList data = (IList)JsonProcessor.Deserialize(JsonProcessor.Serialize(new MoreDerived()));
			IList reversedData = (IList)JsonProcessor.Deserialize(JsonProcessor.Serialize(new ReversedMoreDerived()));

			Assert.That(data[0], Is.EqualTo(nameof(MoreDerived)));
			Assert.That(reversedData[0], Is.EqualTo(nameof(ReversedMoreDerived)));
		}

		[Test]
		public void TheMostDerivedTypeIsReadBack()
		{
			Base result = JsonProcessor.Deserialize<Base>(JsonProcessor.Serialize(new MoreDerived { A = 1, B = 2, C = 3 }));
			ReversedBase reversedResult = JsonProcessor.Deserialize<ReversedBase>(JsonProcessor.Serialize(new ReversedMoreDerived { A = 1, B = 2, C = 3 }));

			Assert.That(result, Is.TypeOf<MoreDerived>());
			Assert.That(((MoreDerived)result).C, Is.EqualTo(3));
			Assert.That(reversedResult, Is.TypeOf<ReversedMoreDerived>());
			Assert.That(((ReversedMoreDerived)reversedResult).C, Is.EqualTo(3));
		}

		[Test]
		public void AnIntermediateTypeIsReadBackAsItself()
		{
			Base result = JsonProcessor.Deserialize<Base>(JsonProcessor.Serialize(new Derived { A = 1, B = 2 }));

			Assert.That(result, Is.TypeOf<Derived>());
			Assert.That(((Derived)result).B, Is.EqualTo(2));
		}

		[Test]
		public void TypeInformationAtAnOverriddenIndexIsReadBack()
		{
			string json = JsonProcessor.Serialize(new OverriddenDerived { A = 1, B = 2, C = 3 });
			OverriddenBase result = JsonProcessor.Deserialize<OverriddenBase>(json);

			Assert.That(((IList)JsonProcessor.Deserialize(json))[2], Is.EqualTo(nameof(OverriddenDerived)));
			Assert.That(result, Is.TypeOf<OverriddenDerived>());
			Assert.That(((OverriddenDerived)result).C, Is.EqualTo(3));
		}

		[Test]
		public void TheFeatureFindsTheTypeAtAValidIndex()
		{
			SequenceTypeResolutionFeature feature = new SequenceTypeResolutionFeature<JsonTypeIndexAttribute>(0);
			List<object> data = new List<object> { nameof(MoreDerived), 1, 2, 3 };

			Assert.That(feature.FindTypeInSourceData(typeof(Base), data, new SerializationContext(new JsonSerializationDefinition())), Is.EqualTo(typeof(MoreDerived)));
		}

		[Test]
		public void TheFeatureKeepsTheTypeWhenTheIndexIsPastTheEnd([Values(2, 3, 10)] int typeResolutionIndex)
		{
			SequenceTypeResolutionFeature feature = new SequenceTypeResolutionFeature<JsonTypeIndexAttribute>(typeResolutionIndex);
			List<object> data = new List<object> { nameof(MoreDerived), 1 };

			Assert.That(feature.FindTypeInSourceData(typeof(Base), data, new SerializationContext(new JsonSerializationDefinition())), Is.EqualTo(typeof(Base)));
		}

		[TestCase(-1)]
		[TestCase(int.MinValue)]
		public void TheFeatureRejectsANegativeIndex(int typeResolutionIndex)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => new SequenceTypeResolutionFeature<JsonTypeIndexAttribute>(typeResolutionIndex));
			Assert.That(exception.ParamName, Is.EqualTo("typeResolutionIndex"));
		}

		[Test]
		public void TheFeatureKeepsTheTypeWhenTheValueIsNull()
		{
			SequenceTypeResolutionFeature feature = new SequenceTypeResolutionFeature<JsonTypeIndexAttribute>(0);
			List<object> data = new List<object> { null, 1 };

			Assert.That(feature.FindTypeInSourceData(typeof(Base), data, new SerializationContext(new JsonSerializationDefinition())), Is.EqualTo(typeof(Base)));
		}
	}
}
