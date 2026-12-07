// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.Serialization;

namespace System.Windows.Xps
{
    [Serializable]
    public class XpsException : Exception
    {
        #region Constructors

        public
        XpsException(
            )
            : base()
        {
        }

        public
        XpsException(
            string              message
            )
            : base(message)
        {
        }

        public
        XpsException(
            string              message,
            Exception           innerException
            )
            : base(message, innerException)
        {
        }

#pragma warning disable SYSLIB0051 // Type or member is obsolete
        protected
        XpsException(
            SerializationInfo   info,
            StreamingContext    context
            )
            : base(info, context)
        {
        }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
        #endregion Constructors
    }
}
