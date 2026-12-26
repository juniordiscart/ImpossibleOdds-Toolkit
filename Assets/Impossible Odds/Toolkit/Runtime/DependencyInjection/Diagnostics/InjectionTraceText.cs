using System;
using System.Reflection;
using UnityEngine;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Builds the descriptions of injection targets, members and values used by the tracers.
	/// Unity object names and hierarchy paths can only be read on the main thread, which the caller tells with canReadUnityObjects.
	/// </summary>
	internal static class InjectionTraceText
	{
		public static string DescribeTarget(object target, bool canReadUnityObjects)
		{
			if (target == null)
			{
				return "null";
			}

			if (target is Type type)
			{
				return $"{type.Name} (static)";
			}

			if ((target is Component component) && canReadUnityObjects && (component != null))
			{
				return $"{target.GetType().Name} on '{GetHierarchyPath(component.transform)}'";
			}

			return target.GetType().Name;
		}

		public static string DescribeMethod(object target, MethodBase method, bool canReadUnityObjects)
		{
			if (method is ConstructorInfo)
			{
				return $"new {method.DeclaringType.Name}";
			}

			return $"{DescribeTarget(target, canReadUnityObjects)}.{method.Name}";
		}

		public static string DescribeValue(object value, bool canReadUnityObjects)
		{
			if (value == null)
			{
				return "null";
			}

			if ((value is UnityEngine.Object unityObject) && canReadUnityObjects)
			{
				return (unityObject != null) ? $"{value.GetType().Name} '{unityObject.name}'" : $"{value.GetType().Name} (destroyed)";
			}

			return value.GetType().Name;
		}

		public static string GetContainerName(IReadOnlyDependencyContainer container)
		{
			if (container == null)
			{
				return "unknown container";
			}

			string name = container.Name;
			return string.IsNullOrEmpty(name) ? container.GetType().Name : name;
		}

		/// <summary>
		/// The type a field or property needs a binding for, or null for other members.
		/// </summary>
		public static Type GetMemberType(MemberInfo member)
		{
			switch (member)
			{
				case FieldInfo field:
					return field.FieldType;
				case PropertyInfo property:
					return property.PropertyType;
				default:
					return null;
			}
		}

		public static string GetHierarchyPath(Transform transform)
		{
			string path = transform.name;
			for (Transform parent = transform.parent; parent != null; parent = parent.parent)
			{
				path = parent.name + "/" + path;
			}

			return path;
		}
	}
}
