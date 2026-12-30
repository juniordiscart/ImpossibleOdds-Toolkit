using System;

namespace ImpossibleOdds.Internal
{
	/// <summary>
	/// Base class of the toolkit attributes that mark types and members it only reaches through reflection.
	/// Unity's linker keeps every type or member marked with an attribute named PreserveAttribute, in any namespace,
	/// or with an attribute derived from one. On a member, the member is kept. On a type, the type and its parameterless constructor are kept.
	/// This keeps those types and members in builds with managed code stripping, without a link.xml file.
	/// The linker removes such attributes themselves once it's done with them, but the toolkit reads them at runtime.
	/// So every attribute deriving from this one also needs [UnityEngine.Scripting.RequireAttributeUsages] on its own class:
	/// the linker doesn't pick it up from a base class.
	/// It's in its own namespace so it doesn't clash with UnityEngine.Scripting.PreserveAttribute. Don't use it directly.
	/// </summary>
	public abstract class PreserveAttribute : Attribute
	{ }
}
