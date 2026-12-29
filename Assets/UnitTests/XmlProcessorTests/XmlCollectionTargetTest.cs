using System.Collections.Generic;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// The collections the XML list and dictionary processors read into: members typed as a list or dictionary interface,
	/// and existing lists, arrays and dictionaries, whose contents are replaced by the data rather than merged with it.
	/// </summary>
	public class XmlCollectionTargetTest
	{
		[XmlObject]
		public class InterfaceMembers
		{
			[XmlElement]
			public IList<int> List;

			[XmlElement]
			public IReadOnlyList<string> ReadOnlyList;

			[XmlElement]
			public IEnumerable<int> Enumerable;

			[XmlElement]
			public IDictionary<string, int> Dictionary;

			[XmlElement]
			public IReadOnlyDictionary<string, IList<int>> NestedDictionary;

			[XmlListElement(EntryName = "Entry")]
			public IList<int> NamedEntries;
		}

		private static SerializationContext CreateContext()
		{
			return new SerializationContext(new XmlSerializationDefinition());
		}

		[Test]
		public void InterfaceMembersRoundTrip()
		{
			InterfaceMembers value = new InterfaceMembers
			{
				List = new List<int> { 1, 2 },
				ReadOnlyList = new List<string> { "a", "b" },
				Enumerable = new List<int> { 3 },
				Dictionary = new Dictionary<string, int> { { "x", 4 } },
				NestedDictionary = new Dictionary<string, IList<int>> { { "y", new List<int> { 5, 6 } } },
				NamedEntries = new List<int> { 7, 8 }
			};

			string xml = XmlProcessor.Serialize(value);
			InterfaceMembers result = XmlProcessor.Deserialize<InterfaceMembers>(xml);

			CollectionAssert.AreEqual(value.List, result.List);
			CollectionAssert.AreEqual(value.ReadOnlyList, result.ReadOnlyList);
			CollectionAssert.AreEqual(value.Enumerable, result.Enumerable);
			CollectionAssert.AreEquivalent(value.Dictionary, result.Dictionary);
			CollectionAssert.AreEqual(value.NestedDictionary["y"], result.NestedDictionary["y"]);
			CollectionAssert.AreEqual(value.NamedEntries, result.NamedEntries);
			StringAssert.Contains("<Entry>7</Entry>", xml);
		}

		[Test]
		public void DeserializingIntoAnExistingListReplacesItsContents()
		{
			List<int> target = new List<int> { 1, 2, 3 };
			Serializer.Deserialize(target, XElement.Parse("<L><Entry>9</Entry></L>"), CreateContext());

			CollectionAssert.AreEqual(new[] { 9 }, target);
		}

		[Test]
		public void DeserializingIntoALongerArrayResetsTheRemainingEntries()
		{
			int[] target = { 1, 2, 3 };
			Serializer.Deserialize(target, XElement.Parse("<L><Entry>9</Entry></L>"), CreateContext());

			CollectionAssert.AreEqual(new[] { 9, 0, 0 }, target);
		}

		[Test]
		public void DeserializingIntoAShorterArrayThrowsAndLeavesItUntouched()
		{
			int[] target = { 1 };
			Assert.Throws<SerializationException>(() => Serializer.Deserialize(target, XElement.Parse("<L><Entry>8</Entry><Entry>9</Entry></L>"), CreateContext()));

			CollectionAssert.AreEqual(new[] { 1 }, target);
		}

		[Test]
		public void DeserializingIntoAnExistingDictionaryReplacesItsContents()
		{
			Dictionary<string, int> target = new Dictionary<string, int> { { "removed", 1 }, { "a", 2 } };
			Serializer.Deserialize(target, XElement.Parse("<D><a>10</a><b>20</b></D>"), CreateContext());

			CollectionAssert.AreEquivalent(new Dictionary<string, int> { { "a", 10 }, { "b", 20 } }, target);
		}
	}
}
