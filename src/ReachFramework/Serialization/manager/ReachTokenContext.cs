// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

/*++

    Module Name:
        ReachTokenContext.cs

    Abstract:

    Author:
        Khaled Sedky (khaleds) 1-December-2004

    Revision History:
--*/

using System;
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Xml;
using System.IO;
using System.Security;
using System.ComponentModel.Design.Serialization;
using System.Windows.Reach.Packaging;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Markup;

namespace System.Windows.Reach.Serialization
{
    internal class ReachTokenContext :
                   System.ComponentModel.ITypeDescriptorContext
    {
        public
        ReachTokenContext(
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
        ReachTokenContext(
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

            if (serviceType == typeof(ReachSerializationManager) ||
                serviceType == typeof(ReachSerializationManagerAsync) ||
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
