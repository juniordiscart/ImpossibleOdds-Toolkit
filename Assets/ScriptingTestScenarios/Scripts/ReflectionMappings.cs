using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ImpossibleOdds;

public class ReflectionMappings : MonoBehaviour
{
	private void Start()
	{
		Type concreteListType = typeof(List<int>);
		Type genericListTypeDefintion = concreteListType.GetGenericTypeDefinition();

		Log.Info($"Is {genericListTypeDefintion.Name} a sub-class of {concreteListType.Name}: {genericListTypeDefintion.IsAssignableFrom(concreteListType)}.");

		Type concreteDictionaryType = typeof(Dictionary<int, string>);
		Type genericDictionaryTypeDefinition = concreteDictionaryType.GetGenericTypeDefinition();

		Log.Info(string.Join(", ", concreteDictionaryType.GetInterfaces().Select(t => t.Name)));
		Log.Info(string.Join(", ", genericDictionaryTypeDefinition.GetInterfaces().Select(t => t.Name)));
		Log.Info($"Is still generic type? {genericDictionaryTypeDefinition.IsGenericType}");

		Type customGenericInheritedType = typeof(CustomDictionary);

		Log.Info($"Is the custom generic inherited type still considered generic? {customGenericInheritedType.IsGenericType}");
		Log.Info($"Is the base type of the custom generic inherited type still considered generic? {customGenericInheritedType.BaseType.IsGenericType}");
	}
}
