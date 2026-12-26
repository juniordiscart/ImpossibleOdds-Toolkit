using System;
using System.Reflection;

namespace ImpossibleOdds.Serialization.Caching
{
	/// <summary>
	/// Interface for caching common info of a callback method of an object.
	/// </summary>
	public interface ISerializationCallback
	{
		/// <summary>
		/// The callback method.
		/// </summary>
		MethodInfo Method
		{
			get;
		}

		/// <summary>
		/// The callback attribute applied on the method.
		/// </summary>
		Attribute Attribute
		{
			get;
		}

		/// <summary>
		/// The parameters to invoke the callback.
		/// </summary>
		ParameterInfo[] Parameters
		{
			get;
		}
	}
}
