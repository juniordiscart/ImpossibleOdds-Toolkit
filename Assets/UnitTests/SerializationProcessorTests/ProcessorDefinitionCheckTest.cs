using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Every processor's checks, e.g. CanSerialize and CanDeserialize, require a serialization definition: without one, they throw an ArgumentNullException.
	/// The checks aren't part of the processor interfaces, so they're found by name on each processor of the JSON and XML definitions.
	/// </summary>
	public class ProcessorDefinitionCheckTest
	{
		private const string DefinitionParameter = "definition";

		private static IEnumerable<IProcessor> AllProcessors()
		{
			XmlSerializationDefinition xml = new XmlSerializationDefinition();
			ISerializationDefinition[] definitions =
			{
				new JsonSerializationDefinition(),
				xml,
				xml.AttributeSerializationDefinition,
				xml.CDataSerializationDefinition
			};

			// One instance of each processor type is enough.
			return definitions
				.SelectMany(d => d.SerializationProcessors.Cast<IProcessor>().Concat(d.DeserializationProcessors))
				.GroupBy(p => p.GetType())
				.Select(g => g.First());
		}

		/// <summary>
		/// The arguments for a check: a valid value for every parameter but the definition, which is null.
		/// </summary>
		private static object[] CreateArguments(MethodInfo check)
		{
			return check.GetParameters()
				.Select(p => (p.ParameterType == typeof(Type)) ? typeof(int) : ((p.ParameterType == typeof(ISerializationDefinition)) ? null : (object)0))
				.ToArray();
		}

		[Test]
		public void EveryCheckRequiresADefinition()
		{
			List<string> checkedMethods = new List<string>();
			List<string> failures = new List<string>();

			foreach (IProcessor processor in AllProcessors())
			{
				IEnumerable<MethodInfo> checks = processor.GetType()
					.GetMethods(BindingFlags.Instance | BindingFlags.Public)
					.Where(m => (m.Name == "CanSerialize") || (m.Name == "CanDeserialize"))
					.Where(m => m.GetParameters().Any(p => p.ParameterType == typeof(ISerializationDefinition)));

				foreach (MethodInfo check in checks)
				{
					string name = $"{processor.GetType().Name}.{check.Name}({string.Join(", ", check.GetParameters().Select(p => p.ParameterType.Name))})";
					checkedMethods.Add(name);
					try
					{
						check.Invoke(processor, CreateArguments(check));
						failures.Add($"{name}: didn't throw");
					}
					catch (TargetInvocationException e) when ((e.InnerException is ArgumentNullException argumentException) && (argumentException.ParamName == DefinitionParameter))
					{
						// As expected.
					}
					catch (TargetInvocationException e)
					{
						failures.Add($"{name}: threw {e.InnerException?.GetType().Name}: {e.InnerException?.Message}");
					}
				}
			}

			Assert.That(checkedMethods.Count, Is.GreaterThan(20), "The checks of the processors should be found.");
			Assert.That(failures, Is.Empty, string.Join("\n", failures));
		}
	}
}
