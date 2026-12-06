// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Base for pages returned from the Paginator.GetPage. 
//
//

using System.Windows.Media;

// Visual

namespace System.Windows.Documents;

public class DocumentPage : IDisposable
{
    public static readonly DocumentPage Missing = new MissingDocumentPage();

    private Rect _bleedBox;

    private Rect _contentBox;

    private Size _pageSize;


    private Visual _visual;


    public DocumentPage(Visual visual)
    {
        _visual = visual;
        _pageSize = Size.Empty;
        _bleedBox = Rect.Empty;
        _contentBox = Rect.Empty;
    }

    public DocumentPage(Visual visual, Size pageSize, Rect bleedBox, Rect contentBox)
    {
        _visual = visual;
        _pageSize = pageSize;
        _bleedBox = bleedBox;
        _contentBox = contentBox;
    }


    public virtual Visual Visual => _visual;

    public virtual Size Size
    {
        get
        {
            if (_pageSize == Size.Empty && _visual != null) return VisualTreeHelper.GetContentBounds(_visual).Size;
            return _pageSize;
        }
    }

    public virtual Rect BleedBox
    {
        get
        {
            if (_bleedBox == Rect.Empty) return new Rect(Size);
            return _bleedBox;
        }
    }

    public virtual Rect ContentBox
    {
        get
        {
            if (_contentBox == Rect.Empty) return new Rect(Size);
            return _contentBox;
        }
    }


    public virtual void Dispose()
    {
        _visual = null;
        _pageSize = Size.Empty;
        _bleedBox = Rect.Empty;
        _contentBox = Rect.Empty;
        OnPageDestroyed(EventArgs.Empty);
    }


    public event EventHandler PageDestroyed;


    protected void OnPageDestroyed(EventArgs e)
    {
        if (PageDestroyed != null) PageDestroyed(this, e);
    }

    protected void SetVisual(Visual visual)
    {
        _visual = visual;
    }

    protected void SetSize(Size size)
    {
        _pageSize = size;
    }

    protected void SetBleedBox(Rect bleedBox)
    {
        _bleedBox = bleedBox;
    }

    protected void SetContentBox(Rect contentBox)
    {
        _contentBox = contentBox;
    }


    private sealed class MissingDocumentPage : DocumentPage
    {
        public MissingDocumentPage() : base(null, Size.Empty, Rect.Empty, Rect.Empty)
        {
        }

        public override void Dispose()
        {
        }
    }
}