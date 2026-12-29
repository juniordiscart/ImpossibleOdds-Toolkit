using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ImpossibleOdds.Json;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
	/// <summary>
	/// Runs the parsing files of JSONTestSuite (https://github.com/nst/JSONTestSuite). See the README in its folder.
	/// </summary>
	public class JsonTestSuiteTest
	{
		/// <summary>
		/// Valid JSON that the reader rejects on purpose: duplicate keys throw, rather than one value silently replacing the other.
		/// </summary>
		private static readonly HashSet<string> RejectedByDesign = new HashSet<string>
		{
			"y_object_duplicated_key.json",
			"y_object_duplicated_key_and_value.json"
		};

		private static string SuiteDirectory => Path.Combine(Application.dataPath, "UnitTests", "JsonProcessorTests", "JSONTestSuite~", "test_parsing");

		private static IEnumerable<TestCaseData> Files(string prefix)
		{
			return Directory
				.GetFiles(SuiteDirectory, prefix + "*.json")
				.Select(Path.GetFileName)
				.OrderBy(name => name, StringComparer.Ordinal)
				.Select(name => new TestCaseData(name).SetName($"{prefix}{name.Substring(prefix.Length)}"));
		}

		private static IEnumerable<TestCaseData> ValidFiles() => Files("y_");

		private static IEnumerable<TestCaseData> InvalidFiles() => Files("n_");

		private static IEnumerable<TestCaseData> UndefinedFiles() => Files("i_");

		/// <summary>
		/// Decodes the file as UTF-8. Returns false when the file isn't valid UTF-8, in which case the text reader already rejects it.
		/// </summary>
		private static bool TryReadText(string name, out string text)
		{
			try
			{
				text = new UTF8Encoding(false, true).GetString(File.ReadAllBytes(Path.Combine(SuiteDirectory, name)));
				return true;
			}
			catch (DecoderFallbackException)
			{
				text = null;
				return false;
			}
		}

		[Test]
		public void SuiteIsPresent()
		{
			Assert.AreEqual(95, ValidFiles().Count());
			Assert.AreEqual(188, InvalidFiles().Count());
			Assert.AreEqual(35, UndefinedFiles().Count());
		}

		[TestCaseSource(nameof(ValidFiles))]
		public void ReadsValidJson(string name)
		{
			Assert.IsTrue(TryReadText(name, out string text), "The file isn't valid UTF-8.");

			if (RejectedByDesign.Contains(name))
			{
				Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(text));
				return;
			}

			// Writing the data and reading it back must give the same data.
			string written = JsonProcessor.Serialize(JsonProcessor.Deserialize(text));
			Assert.AreEqual(written, JsonProcessor.Serialize(JsonProcessor.Deserialize(written)));
		}

		[TestCaseSource(nameof(InvalidFiles))]
		public void RejectsInvalidJson(string name)
		{
			if (!TryReadText(name, out string text))
			{
				Assert.Pass("The file isn't valid UTF-8, so it can't be passed to the JSON processor as text.");
			}

			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(text));
		}

		[TestCaseSource(nameof(UndefinedFiles))]
		public void ReadsOrRejectsUndefinedJson(string name)
		{
			if (!TryReadText(name, out string text))
			{
				Assert.Pass("The file isn't valid UTF-8, so it can't be passed to the JSON processor as text.");
			}

			// Both reading and rejecting are allowed, but nothing other than a JsonException may come out, e.g. a raw .NET exception.
			try
			{
				JsonProcessor.Deserialize(text);
			}
			catch (JsonException)
			{
				// Rejecting is allowed, as long as it is with a JsonException.
			}
		}
	}
}
