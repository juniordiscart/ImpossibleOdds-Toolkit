using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
	/// <summary>
	/// Feeds the same invalid values to every place a value can sit, in JSON and XML, processed sequentially and in parallel.
	/// Data that doesn't fit its target type must always fail with a <see cref="SerializationException"/>,
	/// never with a raw .NET exception, a wrapped one, or by silently changing the value.
	/// </summary>
	public class InvalidInputTest
	{
		public abstract class Holder<T>
		{
			[JsonField, XmlElement]
			public T Value;

			[JsonField, XmlElement]
			public List<T> List;

			[JsonField, XmlElement]
			public Dictionary<string, T> Lookup;
		}

		[JsonObject, XmlObject]
		public class IntHolder : Holder<int>
		{ }

		[JsonObject, XmlObject]
		public class ByteHolder : Holder<byte>
		{ }

		[JsonObject, XmlObject]
		public class FloatHolder : Holder<float>
		{ }

		[JsonObject, XmlObject]
		public class Vector2IntHolder : Holder<Vector2Int>
		{ }

		[JsonObject, XmlObject]
		public class Color32Holder : Holder<Color32>
		{ }

		[JsonObject, XmlObject]
		public class Vector2Holder : Holder<Vector2>
		{ }

		public enum Format
		{
			Json,
			Xml
		}

		public enum Placement
		{
			Member,
			ListEntry,
			DictionaryValue
		}

		public enum BadValue
		{
			Fraction,
			TooLarge,
			NotANumber,
			WrongType
		}

		public class TypeCase
		{
			public string Name;
			public Type HolderType;
			public Type ValueType;
			public object Zero;

			/// <summary>
			/// The value, or its first component, is 123: the only place in the data where that number appears, so that it can be replaced by an invalid value.
			/// </summary>
			public object Sentinel;

			public bool IsInteger;
			public string TooLarge;

			public override string ToString() => Name;
		}

		private const string SentinelText = "123";
		private const int ItemCount = ParallelProcessingExtensions.MinimumParallelItemCount + 36;
		private const int SentinelIndex = ItemCount / 2;

		private static readonly TypeCase[] Types =
		{
			new TypeCase { Name = "int", HolderType = typeof(IntHolder), ValueType = typeof(int), Zero = 0, Sentinel = 123, IsInteger = true, TooLarge = "99999999999" },
			new TypeCase { Name = "byte", HolderType = typeof(ByteHolder), ValueType = typeof(byte), Zero = (byte)0, Sentinel = (byte)123, IsInteger = true, TooLarge = "300" },
			new TypeCase { Name = "float", HolderType = typeof(FloatHolder), ValueType = typeof(float), Zero = 0f, Sentinel = 123f, IsInteger = false, TooLarge = "1e40" },
			new TypeCase { Name = "Vector2Int.x", HolderType = typeof(Vector2IntHolder), ValueType = typeof(Vector2Int), Zero = Vector2Int.zero, Sentinel = new Vector2Int(123, 0), IsInteger = true, TooLarge = "99999999999" },
			new TypeCase { Name = "Color32.r", HolderType = typeof(Color32Holder), ValueType = typeof(Color32), Zero = new Color32(0, 0, 0, 0), Sentinel = new Color32(123, 0, 0, 0), IsInteger = true, TooLarge = "300" },
			new TypeCase { Name = "Vector2.x", HolderType = typeof(Vector2Holder), ValueType = typeof(Vector2), Zero = Vector2.zero, Sentinel = new Vector2(123f, 0f), IsInteger = false, TooLarge = "1e40" }
		};

		private static IEnumerable<TestCaseData> Cases()
		{
			foreach (Format format in Enum.GetValues(typeof(Format)))
			{
				foreach (TypeCase type in Types)
				{
					foreach (Placement placement in Enum.GetValues(typeof(Placement)))
					{
						foreach (bool parallel in new[] { false, true })
						{
							// Members are only processed in parallel for types with many of them, so only collections are tested in parallel.
							if (parallel && (placement == Placement.Member))
							{
								continue;
							}

							foreach (BadValue badValue in Enum.GetValues(typeof(BadValue)))
							{
								if (GetLiteral(format, type, badValue) == null)
								{
									continue;
								}

								string mode = parallel ? "parallel" : "sequential";
								yield return new TestCaseData(format, type, placement, parallel, badValue)
									.SetName($"InvalidValueThrowsASerializationException({format}, {type.Name}, {placement}, {mode}, {badValue})");
							}
						}
					}
				}
			}
		}

		/// <summary>
		/// The text that replaces the sentinel, or null when the bad value doesn't apply.
		/// </summary>
		private static string GetLiteral(Format format, TypeCase type, BadValue badValue)
		{
			switch (badValue)
			{
				case BadValue.Fraction:
					// A fraction is valid for floating point types.
					return type.IsInteger ? "1.5" : null;
				case BadValue.TooLarge:
					return type.TooLarge;
				case BadValue.NotANumber:
					return (format == Format.Json) ? "\"abc\"" : "abc";
				case BadValue.WrongType:
					// XML text has no other type of value to put in its place.
					return (format == Format.Json) ? "[1]" : null;
				default:
					throw new ArgumentOutOfRangeException(nameof(badValue));
			}
		}

		[TestCaseSource(nameof(Cases))]
		public void InvalidValueThrowsASerializationException(Format format, TypeCase type, Placement placement, bool parallel, BadValue badValue)
		{
			string valid = Serialize(format, CreateHolder(type, placement));
			string invalid = ReplaceSentinel(valid, GetLiteral(format, type, badValue));

			Assert.DoesNotThrow(() => Deserialize(format, type.HolderType, valid, parallel), "The data is valid before the sentinel is replaced.");
			Assert.Throws<SerializationException>(() => Deserialize(format, type.HolderType, invalid, parallel), invalid);
		}

		private static object CreateHolder(TypeCase type, Placement placement)
		{
			object holder = Activator.CreateInstance(type.HolderType);
			IList list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type.ValueType));
			IDictionary lookup = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), type.ValueType));

			for (int i = 0; i < ItemCount; ++i)
			{
				list.Add(((placement == Placement.ListEntry) && (i == SentinelIndex)) ? type.Sentinel : type.Zero);
				lookup.Add($"k{i}", ((placement == Placement.DictionaryValue) && (i == SentinelIndex)) ? type.Sentinel : type.Zero);
			}

			type.HolderType.GetField(nameof(Holder<int>.Value)).SetValue(holder, (placement == Placement.Member) ? type.Sentinel : type.Zero);
			type.HolderType.GetField(nameof(Holder<int>.List)).SetValue(holder, list);
			type.HolderType.GetField(nameof(Holder<int>.Lookup)).SetValue(holder, lookup);
			return holder;
		}

		private static string ReplaceSentinel(string data, string literal)
		{
			Regex sentinel = new Regex($@"(?<![\w.]){SentinelText}(?![\w.])");
			Assert.AreEqual(1, sentinel.Matches(data).Count, $"The sentinel must appear exactly once in: {data}");
			return sentinel.Replace(data, literal);
		}

		private static string Serialize(Format format, object holder)
		{
			return (format == Format.Json) ? JsonProcessor.Serialize(holder) : XmlProcessor.Serialize(holder);
		}

		private static void Deserialize(Format format, Type holderType, string data, bool parallel)
		{
			if (format == Format.Json)
			{
				JsonProcessor.Deserialize(holderType, data, new JsonOptions { SerializationDefinition = new JsonSerializationDefinition(parallel) });
			}
			else
			{
				XmlProcessor.Deserialize(holderType, data, new XmlOptions { SerializationDefinition = new XmlSerializationDefinition(parallel) });
			}
		}
	}
}
