// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: IItemContainerGenerator interface
//
// Specs:       Data Styling.mht
//

using System.Windows.Markup;

namespace System.Windows.Controls.Primitives;

public interface IItemContainerGenerator
{
    ItemContainerGenerator GetItemContainerGeneratorForPanel(Panel panel);

    IDisposable StartAt(GeneratorPosition position, GeneratorDirection direction);

    IDisposable StartAt(GeneratorPosition position, GeneratorDirection direction, bool allowStartAtRealizedItem);

    DependencyObject GenerateNext();

    DependencyObject GenerateNext(out bool isNewlyRealized);

    void PrepareItemContainer(DependencyObject container);

    void RemoveAll();

    void Remove(GeneratorPosition position, int count);

    GeneratorPosition GeneratorPositionFromIndex(int itemIndex);

    int IndexFromGeneratorPosition(GeneratorPosition position);
}

public struct GeneratorPosition
{
    public int Index { get; set; }

    public int Offset { get; set; }

    public GeneratorPosition(int index, int offset)
    {
        Index = index;
        Offset = offset;
    }

    // This is required by FxCop.
    public override int GetHashCode()
    {
        return Index.GetHashCode() + Offset.GetHashCode();
    }

    public override string ToString()
    {
        return string.Create(TypeConverterHelper.InvariantEnglishUS, $"GeneratorPosition ({Index},{Offset})");
    }


    // The remaining methods are present only because they are required by FxCop.

    // This is required by FxCop.
    public override bool Equals(object o)
    {
        if (o is GeneratorPosition that)
            return Index == that.Index &&
                   Offset == that.Offset;
        return false;
    }

    // This is required by FxCop.
    public static bool operator ==(GeneratorPosition gp1, GeneratorPosition gp2)
    {
        return gp1.Index == gp2.Index &&
               gp1.Offset == gp2.Offset;
    }

    // This is required by FxCop.
    public static bool operator !=(GeneratorPosition gp1, GeneratorPosition gp2)
    {
        return !(gp1 == gp2);
    }
}

public enum GeneratorDirection
{
    Forward,

    Backward
}

public enum GeneratorStatus
{
    NotStarted,
    GeneratingContainers,
    ContainersGenerated,
    Error
}