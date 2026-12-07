// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Used to control an (RM or DigSig) InfoBar and ToolBar item in MongooseUI


using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;

namespace MS.Internal.Documents.Application
{

    internal enum StatusInfoItemType
    {
        Unknown,
        DigSig,
        RM,
    }

    internal class StatusInfoItem
    {
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------
        public StatusInfoItem(StatusInfoItemType type, Button infoBarButton, Control toolBarControl)
        {
            // Set Type
            _type = type;

            // If InfoBar button is not null, set references to the Icon and Text.
            if (infoBarButton != null)
            {
                _infoBarButton = infoBarButton;
                _infoBarIcon = infoBarButton.Template.FindName("PUIInfoBarIcon", infoBarButton) as Rectangle;
                _infoBarText = infoBarButton.Template.FindName("PUIInfoBarText", infoBarButton) as TextBlock;
            }
            // Set ToolBar button reference.
            if (toolBarControl != null)
            {
                _toolBarControl = toolBarControl;
            }
        }

        //------------------------------------------------------
        //
        //  Public Properties
        //
        //------------------------------------------------------

        public Visibility Visibility
        {
            get
            {
                return _infoBarButton.Visibility;
            }
            set
            {
                _infoBarButton.Visibility = value;
                // When the Visibility is set, notify the DocumentViewer to check the visibility
                // of the entire InfoBar
                if (InfoBarVisibilityChanged != null)
                {
                    InfoBarVisibilityChanged(this, new EventArgs());
                }
            }
        }

        //------------------------------------------------------
        //
        //  Public Events
        //
        //------------------------------------------------------

        public event EventHandler InfoBarVisibilityChanged;

        //------------------------------------------------------
        //
        //  Public Methods
        //
        //------------------------------------------------------

        public void OnStatusChange(object sender, DocumentSignatureManager.SignatureStatusEventArgs args)
        {
            if ((args != null) && (_type == StatusInfoItemType.DigSig))
            {
                UpdateUI(args.StatusResources);

                // If the Document is not signed, collapse the infobar button.
                if (args.SignatureStatus != SignatureStatus.NotSigned)
                {
                    this.Visibility = Visibility.Visible;
                }
                else
                {
                    this.Visibility = Visibility.Collapsed;
                }
            }
        }

        public void OnStatusChange(object sender, DocumentRightsManagementManager.RightsManagementStatusEventArgs args)
        {
            if ((args != null) && (_type == StatusInfoItemType.RM))
            {
                UpdateUI(args.StatusResources);

                // If the Document is not RM protected, collapse the infobar button.
                if (args.RMStatus == RightsManagementStatus.Protected)
                {
                    this.Visibility = Visibility.Visible;
                }
                else
                {
                    this.Visibility = Visibility.Collapsed;
                }
            }
        }

        //------------------------------------------------------
        //
        //  Private Methods
        //
        //------------------------------------------------------

        private void UpdateUI(DocumentStatusResources resources)
        {
            // Set the InfoBar Image
            _infoBarIcon?.Fill = resources.Image;

            // Set the InfoBar Text
            _infoBarText?.Text = resources.Text;

            // Set the InfoBar ToolTip
            _infoBarButton?.ToolTip = resources.ToolTip;

            if (_toolBarControl != null)
            {
                // Set the ToolBarButton Image and ToolTip
                _toolBarControl.Background = resources.Image;
                _toolBarControl.ToolTip = resources.ToolTip;
            }
        }


        //------------------------------------------------------
        //
        //  Private Fields
        //
        //------------------------------------------------------

        private StatusInfoItemType      _type;
        private Rectangle               _infoBarIcon;
        private TextBlock               _infoBarText;
        private Button                  _infoBarButton;
        private Control                 _toolBarControl;
    }

}
