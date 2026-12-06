// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: This is a super simple Matrix3DStack implementation.
//              MatrixStack (2D) is optimized to avoid boxig and copying
//              of structs.  This was written as a stop-gap to address
//              a 

namespace System.Windows.Media.Media3D;

// Use Generics to port MatrixStack to Matrix3D
//
//  MatrixStack (2D) is much more advanced.  This was written as a stop-gap to address
//  a bug until we can use CodeGen here.
//
internal class Matrix3DStack
{
    private readonly List<Matrix3D> _stack = new();


    public int Count => _stack.Count;

    public bool IsEmpty => _stack.Count == 0;

    public Matrix3D Top => _stack[^1];


    public void Clear()
    {
        _stack.Clear();
    }

    public Matrix3D Pop()
    {
        var top = Top;
        _stack.RemoveAt(_stack.Count - 1);
        return top;
    }

    public void Push(Matrix3D matrix)
    {
        if (_stack.Count > 0) matrix.Append(Top);

        _stack.Add(matrix);
    }
}