// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//              Implements indexing filters for core properties.
//              Invoked by PackageFilter and EncryptedPackageFilter
//              for filtering core properties in Package and
//              EncryptedPackageEnvelope respectively.
//

using System.Windows;
using System.IO.Packaging;
using MS.Internal.Interop;
using System.Runtime.InteropServices;
using System.Globalization;

namespace MS.Internal.IO.Packaging
{

    internal class CorePropertiesFilter : IManagedFilter
    {

        private class PropertyChunk : ManagedChunk
        {
            internal PropertyChunk(uint chunkId, Guid guid, uint propId)
                : base(
                    chunkId,
                    CHUNK_BREAKTYPE.CHUNK_EOS,
                    new ManagedFullPropSpec(guid, propId),
                    (uint)CultureInfo.InvariantCulture.LCID,
                    CHUNKSTATE.CHUNK_VALUE
                )
            {
            }
        }



        internal CorePropertiesFilter(PackageProperties coreProperties)
        {
            ArgumentNullException.ThrowIfNull(coreProperties);

            _coreProperties = coreProperties;
        }



        public IFILTER_FLAGS Init(IFILTER_INIT grfFlags, ManagedFullPropSpec[] aAttributes)
        {
            // NOTE: Methods parameters have already been validated by XpsFilter.

            _grfFlags = grfFlags;
            _aAttributes = aAttributes;

            // Each call to Init() creates a new enumerator
            // with parameters corresponding to current Init() call.
            _corePropertyEnumerator = new CorePropertyEnumerator(
                _coreProperties, _grfFlags, _aAttributes);

            return IFILTER_FLAGS.IFILTER_FLAGS_NONE;
        }

        public ManagedChunk GetChunk()
        {
            // No GetValue() call pending from this point on.
            _pendingGetValue = false;

            //
            // Move to the next core property that exists and has a value
            // and create a chunk descriptor out of it.
            //

            if (!CorePropertyEnumerator.MoveNext())
            {
                // End of chunks.
                return null;
            }

            ManagedChunk chunk = new PropertyChunk(
                AllocateChunkID(),
                CorePropertyEnumerator.CurrentGuid,
                CorePropertyEnumerator.CurrentPropId
                );

            // GetValue() call pending from this point on
            // for the current GetChunk call.
            _pendingGetValue = true;

            return chunk;
        }

        public string GetText(int bufferCharacterCount)
        {
            throw new COMException(SR.FilterGetTextNotSupported,
                (int)FilterErrorCode.FILTER_E_NO_TEXT);
        }

        public object GetValue()
        {
            // If GetValue() is already called for current chunk,
            // return error with FILTER_E_NO_MORE_VALUES.
            if (!_pendingGetValue)
            {
                throw new COMException(SR.FilterGetValueAlreadyCalledOnCurrentChunk,
                    (int)FilterErrorCode.FILTER_E_NO_MORE_VALUES);
            }

            // No GetValue() call pending from this point on
            // until another call to GetChunk() is made successfully.
            _pendingGetValue = false;

            return CorePropertyEnumerator.CurrentValue;
        }



        private uint AllocateChunkID()
        {
            if (_chunkID == UInt32.MaxValue)
            {
                _chunkID = 1;
            }
            else
            {
                _chunkID++;
            }
            return _chunkID;
        }



        private CorePropertyEnumerator CorePropertyEnumerator
        {
            get
            {
                if (_corePropertyEnumerator == null)
                {
                    _corePropertyEnumerator = new CorePropertyEnumerator(
                        _coreProperties, _grfFlags, _aAttributes);
                }

                return _corePropertyEnumerator;
            }
        }



        private IFILTER_INIT _grfFlags = 0;
        private ManagedFullPropSpec[] _aAttributes = null;

        private uint _chunkID = 0;

        private bool _pendingGetValue = false;

        private CorePropertyEnumerator _corePropertyEnumerator = null;

        private PackageProperties _coreProperties = null;

    }



    internal class CorePropertyEnumerator
    {

        internal CorePropertyEnumerator(PackageProperties coreProperties,
            IFILTER_INIT grfFlags,
            ManagedFullPropSpec[] attributes)
        {
            if (attributes != null && attributes.Length > 0)
            {
                //
                // If attruibutes list specified,
                // return core properties for only those attributes.
                //

                _attributes = attributes;
            }
            else if ((grfFlags & IFILTER_INIT.IFILTER_INIT_APPLY_INDEX_ATTRIBUTES)
                == IFILTER_INIT.IFILTER_INIT_APPLY_INDEX_ATTRIBUTES)
            {
                //
                // If no attributes list specified,
                // but IFILTER_INIT_APPLY_INDEX_ATTRIBUTES is present in grfFlags,
                // return all core properties.
                //

                _attributes = new ManagedFullPropSpec[]
                {
                    //
                    // SummaryInformation
                    //
                    new ManagedFullPropSpec(FormatId.SummaryInformation, PropertyId.Title),
                    new ManagedFullPropSpec(FormatId.SummaryInformation, PropertyId.Subject),
                    new ManagedFullPropSpec(FormatId.SummaryInformation, PropertyId.Creator),
                    new ManagedFullPropSpec(FormatId.SummaryInformation, PropertyId.Keywords),
                    new ManagedFullPropSpec(FormatId.SummaryInformation, PropertyId.Description),
                    new ManagedFullPropSpec(FormatId.SummaryInformation, PropertyId.LastModifiedBy),
                    new ManagedFullPropSpec(FormatId.SummaryInformation, PropertyId.Revision),
                    new ManagedFullPropSpec(FormatId.SummaryInformation, PropertyId.LastPrinted),
                    new ManagedFullPropSpec(FormatId.SummaryInformation, PropertyId.DateCreated),
                    new ManagedFullPropSpec(FormatId.SummaryInformation, PropertyId.DateModified),

                    //
                    // DocumentSummaryInformation
                    //
                    new ManagedFullPropSpec(FormatId.DocumentSummaryInformation, PropertyId.Category),
                    new ManagedFullPropSpec(FormatId.DocumentSummaryInformation, PropertyId.Identifier),
                    new ManagedFullPropSpec(FormatId.DocumentSummaryInformation, PropertyId.ContentType),
                    new ManagedFullPropSpec(FormatId.DocumentSummaryInformation, PropertyId.Language),
                    new ManagedFullPropSpec(FormatId.DocumentSummaryInformation, PropertyId.Version),
                    new ManagedFullPropSpec(FormatId.DocumentSummaryInformation, PropertyId.ContentStatus)
                };
            }
            else
            {
                // No core properties to be returned.
            }

            _coreProperties = coreProperties;
            _currentIndex = -1;
        }



        internal bool MoveNext()
        {
            if (_attributes == null)
            {
                return false;
            }

            _currentIndex++;

            // Move to next existing property with value present.
            while (_currentIndex < _attributes.Length)
            {
                if (   _attributes[_currentIndex].Property.PropType == PropSpecType.Id
                    && CurrentValue != null)
                {
                    return true;
                }
                _currentIndex++;
            }

            // End of properties.
            return false;
        }



        internal Guid CurrentGuid
        {
            get
            {
                ValidateCurrent();
                return _attributes[_currentIndex].Guid;
            }
        }

        internal uint CurrentPropId
        {
            get
            {
                ValidateCurrent();
                return _attributes[_currentIndex].Property.PropId;
            }
        }

        internal object CurrentValue
        {
            get
            {
                ValidateCurrent();
                return GetValue(CurrentGuid, CurrentPropId);
            }
        }



        private void ValidateCurrent()
        {
            if (_currentIndex < 0 || _currentIndex >= _attributes.Length)
            {
                throw new InvalidOperationException(
                    SR.CorePropertyEnumeratorPositionedOutOfBounds);
            }
        }



        private object GetValue(Guid guid, uint propId)
        {
            if (guid == FormatId.SummaryInformation)
            {
                switch (propId)
                {
                    case PropertyId.Title:
                        return _coreProperties.Title;

                    case PropertyId.Subject:
                        return _coreProperties.Subject;

                    case PropertyId.Creator:
                        return _coreProperties.Creator;

                    case PropertyId.Keywords:
                        return _coreProperties.Keywords;

                    case PropertyId.Description:
                        return _coreProperties.Description;

                    case PropertyId.LastModifiedBy:
                        return _coreProperties.LastModifiedBy;

                    case PropertyId.Revision:
                        return _coreProperties.Revision;

                    case PropertyId.LastPrinted:
                        if (_coreProperties.LastPrinted != null)
                        {
                            return _coreProperties.LastPrinted.Value;
                        }
                        return null;

                    case PropertyId.DateCreated:
                        if (_coreProperties.Created != null)
                        {
                            return _coreProperties.Created.Value;
                        }
                        return null;

                    case PropertyId.DateModified:
                        if (_coreProperties.Modified != null)
                        {
                            return _coreProperties.Modified.Value;
                        }
                        return null;
                }
}
            else if (guid == FormatId.DocumentSummaryInformation)
            {
                switch (propId)
                {
                    case PropertyId.Category:
                        return _coreProperties.Category;

                    case PropertyId.Identifier:
                        return _coreProperties.Identifier;

                    case PropertyId.ContentType:
                        return _coreProperties.ContentType;

                    case PropertyId.Language:
                        return _coreProperties.Language;

                    case PropertyId.Version:
                        return _coreProperties.Version;

                    case PropertyId.ContentStatus:
                        return _coreProperties.ContentStatus;
                }
            }

            // Property/value not found.
            return null;
        }



        private PackageProperties _coreProperties;

        private ManagedFullPropSpec[] _attributes = null;

        private int _currentIndex;

    }

}
