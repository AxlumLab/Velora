// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


#region Using declarations

using System.Windows.Markup;

#if RIBBON_IN_FRAMEWORK
namespace System.Windows.Controls.Ribbon
#else
namespace Microsoft.Windows.Controls.Ribbon
#endif
{
    #endregion

    [ContentProperty("ControlSizeDefinitions")]
    public class RibbonGroupSizeDefinition : RibbonGroupSizeDefinitionBase
    {
        #region Constructors

        public RibbonGroupSizeDefinition()
        {
            ControlSizeDefinitions = new RibbonControlSizeDefinitionCollection();
        }

        #endregion

        #region Public Properties

        public RibbonControlSizeDefinitionCollection ControlSizeDefinitions
        {
            get { return (RibbonControlSizeDefinitionCollection)GetValue(ControlSizeDefinitionsProperty); }
            set { SetValue(ControlSizeDefinitionsProperty, value); }
        }

        // Using a DependencyProperty as the backing store for ControlSizeDefinitions.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty ControlSizeDefinitionsProperty =
            DependencyProperty.Register("ControlSizeDefinitions", 
            typeof(RibbonControlSizeDefinitionCollection), 
            typeof(RibbonGroupSizeDefinition), 
            new FrameworkPropertyMetadata(null));        

        #endregion

        #region Freezable

        protected override Freezable CreateInstanceCore()
        {
            return new RibbonGroupSizeDefinition();
        }

        #endregion
    }
}