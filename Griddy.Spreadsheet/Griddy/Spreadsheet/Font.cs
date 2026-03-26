namespace Griddy.Spreadsheet;

public class Font : IFont
{
    private byte _flags = 0x00;
    private const byte BoldMask = 0x01;
    private const byte ItalicMask = 0x02;
    private const byte UnderlineMask = 0x04;
    private const byte SuperscriptMask = 0x08;
    private const byte SubscriptMask = 0x10;
    private const byte StrikeThroughMask = 0x20;
    public string? Name { get; set; }
    public Color? Color { get; set; }

    public bool? Bold
    {
        get => (_flags & BoldMask) != 0;
        set
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            _flags = (byte)((bool)value ? _flags | BoldMask : _flags & ~BoldMask);
        }
    }

    public bool? Italic
    {
        get => (_flags & ItalicMask) != 0;
        set
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            _flags = (byte)((bool)value ? _flags | ItalicMask : _flags & ~ItalicMask);
        }
    }

    public bool? Underline
    {
        get => (_flags & UnderlineMask) != 0;
        set
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            _flags = (byte)((bool)value ? _flags | UnderlineMask : _flags & ~UnderlineMask);
        }
    }

    public bool? Superscript
    {
        get => (_flags & SuperscriptMask) != 0;
        set
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if ((bool)value)
            {
                _flags = (byte)((_flags | SuperscriptMask) & ~SubscriptMask);
            }
            else
            {
                _flags = (byte)(_flags & ~SuperscriptMask);
            }
        }
    }
    public bool? Subscript
    {
        get => (_flags & SubscriptMask) != 0;
        set
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if ((bool)value)
            {
                _flags = (byte)((_flags | SubscriptMask) & ~SuperscriptMask);
            }
            else
            {
                _flags = (byte)(_flags & ~SubscriptMask);
            }
        }
    }
    public bool? StrikeThrough
    {
        get => (_flags & StrikeThroughMask) != 0;
        set
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            _flags = (byte)((bool)value ? _flags | StrikeThroughMask : _flags & ~StrikeThroughMask);
        }
    }

    private float? _size;
    public float? Size
    {
        get
        {
            return _size ?? 10.0f; // Default font size
        }
        set
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            _size = value.Value;
        }
    }
    public Font()
    {
        Name = "Arial";
        Bold = false;
        Italic = false;
        Underline = false;
        Superscript = false;
        Subscript = false;
    }

    public bool Equals(IFont? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        if (!object.Equals(Color, other.Color)) return false;

        float thisSize = Size ?? 10.0f;
        float otherSize = other.Size ?? 10.0f;

        return Bold == other.Bold &&
               Italic == other.Italic &&
               Underline == other.Underline &&
               Superscript == other.Superscript &&
               Subscript == other.Subscript &&
               StrikeThrough == other.StrikeThrough &&
               Math.Abs(thisSize - otherSize) < 0.001f;
    }

    public object Clone()
    {
        return new Font
        {
            Color = Color,
            Bold = Bold,
            Italic = Italic,
            Underline = Underline,
            Superscript = Superscript,
            Subscript = Subscript,
            StrikeThrough = StrikeThrough,
            Size = Size,
        };

    }
}