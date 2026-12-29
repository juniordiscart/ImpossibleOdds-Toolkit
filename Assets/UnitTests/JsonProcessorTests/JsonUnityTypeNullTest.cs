using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
	/// <summary>
	/// A component of a Unity type can't be null, like any other value type: it throws rather than becoming 0.
	/// The data is changed after serializing, rather than written as JSON text, so that each Unity type is checked in both of its representations.
	/// </summary>
	public class JsonUnityTypeNullTest
	{
		private static readonly object[] UnityValues =
		{
			new Vector2(1, 2),
			new Vector2Int(1, 2),
			new Vector3(1, 2, 3),
			new Vector3Int(1, 2, 3),
			new Vector4(1, 2, 3, 4),
			new Quaternion(0, 0, 0, 1),
			new Color(0.1f, 0.2f, 0.3f, 1f),
			new Color32(1, 2, 3, 4)
		};

		private static JsonSerializationDefinition CreateDefinition(PrimitiveProcessingMethod method)
		{
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			foreach (IUnityPrimitiveSwitchProcessor processor in definition.SerializationProcessors.OfType<IUnityPrimitiveSwitchProcessor>())
			{
				processor.ProcessingMethod = method;
			}

			return definition;
		}

		private static void AssertThrowsMentioning(TestDelegate action, string text)
		{
			JsonTestAssert.ThrowsMentioning<SerializationException>(action, text);
		}

		[TestCaseSource(nameof(UnityValues))]
		public void NullComponentInLookupThrows(object value)
		{
			SerializationContext context = new SerializationContext(CreateDefinition(PrimitiveProcessingMethod.Lookup));
			IDictionary data = (IDictionary)Serializer.Serialize(value, context);
			object firstKey = data.Keys.Cast<object>().First();
			data[firstKey] = null;

			AssertThrowsMentioning(() => Serializer.Deserialize(value.GetType(), data, context), $"'{firstKey}'");
		}

		[TestCaseSource(nameof(UnityValues))]
		public void NullComponentInSequenceThrows(object value)
		{
			SerializationContext context = new SerializationContext(CreateDefinition(PrimitiveProcessingMethod.Sequence));
			IList data = (IList)Serializer.Serialize(value, context);
			data[1] = null;

			AssertThrowsMentioning(() => Serializer.Deserialize(value.GetType(), data, context), "index 1");
		}

		[TestCaseSource(nameof(UnityValues))]
		public void ValuesStillRoundTrip(object value)
		{
			foreach (PrimitiveProcessingMethod method in new[] { PrimitiveProcessingMethod.Lookup, PrimitiveProcessingMethod.Sequence })
			{
				SerializationContext context = new SerializationContext(CreateDefinition(method));
				Assert.AreEqual(value, Serializer.Deserialize(value.GetType(), Serializer.Serialize(value, context), context));
			}
		}

		[Test]
		public void NullForNullableUnityTypeIsAllowed()
		{
			Assert.IsNull(JsonProcessor.Deserialize<Vector3?>("null"));
		}
	}
}
