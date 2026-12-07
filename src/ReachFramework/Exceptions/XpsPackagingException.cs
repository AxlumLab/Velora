// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.Serialization;

namespace System.Windows.Xps
{
    [Serializable]
    public class XpsPackagingException : XpsException
    {
        #region Constructors

        public
        XpsPackagingException(
            )
            :
            base()
        {
        }

        public
        XpsPackagingException(
            string              message
            )
            : base(message)
        {
        }

        public XpsPackagingException(
            string              message,
            Exception           innerException
            )
            : base(message, innerException)
        {
        }

        protected
        XpsPackagingException(
            SerializationInfo   info,
            StreamingContext    context
            )
            : base(info, context)
        {
        }

        #endregion Constructors
    }
}
