// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


Abstract:

    Definition and implementation of this public feature/parameter related types.



--*/

using System.Collections.ObjectModel;

using System.Printing;

namespace MS.Internal.Printing.Configuration
{
    internal class PhotoPrintingIntentOption: PrintCapabilityOption
    {
        #region Constructors

        internal PhotoPrintingIntentOption(PrintCapabilityFeature ownerFeature) : base(ownerFeature)
        {
            _value = 0;
        }

        #endregion Constructors

        #region Public Properties

        public PhotoPrintingIntent Value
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

        internal PhotoPrintingIntent _value;

        #endregion Internal Fields
    }

    internal class PagePhotoPrintingIntentCapability : PrintCapabilityFeature
    {
        #region Constructors

        internal PagePhotoPrintingIntentCapability(InternalPrintCapabilities ownerPrintCap)
            : base(ownerPrintCap)
        {
        }

        #endregion Constructors

        #region Public Properties

        public Collection<PhotoPrintingIntentOption> PhotoPrintingIntentOptions
        {
            get
            {
                return _intentOptions;
            }
        }

        #endregion Public Properties

        #region Internal Methods

        internal static PrintCapabilityFeature NewFeatureCallback(InternalPrintCapabilities printCap)
        {
            PagePhotoPrintingIntentCapability cap = new PagePhotoPrintingIntentCapability(printCap)
            {
                _intentOptions = new Collection<PhotoPrintingIntentOption>()
            };

            return cap;
        }

        internal sealed override bool AddOptionCallback(PrintCapabilityOption baseOption)
        {
            bool added = false;

            PhotoPrintingIntentOption option = baseOption as PhotoPrintingIntentOption;

            // validate the option is complete before adding it to the collection
            if (option._optionName != null)
            {
                int enumValue = PrintSchemaMapper.SchemaNameToEnumValueWithArray(
                                    PrintSchemaTags.Keywords.PagePhotoPrintingIntentKeys.PhotoIntentNames,
                                    PrintSchemaTags.Keywords.PagePhotoPrintingIntentKeys.PhotoIntentEnums,
                                    option._optionName);

                if (enumValue > 0)
                {
                    option._value = (PhotoPrintingIntent)enumValue;
                    this.PhotoPrintingIntentOptions.Add(option);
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
            PhotoPrintingIntentOption option = new PhotoPrintingIntentOption(baseFeature);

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
                return (this.PhotoPrintingIntentOptions.Count > 0);
            }
        }

        internal sealed override string FeatureName
        {
            get
            {
                return PrintSchemaTags.Keywords.PagePhotoPrintingIntentKeys.Self;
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

        internal Collection<PhotoPrintingIntentOption> _intentOptions;

        #endregion Internal Fields
    }

    internal class PagePhotoPrintingIntentSetting : PrintTicketFeature
    {
        #region Constructors

        internal PagePhotoPrintingIntentSetting(InternalPrintTicket ownerPrintTicket)
            : base(ownerPrintTicket)
        {
            this._featureName = PrintSchemaTags.Keywords.PagePhotoPrintingIntentKeys.Self;

            this._propertyMaps = new PTPropertyMapEntry[] {
                new PTPropertyMapEntry(this,
                                       PrintSchemaTags.Framework.OptionNameProperty,
                                       PTPropValueTypes.EnumStringValue,
                                       PrintSchemaTags.Keywords.PagePhotoPrintingIntentKeys.PhotoIntentNames,
                                       PrintSchemaTags.Keywords.PagePhotoPrintingIntentKeys.PhotoIntentEnums)
                };
        }

        #endregion Constructors

        #region Public Properties

        public PhotoPrintingIntent Value
        {
            get
            {
                return (PhotoPrintingIntent)this[PrintSchemaTags.Framework.OptionNameProperty];
            }
            set
            {
                if (value < PrintSchema.PhotoPrintingIntentEnumMin ||
                    value > PrintSchema.PhotoPrintingIntentEnumMax)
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