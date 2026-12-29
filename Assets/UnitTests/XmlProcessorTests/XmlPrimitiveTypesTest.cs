using System.Collections.Generic;
using System.Reflection;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Every primitive type keeps its exact value through an XML document, as an element and as an attribute.
	/// The XML definitions, for elements and for attributes, don't support all of these types directly, so some of them are converted on the way.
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

		/// <summary>
		/// The values per field name, shared by both types.
		/// </summary>
		private static readonly Dictionary<string, object> MinimumValues = new Dictionary<string, object>
		{
			{ "SByte", sbyte.MinValue }, { "Byte", byte.MinValue }, { "Char", 'A' }, { "Short", short.MinValue }, { "UShort", ushort.MinValue }, { "Int", int.MinValue },
			{ "UInt", uint.MinValue }, { "Long", long.MinValue }, { "ULong", ulong.MinValue }, { "Float", float.MinValue }, { "Double", double.MinValue }, { "Bool", false }
		};

		private static readonly Dictionary<string, object> MaximumValues = new Dictionary<string, object>
		{
			{ "SByte", sbyte.MaxValue }, { "Byte", byte.MaxValue }, { "Char", '\u00E9' }, { "Short", short.MaxValue }, { "UShort", ushort.MaxValue }, { "Int", int.MaxValue },
			{ "UInt", uint.MaxValue }, { "Long", long.MaxValue }, { "ULong", ulong.MaxValue }, { "Float", float.MaxValue }, { "Double", double.MaxValue }, { "Bool", true }
		};

		[Test]
		public void ValuesRoundTripAsElements([Values(false, true)] bool maximum)
		{
			AssertRoundTrips(new Elements(), maximum ? MaximumValues : MinimumValues);
		}

		[Test]
		public void ValuesRoundTripAsAttributes([Values(false, true)] bool maximum)
		{
			AssertRoundTrips(new Attributes(), maximum ? MaximumValues : MinimumValues);
		}

		private static void AssertRoundTrips<T>(T source, Dictionary<string, object> values)
		{
			FieldInfo[] fields = typeof(T).GetFields();
			Assert.AreEqual(values.Count, fields.Length, "Every field is expected to have a value.");

			foreach (FieldInfo field in fields)
			{
				field.SetValue(source, values[field.Name]);
			}

			T result = XmlProcessor.Deserialize<T>(XmlProcessor.Serialize(source));

			foreach (FieldInfo field in fields)
			{
				Assert.AreEqual(values[field.Name], field.GetValue(result), field.Name);
			}
		}
	}
}
