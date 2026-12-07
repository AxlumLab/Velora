// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++

    Abstract:
        This file implements the XpsFontSerializationService
        used by the Xps Serialization APIs for serializing
        fonts to a Xps package.


--*/
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Xps.Serialization
{
    internal class XpsFontSerializationService
    {
        public
        XpsFontSerializationService(
            BasePackagingPolicy packagingPolicy
            )
        {

            _fontSubsetter = new XpsFontSubsetter(packagingPolicy);
        }

        public
        bool
        SignalCommit( Type type )
        {
            FontSubsetterCommitPolicies signal;
            if(type == typeof(FixedDocumentSequence))
            {
                signal = FontSubsetterCommitPolicies.CommitEntireSequence;
            }
            else if(type ==  typeof(FixedDocument))
            {
                signal = FontSubsetterCommitPolicies.CommitPerDocument;
            }
            else if(type== typeof(FixedPage))
            {
                signal = FontSubsetterCommitPolicies.CommitPerPage;
            }
            else if(type == typeof(Visual))
            {
                signal = FontSubsetterCommitPolicies.CommitPerPage;
            }
            else
            {
                throw new XpsSerializationException(SR.ReachSerialization_NotSupported);
            }
            return _fontSubsetter.CommitFontSubsetsSignal(signal);
        }

        public
        XpsFontSubsetter
        FontSubsetter
        {
            get
            {
                return _fontSubsetter;
            }
        }

        private XpsFontSubsetter _fontSubsetter;
    }
}
