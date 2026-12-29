using System;
using System.Collections.Generic;
using System.Globalization;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
    public class DateTimeProcessorTest
    {
        private static TestSerializationDefinition StringDefinition => new TestSerializationDefinition(new HashSet<Type>() { typeof(string), typeof(long) });
        private static TestSerializationDefinition LongDefinition => new TestSerializationDefinition(new HashSet<Type>() { typeof(long) });

        private static IEnumerable<TestCaseData> Iso8601Values()
        {
            yield return new TestCaseData(new DateTime(2026, 12, 27, 10, 20, 30, 123, DateTimeKind.Utc), "2026-12-27T10:20:30.1230000Z").SetName("DefaultFormatIsIso8601RoundTrip(Utc)");
            yield return new TestCaseData(new DateTime(2026, 12, 27, 10, 20, 30, 123, DateTimeKind.Unspecified), "2026-12-27T10:20:30.1230000").SetName("DefaultFormatIsIso8601RoundTrip(Unspecified)");
            yield return new TestCaseData(new DateTime(2026, 12, 27, 10, 20, 30, 123, DateTimeKind.Local), new DateTime(2026, 12, 27, 10, 20, 30, 123, DateTimeKind.Local).ToString("o", CultureInfo.InvariantCulture)).SetName("DefaultFormatIsIso8601RoundTrip(Local)");
            yield return new TestCaseData(new DateTime(2026, 12, 27, 10, 20, 30, DateTimeKind.Utc).AddTicks(1), "2026-12-27T10:20:30.0000001Z").SetName("DefaultFormatIsIso8601RoundTrip(single tick)");
        }

        [TestCaseSource(nameof(Iso8601Values))]
        public void DefaultFormatIsIso8601RoundTrip(DateTime value, string expected)
        {
            DateTimeProcessor processor = new DateTimeProcessor();

            object serialized = processor.SerializeValue(StringDefinition, value);
            Assert.AreEqual(expected, serialized);

            DateTime result = (DateTime)processor.DeserializeValue(StringDefinition, typeof(DateTime), serialized);
            Assert.AreEqual(value.Ticks, result.Ticks, "The full precision is kept.");
            Assert.AreEqual(value.Kind, result.Kind);
        }

        [Test]
        public void PreviousDefaultFormatIsStillRead()
        {
            // Before 2.0, values were written with DateTime.ToString in the invariant culture.
            DateTime result = (DateTime)new DateTimeProcessor().DeserializeValue(StringDefinition, typeof(DateTime), "12/27/2026 10:20:30");

            Assert.AreEqual(new DateTime(2026, 12, 27, 10, 20, 30), result);
        }

        [Test]
        public void SupportedDateTimeIsPassedThrough()
        {
            TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>() { typeof(DateTime), typeof(string), typeof(long) });
            DateTime value = new DateTime(2026, 12, 27, 10, 20, 30, DateTimeKind.Utc);

            Assert.AreEqual(value, new DateTimeProcessor().SerializeValue(definition, value));
            Assert.AreEqual(value, new DateTimeProcessor().DeserializeValue(definition, typeof(DateTime), value));
        }

        [Test]
        public void NumberIsWrittenWhenStringsArentSupported()
        {
            DateTime value = new DateTime(2026, 12, 27, 10, 20, 30, DateTimeKind.Utc);

            Assert.AreEqual(value.ToBinary(), new DateTimeProcessor().SerializeValue(LongDefinition, value));
        }

        [Test]
        public void DateTimeIsNotSerializedWithoutDateTimeStringOrLongSupport()
        {
            DateTimeProcessor processor = new DateTimeProcessor();
            TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>() { typeof(int), typeof(double) });

            Assert.IsFalse(processor.TrySerialize(DateTime.UtcNow, new SerializationContext(definition), out _));
            Assert.IsFalse(processor.TryDeserialize(typeof(DateTime), null, new SerializationContext(StringDefinition), out _), "Null is left to the null value processor.");
        }

        [Test]
        public void InvalidStringThrows([Values(null, "dd/MM/yyyy")] string format, [Values("", " ", "ABCDE")] string data)
        {
            DateTimeProcessor processor = new DateTimeProcessor() { Format = format };

            Assert.Throws<SerializationException>(() => processor.DeserializeValue(StringDefinition, typeof(DateTime), data));
        }

        [Test]
        public void NumberThatIsntAValidDateTimeThrows()
        {
            // Negative numbers are valid binary forms of local values, so an invalid value is made of the UTC marker and ticks beyond the maximum.
            long invalidUtc = (1L << 62) | (DateTime.MaxValue.Ticks + 1);
            long invalidUnspecified = DateTime.MaxValue.Ticks + 1;
            DateTimeProcessor processor = new DateTimeProcessor();

            Assert.Throws<SerializationException>(() => processor.DeserializeValue(LongDefinition, typeof(DateTime), invalidUtc));
            Assert.Throws<SerializationException>(() => processor.DeserializeValue(LongDefinition, typeof(DateTime), invalidUnspecified));
        }

        [Test]
        public void FormatIsReadExactly()
        {
            TestSerializationDefinition sd = new TestSerializationDefinition(new HashSet<Type>() { typeof(string) });
            DateTimeProcessor processor = new DateTimeProcessor() { Format = "dd/MM/yyyy" };

            // In the en-US format, this would be the 2nd of March.
            DateTime result = (DateTime)processor.DeserializeValue(sd, typeof(DateTime), "03/02/2024");
            Assert.AreEqual(new DateTime(2024, 2, 3), result);
        }

        [Test]
        public void ValueNotMatchingFormatFallsBackToGeneralParsing()
        {
            TestSerializationDefinition sd = new TestSerializationDefinition(new HashSet<Type>() { typeof(string) });
            DateTimeProcessor processor = new DateTimeProcessor() { Format = "dd/MM/yyyy" };

            DateTime result = (DateTime)processor.DeserializeValue(sd, typeof(DateTime), "2024-02-03T10:20:30Z");
            Assert.AreEqual(DateTimeKind.Utc, result.Kind);
            Assert.AreEqual(new DateTime(2024, 2, 3, 10, 20, 30, DateTimeKind.Utc), result);
        }

        [Test]
        public void RoundTripFormatAcceptsIso8601WithoutFractionalSeconds()
        {
            TestSerializationDefinition sd = new TestSerializationDefinition(new HashSet<Type>() { typeof(string) });
            DateTimeProcessor processor = new DateTimeProcessor() { Format = "o" };

            DateTime original = new DateTime(2024, 2, 3, 10, 20, 30, 123, DateTimeKind.Utc);
            Assert.AreEqual(original, processor.DeserializeValue(sd, typeof(DateTime), processor.SerializeValue(sd, original)));

            // ParseExact with "o" requires the fractional seconds; values written by other systems often leave them out.
            DateTime result = (DateTime)processor.DeserializeValue(sd, typeof(DateTime), "2024-02-03T10:20:30Z");
            Assert.AreEqual(DateTimeKind.Utc, result.Kind);
            Assert.AreEqual(new DateTime(2024, 2, 3, 10, 20, 30, DateTimeKind.Utc), result);
        }

        [TestCase("nl-BE")]
        [TestCase("de-DE")]
        public void CustomFormatDoesNotDependOnTheCurrentCulture(string cultureName)
        {
            // The value is read with the invariant culture first, so it must be written with it as well.
            TestSerializationDefinition sd = new TestSerializationDefinition(new HashSet<Type>() { typeof(string) });
            DateTimeProcessor processor = new DateTimeProcessor() { Format = "dd/MM/yyyy HH:mm:ss" };
            DateTime original = new DateTime(2026, 12, 1, 10, 20, 30);
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

                object serialized = processor.SerializeValue(sd, original);
                Assert.AreEqual("01/12/2026 10:20:30", serialized);
                Assert.AreEqual(original, processor.DeserializeValue(sd, typeof(DateTime), serialized));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Test]
        public void TicksRoundTripWhenStringsAreNotPreferred()
        {
            TestSerializationDefinition sd = new TestSerializationDefinition(new HashSet<Type>() { typeof(long), typeof(string) });
            DateTimeProcessor processor = new DateTimeProcessor() { PreferStringSerialization = false };
            DateTime original = new DateTime(2026, 12, 27, 10, 20, 30, 123);

            object serialized = processor.SerializeValue(sd, original);
            Assert.AreEqual(original.Ticks, serialized);
            Assert.AreEqual(original, processor.DeserializeValue(sd, typeof(DateTime), serialized));
        }

        [TestCase(DateTimeKind.Utc)]
        [TestCase(DateTimeKind.Local)]
        [TestCase(DateTimeKind.Unspecified)]
        public void KindIsKeptWhenWrittenAsNumber(DateTimeKind kind)
        {
            TestSerializationDefinition sd = new TestSerializationDefinition(new HashSet<Type>() { typeof(long) });
            DateTimeProcessor processor = new DateTimeProcessor() { PreferStringSerialization = false };
            DateTime original = new DateTime(2026, 12, 27, 10, 20, 30, 123, kind);

            DateTime result = (DateTime)processor.DeserializeValue(sd, typeof(DateTime), processor.SerializeValue(sd, original));

            Assert.AreEqual(original, result);
            Assert.AreEqual(kind, result.Kind);
            Assert.AreEqual(original.ToUniversalTime(), result.ToUniversalTime(), "The value is the same moment in time.");
        }

        [Test]
        public void PlainTicksAreStillRead()
        {
            TestSerializationDefinition sd = new TestSerializationDefinition(new HashSet<Type>() { typeof(long) });
            DateTime original = new DateTime(2026, 12, 27, 10, 20, 30, DateTimeKind.Utc);

            DateTime result = (DateTime)new DateTimeProcessor().DeserializeValue(sd, typeof(DateTime), original.Ticks);

            Assert.AreEqual(original.Ticks, result.Ticks);
            Assert.AreEqual(DateTimeKind.Unspecified, result.Kind);
        }

        [TestCase(true)]
        [TestCase('A')]
        [TestCase(1.5)]
        [TestCase(1.5f)]
        public void ValuesThatArentWholeNumbersThrow(object value)
        {
            TestSerializationDefinition sd = new TestSerializationDefinition(new HashSet<Type>() { typeof(long) });

            Assert.Throws<SerializationException>(() => new DateTimeProcessor().DeserializeValue(sd, typeof(DateTime), value));
        }

        [Test]
        public void WholeFloatingPointNumbersAreRead()
        {
            TestSerializationDefinition sd = new TestSerializationDefinition(new HashSet<Type>() { typeof(long) });

            Assert.AreEqual(new DateTime(1000), new DateTimeProcessor().DeserializeValue(sd, typeof(DateTime), 1000.0));
        }
    }
}
