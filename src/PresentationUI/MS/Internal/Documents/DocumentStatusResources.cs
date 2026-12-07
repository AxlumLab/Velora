// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal.Documents
{
    internal struct DocumentStatusResources
    {
        internal System.Windows.Media.DrawingBrush Image
        {
            get
            {
                return _image;
            }
            set
            {
                _image = value;
            }
        }

        internal string Text
        {
            get
            {
                return _text;
            }
            set
            {
                _text = value;
            }
        }

        internal string ToolTip
        {
            get
            {
                return _toolTip;
            }
            set
            {
                _toolTip = value;
            }
        }

        // Private Fields
        private System.Windows.Media.DrawingBrush _image;
        private string _text;
        private string _toolTip;
    }
}
