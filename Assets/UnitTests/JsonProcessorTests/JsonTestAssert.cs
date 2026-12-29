using System;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Assertions shared by the JSON tests.
	/// </summary>
	internal static class JsonTestAssert
	{
		/// <summary>
		/// Asserts that the action throws exactly the given exception type, and that its message, or that of one of its inner exceptions, mentions the text.
		/// Only the messages are searched, not the stack traces, so that the text must really be part of the error that is reported.
		/// </summary>
		public static TException ThrowsMentioning<TException>(TestDelegate action, string text)
			where TException : Exception
		{
			TException exception = Assert.Throws<TException>(action);
			for (Exception current = exception; current != null; current = current.InnerException)
			{
				if (current.Message.Contains(text))
				{
					return exception;
				}
			}

			Assert.Fail($"Expected an exception mentioning '{text}', but got: {exception}");
			return exception;
		}
	}
}
