// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++



Abstract:

    Definition and implementation of this public feature/parameter related types.



--*/

using System.Xml;
using System.Collections.ObjectModel;
using System.Globalization;

using System.Printing;

namespace MS.Internal.Printing.Configuration
{
    internal class NUpOption: PrintCapabilityOption
    {
        #region Constructors

        internal NUpOption(PrintCapabilityFeature ownerFeature) : base(ownerFeature)
        {
            _pagesPerSheet = PrintSchema.UnspecifiedIntValue;
        }

        #endregion Constructors

        #region Public Properties

        public int PagesPerSheet
        {
            get
            {
                return _pagesPerSheet;
            }
        }

        #endregion Public Properties

        #region Public Methods

        public override string ToString()
        {
            return PagesPerSheet.ToString(CultureInfo.CurrentCulture);
        }

        #endregion Public Methods

        #region Internal Fields

        internal int _pagesPerSheet;

        #endregion Internal Fields
    }

    internal abstract class NUpCapability : PrintCapabilityFeature
    {
        #region Constructors

        internal NUpCapability(InternalPrintCapabilities ownerPrintCap) : base(ownerPrintCap)
        {
        }

        #endregion Constructors

        #region Public Properties

        public Collection<NUpOption> NUps
        {
            get
            {
                return _nUps;
            }
        }

        public bool SupportsPresentationDirection
        {
            get
            {
                return (PresentationDirectionCapability != null);
            }
        }

        public NUpPresentationDirectionCapability PresentationDirectionCapability
        {
            get
            {
                return _presentationDirectionCap;
            }
        }

        #endregion Public Properties

        #region Internal Methods

        internal sealed override bool AddOptionCallback(PrintCapabilityOption baseOption)
        {
            bool added = false;

            NUpOption option = baseOption as NUpOption;

            // validate the option is complete before adding it to the collection
            if (option.PagesPerSheet > 0)
            {
                this.NUps.Add(option);
                added = true;
            }

            return added;
        }

        internal sealed override void AddSubFeatureCallback(PrintCapabilityFeature subFeature)
        {
            _presentationDirectionCap = subFeature as NUpPresentationDirectionCapability;
        }

        internal sealed override bool FeaturePropCallback(PrintCapabilityFeature feature, XmlPrintCapReader reader)
        {
            // no feature property to handle
            return false;
        }

        internal sealed override PrintCapabilityOption NewOptionCallback(PrintCapabilityFeature baseFeature)
        {
            NUpOption option = new NUpOption(baseFeature);

            return option;
        }

        internal sealed override void OptionAttrCallback(PrintCapabilityOption baseOption, XmlPrintCapReader reader)
        {
            // no option attribute to handle
            return;
        }

        internal sealed override bool OptionPropCallback(PrintCapabilityOption baseOption, XmlPrintCapReader reader)
        {
            NUpOption option = baseOption as NUpOption;
            bool handled = false;

            // we are only handling scored property here
            if (reader.CurrentElementNodeType == PrintSchemaNodeTypes.ScoredProperty)
            {
                if (reader.CurrentElementNameAttrValue == PrintSchemaTags.Keywords.NUpKeys.PagesPerSheet)
                {
                    try
                    {
                        option._pagesPerSheet = reader.GetCurrentPropertyIntValueWithException();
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

                    handled = true;
                }
            }

            return handled;
        }

        #endregion Internal Methods

        #region Internal Properties

        internal sealed override bool IsValid
        {
            get
            {
                bool valid = false;

                if (this.NUps.Count > 0)
                {
                    valid = true;

                    if (this.PresentationDirectionCapability != null)
                    {
                        valid = false;

                        if (this.PresentationDirectionCapability.PresentationDirections.Count > 0)
                        {
                            valid = true;
                        }
                    }
                }

                return valid;
            }
        }

        internal abstract override string FeatureName
        {
            get;
        }

        internal sealed override bool HasSubFeature
        {
            get
            {
                return true;
            }
        }

        #endregion Internal Properties

        #region Internal Fields

        internal Collection<NUpOption> _nUps;
        internal NUpPresentationDirectionCapability _presentationDirectionCap;

        #endregion Internal Fields
    }

    internal class JobNUpCapability : NUpCapability
    {
        #region Constructors

        internal JobNUpCapability(InternalPrintCapabilities ownerPrintCap) : base(ownerPrintCap)
        {
        }

        #endregion Constructors

        #region Internal Methods

        internal static PrintCapabilityFeature NewFeatureCallback(InternalPrintCapabilities printCap)
        {
            JobNUpCapability cap = new JobNUpCapability(printCap)
            {
                _nUps = new Collection<NUpOption>()
            };

            return cap;
        }

        #endregion Internal Methods

        #region Internal Properties

        internal sealed override string FeatureName
        {
            get
            {
                return PrintSchemaTags.Keywords.NUpKeys.JobNUp;
            }
        }

        #endregion Internal Properties
    }

    internal class NUpPresentationDirectionOption: PrintCapabilityOption
    {
        #region Constructors

        internal NUpPresentationDirectionOption(PrintCapabilityFeature ownerFeature) : base(ownerFeature)
        {
            _value = 0;
        }

        #endregion Constructors

        #region Public Properties

        public PagesPerSheetDirection Value
        {
            get
            {
                return _value;
            }
        }

        #endregion Public Properties

        #region Public Methods

        public override string ToString()
        {
            return Value.ToString();
        }

        #endregion Public Methods

        #region Internal Fields

        internal PagesPerSheetDirection _value;

        #endregion Internal Fields
    }

    internal class NUpPresentationDirectionCapability : PrintCapabilityFeature
    {
        #region Constructors

        internal NUpPresentationDirectionCapability(InternalPrintCapabilities ownerPrintCap) : base(ownerPrintCap)
        {
        }

        #endregion Constructors

        #region Public Properties

        public Collection<NUpPresentationDirectionOption> PresentationDirections
        {
            get
            {
                return _presentationDirections;
            }
        }

        #endregion Public Properties

        #region Internal Methods

        internal static PrintCapabilityFeature NewFeatureCallback(InternalPrintCapabilities printCap)
        {
            NUpPresentationDirectionCapability cap = new NUpPresentationDirectionCapability(printCap)
            {
                _presentationDirections = new Collection<NUpPresentationDirectionOption>()
            };

            return cap;
        }

        internal sealed override bool AddOptionCallback(PrintCapabilityOption baseOption)
        {
            bool added = false;

            NUpPresentationDirectionOption option = baseOption as NUpPresentationDirectionOption;

            // validate the option is complete before adding it to the collection
            if (option._optionName != null)
            {
                int enumValue = PrintSchemaMapper.SchemaNameToEnumValueWithArray(
                                    PrintSchemaTags.Keywords.NUpKeys.DirectionNames,
                                    PrintSchemaTags.Keywords.NUpKeys.DirectionEnums,
                                    option._optionName);

                if (enumValue > 0)
                {
                    option._value = (PagesPerSheetDirection)enumValue;
                    this.PresentationDirections.Add(option);
                    added = true;
                }
            }

            return added;
        }

        internal sealed override void AddSubFeatureCallback(PrintCapabilityFeature subFeature)
        {
            // no sub-feature
            return;
        }

        internal sealed override bool FeaturePropCallback(PrintCapabilityFeature feature, XmlPrintCapReader reader)
        {
            // no feature property to handle
            return false;
        }

        internal sealed override PrintCapabilityOption NewOptionCallback(PrintCapabilityFeature baseFeature)
        {
            NUpPresentationDirectionOption option = new NUpPresentationDirectionOption(baseFeature);

            return option;
        }

        internal sealed override void OptionAttrCallback(PrintCapabilityOption baseOption, XmlPrintCapReader reader)
        {
            // no option attribute to handle
            return;
        }

        internal sealed override bool OptionPropCallback(PrintCapabilityOption option, XmlPrintCapReader reader)
        {
            // no option property to handle
            return false;
        }

        #endregion Internal Methods

        #region Internal Properties

        internal sealed override bool IsValid
        {
            get
            {
                return (this.PresentationDirections.Count > 0);
            }
        }

        internal sealed override string FeatureName
        {
            get
            {
                return PrintSchemaTags.Keywords.NUpKeys.PresentationDirection;
            }
        }

        internal sealed override bool HasSubFeature
        {
            get
            {
                return false;
            }
        }

        #endregion Internal Properties

        #region Internal Fields

        internal Collection<NUpPresentationDirectionOption> _presentationDirections;

        #endregion Internal Fields
    }

    internal abstract class NUpSetting : PrintTicketFeature
    {
        #region Constructors

        internal NUpSetting(InternalPrintTicket ownerPrintTicket, string featureName) : base(ownerPrintTicket)
        {
            this._featureName = featureName;

            this._propertyMaps = new PTPropertyMapEntry[] {
                new PTPropertyMapEntry(this,
                                       PrintSchemaTags.Keywords.NUpKeys.PagesPerSheet,
                                       PTPropValueTypes.PositiveIntValue),
            };
        }

        #endregion Constructors

        #region Public Properties

        public int PagesPerSheet
        {
            get
            {
                return this[PrintSchemaTags.Keywords.NUpKeys.PagesPerSheet];
            }
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value),
                                  PTUtility.GetTextFromResource("ArgumentException.PositiveValue"));
                }

                this[PrintSchemaTags.Keywords.NUpKeys.PagesPerSheet] = value;
            }
        }

        public NUpPresentationDirectionSetting PresentationDirection
        {
            get
            {
                if (_presentationDirection == null)
                {
                    _presentationDirection = new NUpPresentationDirectionSetting(this._ownerPrintTicket)
                    {
                        // This is a sub-feature so we need to set its parent feature field
                        _parentFeature = this
                    };
                }

                return _presentationDirection;
            }
        }

        #endregion Public Properties

        #region Public Methods

        public override string ToString()
        {
            return PagesPerSheet.ToString(CultureInfo.CurrentCulture) + ", " +
                   PresentationDirection.ToString();
        }

        #endregion Public Methods

        #region Private Fields

        private NUpPresentationDirectionSetting _presentationDirection;

        #endregion Private Fields
    }

    internal class JobNUpSetting : NUpSetting
    {
        #region Constructors

        internal JobNUpSetting(InternalPrintTicket ownerPrintTicket)
            : base(ownerPrintTicket, PrintSchemaTags.Keywords.NUpKeys.JobNUp)
        {
        }

        #endregion Constructors
    }

    internal class NUpPresentationDirectionSetting : PrintTicketFeature
    {
        #region Constructors

        internal NUpPresentationDirectionSetting(InternalPrintTicket ownerPrintTicket)
            : base(ownerPrintTicket)
        {
            this._featureName = PrintSchemaTags.Keywords.NUpKeys.PresentationDirection;

            this._propertyMaps = new PTPropertyMapEntry[] {
                new PTPropertyMapEntry(this,
                                       PrintSchemaTags.Framework.OptionNameProperty,
                                       PTPropValueTypes.EnumStringValue,
                                       PrintSchemaTags.Keywords.NUpKeys.DirectionNames,
                                       PrintSchemaTags.Keywords.NUpKeys.DirectionEnums),
            };
        }

        #endregion Constructors

        #region Public Properties

        public PagesPerSheetDirection Value
        {
            get
            {
                return (PagesPerSheetDirection)this[PrintSchemaTags.Framework.OptionNameProperty];
            }
            set
            {
                if (value < PrintSchema.PagesPerSheetDirectionEnumMin ||
                    value > PrintSchema.PagesPerSheetDirectionEnumMax)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                this[PrintSchemaTags.Framework.OptionNameProperty] = (int)value;
            }
        }

        #endregion Public Properties

        #region Public Methods

        public override string ToString()
        {
            return Value.ToString();
        }

        #endregion Public Methods
    }
}
