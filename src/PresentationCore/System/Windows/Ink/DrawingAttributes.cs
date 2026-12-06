// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Ink.InkSerializedFormat;

namespace System.Windows.Ink;

public class DrawingAttributes : INotifyPropertyChanged
{
    internal const float StylusPrecision = 1000.0f;
    internal const double DefaultWidth = 2.0031496062992127;
    internal const double DefaultHeight = 2.0031496062992127;


    public static readonly double MinHeight = 0.00003779527559055120;

    public static readonly double MinWidth = 0.00003779527559055120;

    public static readonly double MaxHeight = 162329.4614173230;


    public static readonly double MaxWidth = 162329.4614173230;


    // The private PropertyChanged event
    private PropertyChangedEventHandler _propertyChanged;

    public DrawingAttributes()
    {
        ExtendedProperties = new ExtendedPropertyCollection();

        Initialize();
    }

    internal DrawingAttributes(ExtendedPropertyCollection extendedProperties)
    {
        Debug.Assert(extendedProperties != null);
        ExtendedProperties = extendedProperties;

        Initialize();
    }


    public Color Color
    {
        get
        {
            //prevent boxing / unboxing if possible
            if (!ExtendedProperties.Contains(KnownIds.Color))
            {
                Debug.Assert(Colors.Black == (Color)GetDefaultDrawingAttributeValue(KnownIds.Color));
                return Colors.Black;
            }

            return (Color)GetExtendedPropertyBackedProperty(KnownIds.Color);
        }
        set =>
            //no need to raise change events, they will bubble up from the EPC
            //underneath us
            // Validation of value is done in EPC
            SetExtendedPropertyBackedProperty(KnownIds.Color, value);
    }

    public StylusTip StylusTip
    {
        get
        {
            //prevent boxing / unboxing if possible
            if (!ExtendedProperties.Contains(KnownIds.StylusTip))
            {
                Debug.Assert(StylusTip.Ellipse == (StylusTip)GetDefaultDrawingAttributeValue(KnownIds.StylusTip));
                return StylusTip.Ellipse;
            }

            //if we ever add to StylusTip enumeration, we need to just return GetExtendedPropertyBackedProperty
            Debug.Assert(StylusTip.Rectangle == (StylusTip)GetExtendedPropertyBackedProperty(KnownIds.StylusTip));
            return StylusTip.Rectangle;
        }
        set =>
            //no need to raise change events, they will bubble up from the EPC
            //underneath us
            // Validation of value is done in EPC
            SetExtendedPropertyBackedProperty(KnownIds.StylusTip, value);
    }

    public Matrix StylusTipTransform
    {
        get
        {
            //prevent boxing / unboxing if possible
            if (!ExtendedProperties.Contains(KnownIds.StylusTipTransform))
            {
                Debug.Assert(Matrix.Identity == (Matrix)GetDefaultDrawingAttributeValue(KnownIds.StylusTipTransform));
                return Matrix.Identity;
            }

            return (Matrix)GetExtendedPropertyBackedProperty(KnownIds.StylusTipTransform);
        }
        set
        {
            var m = value;
            if (m.OffsetX != 0 || m.OffsetY != 0) throw new ArgumentException(SR.InvalidSttValue, nameof(value));
            //no need to raise change events, they will bubble up from the EPC
            //underneath us
            // Validation of value is done in EPC
            SetExtendedPropertyBackedProperty(KnownIds.StylusTipTransform, value);
        }
    }

    public double Height
    {
        get
        {
            //prevent boxing / unboxing if possible
            if (!ExtendedProperties.Contains(KnownIds.StylusHeight))
            {
                Debug.Assert(DefaultHeight == (double)GetDefaultDrawingAttributeValue(KnownIds.StylusHeight));
                return DefaultHeight;
            }

            return (double)GetExtendedPropertyBackedProperty(KnownIds.StylusHeight);
        }
        set
        {
            if (double.IsNaN(value) || value < MinHeight || value > MaxHeight)
                throw new ArgumentOutOfRangeException("Height", SR.InvalidDrawingAttributesHeight);
            //no need to raise change events, they will bubble up from the EPC
            //underneath us
            SetExtendedPropertyBackedProperty(KnownIds.StylusHeight, value);
        }
    }

    public double Width
    {
        get
        {
            //prevent boxing / unboxing if possible
            if (!ExtendedProperties.Contains(KnownIds.StylusWidth))
            {
                Debug.Assert(DefaultWidth == (double)GetDefaultDrawingAttributeValue(KnownIds.StylusWidth));
                return DefaultWidth;
            }

            return (double)GetExtendedPropertyBackedProperty(KnownIds.StylusWidth);
        }
        set
        {
            if (double.IsNaN(value) || value < MinWidth || value > MaxWidth)
                throw new ArgumentOutOfRangeException("Width", SR.InvalidDrawingAttributesWidth);
            //no need to raise change events, they will bubble up from the EPC
            //underneath us
            SetExtendedPropertyBackedProperty(KnownIds.StylusWidth, value);
        }
    }

    public bool FitToCurve
    {
        get
        {
            var flags = (DrawingFlags)GetExtendedPropertyBackedProperty(KnownIds.DrawingFlags);
            return 0 != (flags & DrawingFlags.FitToCurve);
        }
        set
        {
            //no need to raise change events, they will bubble up from the EPC
            //underneath us
            var flags = (DrawingFlags)GetExtendedPropertyBackedProperty(KnownIds.DrawingFlags);
            if (value)
                //turn on the bit
                flags |= DrawingFlags.FitToCurve;
            else
                //turn off the bit
                flags &= ~DrawingFlags.FitToCurve;
            SetExtendedPropertyBackedProperty(KnownIds.DrawingFlags, flags);
        }
    }

    public bool IgnorePressure
    {
        get
        {
            var flags = (DrawingFlags)GetExtendedPropertyBackedProperty(KnownIds.DrawingFlags);
            return 0 != (flags & DrawingFlags.IgnorePressure);
        }
        set
        {
            //no need to raise change events, they will bubble up from the EPC
            //underneath us
            var flags = (DrawingFlags)GetExtendedPropertyBackedProperty(KnownIds.DrawingFlags);
            if (value)
                //turn on the bit
                flags |= DrawingFlags.IgnorePressure;
            else
                //turn off the bit
                flags &= ~DrawingFlags.IgnorePressure;
            SetExtendedPropertyBackedProperty(KnownIds.DrawingFlags, flags);
        }
    }

    public bool IsHighlighter
    {
        get
        {
            //prevent boxing / unboxing if possible
            if (!ExtendedProperties.Contains(KnownIds.IsHighlighter))
            {
                Debug.Assert(!(bool)GetDefaultDrawingAttributeValue(KnownIds.IsHighlighter));
                return false;
            }

            Debug.Assert((bool)GetExtendedPropertyBackedProperty(KnownIds.IsHighlighter));
            return true;
        }
        set
        {
            //no need to raise change events, they will bubble up from the EPC
            //underneath us
            SetExtendedPropertyBackedProperty(KnownIds.IsHighlighter, value);

            //
            // set RasterOp for V1 interop
            //
            if (value)
                RasterOperation = DrawingAttributeSerializer.RasterOperationMaskPen;
            else
                RasterOperation = DrawingAttributeSerializer.RasterOperationDefaultV1;
        }
    }

    internal ExtendedPropertyCollection ExtendedProperties { get; private set; }


    internal StylusShape StylusShape
    {
        get
        {
            StylusShape s;
            if (StylusTip == StylusTip.Rectangle)
                s = new RectangleStylusShape(Width, Height);
            else
                s = new EllipseStylusShape(Width, Height);

            s.Transform = StylusTipTransform;
            return s;
        }
    }

    internal int FittingError
    {
        get
        {
            if (!ExtendedProperties.Contains(KnownIds.CurveFittingError)) return 0;

            return (int)ExtendedProperties[KnownIds.CurveFittingError];
        }
        set => ExtendedProperties[KnownIds.CurveFittingError] = value;
    }

    internal DrawingFlags DrawingFlags
    {
        get => (DrawingFlags)GetExtendedPropertyBackedProperty(KnownIds.DrawingFlags);
        set =>
            //no need to raise change events, they will bubble up from the EPC
            //underneath us
            SetExtendedPropertyBackedProperty(KnownIds.DrawingFlags, value);
    }


    internal uint RasterOperation { get; set; } = DrawingAttributeSerializer.RasterOperationDefaultV1;

    internal bool HeightChangedForCompatabity { get; set; }


    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    private void Initialize()
    {
        Debug.Assert(ExtendedProperties != null);
        ExtendedProperties.Changed +=
            ExtendedPropertiesChanged_EventForwarder;
    }

    public void AddPropertyData(Guid propertyDataId, object propertyData)
    {
        ValidateStylusTipTransform(propertyDataId, propertyData);
        SetExtendedPropertyBackedProperty(propertyDataId, propertyData);
    }

    public void RemovePropertyData(Guid propertyDataId)
    {
        ExtendedProperties.Remove(propertyDataId);
    }

    public object GetPropertyData(Guid propertyDataId)
    {
        return GetExtendedPropertyBackedProperty(propertyDataId);
    }

    public Guid[] GetPropertyDataIds()
    {
        return ExtendedProperties.GetGuidArray();
    }

    public bool ContainsPropertyData(Guid propertyDataId)
    {
        return ExtendedProperties.Contains(propertyDataId);
    }


    internal ExtendedPropertyCollection CopyPropertyData()
    {
        return ExtendedProperties.Clone();
    }


    // What should ExtendedPropertyCollection.GetHashCode return?
    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public override bool Equals(object o)
    {
        if (o == null || o.GetType() != GetType()) return false;

        //use as and check for null instead of casting to DA to make presharp happy
        var that = o as DrawingAttributes;
        if (that == null) return false;

        return ExtendedProperties == that.ExtendedProperties;
    }

    public static bool operator ==(DrawingAttributes first, DrawingAttributes second)
    {
        // compare the GC ptrs for the obvious reference equality
        if (((object)first == null && (object)second == null) ||
            first == (object)second)
            return true;
        // otherwise, if one of the ptrs are null, but not the other then return false
        if ((object)first == null || (object)second == null) return false;
        // finally use the full `blown value-style comparison against the collection contents
        return first.Equals(second);
    }

    public static bool operator !=(DrawingAttributes first, DrawingAttributes second)
    {
        return !(first == second);
    }

    public virtual DrawingAttributes Clone()
    {
        //
        // use MemberwiseClone, which will instance the most derived type
        // We use this instead of Activator.CreateInstance because it does not 
        // require ReflectionPermission.  One thing to note, all references 
        // are shared, including event delegates, so we need to set those to null
        //
        var clone = (DrawingAttributes)MemberwiseClone();

        //
        // null the delegates in the cloned DrawingAttributes
        //
        clone.AttributeChanged = null;
        clone.PropertyDataChanged = null;

        //make a copy of the epc , set up listeners
        clone.ExtendedProperties = ExtendedProperties.Clone();
        clone.Initialize();

        //don't need to clone these, it is a value type 
        //and is copied by MemberwiseClone
        //_v1RasterOperation
        //_heightChangedForCompatabity
        return clone;
    }


    public event PropertyDataChangedEventHandler AttributeChanged;

    protected virtual void OnAttributeChanged(PropertyDataChangedEventArgs e)
    {
        if (null == e) throw new ArgumentNullException(nameof(e), SR.EventArgIsNull);

        try
        {
            PrivateNotifyPropertyChanged(e);
        }
        finally
        {
            if (AttributeChanged != null) AttributeChanged(this, e);
        }
    }

    public event PropertyDataChangedEventHandler PropertyDataChanged;

    protected virtual void OnPropertyDataChanged(PropertyDataChangedEventArgs e)
    {
        if (null == e) throw new ArgumentNullException(nameof(e), SR.EventArgIsNull);

        if (PropertyDataChanged != null) PropertyDataChanged(this, e);
    }


    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (_propertyChanged != null) _propertyChanged(this, e);
    }


    internal static object GetDefaultDrawingAttributeValue(Guid id)
    {
        if (KnownIds.Color == id) return Colors.Black;
        if (KnownIds.StylusWidth == id) return DefaultWidth;
        if (KnownIds.StylusTip == id) return StylusTip.Ellipse;
        if (KnownIds.DrawingFlags == id)
            //note that in this implementation, FitToCurve is false by default
            return DrawingFlags.AntiAliased;
        if (KnownIds.StylusHeight == id) return DefaultHeight;
        if (KnownIds.StylusTipTransform == id) return Matrix.Identity;
        if (KnownIds.IsHighlighter == id) return false;
        // this is a valid case
        // as this helper method is used not only to
        // get the default value, but also to see if
        // the Guid is a drawing attribute value
        return null;
    }

    internal static void ValidateStylusTipTransform(Guid propertyDataId, object propertyData)
    {
        // 
        // Calling AddPropertyData(KnownIds.StylusTipTransform, "d") does not throw an ArgumentException.
        //  ExtendedPropertySerializer.Validate take a string as a valid type since StylusTipTransform
        //  gets serialized as a String, but at runtime is a Matrix
        ArgumentNullException.ThrowIfNull(propertyData);

        if (propertyDataId == KnownIds.StylusTipTransform)
        {
            // StylusTipTransform gets serialized as a String, but at runtime is a Matrix
            var t = propertyData.GetType();
            if (t == typeof(string))
                throw new ArgumentException(SR.Format(SR.InvalidValueType, typeof(Matrix)), nameof(propertyData));
        }
    }

    internal static bool RemoveIdFromExtendedProperties(Guid id)
    {
        if (KnownIds.Color == id ||
            KnownIds.Transparency == id ||
            KnownIds.StylusWidth == id ||
            KnownIds.DrawingFlags == id ||
            KnownIds.StylusHeight == id ||
            KnownIds.CurveFittingError == id)
            return true;
        return false;
    }

    internal static bool GeometricallyEqual(DrawingAttributes left, DrawingAttributes right)
    {
        // Optimization case:
        // must correspond to the same path geometry if they refer to the same instance.
        if (ReferenceEquals(left, right)) return true;

        if (left.StylusTip == right.StylusTip &&
            left.StylusTipTransform == right.StylusTipTransform &&
            DoubleUtil.AreClose(left.Width, right.Width) &&
            DoubleUtil.AreClose(left.Height, right.Height) &&
            left.DrawingFlags == right.DrawingFlags /*contains IgnorePressure / FitToCurve*/)
            return true;
        return false;
    }

    internal static bool IsGeometricalDaGuid(Guid guid)
    {
        // Assert it is a DA guid
        Debug.Assert(null != GetDefaultDrawingAttributeValue(guid));

        if (guid == KnownIds.StylusHeight || guid == KnownIds.StylusWidth ||
            guid == KnownIds.StylusTipTransform || guid == KnownIds.StylusTip ||
            guid == KnownIds.DrawingFlags)
            return true;

        return false;
    }


    private void ExtendedPropertiesChanged_EventForwarder(object sender, ExtendedPropertiesChangedEventArgs args)
    {
        Debug.Assert(sender != null);
        Debug.Assert(args != null);

        //see if the EP that changed is a drawingattribute
        if (args.NewProperty == null)
        {
            //a property was removed, see if it is a drawing attribute property
            var defaultValueIfDrawingAttribute
                = GetDefaultDrawingAttributeValue(args.OldProperty.Id);
            if (defaultValueIfDrawingAttribute != null)
            {
                ExtendedProperty newProperty =
                    new(args.OldProperty.Id,
                        defaultValueIfDrawingAttribute);
                //this is a da guid
                PropertyDataChangedEventArgs dargs =
                    new(args.OldProperty.Id,
                        newProperty.Value, //the property
                        args.OldProperty.Value); //previous value

                OnAttributeChanged(dargs);
            }
            else
            {
                PropertyDataChangedEventArgs dargs =
                    new(args.OldProperty.Id,
                        null, //the property
                        args.OldProperty.Value); //previous value

                OnPropertyDataChanged(dargs);
            }
        }
        else if (args.OldProperty == null)
        {
            //a property was added, see if it is a drawing attribute property
            var defaultValueIfDrawingAttribute
                = GetDefaultDrawingAttributeValue(args.NewProperty.Id);
            if (defaultValueIfDrawingAttribute != null)
            {
                if (!defaultValueIfDrawingAttribute.Equals(args.NewProperty.Value))
                {
                    //this is a da guid
                    PropertyDataChangedEventArgs dargs =
                        new(args.NewProperty.Id,
                            args.NewProperty.Value, //the property
                            defaultValueIfDrawingAttribute); //previous value

                    OnAttributeChanged(dargs);
                }
            }
            else
            {
                PropertyDataChangedEventArgs dargs =
                    new(args.NewProperty.Id,
                        args.NewProperty.Value, //the property
                        null); //previous value
                OnPropertyDataChanged(dargs);
            }
        }
        else
        {
            //something was modified, see if it is a drawing attribute property
            var defaultValueIfDrawingAttribute
                = GetDefaultDrawingAttributeValue(args.NewProperty.Id);
            if (defaultValueIfDrawingAttribute != null)
            {
                //
                // we only raise DA changed when the value actually changes
                //
                if (!args.NewProperty.Value.Equals(args.OldProperty.Value))
                {
                    //this is a da guid
                    PropertyDataChangedEventArgs dargs =
                        new(args.NewProperty.Id,
                            args.NewProperty.Value, //the da
                            args.OldProperty.Value); //old value

                    OnAttributeChanged(dargs);
                }
            }
            else
            {
                if (!args.NewProperty.Value.Equals(args.OldProperty.Value))
                {
                    PropertyDataChangedEventArgs dargs =
                        new(args.NewProperty.Id,
                            args.NewProperty.Value,
                            args.OldProperty.Value); //old value

                    OnPropertyDataChanged(dargs);
                }
            }
        }
    }

    private void SetExtendedPropertyBackedProperty(Guid id, object value)
    {
        if (ExtendedProperties.Contains(id))
        {
            //
            // check to see if we're setting the property back
            // to a default value.  If we are we should remove it from
            // the EPC
            //
            var defaultValue = GetDefaultDrawingAttributeValue(id);
            if (defaultValue != null)
                if (defaultValue.Equals(value))
                {
                    ExtendedProperties.Remove(id);
                    return;
                }

            //
            // we're setting a non-default value on a EP that
            // already exists, check for equality before we do
            // so we don't raise unnecessary EPC changed events
            //
            var o = GetExtendedPropertyBackedProperty(id);
            if (!o.Equals(value)) ExtendedProperties[id] = value;
        }
        else
        {
            //
            // make sure we're not setting a default value of the guid
            // there is no need to do this
            //
            var defaultValue = GetDefaultDrawingAttributeValue(id);
            if (defaultValue == null || !defaultValue.Equals(value)) ExtendedProperties[id] = value;
        }
    }

    private object GetExtendedPropertyBackedProperty(Guid id)
    {
        if (!ExtendedProperties.Contains(id))
        {
            if (null != GetDefaultDrawingAttributeValue(id)) return GetDefaultDrawingAttributeValue(id);
            throw new ArgumentException(SR.EPGuidNotFound, nameof(id));
        }

        return ExtendedProperties[id];
    }

    private void PrivateNotifyPropertyChanged(PropertyDataChangedEventArgs e)
    {
        if (e.PropertyGuid == KnownIds.Color)
        {
            OnPropertyChanged(nameof(Color));
        }
        else if (e.PropertyGuid == KnownIds.StylusTip)
        {
            OnPropertyChanged(nameof(StylusTip));
        }
        else if (e.PropertyGuid == KnownIds.StylusTipTransform)
        {
            OnPropertyChanged(nameof(StylusTipTransform));
        }
        else if (e.PropertyGuid == KnownIds.StylusHeight)
        {
            OnPropertyChanged(nameof(Height));
        }
        else if (e.PropertyGuid == KnownIds.StylusWidth)
        {
            OnPropertyChanged(nameof(Width));
        }
        else if (e.PropertyGuid == KnownIds.IsHighlighter)
        {
            OnPropertyChanged(nameof(IsHighlighter));
        }
        else if (e.PropertyGuid == KnownIds.DrawingFlags)
        {
            var changedBits = (DrawingFlags)e.PreviousValue ^ (DrawingFlags)e.NewValue;

            // NOTICE-2006/01/20-WAYNEZEN,
            // If someone changes FitToCurve and IgnorePressure simultaneously via AddPropertyData/RemovePropertyData,
            // we will fire both OnPropertyChangeds in advance the order of the values.
            if ((changedBits & DrawingFlags.FitToCurve) != 0) OnPropertyChanged(nameof(FitToCurve));

            if ((changedBits & DrawingFlags.IgnorePressure) != 0) OnPropertyChanged(nameof(IgnorePressure));
        }
    }

    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }
}