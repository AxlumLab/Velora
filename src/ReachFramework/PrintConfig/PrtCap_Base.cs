// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


Abstract:

    Definition and implementation of PrintCapabilities base types.


--*/

using System.Xml;

namespace MS.Internal.Printing.Configuration
{
    internal abstract class PrintCapabilityFeature
    {
        #region Constructors

        protected PrintCapabilityFeature(InternalPrintCapabilities ownerPrintCap)
        {
            this.OwnerPrintCap = ownerPrintCap;
        }

        #endregion Constructors

        #region Internal Methods

        // derived types must implement following abstract methods

        internal abstract bool AddOptionCallback(PrintCapabilityOption option);

        internal abstract void AddSubFeatureCallback(PrintCapabilityFeature subFeature);

        internal abstract bool FeaturePropCallback(PrintCapabilityFeature feature, XmlPrintCapReader reader);

        internal abstract PrintCapabilityOption NewOptionCallback(PrintCapabilityFeature baseFeature);

        internal abstract void OptionAttrCallback(PrintCapabilityOption option, XmlPrintCapReader reader);

        internal abstract bool OptionPropCallback(PrintCapabilityOption option, XmlPrintCapReader reader);

        #endregion Internal Methods

        #region Internal Properties

        internal InternalPrintCapabilities OwnerPrintCap
        {
            get
            {
                return _ownerPrintCap;
            }
            set
            {
                _ownerPrintCap = value;
            }
        }

        // derived types must implement these abstract properties
        internal abstract bool IsValid
        {
            get;
        }

        internal abstract string FeatureName
        {
            get;
        }

        internal abstract bool HasSubFeature
        {
            get;
        }

        #endregion Internal Properties

        #region Internal/Private Fields

        private InternalPrintCapabilities _ownerPrintCap;

        #endregion Internal/Private Fields
    }

    internal abstract class PrintCapabilityOption
    {
        #region Constructors

        protected PrintCapabilityOption(PrintCapabilityFeature ownerFeature)
        {
            this.OwnerFeature = ownerFeature;
        }

        #endregion Constructors

        #region Internal Properties

        internal PrintCapabilityFeature OwnerFeature
        {
            get
            {
                return _ownerFeature;
            }
            set
            {
                _ownerFeature = value;
            }
        }

        #endregion Internal Properties

        #region Internal/Private Fields

        internal string _optionName;

        private PrintCapabilityFeature _ownerFeature;

        #endregion Internal/Private Fields
    }

    internal abstract class ParameterDefinition
    {
        #region Constructors

        protected ParameterDefinition()
        {
        }

        #endregion Constructors

        #region Internal Methods

        // derived types must implement following abstract methods

        internal abstract bool ParamDefPropCallback(ParameterDefinition baseParam, XmlPrintCapReader reader);

        #endregion Internal Methods

        #region Internal Properties

        internal string ParameterName
        {
            get
            {
                return _parameterName;
            }
            set
            {
                _parameterName = value;
            }
        }

        // derived types must implement these abstract properties
        internal abstract bool IsValid
        {
            get;
        }

        #endregion Internal Properties

        #region Internal/Private Fields

        private string _parameterName;

        #endregion Internal/Private Fields
    }

    internal class NonNegativeIntParameterDefinition : ParameterDefinition
    {
        #region Constructors

        internal NonNegativeIntParameterDefinition() : base()
        {
            _minValue = _maxValue = _defaultValue = PrintSchema.UnspecifiedIntValue;
        }

        #endregion Constructors

        #region Public Properties

        public int MaxValue
        {
            get
            {
                return _maxValue;
            }
        }

        public int MinValue
        {
            get
            {
                return _minValue;
            }
        }

        public int DefaultValue
        {
            get
            {
                return _defaultValue;
            }
        }

        #endregion Public Properties

        #region Public Methods

        public override string ToString()
        {
            return ParameterName + ": min=" + MinValue + ", max=" + MaxValue +
                   ", default=" + DefaultValue;
        }

        #endregion Public Methods

        #region Internal Methods

        // With current design, all parameter-def properties are generic to any specific parameters,
        // so we just need to implement the prop-callback at the base class level and all derived
        // classes will inherit the implementation.
        internal sealed override bool ParamDefPropCallback(ParameterDefinition baseParam, XmlPrintCapReader reader)
        {
            NonNegativeIntParameterDefinition param = baseParam as NonNegativeIntParameterDefinition;
            bool handled = true;

            #if _DEBUG
            Trace.Assert(reader.CurrentElementNodeType == PrintSchemaNodeTypes.Property,
                         "THIS SHOULD NOT HAPPEN: NonNegativeIntParamDefPropCallback() gets non-Property node");
            #endif

            if (reader.CurrentElementPSFNameAttrValue == PrintSchemaTags.Keywords.ParameterProps.DefaultValue)
            {
                try
                {
                    param._defaultValue = reader.GetCurrentPropertyIntValueWithException();
                }
                // We want to catch internal FormatException to skip recoverable XML content syntax error
#if _DEBUG
                catch (FormatException e)
#else
                catch (FormatException)
#endif
                {
#if _DEBUG
                    Trace.WriteLine("-Error- " + e.Message);
#endif
                }
            }
            else if (reader.CurrentElementPSFNameAttrValue == PrintSchemaTags.Keywords.ParameterProps.MaxValue)
            {
                try
                {
                    param._maxValue = reader.GetCurrentPropertyIntValueWithException();
                }
                // We want to catch internal FormatException to skip recoverable XML content syntax error
#if _DEBUG
                catch (FormatException e)
#else
                catch (FormatException)
#endif
                {
#if _DEBUG
                    Trace.WriteLine("-Error- " + e.Message);
#endif
                }
            }
            else if (reader.CurrentElementPSFNameAttrValue == PrintSchemaTags.Keywords.ParameterProps.MinValue)
            {
                try
                {
                    param._minValue = reader.GetCurrentPropertyIntValueWithException();
                }
                // We want to catch internal FormatException to skip recoverable XML content syntax error
#if _DEBUG
                catch (FormatException e)
#else
                catch (FormatException)
#endif
                {
#if _DEBUG
                    Trace.WriteLine("-Error- " + e.Message);
#endif
                }
            }
            else
            {
                handled = false;

                #if _DEBUG
                Trace.WriteLine("-Warning- skip unknown Property '" +
                                reader.CurrentElementNameAttrValue + "' at line " +
                                reader._xmlReader.LineNumber + ", position " +
                                reader._xmlReader.LinePosition);
                #endif
            }

            return handled;
        }

        #endregion Internal Methods

        #region Internal Properties

        internal sealed override bool IsValid
        {
            get
            {
                if ((MinValue >= 0) && (MaxValue >= 0) && (DefaultValue >= 0))
                {
                    return true;
                }
                else
                {
                    #if _DEBUG
                    Trace.WriteLine("-Warning- negative integer is invalid in " + this.ToString());
                    #endif

                    return false;
                }
            }
        }

        #endregion Internal Properties

        #region Internal Fields

        internal int _maxValue;
        internal int _minValue;
        internal int _defaultValue;

        #endregion Internal Fields
    }

    internal class LengthParameterDefinition : NonNegativeIntParameterDefinition
    {
        #region Constructors

        internal LengthParameterDefinition() : base()
        {
        }

        #endregion Constructors

        #region Public Properties

        public new double MaxValue
        {
            get
            {
                return UnitConverter.LengthValueFromMicronToDIP(_maxValue);
            }
        }

        public new double MinValue
        {
            get
            {
                return UnitConverter.LengthValueFromMicronToDIP(_minValue);
            }
        }

        public new double DefaultValue
        {
            get
            {
                return UnitConverter.LengthValueFromMicronToDIP(_defaultValue);
            }
        }

        #endregion Public Properties

        #region Public Methods

        public override string ToString()
        {
            return ParameterName + ": min=" + MinValue + ", max=" + MaxValue +
                   ", default=" + DefaultValue;
        }

        #endregion Public Methods
    }

    internal abstract class PrintCapabilityRootProperty
    {
        #region Constructors

        protected PrintCapabilityRootProperty()
        {
        }

        #endregion Constructors

        #region Internal Methods

        // derived types must implement following abstract method
        internal abstract bool BuildProperty(XmlPrintCapReader reader);

        #endregion Internal Methods
    }
}
