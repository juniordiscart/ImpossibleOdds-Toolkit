using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Every primitive type keeps its exact value through an XML document, as an element and as an attribute.
	/// The XML definitions don't support all of these types directly, so some of them are converted on the way.
	/// </summary>
	public class XmlPrimitiveTypesTest
	{
		[XmlObject]
		public class Elements
		{
			[XmlElement] public sbyte SByte;
			[XmlElement] public byte Byte;
			[XmlElement] public char Char;
			[XmlElement] public short Short;
			[XmlElement] public ushort UShort;
			[XmlElement] public int Int;
			[XmlElement] public uint UInt;
			[XmlElement] public long Long;
			[XmlElement] public ulong ULong;
			[XmlElement] public float Float;
			[XmlElement] public double Double;
			[XmlElement] public bool Bool;
		}

		[XmlObject]
		public class Attributes
		{
			[XmlAttribute] public sbyte SByte;
			[XmlAttribute] public byte Byte;
			[XmlAttribute] public char Char;
			[XmlAttribute] public short Short;
			[XmlAttribute] public ushort UShort;
			[XmlAttribute] public int Int;
			[XmlAttribute] public uint UInt;
			[XmlAttribute] public long Long;
			[XmlAttribute] public ulong ULong;
			[XmlAttribute] public float Float;
			[XmlAttribute] public double Double;
			[XmlAttribute] public bool Bool;
		}

		private static T RoundTrip<T>(T value)
		{
			return XmlProcessor.Deserialize<T>(XmlProcessor.Serialize(value));
		}

		[Test]
		public void MinimumValuesRoundTripAsElements()
		{
			Elements source = new Elements
			{
				SByte = sbyte.MinValue, Byte = byte.MinValue, Char = 'A', Short = short.MinValue, UShort = ushort.MinValue, Int = int.MinValue,
				UInt = uint.MinValue, Long = long.MinValue, ULong = ulong.MinValue, Float = float.MinValue, Double = double.MinValue, Bool = false
			};

			AssertEqual(source, RoundTrip(source));
		}

		[Test]
		public void MaximumValuesRoundTripAsElements()
		{
			Elements source = new Elements
			{
				SByte = sbyte.MaxValue, Byte = byte.MaxValue, Char = '\u00E9', Short = short.MaxValue, UShort = ushort.MaxValue, Int = int.MaxValue,
				UInt = uint.MaxValue, Long = long.MaxValue, ULong = ulong.MaxValue, Float = float.MaxValue, Double = double.MaxValue, Bool = true
			};

			AssertEqual(source, RoundTrip(source));
		}

		[Test]
		public void MinimumValuesRoundTripAsAttributes()
		{
			Attributes source = new Attributes
			{
				SByte = sbyte.MinValue, Byte = byte.MinValue, Char = 'A', Short = short.MinValue, UShort = ushort.MinValue, Int = int.MinValue,
				UInt = uint.MinValue, Long = long.MinValue, ULong = ulong.MinValue, Float = float.MinValue, Double = double.MinValue, Bool = false
			};

			AssertEqual(source, RoundTrip(source));
		}

		[Test]
		public void MaximumValuesRoundTripAsAttributes()
		{
			Attributes source = new Attributes
			{
				SByte = sbyte.MaxValue, Byte = byte.MaxValue, Char = '\u00E9', Short = short.MaxValue, UShort = ushort.MaxValue, Int = int.MaxValue,
				UInt = uint.MaxValue, Long = long.MaxValue, ULong = ulong.MaxValue, Float = float.MaxValue, Double = double.MaxValue, Bool = true
			};

			AssertEqual(source, RoundTrip(source));
		}

		private static void AssertEqual(Elements expected, Elements actual)
		{
			Assert.AreEqual(expected.SByte, actual.SByte, nameof(Elements.SByte));
			Assert.AreEqual(expected.Byte, actual.Byte, nameof(Elements.Byte));
			Assert.AreEqual(expected.Char, actual.Char, nameof(Elements.Char));
			Assert.AreEqual(expected.Short, actual.Short, nameof(Elements.Short));
			Assert.AreEqual(expected.UShort, actual.UShort, nameof(Elements.UShort));
			Assert.AreEqual(expected.Int, actual.Int, nameof(Elements.Int));
			Assert.AreEqual(expected.UInt, actual.UInt, nameof(Elements.UInt));
			Assert.AreEqual(expected.Long, actual.Long, nameof(Elements.Long));
			Assert.AreEqual(expected.ULong, actual.ULong, nameof(Elements.ULong));
			Assert.AreEqual(expected.Float, actual.Float, nameof(Elements.Float));
			Assert.AreEqual(expected.Double, actual.Double, nameof(Elements.Double));
			Assert.AreEqual(expected.Bool, actual.Bool, nameof(Elements.Bool));
		}

		private static void AssertEqual(Attributes expected, Attributes actual)
		{
			Assert.AreEqual(expected.SByte, actual.SByte, nameof(Attributes.SByte));
			Assert.AreEqual(expected.Byte, actual.Byte, nameof(Attributes.Byte));
			Assert.AreEqual(expected.Char, actual.Char, nameof(Attributes.Char));
			Assert.AreEqual(expected.Short, actual.Short, nameof(Attributes.Short));
			Assert.AreEqual(expected.UShort, actual.UShort, nameof(Attributes.UShort));
			Assert.AreEqual(expected.Int, actual.Int, nameof(Attributes.Int));
			Assert.AreEqual(expected.UInt, actual.UInt, nameof(Attributes.UInt));
			Assert.AreEqual(expected.Long, actual.Long, nameof(Attributes.Long));
			Assert.AreEqual(expected.ULong, actual.ULong, nameof(Attributes.ULong));
			Assert.AreEqual(expected.Float, actual.Float, nameof(Attributes.Float));
			Assert.AreEqual(expected.Double, actual.Double, nameof(Attributes.Double));
			Assert.AreEqual(expected.Bool, actual.Bool, nameof(Attributes.Bool));
		}
	}
}
