// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*
\***************************************************************************/

namespace System.Windows.Markup;

// Data maintained on the reader's context stack.  The root of the tree is at the bottom
// of the stack.
internal class ReaderContextStackData
{
    //
    // NOTE:  If you add a field here, be sure to update ClearData
    //

    //
    // NOTE:  If you add a field here, be sure to update ClearData
    //


    // Returns just the part of the flags field corresponding to the context type
    internal ReaderFlags ContextType => ContextFlags & ReaderFlags.ContextTypeMask;

    // The data object for this point in the stack.  Typically the element at
    // this scoping level
    internal object ObjectData { get; set; }

    // The key attribute defined for the current context, whose parent context is expected
    // to be an IDictionary
    internal object Key { get; set; }

    // The x:Uid of this object, if it has one and has been read yet.
    internal string Uid { get; set; }

    // The x:Name (or Name) of this object, if it has one and has been read yet.
    // Alternatively if this context object represents a property this member 
    // gives you the name of the property. This is used to find a fallback value 
    // for this property in the event of an exception during property parsing.
    internal string ElementNameOrPropertyName { get; set; }

    internal object ContentProperty { get; set; }

    // If an object has not yet been created at this point, this is the type of
    // element to created
    internal Type ExpectedType { get; set; }

    // If an object has not yet been created at this point, this is the Baml type id
    // of the element.  This is used for faster creation of known types.
    internal short ExpectedTypeId { get; set; }

    // This object is expected to be created using a TypeConverter.  If this
    //  is true, the following are also expected to be true:
    // -ObjectData is null
    // -ExpectedType is non-null
    // -ExpectedTypeId is non-null
    internal bool CreateUsingTypeConverter { get; set; }

    // Context identifying what this reader stack item represents
    internal ReaderFlags ContextFlags { get; set; }

    // True if this element has not yet been added to the tree, but needs to be.
    internal bool NeedToAddToTree => CheckFlag(ReaderFlags.NeedToAddToTree);

    // Helper to determine if this represents an object element.
    internal bool IsObjectElement =>
        ContextType is ReaderFlags.DependencyObject
            or
            ReaderFlags.ClrObject;

    // simple helper method to remove the NeedToAddToTree flag and add the AddedToTree flag
    internal void MarkAddedToTree()
    {
        ContextFlags = (ContextFlags | ReaderFlags.AddedToTree) & ~ReaderFlags.NeedToAddToTree;
    }

    // simple helper method that returns true if the context contains the given flag or flags.
    // If multiple flags are passed in, the context must contain all the flags.
    internal bool CheckFlag(ReaderFlags flag)
    {
        return (ContextFlags & flag) == flag;
    }

    // simple helper method adds the flag to the context
    internal void SetFlag(ReaderFlags flag)
    {
        ContextFlags |= flag;
    }

    // simple helper method that removes the flag from the context
    internal void ClearFlag(ReaderFlags flag)
    {
        ContextFlags &= ~flag;
    }

    // Clear all the fields on this instance before it put into the factory cache
    internal void ClearData()
    {
        ContextFlags = 0;
        ObjectData = null;
        Key = null;
        ContentProperty = null;
        ExpectedType = null;
        ExpectedTypeId = 0;
        CreateUsingTypeConverter = false;
        Uid = null;
        ElementNameOrPropertyName = null;
    }
}