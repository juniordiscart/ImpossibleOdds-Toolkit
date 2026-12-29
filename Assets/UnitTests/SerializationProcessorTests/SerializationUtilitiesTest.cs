using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Caching;
using NUnit.Framework;

namespace Tests
{
	public class SerializationUtilitiesTest
	{
		private enum TestEnum
		{
			A,
			B,
			C
		}

		private static readonly CultureInfo CommaCulture = CultureInfo.GetCultureInfo("nl-BE");

		private CultureInfo originalCulture;

		[SetUp]
		public void SetUp()
		{
			// Run every test under a culture with a comma as decimal separator, so that culture-dependent conversions show up.
			originalCulture = Thread.CurrentThread.CurrentCulture;
			Thread.CurrentThread.CurrentCulture = CommaCulture;
		}

		[TearDown]
		public void TearDown()
		{
			Thread.CurrentThread.CurrentCulture = originalCulture;
		}

		[Test]
		public void PostProcessValueUsesInvariantCultureByDefault()
		{
			Assert.AreEqual("1.5", SerializationUtilities.PostProcessValue<string>(1.5));
			Assert.AreEqual("1.5", SerializationUtilities.PostProcessValue(1.5f, typeof(string)));
			Assert.AreEqual(1.5, SerializationUtilities.PostProcessValue<double>("1.5"));
			Assert.AreEqual(1.5, SerializationUtilities.PostProcessValue("1.5", typeof(double), null));
		}

		[Test]
		public void PostProcessValueUsesTheGivenFormatProvider()
		{
			Assert.AreEqual("1,5", SerializationUtilities.PostProcessValue<string>(1.5, CommaCulture));
			Assert.AreEqual(1.5, SerializationUtilities.PostProcessValue("1,5", typeof(double), CommaCulture));
		}

		[Test]
		public void PostProcessValueReturnsMatchingValuesAsIs()
		{
			object value = 5;
			Assert.AreSame(value, SerializationUtilities.PostProcessValue(value, typeof(int)));
			Assert.AreSame(value, SerializationUtilities.PostProcessValue(value, typeof(int?)));
			Assert.AreSame(value, SerializationUtilities.PostProcessValue(value, typeof(object)));
			Assert.IsNull(SerializationUtilities.PostProcessValue(null, typeof(int?)));
			Assert.IsNull(SerializationUtilities.PostProcessValue(null, typeof(string)));
		}

		[Test]
		public void PostProcessValueConvertsToNullableTypes()
		{
			Assert.AreEqual(5, SerializationUtilities.PostProcessValue(5L, typeof(int?)));
			Assert.IsInstanceOf<int>(SerializationUtilities.PostProcessValue(5L, typeof(int?)));
			Assert.AreEqual(1.5, SerializationUtilities.PostProcessValue("1.5", typeof(double?)));
			Assert.AreEqual((int?)5, SerializationUtilities.PostProcessValue<int?>(5L));
		}

		[Test]
		public void PostProcessValueConvertsToEnums()
		{
			Assert.AreEqual(TestEnum.B, SerializationUtilities.PostProcessValue(1L, typeof(TestEnum)));
			Assert.AreEqual(TestEnum.C, SerializationUtilities.PostProcessValue((byte)2, typeof(TestEnum)));
			Assert.AreEqual(TestEnum.B, SerializationUtilities.PostProcessValue("B", typeof(TestEnum)));
			Assert.AreEqual(TestEnum.B, SerializationUtilities.PostProcessValue("1", typeof(TestEnum)));
			Assert.AreEqual(TestEnum.B, SerializationUtilities.PostProcessValue(1, typeof(TestEnum?)));
			Assert.AreEqual(TestEnum.B, SerializationUtilities.PostProcessValue<TestEnum>(1L));
			Assert.AreEqual("B", SerializationUtilities.PostProcessValue<string>(TestEnum.B));
		}

		[Test]
		public void PostProcessValueThrowsOnInvalidEnumValues()
		{
			Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue("D", typeof(TestEnum)));
			Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue(1.5, typeof(TestEnum)));
			Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue(new object(), typeof(TestEnum)));
			Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue('A', typeof(TestEnum)), "A char isn't read as its character code.");
		}

		[Test]
		public void CharIsNotANumericIntegralType()
		{
			Assert.IsFalse(SerializationUtilities.IsNumericIntegralType(typeof(char)));
			Assert.IsTrue(SerializationUtilities.IsNumericIntegralType(typeof(ushort)), "The numeric type of the same size still is one.");
		}

		[Test]
		public void PostProcessValueConvertsNonConvertibleValuesToString()
		{
			Guid guid = Guid.NewGuid();
			Assert.AreEqual(guid.ToString(), SerializationUtilities.PostProcessValue<string>(guid));

			Version version = new Version(1, 2, 3);
			Assert.AreEqual("1.2.3", SerializationUtilities.PostProcessValue<string>(version));
		}

		[Test]
		public void PostProcessValueThrowsWhenConversionFails()
		{
			SerializationException formatException = Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue("abc", typeof(int)));
			Assert.IsInstanceOf<FormatException>(formatException.InnerException);

			SerializationException overflowException = Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue(300, typeof(byte)));
			Assert.IsInstanceOf<OverflowException>(overflowException.InnerException);
		}

		[Test]
		public void PostProcessValueThrowsWhenNoConversionExists()
		{
			// The value is not convertible.
			Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue(new object(), typeof(int)));
			Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue(Guid.NewGuid(), typeof(int)));

			// The target is not convertible.
			Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue(5, typeof(Guid)));
			Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue("abc", typeof(List<int>)));
			Assert.Throws<SerializationException>(() => SerializationUtilities.PostProcessValue<Guid>("abc"));
		}

		[Test]
		public void InsertInListConvertsToNullableElementType()
		{
			List<int?> list = new List<int?>();
			ListCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(list);

			SerializationUtilities.InsertInList(list, info, 1, 5L);
			CollectionAssert.AreEqual(new int?[] { null, 5 }, list);
		}

		[Test]
		public void InsertInListUsesTheGivenFormatProvider()
		{
			List<double> list = new List<double>();
			ListCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(list);

			SerializationUtilities.InsertInList(list, info, 0, "1.5");
			SerializationUtilities.InsertInList(list, info, 1, "2,5", CommaCulture);
			CollectionAssert.AreEqual(new double[] { 1.5, 2.5 }, list);
		}

		[Test]
		public void InsertInListThrowsWhenConversionFails()
		{
			List<int> list = new List<int>();
			ListCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(list);
			Assert.Throws<SerializationException>(() => SerializationUtilities.InsertInList(list, info, 0, "abc"));
		}

		[Test]
		public void InsertInLookupConvertsKeysAndValues()
		{
			Dictionary<int, TestEnum?> dictionary = new Dictionary<int, TestEnum?>();
			DictionaryCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(dictionary);

			SerializationUtilities.InsertInLookup(dictionary, info, "1", 2L);
			Assert.AreEqual(TestEnum.C, dictionary[1]);
		}

		[Test]
		public void InsertInLookupUsesTheGivenFormatProvider()
		{
			Dictionary<double, string> dictionary = new Dictionary<double, string>();
			DictionaryCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(dictionary);

			SerializationUtilities.InsertInLookup(dictionary, info, "1.5", 1.5);
			SerializationUtilities.InsertInLookup(dictionary, info, "2,5", 2.5, CommaCulture);
			Assert.AreEqual("1.5", dictionary[1.5]);
			Assert.AreEqual("2,5", dictionary[2.5]);
		}

		[Test]
		public void InsertInLookupOverwritesKeysThatConvertToTheSameKey()
		{
			Dictionary<int, string> dictionary = new Dictionary<int, string>();
			DictionaryCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(dictionary);

			SerializationUtilities.InsertInLookup(dictionary, info, "1", "first");
			SerializationUtilities.InsertInLookup(dictionary, info, "01", "second");
			SerializationUtilities.InsertInLookup(dictionary, info, 1L, "third");

			Assert.AreEqual(1, dictionary.Count);
			Assert.AreEqual("third", dictionary[1]);
		}

		private interface IGenericTest<T> { }

		private class GenericBase<T> : IGenericTest<T> { }

		private class DerivedFromGeneric : GenericBase<int> { }

		private class DerivedFromDerived : DerivedFromGeneric { }

		private abstract class AbstractClass { }

		private struct ValueWithFields
		{
			public int number;
		}

		[Test]
		public void GetGenericTypeFindsInterfacesAndBaseClasses()
		{
			Assert.AreEqual(typeof(IList<int>), SerializationUtilities.GetGenericType(typeof(List<int>), typeof(IList<>)));
			Assert.AreEqual(typeof(IList<string>), SerializationUtilities.GetGenericType(typeof(string[]), typeof(IList<>)));
			Assert.AreEqual(typeof(IDictionary<int, string>), SerializationUtilities.GetGenericType(typeof(SortedDictionary<int, string>), typeof(IDictionary<,>)));

			// Inherited from a base class, more than one level up.
			Assert.AreEqual(typeof(IGenericTest<int>), SerializationUtilities.GetGenericType(typeof(DerivedFromDerived), typeof(IGenericTest<>)));
			Assert.AreEqual(typeof(GenericBase<int>), SerializationUtilities.GetGenericType(typeof(DerivedFromDerived), typeof(GenericBase<>)));

			// The type itself, also when it is an interface.
			Assert.AreEqual(typeof(IList<int>), SerializationUtilities.GetGenericType(typeof(IList<int>), typeof(IList<>)));
			Assert.AreEqual(typeof(GenericBase<int>), SerializationUtilities.GetGenericType(typeof(GenericBase<int>), typeof(GenericBase<>)));

			Assert.IsTrue(SerializationUtilities.IsAssignableToGenericType(typeof(DerivedFromDerived), typeof(IGenericTest<>)));
		}

		[Test]
		public void GetGenericTypeReturnsNullWhenNotFound()
		{
			Assert.IsNull(SerializationUtilities.GetGenericType(typeof(ArrayList), typeof(IList<>)));
			Assert.IsNull(SerializationUtilities.GetGenericType(typeof(Hashtable), typeof(IDictionary<,>)));
			Assert.IsNull(SerializationUtilities.GetGenericType(typeof(IList), typeof(IList<>)));
			Assert.IsNull(SerializationUtilities.GetGenericType(typeof(List<int>), typeof(GenericBase<>)));
			Assert.IsFalse(SerializationUtilities.IsAssignableToGenericType(typeof(ArrayList), typeof(IList<>)));
		}

		[Test]
		public void GetGenericTypeValidatesArguments()
		{
			Assert.Throws<ArgumentNullException>(() => SerializationUtilities.GetGenericType(null, typeof(IList<>)));
			Assert.Throws<ArgumentNullException>(() => SerializationUtilities.GetGenericType(typeof(List<int>), null));
			Assert.Throws<ArgumentException>(() => SerializationUtilities.GetGenericType(typeof(List<int>), typeof(IList<int>)));
		}

		[Test]
		public void GetDefaultValueReturnsTheDefaultOfTheType()
		{
			Assert.AreEqual(0, SerializationUtilities.GetDefaultValue(typeof(int)));
			Assert.AreEqual(default(ValueWithFields), SerializationUtilities.GetDefaultValue(typeof(ValueWithFields)));
			Assert.AreEqual(TestEnum.A, SerializationUtilities.GetDefaultValue(typeof(TestEnum)));
			Assert.IsNull(SerializationUtilities.GetDefaultValue(typeof(int?)));
			Assert.IsNull(SerializationUtilities.GetDefaultValue(typeof(string)));
			Assert.IsNull(SerializationUtilities.GetDefaultValue(typeof(List<int>)));
			Assert.Throws<ArgumentNullException>(() => SerializationUtilities.GetDefaultValue(null));
		}

		[Test]
		public void CreateInstanceCreatesInstances()
		{
			Assert.IsInstanceOf<List<int>>(SerializationUtilities.CreateInstance(typeof(List<int>)));
			Assert.AreEqual(default(ValueWithFields), SerializationUtilities.CreateInstance(typeof(ValueWithFields)));
			Assert.IsNull(SerializationUtilities.CreateInstance(typeof(int?)));
		}

		[Test]
		public void CreateInstanceThrowsForTypesThatCantBeCreated()
		{
			Assert.Throws<ArgumentNullException>(() => SerializationUtilities.CreateInstance(null));
			Assert.Throws<SerializationException>(() => SerializationUtilities.CreateInstance(typeof(IList)));
			Assert.Throws<SerializationException>(() => SerializationUtilities.CreateInstance(typeof(AbstractClass)));
			Assert.Throws<SerializationException>(() => SerializationUtilities.CreateInstance(typeof(List<>)));
			Assert.Throws<SerializationException>(() => SerializationUtilities.CreateInstance(typeof(int[])));
			Assert.Throws<SerializationException>(() => SerializationUtilities.CreateInstance(typeof(string)));
		}

		[Test]
		public void InsertInListSetsValuesInArrays()
		{
			int[] array = new int[2];
			ListCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(array);

			SerializationUtilities.InsertInList(array, info, 1, 5L);
			CollectionAssert.AreEqual(new[] { 0, 5 }, array);

			SerializationException exception = Assert.Throws<SerializationException>(() => SerializationUtilities.InsertInList(array, info, 2, 5));
			StringAssert.Contains("fixed size", exception.Message);
		}

		[Test]
		public void InsertInListThrowsOnNegativeIndex()
		{
			List<int> list = new List<int>();
			ListCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(list);
			Assert.Throws<ArgumentOutOfRangeException>(() => SerializationUtilities.InsertInList(list, info, -1, 5));

			int[] array = new int[2];
			Assert.Throws<ArgumentOutOfRangeException>(() => SerializationUtilities.InsertInList(array, SerializationUtilities.GetCollectionTypeInfo(array), -1, 5));
		}

		[Test]
		public void InsertInListChecksReadOnlyBeforeConverting()
		{
			System.Collections.ObjectModel.ReadOnlyCollection<int> list = new List<int>() { 1 }.AsReadOnly();
			ListCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(list);

			// The value can't be converted either, but the list being read-only is reported.
			SerializationException exception = Assert.Throws<SerializationException>(() => SerializationUtilities.InsertInList(list, info, 0, "abc"));
			StringAssert.Contains("read-only", exception.Message);
		}

		[Test]
		public void InsertInLookupThrowsOnNullKey()
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			DictionaryCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(dictionary);
			SerializationException exception = Assert.Throws<SerializationException>(() => SerializationUtilities.InsertInLookup(dictionary, info, null, 1));
			StringAssert.Contains("null", exception.Message);

			Hashtable hashtable = new Hashtable();
			Assert.Throws<SerializationException>(() => SerializationUtilities.InsertInLookup(hashtable, SerializationUtilities.GetCollectionTypeInfo(hashtable), null, 1));
		}

		[Test]
		public void InsertInLookupChecksReadOnlyBeforeConverting()
		{
			System.Collections.ObjectModel.ReadOnlyDictionary<int, int> dictionary = new System.Collections.ObjectModel.ReadOnlyDictionary<int, int>(new Dictionary<int, int>());
			DictionaryCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(dictionary);

			SerializationException exception = Assert.Throws<SerializationException>(() => SerializationUtilities.InsertInLookup(dictionary, info, "abc", "def"));
			StringAssert.Contains("read-only", exception.Message);
		}

		[Test]
		public void InsertInLookupWorksWithNonGenericDictionaries()
		{
			Hashtable dictionary = new Hashtable();
			DictionaryCollectionTypeInfo info = SerializationUtilities.GetCollectionTypeInfo(dictionary);

			SerializationUtilities.InsertInLookup(dictionary, info, "key", 1.5);
			Assert.AreEqual(1.5, dictionary["key"]);
		}
	}
}
