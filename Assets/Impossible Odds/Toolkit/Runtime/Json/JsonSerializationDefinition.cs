using System;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Json
{
	/// <summary>
	/// A serialization definition base with custom JSON object and array type definitions.
	/// </summary>
	public class JsonSerializationDefinition : ISerializationDefinition, ISerializationConfigurationProvider
	{
		public const string JsonDefaultTypeKey = "jsi:type";

		private readonly ISerializationProcessor[] serializationProcessors;
		private readonly IDeserializationProcessor[] deserializationProcessors;
		private readonly ParallelProcessingFeature parallelProcessingFeature;
		private readonly LookupTypeResolutionFeature typeResolutionFeature;
		private readonly NullValueHandlingFeature nullValueHandlingFeature = new NullValueHandlingFeature();

		/// <inheritdoc />
		public IReadOnlyList<ISerializationProcessor> SerializationProcessors => serializationProcessors;

		/// <inheritdoc />
		public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors => deserializationProcessors;

		/// <inheritdoc />
		public HashSet<Type> SupportedTypes { get; }

		/// <inheritdoc />
		public ILookupSerializationConfiguration LookupConfiguration { get; }

		/// <inheritdoc />
		public ISequenceSerializationConfiguration SequenceConfiguration { get; }

		/// <summary>
		/// Enable or disable the parallel processing of data across the data processors.
		/// </summary>
		public bool ParallelProcessingEnabled
		{
			get => parallelProcessingFeature.Enabled;
			set => parallelProcessingFeature.Enabled = value;
		}

		/// <summary>
		/// How members with a null value are written: <see cref="NullValueHandling.Include"/> (default) writes them with a null value,
		/// <see cref="NullValueHandling.Ignore"/> leaves them out. A member can override this on its attribute, and a member marked as required is always written.
		/// Also applies to the properties of anonymous objects. List entries and dictionary values are always written.
		/// </summary>
		public NullValueHandling NullValueHandling
		{
			get => nullValueHandlingFeature.DefaultHandling;
			set => nullValueHandlingFeature.DefaultHandling = value;
		}

		/// <summary>
		/// The key under which type information is saved in JSON objects, <c>jsi:type</c> by default.
		/// A <c>KeyOverride</c> set on a <see cref="JsonTypeAttribute"/> takes precedence over this key.
		/// Changing the key while data is being (de)serialized with this definition can have unexpected results.
		/// </summary>
		public string TypeResolutionKey
		{
			get => (string)typeResolutionFeature.TypeResolutionKey;
			set
			{
				value.ThrowIfNullOrEmpty(nameof(value));
				typeResolutionFeature.TypeResolutionKey = value;
			}
		}

		public JsonSerializationDefinition()
		: this(false)
		{ }

		public JsonSerializationDefinition(bool enableParallelProcessing)
		{
			parallelProcessingFeature = new ParallelProcessingFeature()
			{
				Enabled = enableParallelProcessing
			};

			typeResolutionFeature = new LookupTypeResolutionFeature<JsonTypeAttribute>(JsonDefaultTypeKey);

			ILookupSerializationConfiguration lookupConfiguration = new JsonLookupConfiguration();
			ISequenceSerializationConfiguration sequenceConfiguration = new JsonSequenceConfiguration();
			LookupConfiguration = lookupConfiguration;
			SequenceConfiguration = sequenceConfiguration;
			ICallbackFeature callbackFeature = new CallBackFeature<OnJsonSerializingAttribute, OnJsonSerializedAttribute, OnJsonDeserializingAttribute, OnJsonDeserializedAttribute>();

			PrimitiveProcessingMethod defaultProcessingMethod =
#if IMPOSSIBLE_ODDS_JSON_UNITY_TYPES_AS_ARRAY
			PrimitiveProcessingMethod.Sequence;
#else
			PrimitiveProcessingMethod.Lookup;
#endif
			// All numeric primitive types are written as JSON numbers directly, so that none of them has to be converted to a type that can't hold its range.
			SupportedTypes = new HashSet<Type>()
			{
				typeof(sbyte),
				typeof(byte),
				typeof(short),
				typeof(ushort),
				typeof(int),
				typeof(uint),
				typeof(long),
				typeof(ulong),
				typeof(float),
				typeof(double),
				typeof(bool),
				typeof(string),
				typeof(char)
			};

			List<IProcessor> processors = new List<IProcessor>()
			{
				new NullValueProcessor(),
				new ExactMatchProcessor(),
				new EnumProcessor()
				{
					AliasFeature = new EnumAliasFeature<JsonEnumStringAttribute, JsonEnumAliasAttribute>()
				} ,
				new PrimitiveTypeProcessor(),
				new DecimalProcessor(),
				new DateTimeProcessor(),
				new TimeSpanProcessor(),
				new VersionProcessor(),
				new GuidProcessor(),
				new IPAddressProcessor(),
				new IPEndPointProcessor(),
				new StringProcessor(),
				new Vector2Processor(sequenceConfiguration, lookupConfiguration, defaultProcessingMethod),
				new Vector2IntProcessor(sequenceConfiguration, lookupConfiguration, defaultProcessingMethod),
				new Vector3Processor(sequenceConfiguration, lookupConfiguration, defaultProcessingMethod),
				new Vector3IntProcessor(sequenceConfiguration, lookupConfiguration, defaultProcessingMethod),
				new Vector4Processor(sequenceConfiguration, lookupConfiguration, defaultProcessingMethod),
				new QuaternionProcessor(sequenceConfiguration, lookupConfiguration, defaultProcessingMethod),
				new ColorProcessor(sequenceConfiguration, lookupConfiguration, defaultProcessingMethod),
				new Color32Processor(sequenceConfiguration, lookupConfiguration, defaultProcessingMethod),
				new LookupProcessor(lookupConfiguration)
				{
					ParallelProcessingFeature = parallelProcessingFeature
				},
				new SequenceProcessor(sequenceConfiguration)
				{
					ParallelProcessingFeature = parallelProcessingFeature
				},
				new AnonymousTypeObjectProcessor(lookupConfiguration)
				{
					ParallelProcessingFeature = parallelProcessingFeature,
					NullValueHandlingFeature = nullValueHandlingFeature
				},
				new CustomObjectSequenceProcessor(sequenceConfiguration)
				{
					TypeResolutionFeature = new SequenceTypeResolutionFeature<JsonTypeIndexAttribute>(0),
					CallbackFeature = callbackFeature,
					ParallelProcessingFeature = parallelProcessingFeature,
				},
				new CustomObjectLookupProcessor(lookupConfiguration)
				{
					NullValueHandlingFeature = nullValueHandlingFeature,
					TypeResolutionFeature = typeResolutionFeature,
					RequiredValueFeature = new RequiredValueFeature<JsonRequiredAttribute>(),
					CallbackFeature = callbackFeature,
					ParallelProcessingFeature = parallelProcessingFeature,
				},
			};

			serializationProcessors = processors.OfType<ISerializationProcessor>().ToArray();
			deserializationProcessors = processors.OfType<IDeserializationProcessor>().ToArray();
		}

		/// <summary>
		/// Update the registered processors that handle Unity primitive types to switch to a different (de)serialization style.
		/// </summary>
		/// <param name="preferredProcessingMethod">The preferred processing method.</param>
		public void UpdateUnityPrimitiveRepresentation(PrimitiveProcessingMethod preferredProcessingMethod)
		{
			foreach (ISerializationProcessor processor in serializationProcessors)
			{
				if (processor is IUnityPrimitiveSwitchProcessor switchProcessor)
				{
					switchProcessor.ProcessingMethod = preferredProcessingMethod;
				}
			}

			foreach (IDeserializationProcessor processor in deserializationProcessors)
			{
				if (processor is IUnityPrimitiveSwitchProcessor switchProcessor)
				{
					switchProcessor.ProcessingMethod = preferredProcessingMethod;
				}
			}
		}
	}
}