// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++



Abstract:

    Definition and implementation of this public feature/parameter related types.


--*/

using System.Globalization;

namespace MS.Internal.Printing.Configuration
{
    internal sealed class JobCopyCountCapability : NonNegativeIntParameterDefinition
    {
        #region Constructors

        internal JobCopyCountCapability() : base()
        {
        }

        #endregion Constructors

        #region Internal Methods

        internal static ParameterDefinition NewParamDefCallback(InternalPrintCapabilities printCap)
        {
            JobCopyCountCapability cap = new JobCopyCountCapability();

            return cap;
        }

        #endregion Internal Methods
    }

    internal class JobCopyCountSetting : PrintTicketParameter
    {
        #region Constructors

        internal JobCopyCountSetting(InternalPrintTicket ownerPrintTicket)
            : base(ownerPrintTicket,
                   PrintSchemaTags.Keywords.ParameterDefs.JobCopyCount,
                   PrintTicketParamTypes.Parameter,
                   PrintTicketParamValueTypes.IntValue)
        {
        }

        #endregion Constructors

        #region Public Properties

        public int Value
        {
            get
            {
                return this.IntValue;
            }
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value),
                                  PTUtility.GetTextFromResource("ArgumentException.PositiveValue"));
                }

                this.IntValue = value;
            }
        }

        #endregion Public Properties

        #region Public Methods

        public override string ToString()
        {
            return Value.ToString(CultureInfo.CurrentCulture);
        }

        #endregion Public Methods

        #region Internal Methods

        internal sealed override void SettingClearCallback()
        {
        }

        #endregion Internal Methods
    }
}
