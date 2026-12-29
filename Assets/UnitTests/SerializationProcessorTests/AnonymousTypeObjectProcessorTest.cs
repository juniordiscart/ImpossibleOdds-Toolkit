using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	public class AnonymousTypeObjectProcessorTest
	{
		private class Regular
		{
			public int Value { get; set; }
		}

		private static AnonymousTypeObjectProcessor CreateProcessor(JsonSerializationDefinition definition)
		{
			return new AnonymousTypeObjectProcessor(definition.LookupConfiguration);
		}

		[Test]
		public void AnonymousTypesAreRecognized()
		{
			Assert.IsTrue(SerializationUtilities.IsAnonymousType(new { a = 1 }.GetType()));
			Assert.IsTrue(SerializationUtilities.IsAnonymousType(new { }.GetType()));
			Assert.IsTrue(SerializationUtilities.IsAnonymousType(new { a = 1, b = "x", c = new { d = 2 } }.c.GetType()));
		}

		[Test]
		public void OtherTypesAreNotRecognizedAsAnonymous()
		{
			Assert.IsFalse(SerializationUtilities.IsAnonymousType(typeof(Regular)));
			Assert.IsFalse(SerializationUtilities.IsAnonymousType(typeof(List<int>)));
			Assert.IsFalse(SerializationUtilities.IsAnonymousType(typeof(Tuple<int, string>)));
			Assert.IsFalse(SerializationUtilities.IsAnonymousType(typeof(KeyValuePair<int, int>)));
			Assert.IsFalse(SerializationUtilities.IsAnonymousType(typeof(int)));

			// The closure class the compiler generates for a lambda is not an anonymous type.
			int captured = 5;
			Func<int> lambda = () => captured;
			Assert.IsFalse(SerializationUtilities.IsAnonymousType(lambda.Target.GetType()));
		}

		[Test]
		public void IsAnonymousTypeRejectsNull()
		{
			Assert.Throws<ArgumentNullException>(() => SerializationUtilities.IsAnonymousType(null));
		}

		[Test]
		public void ConstructorRejectsNullConfiguration()
		{
			Assert.Throws<ArgumentNullException>(() => new AnonymousTypeObjectProcessor(null));
		}

		[Test]
		public void OnlyAnonymousObjectsAreAccepted()
		{
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			AnonymousTypeObjectProcessor processor = CreateProcessor(definition);

			Assert.IsTrue(processor.CanSerialize(new { a = 1 }, definition));
			Assert.IsFalse(processor.CanSerialize(null, definition));
			Assert.IsFalse(processor.CanSerialize(new Regular(), definition));
			Assert.IsFalse(processor.CanSerialize(new Dictionary<string, int>(), definition));
			Assert.IsFalse(processor.CanSerialize(5, definition));
			Assert.IsFalse(processor.TrySerialize(new Regular(), new SerializationContext(definition), out object result));
			Assert.IsNull(result);
		}

		[Test]
		public void IsNotADeserializationProcessor()
		{
			Assert.IsNotInstanceOf<IDeserializationProcessor>(CreateProcessor(new JsonSerializationDefinition()));
		}

		[Test]
		public void PropertiesAreSerializedInDeclarationOrder()
		{
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			IDictionary result = (IDictionary)CreateProcessor(definition).SerializeValue(definition, new { b = 2, a = "x", c = (object)null });

			CollectionAssert.AreEqual(new[] { "b", "a", "c" }, result.Keys);
			Assert.AreEqual(2, result["b"]);
			Assert.AreEqual("x", result["a"]);
			Assert.IsTrue(result.Contains("c"), "Null values of anonymous objects are written, as they were set explicitly.");
			Assert.IsNull(result["c"]);
		}

		[Test]
		public void EmptyAnonymousObjectIsSerializedAsEmptyLookup()
		{
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			object result = CreateProcessor(definition).SerializeValue(definition, new { });

			Assert.IsInstanceOf<IDictionary>(result);
			CollectionAssert.IsEmpty((IDictionary)result);
		}

		[Test]
		public void ValuesAreSerializedFurther()
		{
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			IDictionary result = (IDictionary)CreateProcessor(definition).SerializeValue(definition, new { when = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc), list = new[] { 1, 2 } });

			Assert.AreEqual("2024-01-02T00:00:00.0000000Z", result["when"], "The DateTime is processed to a string by the definition.");
			CollectionAssert.AreEqual(new object[] { 1, 2 }, (IList)result["list"]);
		}

		[Test]
		public void NullPropertiesFollowTheDefaultHandlingOfTheFeature([Values(false, true)] bool parallel)
		{
			// Enough properties to be processed in parallel.
			var wide = new { p0 = (string)null, p1 = 1, p2 = 2, p3 = 3, p4 = 4, p5 = 5, p6 = 6, p7 = 7, p8 = 8, p9 = 9, p10 = 10, p11 = 11, p12 = 12, p13 = 13, p14 = 14, p15 = 15, p16 = 16, p17 = 17, p18 = 18, p19 = 19, p20 = 20, p21 = 21, p22 = 22, p23 = 23, p24 = 24, p25 = 25, p26 = 26, p27 = 27, p28 = 28, p29 = 29, p30 = 30, p31 = 31, p32 = 32, p33 = 33, p34 = 34, p35 = 35, p36 = 36, p37 = 37, p38 = 38, p39 = 39, p40 = 40, p41 = 41, p42 = 42, p43 = 43, p44 = 44, p45 = 45, p46 = 46, p47 = 47, p48 = 48, p49 = 49, p50 = 50, p51 = 51, p52 = 52, p53 = 53, p54 = 54, p55 = 55, p56 = 56, p57 = 57, p58 = 58, p59 = 59, p60 = 60, p61 = 61, p62 = 62, p63 = 63, p64 = 64, p65 = 65, p66 = 66, p67 = 67, p68 = 68, p69 = (string)null };
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			AnonymousTypeObjectProcessor processor = new AnonymousTypeObjectProcessor(definition.LookupConfiguration)
			{
				ParallelProcessingFeature = new ParallelProcessingFeature { Enabled = parallel },
				NullValueHandlingFeature = new NullValueHandlingFeature(NullValueHandling.Ignore)
			};

			IDictionary result = (IDictionary)processor.SerializeValue(definition, wide);

			Assert.AreEqual(68, result.Count);
			Assert.IsFalse(result.Contains("p0"));
			Assert.IsFalse(result.Contains("p69"));
			CollectionAssert.AreEqual(Enumerable.Range(1, 68).Select(i => $"p{i}"), result.Keys, "The order of the properties is kept.");
			Assert.AreEqual(68, result["p68"]);
		}
	}
}
