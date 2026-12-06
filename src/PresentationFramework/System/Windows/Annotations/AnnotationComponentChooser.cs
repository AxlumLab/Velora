// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      AnnotationComponentChooser
//

using System.Windows.Controls;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Component;

namespace System.Windows.Annotations;

internal sealed class AnnotationComponentChooser
{
    /*
     *  This member is not used in V1.  Its only used to set no chooser but in V1 we don't
     *  expose changing the chooser.  We have one and only one chooser.
     *
    public static readonly AnnotationComponentChooser None = new NoAnnotationComponentChooser();
     *
     */


    public IAnnotationComponent ChooseAnnotationComponent(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);

        IAnnotationComponent ac = null;

        // Text StickyNote
        if (attachedAnnotation.Annotation.AnnotationType == StickyNoteControl.TextSchemaName)
            ac = new StickyNoteControl(StickyNoteType.Text);
        // Ink StickyNote
        else if (attachedAnnotation.Annotation.AnnotationType == StickyNoteControl.InkSchemaName)
            ac = new StickyNoteControl(StickyNoteType.Ink);
        // Highlight
        else if (attachedAnnotation.Annotation.AnnotationType == HighlightComponent.TypeName)
            ac = new HighlightComponent();

        return ac;
    }


    /*
     * This class won't be used in V1.  We have one and only one chooser.  There's no way to change it.
     *
    private class NoAnnotationComponentChooser : AnnotationComponentChooser
    {
        public override IAnnotationComponent ChooseAnnotationComponent(IAttachedAnnotation attachedAnnotation)
        {
            return null;
        }
    }
     *
     */
}