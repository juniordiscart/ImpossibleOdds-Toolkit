using System;
using ImpossibleOdds;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// The ThrowIf* value checks: null throws an ArgumentNullException, an empty or whitespace string an ArgumentException,
	/// and a valid value is returned so it can be assigned in one go.
	/// </summary>
	public class ValueCheckingTest
	{
		[Test]
		public void ThrowIfNull_NotNull_ReturnsTheValue()
		{
			object value = new object();

			Assert.AreSame(value, value.ThrowIfNull(nameof(value)));
		}

		[Test]
		public void ThrowIfNull_Null_ThrowsArgumentNullExceptionWithTheArgumentName()
		{
			object value = null;

			ArgumentNullException e = Assert.Throws<ArgumentNullException>(() => value.ThrowIfNull(nameof(value)));
			Assert.AreEqual(nameof(value), e.ParamName);
		}

		[Test]
		public void StringChecks_Null_ThrowArgumentNullExceptionWithTheArgumentName()
		{
			string value = null;

			Assert.AreEqual(nameof(value), Assert.Throws<ArgumentNullException>(() => value.ThrowIfNullOrEmpty(nameof(value))).ParamName);
			Assert.AreEqual(nameof(value), Assert.Throws<ArgumentNullException>(() => value.ThrowIfNullOrWhitespace(nameof(value))).ParamName);
		}

		[Test]
		public void ThrowIfNullOrEmpty_Empty_ThrowsArgumentException()
		{
			// The name goes in ParamName, not in the message.
			Assert.AreEqual("value", Assert.Throws<ArgumentException>(() => string.Empty.ThrowIfNullOrEmpty("value")).ParamName);
		}

		[TestCase("")]
		[TestCase(" ")]
		[TestCase("\t\n")]
		public void ThrowIfNullOrWhitespace_EmptyOrWhitespace_ThrowsArgumentException(string value)
		{
			Assert.AreEqual(nameof(value), Assert.Throws<ArgumentException>(() => value.ThrowIfNullOrWhitespace(nameof(value))).ParamName);
		}

		[TestCase(" ")] // Whitespace isn't empty.
		[TestCase("text")]
		public void ThrowIfNullOrEmpty_NotEmpty_ReturnsTheString(string value)
		{
			Assert.AreSame(value, value.ThrowIfNullOrEmpty(nameof(value)));
		}

		[TestCase(" text ")]
		[TestCase("text")]
		public void ThrowIfNullOrWhitespace_NotWhitespace_ReturnsTheString(string value)
		{
			Assert.AreSame(value, value.ThrowIfNullOrWhitespace(nameof(value)));
		}
	}
}
