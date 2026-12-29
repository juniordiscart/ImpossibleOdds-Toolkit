using System;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Photon.WebRpc
{
	/// <summary>
	/// A default implementation to handle (de)serialization of Photon-based webhook calls.
	/// </summary>
	public class WebRpcBodySerializationDefinition : ISerializationDefinition, ISerializationConfigurationProvider
	{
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
		/// A <c>KeyOverride</c> set on a <see cref="WebRpcTypeAttribute"/> takes precedence over this key.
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

		public WebRpcBodySerializationDefinition()
			:this (false)
		{ }

		public WebRpcBodySerializationDefinition(bool enableParallelProcessing)
		{
			parallelProcessingFeature = new ParallelProcessingFeature()
			{
				Enabled = enableParallelProcessing
			};

			typeResolutionFeature = new LookupTypeResolutionFeature<WebRpcTypeAttribute>(JsonSerializationDefinition.JsonDefaultTypeKey);

			ILookupSerializationConfiguration lookupConfiguration = new WebRpcBodyLookupConfiguration();
			ISequenceSerializationConfiguration sequenceConfiguration = new WebRpcBodySequenceConfiguration();
			LookupConfiguration = lookupConfiguration;
			SequenceConfiguration = sequenceConfiguration;

			PrimitiveProcessingMethod defaultProcessingMethod =
#if IMPOSSIBLE_ODDS_WEBHOOK_UNITY_TYPES_AS_ARRAY
			PrimitiveProcessingMethod.Sequence;
#else
			PrimitiveProcessingMethod.Lookup;
#endif

			// Based on the list of types supported by the Photon serializer
			// https://doc.photonengine.com/en-us/realtime/current/reference/webrpc#data_types_conversion
			SupportedTypes = new HashSet<Type>()
			{
				typeof(byte),
				typeof(short),
				typeof(int),
				typeof(long),
				typeof(double),
				typeof(bool),
				typeof(string),
				typeof(byte[]),
			};

			List<IProcessor> processors = new List<IProcessor>()
			{
				new NullValueProcessor(),
				new ExactMatchProcessor(),
				new EnumProcessor()
				{
					AliasFeature = new EnumAliasFeature<WebRpcEnumStringAttribute, WebRpcEnumAliasAttribute>()
				},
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
					TypeResolutionFeature = new SequenceTypeResolutionFeature<WebRpcTypeIndexAttribute>(0),
					CallbackFeature = new CallBackFeature<OnWebRpcSerializingAttribute, OnWebRpcSerializedAttribute, OnWebRpcDeserializingAttribute, OnWebRpcDeserializedAttribute>(),
					ParallelProcessingFeature = parallelProcessingFeature,
				},
				new CustomObjectLookupProcessor(lookupConfiguration)
				{
					NullValueHandlingFeature = nullValueHandlingFeature,
					TypeResolutionFeature = typeResolutionFeature,
					CallbackFeature = new CallBackFeature<OnWebRpcSerializingAttribute, OnWebRpcSerializedAttribute, OnWebRpcDeserializingAttribute, OnWebRpcDeserializedAttribute>(),
					RequiredValueFeature = new RequiredValueFeature<WebRpcRequiredAttribute>(),
					ParallelProcessingFeature = parallelProcessingFeature,
				},
			};

			serializationProcessors = processors.Where(p => p is ISerializationProcessor).Cast<ISerializationProcessor>().ToArray();
			deserializationProcessors = processors.Where(p => p is IDeserializationProcessor).Cast<IDeserializationProcessor>().ToArray();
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