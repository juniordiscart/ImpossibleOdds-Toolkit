using System;
using System.Collections;
using System.Collections.Generic;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Tests
{
	/// <summary>
	/// Tests how members with a null value are written and read:
	/// <list type="bullet">
	/// <item>writing: null values are included by default, or left out with <see cref="NullValueHandling.Ignore"/>, per definition or per member. Required members are always written;</item>
	/// <item>reading: a null value is assigned, and a missing value leaves the member untouched. A null value for a type that can't hold null throws.</item>
	/// </list>
	/// </summary>
	public class JsonNullMemberTest
	{
		[JsonObject]
		public class Owner
		{
			[JsonField]
			public string Text;

			[JsonField]
			public int? Number;

			[JsonField]
			public List<int> Values;

			[JsonField, JsonRequired]
			public string Required;

			[JsonField]
			public int Count;
		}

		[JsonObject]
		public class Overrides
		{
			[JsonField(NullValueHandling = NullValueHandling.Include)]
			public string AlwaysWritten;

			[JsonField(NullValueHandling = NullValueHandling.Ignore)]
			public string NeverWritten;

			[JsonField]
			public string FollowsDefinition;

			[JsonField(NullValueHandling = NullValueHandling.Ignore), JsonRequired]
			public string RequiredWins;
		}

		[JsonObject]
		public class NullCheckedOwner
		{
			[JsonField, JsonRequired(NullCheck = true)]
			public string Name;
		}

		[JsonArray]
		public class ArrayOwner
		{
			[JsonIndex(0)]
			public string First;

			[JsonIndex(1)]
			public int Second;
		}

		[JsonObject]
		public class Collections
		{
			[JsonField]
			public Dictionary<string, string> Lookup;

			[JsonField]
			public List<string> Entries;
		}

		[JsonObject]
		public class ValueCollections
		{
			[JsonField]
			public List<int> Numbers;

			[JsonField]
			public Dictionary<string, int> Lookup;
		}

		[JsonObject]
		public class WideOwner
		{
			[JsonField]
			public string F00;

			[JsonField]
			public string F01;

			[JsonField]
			public string F02;

			[JsonField]
			public string F03;

			[JsonField]
			public string F04;

			[JsonField]
			public string F05;

			[JsonField]
			public string F06;

			[JsonField]
			public string F07;

			[JsonField]
			public string F08;

			[JsonField]
			public string F09;

			[JsonField]
			public string F10;

			[JsonField]
			public string F11;

			[JsonField]
			public string F12;

			[JsonField]
			public string F13;

			[JsonField]
			public string F14;

			[JsonField]
			public string F15;

			[JsonField]
			public string F16;

			[JsonField]
			public string F17;

			[JsonField]
			public string F18;

			[JsonField]
			public string F19;

			[JsonField]
			public string F20;

			[JsonField]
			public string F21;

			[JsonField]
			public string F22;

			[JsonField]
			public string F23;

			[JsonField]
			public string F24;

			[JsonField]
			public string F25;

			[JsonField]
			public string F26;

			[JsonField]
			public string F27;

			[JsonField]
			public string F28;

			[JsonField]
			public string F29;

			[JsonField]
			public string F30;

			[JsonField]
			public string F31;

			[JsonField]
			public string F32;

			[JsonField]
			public string F33;

			[JsonField]
			public string F34;

			[JsonField]
			public string F35;

			[JsonField]
			public string F36;

			[JsonField]
			public string F37;

			[JsonField]
			public string F38;

			[JsonField]
			public string F39;

			[JsonField]
			public string F40;

			[JsonField]
			public string F41;

			[JsonField]
			public string F42;

			[JsonField]
			public string F43;

			[JsonField]
			public string F44;

			[JsonField]
			public string F45;

			[JsonField]
			public string F46;

			[JsonField]
			public string F47;

			[JsonField]
			public string F48;

			[JsonField]
			public string F49;

			[JsonField]
			public string F50;

			[JsonField]
			public string F51;

			[JsonField]
			public string F52;

			[JsonField]
			public string F53;

			[JsonField]
			public string F54;

			[JsonField]
			public string F55;

			[JsonField]
			public string F56;

			[JsonField]
			public string F57;

			[JsonField]
			public string F58;

			[JsonField]
			public string F59;

			[JsonField]
			public string F60;

			[JsonField]
			public string F61;

			[JsonField]
			public string F62;

			[JsonField]
			public string F63;

			[JsonField]
			public string F64;

			[JsonField]
			public string F65;

			[JsonField]
			public string F66;

			[JsonField]
			public string F67;

			[JsonField]
			public string F68;

			[JsonField]
			public string F69;
		}

		private static JsonOptions IgnoreNulls(bool parallel = false)
		{
			return new JsonOptions { SerializationDefinition = new JsonSerializationDefinition(parallel) { NullValueHandling = NullValueHandling.Ignore } };
		}

		private static void AssertThrowsMentioning(TestDelegate action, string text)
		{
			JsonTestAssert.ThrowsMentioning<SerializationException>(action, text);
		}

		#region Writing
		[Test]
		public void NullMembersAreWrittenByDefault()
		{
			string json = JsonProcessor.Serialize(new Owner { Required = "r", Count = 1 });
			Assert.AreEqual("{\"Text\":null,\"Number\":null,\"Values\":null,\"Required\":\"r\",\"Count\":1}", json);
		}

		[Test]
		public void NullMembersAreLeftOutWhenIgnored()
		{
			string json = JsonProcessor.Serialize(new Owner { Required = "r", Count = 1 }, IgnoreNulls());
			Assert.AreEqual("{\"Required\":\"r\",\"Count\":1}", json);
		}

		[Test]
		public void MemberHandlingOverridesTheDefinition()
		{
			Assert.AreEqual("{\"AlwaysWritten\":null,\"FollowsDefinition\":null,\"RequiredWins\":null}", JsonProcessor.Serialize(new Overrides()));
			Assert.AreEqual("{\"AlwaysWritten\":null,\"RequiredWins\":null}", JsonProcessor.Serialize(new Overrides(), IgnoreNulls()));
		}

		[Test]
		public void RequiredMemberIsAlwaysWritten()
		{
			// The data must pass its own required check when it's read again.
			string json = JsonProcessor.Serialize(new Owner(), IgnoreNulls());
			Assert.AreEqual("{\"Required\":null,\"Count\":0}", json);
			Assert.DoesNotThrow(() => JsonProcessor.Deserialize<Owner>(json, IgnoreNulls()));
		}

		[Test]
		public void NullCheckedRequiredMemberThrowsWhenWritten()
		{
			// Writing it would produce data that fails its own required check when read.
			AssertThrowsMentioning(() => JsonProcessor.Serialize(new NullCheckedOwner()), "Name");
			AssertThrowsMentioning(() => JsonProcessor.Serialize(new NullCheckedOwner(), IgnoreNulls()), "Name");
		}

		[Test]
		public void NullEntriesOfJsonArraysAreAlwaysWritten()
		{
			// Leaving out an entry of an array would shift the ones after it.
			Assert.AreEqual("[null,2]", JsonProcessor.Serialize(new ArrayOwner { Second = 2 }, IgnoreNulls()));
		}

		[Test]
		public void NullListEntriesAndDictionaryValuesAreAlwaysWritten()
		{
			Collections source = new Collections
			{
				Lookup = new Dictionary<string, string> { { "a", null } },
				Entries = new List<string> { null, "x" }
			};

			Assert.AreEqual("{\"Lookup\":{\"a\":null},\"Entries\":[null,\"x\"]}", JsonProcessor.Serialize(source, IgnoreNulls()));
		}

		[Test]
		public void AnonymousObjectsFollowTheDefinition()
		{
			var source = new { a = 1, b = (string)null };
			Assert.AreEqual("{\"a\":1,\"b\":null}", JsonProcessor.Serialize(source));
			Assert.AreEqual("{\"a\":1}", JsonProcessor.Serialize(source, IgnoreNulls()));
		}

		[Test]
		public void DefinitionRejectsDefaultHandling()
		{
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			Assert.Throws<ArgumentOutOfRangeException>(() => definition.NullValueHandling = NullValueHandling.Default);
			Assert.AreEqual(NullValueHandling.Include, definition.NullValueHandling);
		}

		private static WideOwner CreateWideOwner()
		{
			WideOwner owner = new WideOwner();
			foreach (System.Reflection.FieldInfo field in typeof(WideOwner).GetFields())
			{
				// Every other field is left null.
				int index = int.Parse(field.Name.Substring(1));
				field.SetValue(owner, (index % 2) == 0 ? $"v{index}" : null);
			}

			return owner;
		}

		[Test]
		public void ParallelProcessingHandlesNullsTheSame()
		{
			WideOwner source = CreateWideOwner();

			Assert.AreEqual(JsonProcessor.Serialize(source), JsonProcessor.Serialize(source, new JsonOptions { SerializationDefinition = new JsonSerializationDefinition(true) }));
			StringAssert.StartsWith("{\"F00\":\"v0\",\"F01\":null,", JsonProcessor.Serialize(source));

			string ignored = JsonProcessor.Serialize(source, IgnoreNulls(true));
			Assert.AreEqual(JsonProcessor.Serialize(source, IgnoreNulls()), ignored);
			StringAssert.StartsWith("{\"F00\":\"v0\",\"F02\":\"v2\",", ignored);
			StringAssert.DoesNotContain("null", ignored);
		}

		[Test]
		public void ParallelProcessingHandlesNullsOfAnonymousObjectsTheSame()
		{
			var wide = new { p00 = "v0", p01 = (string)null, p02 = "v2", p03 = (string)null, p04 = "v4", p05 = (string)null, p06 = "v6", p07 = (string)null, p08 = "v8", p09 = (string)null, p10 = "v10", p11 = (string)null, p12 = "v12", p13 = (string)null, p14 = "v14", p15 = (string)null, p16 = "v16", p17 = (string)null, p18 = "v18", p19 = (string)null, p20 = "v20", p21 = (string)null, p22 = "v22", p23 = (string)null, p24 = "v24", p25 = (string)null, p26 = "v26", p27 = (string)null, p28 = "v28", p29 = (string)null, p30 = "v30", p31 = (string)null, p32 = "v32", p33 = (string)null, p34 = "v34", p35 = (string)null, p36 = "v36", p37 = (string)null, p38 = "v38", p39 = (string)null, p40 = "v40", p41 = (string)null, p42 = "v42", p43 = (string)null, p44 = "v44", p45 = (string)null, p46 = "v46", p47 = (string)null, p48 = "v48", p49 = (string)null, p50 = "v50", p51 = (string)null, p52 = "v52", p53 = (string)null, p54 = "v54", p55 = (string)null, p56 = "v56", p57 = (string)null, p58 = "v58", p59 = (string)null, p60 = "v60", p61 = (string)null, p62 = "v62", p63 = (string)null, p64 = "v64", p65 = (string)null, p66 = "v66", p67 = (string)null, p68 = "v68", p69 = (string)null };

			string ignored = JsonProcessor.Serialize(wide, IgnoreNulls(true));
			Assert.AreEqual(JsonProcessor.Serialize(wide, IgnoreNulls()), ignored);
			StringAssert.StartsWith("{\"p00\":\"v0\",\"p02\":\"v2\",", ignored);
			StringAssert.DoesNotContain("null", ignored);
			Assert.AreEqual(35, ((IDictionary)JsonProcessor.Deserialize(ignored)).Count);
		}
		#endregion

		#region Reading
		[Test]
		public void NullValueIsAssignedToExistingInstance()
		{
			// With null values included, a null reaches an object that is deserialized into.
			Owner target = new Owner { Text = "old", Values = new List<int> { 1 } };
			JsonProcessor.Deserialize(target, JsonProcessor.Serialize(new Owner { Required = "r" }));

			Assert.IsNull(target.Text);
			Assert.IsNull(target.Values);
		}

		[Test]
		public void MissingMemberIsLeftUntouchedWithoutWarning()
		{
			Owner target = new Owner { Text = "keep", Count = 7 };
			JsonProcessor.Deserialize(target, "{\"Required\":\"r\"}");

			Assert.AreEqual("keep", target.Text);
			Assert.AreEqual(7, target.Count);
			LogAssert.NoUnexpectedReceived();
		}

		[Test]
		public void IgnoredMembersRoundTripIntoNewInstance()
		{
			JsonOptions options = IgnoreNulls(true);
			WideOwner result = JsonProcessor.Deserialize<WideOwner>(JsonProcessor.Serialize(CreateWideOwner(), options), options);

			Assert.AreEqual("v68", result.F68);
			Assert.IsNull(result.F69);
		}

		[Test]
		public void NullIntoNullableValueTypeIsAllowed()
		{
			Owner result = JsonProcessor.Deserialize<Owner>("{\"Number\":null,\"Required\":\"r\",\"Count\":1}");
			Assert.IsNull(result.Number);
		}

		[Test]
		public void NullIntoValueTypeMemberThrows()
		{
			AssertThrowsMentioning(() => JsonProcessor.Deserialize<Owner>("{\"Required\":\"r\",\"Count\":null}"), "Count");
		}

		[Test]
		public void NullIntoValueTypeIndexThrows()
		{
			AssertThrowsMentioning(() => JsonProcessor.Deserialize<ArrayOwner>("[\"a\",null]"), "Second");
		}

		[Test]
		public void NullIntoValueTypeListEntryOrDictionaryValueThrows()
		{
			Assert.Throws<SerializationException>(() => JsonProcessor.Deserialize<ValueCollections>("{\"Numbers\":[1,null]}"));
			Assert.Throws<SerializationException>(() => JsonProcessor.Deserialize<ValueCollections>("{\"Lookup\":{\"a\":null}}"));
		}

		[Test]
		public void NullIntoValueTypeAtTopLevelThrows()
		{
			Assert.Throws<SerializationException>(() => JsonProcessor.Deserialize<int>("null"));
			Assert.IsNull(JsonProcessor.Deserialize<int?>("null"));
		}

		[Test]
		public void NullCheckedRequiredMemberRejectsNullWhenRead()
		{
			AssertThrowsMentioning(() => JsonProcessor.Deserialize<NullCheckedOwner>("{\"Name\":null}"), "Name");
		}
		#endregion
	}
}
