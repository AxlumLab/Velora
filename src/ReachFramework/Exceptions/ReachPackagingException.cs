// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Runtime.Serialization;

namespace System.Windows.Reach
{
    [Serializable]
    public class ReachPackagingException : ReachException
    {
        #region Constructors

        public
        ReachPackagingException(
            )
            :
            base()
        {
        }

        public
        ReachPackagingException(
            string              message
            )
            : base(message)
        {
        }

        public ReachPackagingException(
            string              message,
            Exception           innerException
            )
            : base(message, innerException)
        {
        }

        protected
        ReachPackagingException(
            SerializationInfo   info,
            StreamingContext    context
            )
            : base(info, context)
        {
        }

        #endregion Constructors
    }
}
