// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;

namespace System.Windows.Xps.Serialization
{
    internal class XpsTokenContext :
                   System.ComponentModel.ITypeDescriptorContext
    {
        public
        XpsTokenContext(
            PackageSerializationManager   serializationManager,
            SerializablePropertyContext   propertyContext
            )
        {
            //
            // Make necessary checks and throw necessary exceptions
            //
            this.serializationManager = serializationManager;
            this.targetObject         = propertyContext.TargetObject;
            this.objectValue          = propertyContext.Value;
            this.propertyInfo         = propertyContext.PropertyInfo;
            this.dependencyProperty   = (propertyContext is SerializableDependencyPropertyContext) ?
                                        (DependencyProperty)((SerializableDependencyPropertyContext)propertyContext).DependencyProperty :
                                        null;
        }

        public
        XpsTokenContext(
            PackageSerializationManager   serializationManager,
            Object                        targetObject,
            Object                        objectValue
            )
        {
            //
            // Make necessary checks and throw necessary exceptions
            //
            this.serializationManager = serializationManager;
            this.targetObject         = targetObject;
            this.objectValue          = objectValue;
            this.propertyInfo         = null;
            this.dependencyProperty   = null;
        }

        public
        void
        OnComponentChanged()
        {
        }

        public
        bool
        OnComponentChanging()
        {
            return false;
        }


        public
        object
        GetService(
            Type serviceType
            )
        {
            Object serviceObject = null;

            if (serviceType == typeof(XpsSerializationManager) ||
                serviceType == typeof(XpsSerializationManagerAsync) ||
                serviceType == typeof(ServiceProviders))
            {
                serviceObject = serializationManager;
            }

            return serviceObject;
        }

        public
        System.ComponentModel.IContainer
        Container
        {
            get
            {
                return null;
            }
        }

        public
        object
        Instance
        {
            get
            {
                return objectValue;
            }
        }


        public
        PropertyInfo
        PropertyInfo
        {
            get
            {
                return propertyInfo;
            }
        }


        public
        DependencyProperty
        DependencyProperty
        {
          get
          {
              return dependencyProperty;
          }
        }

        public
        object
        TargetObject
        {
            get
            {
                return targetObject;
            }
        }

        public
        PropertyDescriptor
        PropertyDescriptor
        {
            get
            {
                return null;
            }
        }

        private
        PackageSerializationManager   serializationManager;

        private
        Object                        targetObject;

        private
        Object                        objectValue;


        private
        PropertyInfo                  propertyInfo;

        private
        DependencyProperty            dependencyProperty;
    };
}
