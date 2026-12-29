using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEditor;

namespace ImpossibleOdds
{
	/// <summary>
	/// Applies the execution order values that follow from the ExecuteAt, ExecuteBefore
	/// and ExecuteAfter attributes found on MonoBehaviour scripts.
	/// </summary>
	[InitializeOnLoad]
	internal static class ScriptOrderManager
	{
		static ScriptOrderManager()
		{
			// Entering Play Mode reloads the domain without changing any scripts, so there's nothing new to apply.
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				return;
			}

			// Changing execution orders reimports scripts, which is best not done in the middle of a domain reload.
			EditorApplication.delayCall += ApplyExecutionOrder;
		}

		/// <summary>
		/// The fixed execution order of the type, if it, or one of its base types, has an ExecuteAt attribute.
		/// </summary>
		internal static int? GetFixedOrder(Type type)
		{
			ExecuteAtAttribute attr = type.GetCustomAttribute<ExecuteAtAttribute>(true);
			return (attr != null) ? attr.Order : (int?)null;
		}

		/// <summary>
		/// The types this type should execute before, as defined by an ExecuteBefore attribute on it, or one of its base types.
		/// </summary>
		internal static Type[] GetExecuteBefore(Type type)
		{
			ExecuteBeforeAttribute attr = type.GetCustomAttribute<ExecuteBeforeAttribute>(true);
			return (attr != null) ? attr.ExecuteBefore : Type.EmptyTypes;
		}

		/// <summary>
		/// The types this type should execute after, as defined by an ExecuteAfter attribute on it, or one of its base types.
		/// </summary>
		internal static Type[] GetExecuteAfter(Type type)
		{
			ExecuteAfterAttribute attr = type.GetCustomAttribute<ExecuteAfterAttribute>(true);
			return (attr != null) ? attr.ExecuteAfter : Type.EmptyTypes;
		}

		private static void ApplyExecutionOrder()
		{
			List<ScriptExecutionInfo> scripts;
			try
			{
				scripts = CollectScripts();
				ScriptExecutionOrderResolver.Resolve(scripts);
			}
			catch (Exception e)
			{
				Log.Exception(e);
				Log.Error("Failed to resolve the script execution order dependencies. New script execution order values will not be applied.");
				return;
			}

			// Each change reimports the script: batch them into a single import.
			AssetDatabase.StartAssetEditing();
			try
			{
				foreach (ScriptExecutionInfo script in scripts)
				{
					if (script.Order != MonoImporter.GetExecutionOrder(script.MonoScript))
					{
						MonoImporter.SetExecutionOrder(script.MonoScript, script.Order);
					}
				}
			}
			finally
			{
				AssetDatabase.StopAssetEditing();
			}
		}

		private static List<ScriptExecutionInfo> CollectScripts()
		{
			Dictionary<Type, ScriptExecutionInfo> scripts = new Dictionary<Type, ScriptExecutionInfo>();

			// Find all mono scripts, and catalog them.
			foreach (MonoScript monoScript in MonoImporter.GetAllRuntimeMonoScripts())
			{
				Type monoType = monoScript.GetClass();
				if ((monoType == null) || !typeof(MonoBehaviour).IsAssignableFrom(monoType))
				{
					continue;
				}

				int? fixedOrder = null;
				try
				{
					fixedOrder = GetFixedOrder(monoType);
				}
				catch (Exception e)
				{
					LogInvalidAttribute(monoType, e);
				}

				scripts[monoType] = fixedOrder.HasValue ?
					new ScriptExecutionInfo(monoScript, monoType, fixedOrder.Value, true) :
					new ScriptExecutionInfo(monoScript, monoType, MonoImporter.GetExecutionOrder(monoScript));
			}

			// Find scripts that have execution dependencies on others.
			foreach (ScriptExecutionInfo script in scripts.Values)
			{
				try
				{
					AddRules(script, scripts);
				}
				catch (Exception e)
				{
					LogInvalidAttribute(script.Type, e);
				}
			}

			return new List<ScriptExecutionInfo>(scripts.Values);
		}

		/// <summary>
		/// Adds the ExecuteBefore and ExecuteAfter rules of the script. A rule that can't be applied is ignored with a warning, and the other rules still apply:
		/// a target that is the script itself, a target that isn't a MonoBehaviour, or one that Unity has no script for.
		/// </summary>
		internal static void AddRules(ScriptExecutionInfo script, IReadOnlyDictionary<Type, ScriptExecutionInfo> scripts)
		{
			foreach (Type executeBeforeType in GetExecuteBefore(script.Type))
			{
				if (TryGetTarget(script.Type, executeBeforeType, scripts, out ScriptExecutionInfo other))
				{
					script.AddExecuteBefore(other);
				}
			}

			foreach (Type executeAfterType in GetExecuteAfter(script.Type))
			{
				if (TryGetTarget(script.Type, executeAfterType, scripts, out ScriptExecutionInfo other))
				{
					other.AddExecuteBefore(script);
				}
			}
		}

		private static bool TryGetTarget(Type type, Type target, IReadOnlyDictionary<Type, ScriptExecutionInfo> scripts, out ScriptExecutionInfo targetScript)
		{
			targetScript = null;
			if (target == type)
			{
				Log.Warning($"The execution order rule of {type.Name} that refers to itself is ignored: a script can't execute before or after itself.");
				return false;
			}

			if (!typeof(MonoBehaviour).IsAssignableFrom(target))
			{
				Log.Warning($"The execution order rule of {type.Name} that refers to {target.Name} is ignored: it doesn't derive from {nameof(MonoBehaviour)}, and Unity only assigns execution orders to those.");
				return false;
			}

			if (!scripts.TryGetValue(target, out targetScript))
			{
				LogUnknownTarget(type, target);
				return false;
			}

			return true;
		}

		private static void LogInvalidAttribute(Type type, Exception e)
		{
			Log.Exception(e);
			Log.Error($"The script execution order attributes of {type.Name} are invalid. (Part of) its execution order rules are ignored.");
		}

		private static void LogUnknownTarget(Type type, Type target)
		{
			string reason = target.IsAbstract ?
				"it is abstract, and Unity only assigns execution orders to concrete scripts" :
				"Unity has no script for it. Make sure its file name matches its class name, and that it's not an Editor script";
			Log.Warning($"The execution order rule of {type.Name} that refers to {target.Name} is ignored: {reason}.");
		}
	}
}
