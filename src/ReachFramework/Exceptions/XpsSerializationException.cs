// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.Serialization;

namespace System.Windows.Xps
{
    [Serializable]
    public class XpsSerializationException : XpsException
    {
        #region Constructors

        public
        XpsSerializationException(
            )
            : base()
        {
        }

        public
        XpsSerializationException(
            string          message
            )
            : base(message)
        {
        }

        public
        XpsSerializationException(
            string              message,
            Exception           innerException
            )
            : base(message, innerException)
        {
        }

        protected
        XpsSerializationException(
            SerializationInfo   info,
            StreamingContext    context
            )
            : base(info, context)
        {
        }

        #endregion Constructors
    }
}
