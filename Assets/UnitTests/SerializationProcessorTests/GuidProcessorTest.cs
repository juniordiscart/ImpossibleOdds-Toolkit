using System;
using System.Collections.Generic;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
    public class GuidProcessorTest
    {
        private static TestSerializationDefinition StringDefinition => new TestSerializationDefinition(new HashSet<Type>() { typeof(string) });

        [Test]
        public void SupportedGuidIsPassedThrough()
        {
            TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>() { typeof(Guid), typeof(string) });

            Assert.AreEqual(SampleGuid, new GuidProcessor().SerializeValue(definition, SampleGuid));
            Assert.AreEqual(SampleGuid, new GuidProcessor().DeserializeValue(definition, typeof(Guid), SampleGuid));
        }

        [TestCase("0f8fad5b-d9cb-469f-a165-70867728950e")]
        [TestCase("0F8FAD5B-D9CB-469F-A165-70867728950E")]
        [TestCase("0f8fad5bd9cb469fa16570867728950e")]
        [TestCase("{0f8fad5b-d9cb-469f-a165-70867728950e}")]
        [TestCase("(0f8fad5b-d9cb-469f-a165-70867728950e)")]
        [TestCase("{0x0f8fad5b,0xd9cb,0x469f,{0xa1,0x65,0x70,0x86,0x77,0x28,0x95,0x0e}}")]
        public void EveryStandardFormatIsRead(string data)
        {
            // Whatever the format the processor writes with.
            GuidProcessor processor = new GuidProcessor { Format = "N" };
            Assert.AreEqual(SampleGuid, processor.DeserializeValue(StringDefinition, typeof(Guid), data));
        }

        [TestCase("")]
        [TestCase("ABCDE")]
        [TestCase("0f8fad5b-d9cb-469f-a165-70867728950")]
        public void InvalidStringThrows(string data)
        {
            Assert.Throws<SerializationException>(() => new GuidProcessor().DeserializeValue(StringDefinition, typeof(Guid), data));
        }

        [Test]
        public void OtherValuesAreNotAccepted()
        {
            GuidProcessor processor = new GuidProcessor();
            SerializationContext context = new SerializationContext(StringDefinition);

            Assert.IsFalse(processor.TrySerialize(SampleGuid, new SerializationContext(new TestSerializationDefinition(new HashSet<Type>())), out _), "Without Guid or string support, it can't be written.");
            Assert.IsFalse(processor.TrySerialize(SampleGuid.ToString(), context, out _));
            Assert.IsFalse(processor.TryDeserialize(typeof(Guid), 101, context, out _));
            Assert.IsFalse(processor.TryDeserialize(typeof(Guid), null, context, out _));
        }

        private static readonly Guid SampleGuid = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");

        private static string SerializeWithFormat(string format)
        {
            GuidProcessor processor = new GuidProcessor { Format = format };
            SerializationContext context = new SerializationContext(new TestSerializationDefinition(new HashSet<Type>() { typeof(string) }));
            Assert.IsTrue(processor.TrySerialize(SampleGuid, context, out object result));
            return (string)result;
        }

        [TestCase(null, "0f8fad5b-d9cb-469f-a165-70867728950e")]
        [TestCase("", "0f8fad5b-d9cb-469f-a165-70867728950e")]
        [TestCase("D", "0f8fad5b-d9cb-469f-a165-70867728950e")]
        [TestCase("d", "0f8fad5b-d9cb-469f-a165-70867728950e")]
        [TestCase("n", "0f8fad5bd9cb469fa16570867728950e")]
        [TestCase("b", "{0f8fad5b-d9cb-469f-a165-70867728950e}")]
        [TestCase("p", "(0f8fad5b-d9cb-469f-a165-70867728950e)")]
        [TestCase("x", "{0x0f8fad5b,0xd9cb,0x469f,{0xa1,0x65,0x70,0x86,0x77,0x28,0x95,0x0e}}")]
        public void AllStandardFormatsAreAccepted(string format, string expected)
        {
            Assert.AreEqual(expected, SerializeWithFormat(format));
        }

        [TestCase("Q")]
        [TestCase("DD")]
        [TestCase(" ")]
        public void InvalidFormatThrowsWithTheValueAndParameterName(string format)
        {
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => new GuidProcessor().Format = format);

            Assert.AreEqual("value", exception.ParamName);
            Assert.AreEqual(format, exception.ActualValue);
            StringAssert.Contains("'D', 'N', 'B', 'P' or 'X'", exception.Message);
        }

        [Test]
        public void ParseErrorNamesTheText()
        {
            GuidProcessor processor = new GuidProcessor();
            SerializationContext context = new SerializationContext(new TestSerializationDefinition(new HashSet<Type>() { typeof(string) }));

            SerializationException exception = Assert.Throws<SerializationException>(() => processor.TryDeserialize(typeof(Guid), "not-a-guid", context, out _));

            StringAssert.Contains("'not-a-guid'", exception.Message);
        }
    }
}
