using System;
using System.Collections.Generic;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// A version is passed through when the definition supports it, and written as a string with all of its components otherwise.
	/// </summary>
	public class VersionProcessorTest
	{
		private static TestSerializationDefinition StringDefinition => new TestSerializationDefinition(new HashSet<Type>() { typeof(string) });

		private static IEnumerable<TestCaseData> Versions()
		{
			yield return new TestCaseData(new Version(1, 2), "1.2");
			yield return new TestCaseData(new Version(1, 2, 3), "1.2.3");
			yield return new TestCaseData(new Version(1, 2, 3, 4), "1.2.3.4");
			yield return new TestCaseData(new Version(0, 0), "0.0");
			yield return new TestCaseData(new Version(int.MaxValue, 0, 0, int.MaxValue), "2147483647.0.0.2147483647");
		}

		[TestCaseSource(nameof(Versions))]
		public void RoundTripAsStringKeepsAllComponents(Version version, string expected)
		{
			VersionProcessor processor = new VersionProcessor();

			object serialized = processor.SerializeValue(StringDefinition, version);
			Assert.AreEqual(expected, serialized);
			Assert.AreEqual(version, processor.DeserializeValue(StringDefinition, typeof(Version), serialized));
		}

		[Test]
		public void SupportedVersionIsPassedThrough()
		{
			TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>() { typeof(Version), typeof(string) });
			Version version = new Version(1, 2, 3);

			Assert.AreSame(version, new VersionProcessor().SerializeValue(definition, version));
			Assert.AreSame(version, new VersionProcessor().DeserializeValue(definition, typeof(Version), version));
		}

		[TestCase("")]
		[TestCase(" ")]
		[TestCase("ABCDE")]
		[TestCase("1")]
		[TestCase("1.2.3.4.5")]
		[TestCase("1.2.-3.4")]
		public void InvalidStringThrows(string data)
		{
			Assert.Throws<SerializationException>(() => new VersionProcessor().DeserializeValue(StringDefinition, typeof(Version), data));
		}

		[Test]
		public void OtherValuesAreNotAccepted()
		{
			VersionProcessor processor = new VersionProcessor();
			SerializationContext context = new SerializationContext(StringDefinition);

			Assert.IsFalse(processor.TrySerialize(new Version(1, 2), new SerializationContext(new TestSerializationDefinition(new HashSet<Type>())), out _), "Without Version or string support, it can't be written.");
			Assert.IsFalse(processor.TrySerialize("1.2", context, out _));
			Assert.IsFalse(processor.TryDeserialize(typeof(Version), 101, context, out _));
			Assert.IsFalse(processor.TryDeserialize(typeof(Version), null, context, out _));
		}
	}
}
