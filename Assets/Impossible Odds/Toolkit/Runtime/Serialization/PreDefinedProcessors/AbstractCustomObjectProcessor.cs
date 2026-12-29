using System;
using System.Reflection;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization.Processors
{
    public abstract class AbstractCustomObjectProcessor : ISerializationProcessor, IDeserializationProcessor
    {
        /// <summary>
        /// Does the serialization definition supports callbacks?
        /// </summary>
        public bool SupportsSerializationCallbacks => CallbackFeature != null;

        /// <summary>
        /// The callbacks support feature of the current serialization definition.
        /// </summary>
        public ICallbackFeature CallbackFeature { get; set; }

        /// <inheritdoc />
        public abstract bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result);

        /// <inheritdoc />
        public abstract bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result);

        /// <summary>
        /// Does this processor accept the object to serialize?
        /// </summary>
        public abstract bool CanSerialize(object objectToSerialize, ISerializationDefinition definition);

        /// <summary>
        /// Does this processor accept the data to deserialize to the target type?
        /// </summary>
        public abstract bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition);

        /// <summary>
        /// Let the target object know that serialization will start.
        /// </summary>
        /// <param name="target">Target object to notify.</param>
        /// <param name="data">The data structure into which the target will be serialized.</param>
        protected void InvokeOnSerializationCallback(object target, object data)
        {
            if (SupportsSerializationCallbacks)
            {
                InvokeCallback(target, data, CallbackFeature.OnSerializationAttribute);
            }
        }

        /// <summary>
        /// Let the target object know that serialization has ended.
        /// </summary>
        /// <param name="target">Target object to notify.</param>
        /// <param name="data">The data structure into which the target has been serialized.</param>
        protected void InvokeOnSerializedCallback(object target, object data)
        {
            if (SupportsSerializationCallbacks)
            {
                InvokeCallback(target, data, CallbackFeature.OnSerializedAttribute);
            }
        }

        /// <summary>
        /// Let the target object know that deserialization will start.
        /// </summary>
        /// <param name="target">Target object to notify.</param>
        /// <param name="data">The data structure from which will be deserialized.</param>
        protected void InvokeOnDeserializationCallback(object target, object data)
        {
            if (SupportsSerializationCallbacks)
            {
                InvokeCallback(target, data, CallbackFeature.OnDeserializationAttribute);
            }
        }

        /// <summary>
        /// Let the target object know that deserialization has ended.
        /// </summary>
        /// <param name="target">Target object to notify.</param>
        /// <param name="data">The data structure from which was deserialized.</param>
        protected void InvokeOnDeserializedCallback(object target, object data)
        {
            if (SupportsSerializationCallbacks)
            {
                InvokeCallback(target, data, CallbackFeature.OnDeserializedAttribute);
            }
        }

        /// <summary>
        /// The rule for writing a member with a null value, shared by the custom object processors:
        /// <list type="bullet">
        /// <item>a required member that may not be null can't be written, and throws;</item>
        /// <item>any other required member is always written, so that the data passes its own required check when it's read;</item>
        /// <item>otherwise, the null value handling decides. Without a null value handling feature, null values are written.</item>
        /// </list>
        /// </summary>
        /// <param name="sourceType">The type that defines the member.</param>
        /// <param name="member">The member with a null value.</param>
        /// <param name="requiredValueFeature">The required value feature, which may be null.</param>
        /// <param name="nullValueHandlingFeature">The null value handling feature, which may be null.</param>
        /// <returns>True if the member should be written with a null value, false if it should be left out.</returns>
        /// <exception cref="SerializationException">The member is required and may not be null.</exception>
        protected static bool ShouldWriteNullMember(Type sourceType, ISerializableMember member, IRequiredValueFeature requiredValueFeature, INullValueHandlingFeature nullValueHandlingFeature)
        {
            if ((requiredValueFeature != null) && requiredValueFeature.IsMemberRequired(sourceType, member))
            {
                if (!requiredValueFeature.IsValueValid(sourceType, member, null))
                {
                    throw new SerializationException($"The member '{member.Member.Name}' of type {member.Member.DeclaringType?.Name} is marked as required and can't be null, but its value is null.");
                }

                return true;
            }

            return (nullValueHandlingFeature == null) || (nullValueHandlingFeature.GetHandling(member) == NullValueHandling.Include);
        }

        /// <summary>
        /// The message for a null value in the data that can't be assigned to a member, as its type can't hold null.
        /// </summary>
        protected static string GetNullNotAllowedMessage(ISerializableMember member)
        {
            return $"The member '{member.Member.Name}' of type {member.Member.DeclaringType?.Name} can't hold a null value, as it is of type {member.MemberType.Name}, but the value is null in the source.";
        }

        private void InvokeCallback(object target, object data, Type callbackAttributeType)
        {
            target.ThrowIfNull(nameof(target));

            if (callbackAttributeType == null)
            {
                return;
            }

            Type processorType = GetType();
            Type targetType = target.GetType();
            Type dataType = data.GetType();
            ISerializationCallback[] callbacks = SerializationUtilities.GetTypeMap(targetType).GetSerializationCallbackMethods(callbackAttributeType);

            foreach (ISerializationCallback callback in callbacks)
            {
                if (callback.Parameters.Length > 0)
                {
                    ParameterInfo[] callbackParameters = callback.Parameters;
                    object[] callbackParams = new object[callbackParameters.Length];
                    for (int i = 0; i < callbackParameters.Length; ++i)
                    {
                        // The data is checked first, so that a parameter that can hold both, e.g. of type object, receives the data.
                        // A parameter for the processor is typed as one explicitly, which the data never is.
                        Type parameterType = callbackParameters[i].ParameterType;
                        callbackParams[i] =
                            parameterType.IsAssignableFrom(dataType) ? data :
                            parameterType.IsAssignableFrom(processorType) ? this :
                            SerializationUtilities.GetDefaultValue(parameterType);
                    }

                    SerializationUtilities.InvokeMember(callback.Method, target, callbackParams);
                }
                else
                {
                    SerializationUtilities.InvokeMember(callback.Method, target, null);
                }
            }
        }
    }
}