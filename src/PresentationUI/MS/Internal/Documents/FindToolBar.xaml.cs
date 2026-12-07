// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Code behind file for the DocumentViewer FindToolBar.

using System.Windows.Threading;
using System.Windows;
using System.Windows.Controls;

using System.Windows.Input;

using System;

namespace MS.Internal.Documents
{
    internal partial class FindToolBar
    {
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------
        #region Constructors
        public FindToolBar()
        {
            InitializeComponent();
        }
        #endregion Constructors

        //------------------------------------------------------
        //
        //  Public Properties
        //
        //------------------------------------------------------
        #region Public Properties

        public string SearchText
        {
            get { return FindTextBox.Text; }
        }

        public bool SearchUp
        {
            get
            {
                return _searchUp;
            }
            set
            {
                //Our parent control can set this, too.
                if (_searchUp != value)
                {
                    _searchUp = value;
                }
            }
        }

        public bool MatchCase
        {
            get { return OptionsCaseMenuItem.IsChecked; }
        }

        public bool MatchWholeWord
        {
            get { return OptionsWholeWordMenuItem.IsChecked; }
        }
        public bool MatchDiacritic
        {
            get { return OptionsDiacriticMenuItem.IsChecked; }
        }

        public bool MatchKashida
        {
            get { return OptionsKashidaMenuItem.IsChecked; }
        }

        public bool MatchAlefHamza
        {
            get { return OptionsAlefHamzaMenuItem.IsChecked; }
        }

        public bool DocumentLoaded
        {
            set
            {
                if (_documentLoaded != value)
                {
                    _documentLoaded = value;
                    UpdateButtonState();
                }
            }
        }

        public bool FindEnabled
        {
            get
            {
                return _documentLoaded;
            }
        }

        #endregion Public Properties
        //------------------------------------------------------
        //
        //  Public Events
        //
        //------------------------------------------------------
        #region Public Events

        public event EventHandler FindClicked;

        #endregion Public Events

        //------------------------------------------------------
        //
        //  Public Methods
        //
        //------------------------------------------------------
        #region Public Methods

        public void GoToTextBox()
        {
            // Fire a dispatcher job to focus the TextBox.  This is done to support times when the
            // FindToolBar was collapsed, since the focus cannot be given to a non-visible element.
            // The dispatcher will call OnGoToTextBox after the now visible FindToolBar has been
            // rendered.
            Dispatcher.BeginInvoke(DispatcherPriority.Background,
                new DispatcherOperationCallback(OnGoToTextBox), null);
        }

        #endregion  Public Methods


        //------------------------------------------------------
        //
        //  Private Methods
        //
        //------------------------------------------------------
        #region Private Methods

        private object OnGoToTextBox(object param)
        {
            FindTextBox.Focus();
            return null;
        }

        private void OnFindTextBoxChanged(object sender, TextChangedEventArgs e)
        {
            // If there is Text in the TextBox, then hide our label.
            // Otherwise, make sure it is visible.
            if (FindTextBox.Text.Length >= 1)
            {
                FindTextLabel.Visibility = Visibility.Hidden;
            }
            else
            {
                FindTextLabel.Visibility = Visibility.Visible;
            }

            // Now ensure the button state is accurate.
            UpdateButtonState();
        }

        private void OnFindTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
        {
            // If the find action is enabled and
            // if the return key has been pressed,
            // then invoke a find action.

            // Key.Return also covers Key.Enter
            if ((FindEnabled) &&
                (e != null) &&
                (e.Key == Key.Return || e.Key == Key.Execute))
            {
                e.Handled = true;
                OnFindClick();
            }
        }

        private void UpdateButtonState()
        {
            FindNextButton?.IsEnabled = FindEnabled;

            FindPreviousButton?.IsEnabled = FindEnabled;
        }

        private void OnFindNextClick(object sender, EventArgs e)
        {
            // Mark our Search Up bool as false.
            _searchUp = false;

            //Fire our FindClicked event.
           OnFindClick();
        }

        private void OnFindPreviousClick(object sender, EventArgs e)
        {
            // Mark our Search Up bool as true.
            _searchUp = true;

            //Fire our FindClicked event.
           OnFindClick();
        }

        private void OnFindClick()
        {
            //Fire our FindClicked event.
            FindClicked(this, EventArgs.Empty);
        }

        #endregion Private Methods

        //------------------------------------------------------
        //
        //  Private Fields
        //
        //------------------------------------------------------
        #region Private Fields

        private bool    _searchUp;                     // Search up the document?
        private bool    _documentLoaded;               // Do we have a document to search?

        #endregion Private Fields

    }
}
