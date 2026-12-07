// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


Abstract:

    Definition and implementation of public PrintCapabilities class.



--*/

using System.IO;
using System.Xml;
using System.Globalization;

using System.Printing;

namespace MS.Internal.Printing.Configuration
{
    internal class InternalPrintCapabilities
    {
        #region Constructors

        public InternalPrintCapabilities(Stream xmlStream)
        {
            // Verify input parameter
            ArgumentNullException.ThrowIfNull(xmlStream);

#if _DEBUG
            // Direct Trace output to console
            Trace.Listeners.Clear();
            Trace.Listeners.Add(new TextWriterTraceListener(Console.Out));
#endif

            // Calculate the read-only counter values (this rely on the internal rules listed at
            // PrintSchema.Features type)
            _countRootFeatures = Enum.GetNames(typeof(CapabilityName)).Length;
            _countLocalParamDefs = Enum.GetNames(typeof(PrintSchemaLocalParameterDefs)).Length;

            try
            {
                // Construct a builder instance
                _builder = new PrintCapBuilder(xmlStream);

                // Construct the feature and local-parameter arrays.
                // (all elements should be null at this stage)
                _pcRootFeatures = new object[_countRootFeatures];
                _pcLocalParamDefs = new ParameterDefinition[_countLocalParamDefs];
                _baLocalParamRequired = new bool[_countLocalParamDefs];
                for (int i=0; i<_countLocalParamDefs; i++)
                {
                    _baLocalParamRequired[i] = false;
                }

                // Ask the builder to populate the PrintCapabilities object states
                _builder.Build(this);

                // Populate aggregated states based on builder's result
                PostBuildProcessing();
            }
            catch (XmlException e)
            {
                // Translate XMLException into FormatException so client only needs
                // to catch FormatException for non-well-formed XML PrintCapabilities (the non-well-formness
                // could be either non-well-formed raw XML or non-well-formed PrintCapabilities content).
                throw NewPrintCapFormatException(e.Message, e);
            }

            // Notice we are not catching FormatException here, so it will surface to the client.
            // (Only the PrintCapBuilder constructor should throw FormatException for invalid PrintCapabilities
            // root element)
        }

        #endregion Constructors

        #region Public Methods

        public bool SupportsCapability(CapabilityName feature)
        {
            // Verify input parameter
            if (feature < PrintSchema.CapabilityNameEnumMin ||
                feature > PrintSchema.CapabilityNameEnumMax)
            {
                throw new ArgumentOutOfRangeException(nameof(feature));
            }

            return (_pcRootFeatures[(int)feature] != null);
        }

        #endregion Public Methods

        #region Public Properties

        public DocumentCollateCapability DocumentCollateCapability
        {
            get
            {
                return (DocumentCollateCapability)_pcRootFeatures[(int)CapabilityName.DocumentCollate];
            }
        }

        public JobDuplexCapability JobDuplexCapability
        {
            get
            {
                return (JobDuplexCapability)_pcRootFeatures[(int)CapabilityName.JobDuplex];
            }
        }

        public JobNUpCapability JobNUpCapability
        {
            get
            {
                return (JobNUpCapability)_pcRootFeatures[(int)CapabilityName.JobNUp];
            }
        }

        public JobStapleCapability JobStapleCapability
        {
            get
            {
                return (JobStapleCapability)_pcRootFeatures[(int)CapabilityName.JobStaple];
            }
        }

        public PageDeviceFontSubstitutionCapability PageDeviceFontSubstitutionCapability
        {
            get
            {
                return (PageDeviceFontSubstitutionCapability)_pcRootFeatures[(int)CapabilityName.PageDeviceFontSubstitution];
            }
        }

        public PageMediaSizeCapability PageMediaSizeCapability
        {
            get
            {
                return (PageMediaSizeCapability)_pcRootFeatures[(int)CapabilityName.PageMediaSize];
            }
        }

        public PageMediaTypeCapability PageMediaTypeCapability
        {
            get
            {
                return (PageMediaTypeCapability)_pcRootFeatures[(int)CapabilityName.PageMediaType];
            }
        }

        public PageOrientationCapability PageOrientationCapability
        {
            get
            {
                return (PageOrientationCapability)_pcRootFeatures[(int)CapabilityName.PageOrientation];
            }
        }

        public PageOutputColorCapability PageOutputColorCapability
        {
            get
            {
                return (PageOutputColorCapability)_pcRootFeatures[(int)CapabilityName.PageOutputColor];
            }
        }

        public PageResolutionCapability PageResolutionCapability
        {
            get
            {
                return (PageResolutionCapability)_pcRootFeatures[(int)CapabilityName.PageResolution];
            }
        }

        public PageScalingCapability PageScalingCapability
        {
            get
            {
                return (PageScalingCapability)_pcRootFeatures[(int)CapabilityName.PageScaling];
            }
        }

        public PageTrueTypeFontModeCapability PageTrueTypeFontModeCapability
        {
            get
            {
                return (PageTrueTypeFontModeCapability)_pcRootFeatures[(int)CapabilityName.PageTrueTypeFontMode];
            }
        }

        public JobPageOrderCapability JobPageOrderCapability
        {
            get
            {
                return (JobPageOrderCapability)_pcRootFeatures[(int)CapabilityName.JobPageOrder];
            }
        }

        public PagePhotoPrintingIntentCapability PagePhotoPrintingIntentCapability
        {
            get
            {
                return (PagePhotoPrintingIntentCapability)_pcRootFeatures[(int)CapabilityName.PagePhotoPrintingIntent];
            }
        }

        public PageBorderlessCapability PageBorderlessCapability
        {
            get
            {
                return (PageBorderlessCapability)_pcRootFeatures[(int)CapabilityName.PageBorderless];
            }
        }

        public PageOutputQualityCapability PageOutputQualityCapability
        {
            get
            {
                return (PageOutputQualityCapability)_pcRootFeatures[(int)CapabilityName.PageOutputQuality];
            }
        }

        public JobInputBinCapability JobInputBinCapability
        {
            get
            {
                return (JobInputBinCapability)_pcRootFeatures[(int)CapabilityName.JobInputBin];
            }
        }

        public DocumentInputBinCapability DocumentInputBinCapability
        {
            get
            {
                return (DocumentInputBinCapability)_pcRootFeatures[(int)CapabilityName.DocumentInputBin];
            }
        }

        public PageInputBinCapability PageInputBinCapability
        {
            get
            {
                return (PageInputBinCapability)_pcRootFeatures[(int)CapabilityName.PageInputBin];
            }
        }

        public JobCopyCountCapability JobCopyCountCapability
        {
            get
            {
                return (JobCopyCountCapability)_pcRootFeatures[(int)CapabilityName.JobCopyCount];
            }
        }

        public ImageableSizeCapability PageImageableSizeCapability
        {
            get
            {
                return (ImageableSizeCapability)_pcRootFeatures[(int)CapabilityName.PageImageableSize];
            }
        }

        #endregion Public Properties

        #region Internal Methods

        internal static FormatException NewPrintCapFormatException(string detailMsg)
        {
            return NewPrintCapFormatException(detailMsg, null);
        }

        internal static FormatException NewPrintCapFormatException(string detailMsg, Exception innerException)
        {
            return new FormatException(String.Format(CultureInfo.CurrentCulture,
                                                     "{0} {1} {2}",
                                                     PrintSchemaTags.Framework.PrintCapRoot,
                                                     PTUtility.GetTextFromResource("FormatException.XMLNotWellFormed"),
                                                     detailMsg),
                                       innerException);
        }

        internal void SetLocalParameterDefAsRequired(int paramDefIndex, bool isRequired)
        {
            _baLocalParamRequired[paramDefIndex] = isRequired;
        }

        #endregion internal Methods

        #region Internal Fields

        // array of Print Capabilities features (feature or global-parameter-def or root-level property)
        internal object[]              _pcRootFeatures;

        // array of Print Capabilities local parameter definitions
        internal ParameterDefinition[] _pcLocalParamDefs;

        #endregion Internal Fields

        #region Private Methods

        private void PostBuildProcessing()
        {
            for (int i=0; i<_countLocalParamDefs; i++)
            {
                if (_baLocalParamRequired[i])
                {
                    // If a parameter definition has be referenced, then the parameter definition must be present in the XML.
                    if (_pcLocalParamDefs[i] == null)
                    {
                        throw NewPrintCapFormatException(String.Format(CultureInfo.CurrentCulture,
                                                                       PTUtility.GetTextFromResource("FormatException.ParameterDefMissOrInvalid"),
                                                                       PrintSchemaTags.Framework.ParameterDef,
                                                                       (PrintSchemaLocalParameterDefs)i));
                    }
                }
            }
        }

        #endregion Private Methods

        #region Private Fields

        // number of root features
        private readonly int _countRootFeatures;

        // number of local parameter definitions
        private readonly int _countLocalParamDefs;

        // array of Boolean values to indicate whether a local parameter-def is required or not
        private bool[] _baLocalParamRequired;

        private PrintCapBuilder _builder;

        #endregion Private Fields
    }
}