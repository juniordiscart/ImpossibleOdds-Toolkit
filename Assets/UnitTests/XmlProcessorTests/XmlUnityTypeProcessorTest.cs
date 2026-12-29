using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using ImpossibleOdds.Xml;
using ImpossibleOdds.Xml.Processors;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
	public class XmlUnityTypeProcessorTest
	{
		[XmlObject]
		public class UnityTypesOwner
		{
			[XmlElement]
			public Vector2 V2;

			[XmlElement]
			public Vector2Int V2I;

			[XmlElement]
			public Vector3 V3;

			[XmlElement]
			public Vector3Int V3I;

			[XmlElement]
			public Vector4 V4;

			[XmlElement]
			public Quaternion Q;

			[XmlElement]
			public Color C;

			[XmlElement]
			public Color32 C32;
		}

		public class ProcessorCase
		{
			public string Name;
			public Func<XmlPrimitiveProcessingMethod, object> CreateProcessor;
			public object Value;
			public string[] Components;

			public override string ToString() => Name;
		}

		private static readonly string[] XY = { "x", "y" };
		private static readonly string[] XYZ = { "x", "y", "z" };
		private static readonly string[] XYZW = { "x", "y", "z", "w" };
		private static readonly string[] RGBA = { "r", "g", "b", "a" };

		private static ProcessorCase Case<T>(Func<XmlPrimitiveProcessingMethod, object> createProcessor, T value, string[] components)
		{
			return new ProcessorCase { Name = typeof(T).Name, CreateProcessor = createProcessor, Value = value, Components = components };
		}

		private static IEnumerable<ProcessorCase> Cases => new[]
		{
			Case(m => new XmlVector2Processor(m), new Vector2(1.5f, -2.25f), XY),
			Case(m => new XmlVector2IntProcessor(m), new Vector2Int(3, -4), XY),
			Case(m => new XmlVector3Processor(m), new Vector3(1.5f, -2.25f, 1234.5f), XYZ),
			Case(m => new XmlVector3IntProcessor(m), new Vector3Int(3, -4, 5), XYZ),
			Case(m => new XmlVector4Processor(m), new Vector4(1.5f, -2.25f, 0.125f, 8f), XYZW),
			Case(m => new XmlQuaternionProcessor(m), new Quaternion(0.125f, 0.25f, 0.5f, 0.75f), XYZW),
			Case(m => new XmlColorProcessor(m), new Color(0.25f, 0.5f, 0.75f, 1f), RGBA),
			Case(m => new XmlColor32Processor(m), new Color32(10, 20, 30, 255), RGBA)
		};

		private static IEnumerable<XmlPrimitiveProcessingMethod> Methods => new[] { XmlPrimitiveProcessingMethod.Attributes, XmlPrimitiveProcessingMethod.Elements };

		private static object SerializeAndDeserialize(ProcessorCase testCase, XmlPrimitiveProcessingMethod method)
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			SerializationContext context = new SerializationContext(definition);
			object processor = testCase.CreateProcessor(method);

			Assert.IsTrue(((ISerializationProcessor)processor).TrySerialize(testCase.Value, context, out object serialized));
			AssertShape((XElement)serialized, testCase.Components, method);
			Assert.IsTrue(((IDeserializationProcessor)processor).TryDeserialize(testCase.Value.GetType(), serialized, context, out object deserialized));
			return deserialized;
		}

		/// <summary>
		/// The components are written as attributes or as child elements, named after the component, as the processing method decides.
		/// </summary>
		private static void AssertShape(XElement serialized, string[] components, XmlPrimitiveProcessingMethod method)
		{
			if (method == XmlPrimitiveProcessingMethod.Attributes)
			{
				CollectionAssert.AreEqual(components, serialized.Attributes().Select(a => a.Name.LocalName));
				Assert.IsFalse(serialized.HasElements);
			}
			else
			{
				CollectionAssert.AreEqual(components, serialized.Elements().Select(e => e.Name.LocalName));
				Assert.IsFalse(serialized.HasAttributes);
			}
		}

		[Test]
		public void RoundTrip([ValueSource(nameof(Cases))] ProcessorCase testCase, [ValueSource(nameof(Methods))] XmlPrimitiveProcessingMethod method)
		{
			Assert.AreEqual(testCase.Value, SerializeAndDeserialize(testCase, method));
		}

		[Test]
		public void RoundTripInCommaDecimalCulture([ValueSource(nameof(Cases))] ProcessorCase testCase, [ValueSource(nameof(Methods))] XmlPrimitiveProcessingMethod method)
		{
			CultureInfo previousCulture = Thread.CurrentThread.CurrentCulture;
			Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
			try
			{
				Assert.AreEqual(testCase.Value, SerializeAndDeserialize(testCase, method));
			}
			finally
			{
				Thread.CurrentThread.CurrentCulture = previousCulture;
			}
		}

		[Test]
		public void RoundTripInfinity([ValueSource(nameof(Methods))] XmlPrimitiveProcessingMethod method)
		{
			ProcessorCase testCase = Case(m => new XmlVector3Processor(m), new Vector3(float.PositiveInfinity, float.NegativeInfinity, -0f), XYZ);
			Assert.AreEqual(testCase.Value, SerializeAndDeserialize(testCase, method));
		}

		[Test]
		public void DefinitionSwitchesTheRepresentationOfMembers([ValueSource(nameof(Methods))] XmlPrimitiveProcessingMethod method)
		{
			UnityTypesOwner source = new UnityTypesOwner
			{
				V2 = new Vector2(1.5f, -2.25f),
				V2I = new Vector2Int(3, -4),
				V3 = new Vector3(1.5f, -2.25f, 1234.5f),
				V3I = new Vector3Int(3, -4, 5),
				V4 = new Vector4(1.5f, -2.25f, 0.125f, 8f),
				Q = new Quaternion(0.125f, 0.25f, 0.5f, 0.75f),
				C = new Color(0.25f, 0.5f, 0.75f, 1f),
				C32 = new Color32(10, 20, 30, 255)
			};

			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			definition.UpdateUnityPrimitiveRepresentation(method);
			XmlOptions options = new XmlOptions { SerializationDefinition = definition };

			string xml = XmlProcessor.Serialize(source, options);

			// The members are named after the member, not after their type.
			XElement root = XDocument.Parse(xml).Root;
			AssertShape(root.Element(nameof(UnityTypesOwner.V3)), XYZ, method);
			AssertShape(root.Element(nameof(UnityTypesOwner.C32)), RGBA, method);

			UnityTypesOwner result = XmlProcessor.Deserialize<UnityTypesOwner>(xml, options);
			Assert.AreEqual(source.V2, result.V2);
			Assert.AreEqual(source.V2I, result.V2I);
			Assert.AreEqual(source.V3, result.V3);
			Assert.AreEqual(source.V3I, result.V3I);
			Assert.AreEqual(source.V4, result.V4);
			Assert.AreEqual(source.Q, result.Q);
			Assert.AreEqual(source.C, result.C);
			Assert.AreEqual(source.C32, result.C32);
		}
	}
}
