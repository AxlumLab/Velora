// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;

//
// Description: A part of abstract layer of TextOM.
//      Defines an abstraction for a TextRange.
//      As the whole abstract TextOM iot supports only read-only
//      positioning operations based on ITextPointer,
//      and a minimal editing capabilities - plain text
//      only.
//      It includes though rich (Xaml) level of serialization
//      support (read-only).
//

namespace System.Windows.Documents;

internal interface ITextRange
{
    // If true, normalization will ignore text normalization (surrogates,
    // combining marks, etc).
    // Used for fine-grained control by IMEs.
    bool IgnoreTextUnitBoundaries { get; }

    //......................................................
    //
    //  Boundary Positions
    //
    //......................................................

    ITextPointer Start { get; }

    ITextPointer End { get; }

    bool IsEmpty { get; }

    List<TextSegment> TextSegments { get; }
    //  Make table selection public

    //......................................................
    //
    //  Content - rich and plain
    //
    //......................................................

    // true when this TextRange lives in a TextContainer (as opposed to a
    // generic ITextContainer).
    //
    // This property is used to filter commands that have "richer" meanings
    // when we're acting on a TextContainer.  For instance, we can insert
    // TextElements only to TextContainers, not PasswordTextContainers, etc.
    bool HasConcreteTextContainer { get; }
    //  Use this method in all the code consistently instead of (range.Start is TextPointer) test. Maybe rename the property.

    string Text { get; set; }

    string Xml { get; }
    //  Remove this method

    //......................................................
    //
    //  Table Selection Properties
    //
    //......................................................

    bool IsTableCellRange { get; }
    //  Make table selection public

    //......................................................
    //
    //  Change Notification Properties
    //
    //......................................................

    int ChangeBlockLevel { get; }


    //......................................................
    //  NOTE: These members are technicaly not fields,
    // they are exposed as methods and expected to be implemented
    // by concrete classes.
    // By their nature they belong to "private fields"
    // category - they would be fields if TextRangeBase
    // would be an abstact class.
    // They are supposed to be used only in TextRangeBase,
    // while implementing classes must only provide a storage
    // for them.
    //......................................................


    uint _ContentGeneration { get; set; }

    bool _IsTableCellRange { get; set; }

    List<TextSegment> _TextSegments { get; set; }

    int _ChangeBlockLevel { get; set; }

    ChangeBlockUndoRecord _ChangeBlockUndoRecord { get; set; }

    bool _IsChanged { get; set; }


    //......................................................
    //
    // Selection Building
    //
    //......................................................

    bool Contains(ITextPointer position);

    void Select(ITextPointer position1, ITextPointer position2);

    void SelectWord(ITextPointer position);
    //  Remove this method

    void SelectParagraph(ITextPointer position);
    //  Remove this method

    void ApplyTypingHeuristics(bool overType);

    object GetPropertyValue(DependencyProperty formattingProperty);

    UIElement GetUIElementSelected();
    //  Think of renaming to something like GetSingleUIElementSelected

    bool CanSave(string dataFormat);

    void Save(Stream stream, string dataFormat);

    void Save(Stream stream, string dataFormat, bool preserveTextElements);

    //  Consider adding CanLoad & Load methods here

    //......................................................
    //
    // Change Notifications
    //
    //......................................................

    void BeginChange();

    // Like BeginChange, but does not ever create an undo unit.
    // This method is called before UndoManager.Undo, and can't have
    // an open undo unit while running Undo.
    void BeginChangeNoUndo();

    void EndChange();

    void EndChange(bool disableScroll, bool skipEvents);

    IDisposable DeclareChangeBlock();

    IDisposable DeclareChangeBlock(bool disableScroll);

    void NotifyChanged(bool disableScroll, bool skipEvents);


    event EventHandler Changed;

    void FireChanged();
}