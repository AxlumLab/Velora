// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Media;

internal partial class RenderDataDrawingContext : DrawingContext, IDisposable
{
    private bool _disposed;


    private RenderData _renderData;
    private int _stackDepth;

    internal RenderData GetRenderData()
    {
        return _renderData;
    }

    public override void Close()
    {
        VerifyApiNonstructuralChange();

        ((IDisposable)this).Dispose();
    }

    protected override void DisposeCore()
    {
        if (!_disposed)
        {
            EnsureCorrectNesting();
            CloseCore(_renderData);
            _disposed = true;
        }
    }


    protected virtual void CloseCore(RenderData renderData)
    {
    }


    private void EnsureRenderData()
    {
        _renderData ??= new RenderData();
    }

    protected override void VerifyApiNonstructuralChange()
    {
        base.VerifyApiNonstructuralChange();

        ObjectDisposedException.ThrowIf(_disposed, typeof(RenderDataDrawingContext));
    }

    private void EnsureCorrectNesting()
    {
        if (_renderData != null && _stackDepth > 0)
        {
            var stackDepth = _stackDepth;
            for (var i = 0; i < stackDepth; i++) Pop();
        }

        _stackDepth = 0;
    }
}