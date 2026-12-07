// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


/*++

    Abstract:
        This file contains the definition of a class that defines
        the common functionality required to serialize a PrintTicket.
--*/
using System.Printing;

namespace System.Windows.Xps.Serialization
{
    internal class PrintTicketSerializerAsync :
                   ReachSerializerAsync
    {
        #region Constructor

        public
        PrintTicketSerializerAsync(
            PackageSerializationManager manager
            ):
        base(manager)
        {
        }

        #endregion Constructor

        #region Public Methods

        public
        override
        void
        SerializeObject(
            object serializedObject
            )
        {
            PrintTicket printTicket = serializedObject as PrintTicket;

            if (printTicket == null)
            {
                //
                // Throw a meaningful exception
                //
                throw new XpsSerializationException(SR.ReachSerialization_TargetNotPrintTicket);
            }

            ((XpsSerializationManagerAsync)SerializationManager).
            PackagingPolicy.PersistPrintTicket(printTicket);
        }

        #endregion Public Methods

        #region Internal Methods

        internal
        override
        void
        SerializeObject(
            SerializablePropertyContext serializedProperty
            )
        {
            ArgumentNullException.ThrowIfNull(serializedProperty);

            SerializeObject(serializedProperty.Value);
        }


        internal
        override
        void
        PersistObjectData(
            SerializableObjectContext   serializableObjectContext
            )
        {
            //
            // Do nothing here
            //
        }

        #endregion Internal Methods
    };
}
