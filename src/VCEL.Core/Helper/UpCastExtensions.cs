using System;

namespace VCEL.Core.Helper;

public static class UpCastExtensions
{
    public static bool UpCast(ref object l, ref object r)
    {
        switch(l)
        {
            case double _:
                switch(r)
                {
                    case double _:
                        return true;
                    case int t:
                        r = (double)t;
                        return true;
                    case long t:
                        r = (double)t;
                        return true;
                    case decimal t:
                        r = (double)t;
                        return true;
                    case float t:
                        r = (double)t;
                        return true;
                    case short t:
                        r = (double)t;
                        return true;
                    case byte t:
                        r = (double)t;
                        return true;
                }
                return false;
            case int i:
                switch (r)
                {
                    case int _:
                        return true;
                    case double _:
                        l = (double)i;
                        return true;
                    case float _:
                        l = (float)i;
                        return true;
                    case long _:
                        l = (long)i;
                        return true;
                    case decimal _:
                        l = (decimal)i;
                        return true;
                    case short t:
                        r = (int)t;
                        return true;
                    case byte t:
                        r = (int)t;
                        return true;
                }
                return false;
            case long lo:
                switch (r)
                {
                    case long _:
                        return true;
                    case double t:
                        l = (double)lo;
                        return true;
                    case float _:
                        l = (float)lo;
                        return true;
                    case int t:
                        r = (long)t;
                        return true;
                    case decimal _:
                        l = (decimal)lo;
                        return true;
                    case short t:
                        r = (long)t;
                        return true;
                    case byte t:
                        r = (long)t;
                        return true;
                }
                return false;
            case decimal d:
                switch (r)
                {
                    case decimal _:
                        return true;
                    case double _:
                        l = (double)d;
                        return true;
                    case float t:
                        r = (decimal)t;
                        return true;
                    case int t:
                        r = (decimal)t;
                        return true;
                    case long t:
                        r = (decimal)t;
                        return true;
                    case short t:
                        r = (decimal)t;
                        return true;
                    case byte t:
                        r = (decimal)t;
                        return true;
                }
                return false;
            case float f:
                switch(r)
                {
                    case float _:
                        return true;
                    case double t:
                        l = (double)f;
                        r = t;
                        return true;
                    case int t:
                        r = (float)t;
                        return true;
                    case long t:
                        r = (float)t;
                        return true;
                    case decimal t:
                        r = (float)t;
                        return true;
                    case short t:
                        r = (float)t;
                        return true;
                    case byte t:
                        r = (float)t;
                        return true;
                }
                return true;
            case short i:
                switch (r)
                {
                    case short _:
                        return true;
                    case double _:
                        l = (double)i;
                        return true;
                    case float _:
                        l = (float)i;
                        return true;
                    case long _:
                        l = (long)i;
                        return true;
                    case decimal _:
                        l = (decimal)i;
                        return true;
                    case int _:
                        l = (int)i;
                        return true;
                    case byte t:
                        r = (short)t;
                        return true;
                }
                return false;
            case byte i:
                switch (r)
                {
                    case byte _:
                        return true;
                    case double _:
                        l = (double)i;
                        return true;
                    case float _:
                        l = (float)i;
                        return true;
                    case long _:
                        l = (long)i;
                        return true;
                    case decimal _:
                        l = (decimal)i;
                        return true;
                    case int _:
                        l = (int)i;
                        return true;
                    case short t:
                        l = (short)i;
                        return true;
                }
                return false;
        }
        return false;
    }

    public static bool TryCompare(object? l, object? r, out int comparison)
    {
        if (l is null || r is null)
        {
            comparison = 0;
            return false;
        }

        if (l.GetType() == r.GetType())
        {
            if (l is IComparable cl)
            {
                comparison = cl.CompareTo(r);
                return true;
            }

            comparison = 0;
            return false;
        }

        return TryCompareNumeric(l, r, out comparison);
    }

    public static bool TryCompare(object? l, int r, out int comparison)
    {
        if (l is null)
        {
            comparison = 0;
            return false;
        }

        if (TryCompareWithInt(l, r, out comparison))
        {
            return true;
        }

        if (TryToExtendedDouble(l, out var ld))
        {
            comparison = ld.CompareTo((double)r);
            return true;
        }

        comparison = 0;
        return false;
    }

    public static bool TryCompare(object? l, long r, out int comparison)
    {
        if (l is null)
        {
            comparison = 0;
            return false;
        }

        if (TryCompareWithLong(l, r, out comparison))
        {
            return true;
        }

        if (TryToExtendedDouble(l, out var ld))
        {
            comparison = ld.CompareTo((double)r);
            return true;
        }

        comparison = 0;
        return false;
    }

    public static bool TryCompare(object? l, float r, out int comparison)
    {
        if (l is null)
        {
            comparison = 0;
            return false;
        }

        if (TryCompareWithFloat(l, r, out comparison))
        {
            return true;
        }

        if (TryToExtendedDouble(l, out var ld))
        {
            comparison = ld.CompareTo((double)r);
            return true;
        }

        comparison = 0;
        return false;
    }

    public static bool TryCompare(object? l, double r, out int comparison)
    {
        if (l is null)
        {
            comparison = 0;
            return false;
        }

        if (TryCompareWithDouble(l, r, out comparison))
        {
            return true;
        }

        if (TryToExtendedDouble(l, out var ld))
        {
            comparison = ld.CompareTo(r);
            return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareNumeric(object l, object r, out int comparison)
    {
        switch (l)
        {
            case double ld:
                if (TryCompareDoubleWith(ld, r, out comparison))
                {
                    return true;
                }
                break;
            case int li:
                if (TryCompareIntWith(li, r, out comparison))
                {
                    return true;
                }
                break;
            case long ll:
                if (TryCompareLongWith(ll, r, out comparison))
                {
                    return true;
                }
                break;
            case decimal lm:
                if (TryCompareDecimalWith(lm, r, out comparison))
                {
                    return true;
                }
                break;
            case float lf:
                if (TryCompareFloatWith(lf, r, out comparison))
                {
                    return true;
                }
                break;
            case short ls:
                if (TryCompareShortWith(ls, r, out comparison))
                {
                    return true;
                }
                break;
            case byte lb:
                if (TryCompareByteWith(lb, r, out comparison))
                {
                    return true;
                }
                break;
        }

        if (TryToExtendedDouble(l, out var leftDouble) && TryToDouble(r, out var rightDouble))
        {
            comparison = leftDouble.CompareTo(rightDouble);
            return true;
        }

        if (TryToExtendedDouble(r, out rightDouble) && TryToDouble(l, out leftDouble))
        {
            comparison = leftDouble.CompareTo(rightDouble);
            return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryToExtendedDouble(object value, out double result)
    {
        switch (value)
        {
            case sbyte sb:
                result = sb;
                return true;
            case ushort us:
                result = us;
                return true;
            case uint ui:
                result = ui;
                return true;
            case ulong ul:
                result = ul;
                return true;
            default:
                result = 0;
                return false;
        }
    }

    private static bool TryToDouble(object value, out double result)
    {
        switch (value)
        {
            case double d:
                result = d;
                return true;
            case int i:
                result = i;
                return true;
            case long l:
                result = l;
                return true;
            case decimal m:
                result = (double)m;
                return true;
            case float f:
                result = f;
                return true;
            case short s:
                result = s;
                return true;
            case byte b:
                result = b;
                return true;
            default:
                return TryToExtendedDouble(value, out result);
        }
    }

    private static bool TryCompareDoubleWith(double lv, object r, out int comparison)
    {
        switch (r)
        {
            case double rv:
                comparison = lv.CompareTo(rv);
                return true;
            case int rv:
                comparison = lv.CompareTo((double)rv);
                return true;
            case long rv:
                comparison = lv.CompareTo((double)rv);
                return true;
            case decimal rv:
                comparison = lv.CompareTo((double)rv);
                return true;
            case float rv:
                comparison = lv.CompareTo((double)rv);
                return true;
            case short rv:
                comparison = lv.CompareTo((double)rv);
                return true;
            case byte rv:
                comparison = lv.CompareTo((double)rv);
                return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareIntWith(int lv, object r, out int comparison)
    {
        switch (r)
        {
            case int rv:
                comparison = lv.CompareTo(rv);
                return true;
            case double rv:
                comparison = ((double)lv).CompareTo(rv);
                return true;
            case float rv:
                comparison = ((float)lv).CompareTo(rv);
                return true;
            case long rv:
                comparison = ((long)lv).CompareTo(rv);
                return true;
            case decimal rv:
                comparison = ((decimal)lv).CompareTo(rv);
                return true;
            case short rv:
                comparison = lv.CompareTo((int)rv);
                return true;
            case byte rv:
                comparison = lv.CompareTo((int)rv);
                return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareLongWith(long lv, object r, out int comparison)
    {
        switch (r)
        {
            case long rv:
                comparison = lv.CompareTo(rv);
                return true;
            case double rv:
                comparison = ((double)lv).CompareTo(rv);
                return true;
            case float rv:
                comparison = ((float)lv).CompareTo(rv);
                return true;
            case int rv:
                comparison = lv.CompareTo((long)rv);
                return true;
            case decimal rv:
                comparison = ((decimal)lv).CompareTo(rv);
                return true;
            case short rv:
                comparison = lv.CompareTo((long)rv);
                return true;
            case byte rv:
                comparison = lv.CompareTo((long)rv);
                return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareDecimalWith(decimal lv, object r, out int comparison)
    {
        switch (r)
        {
            case decimal rv:
                comparison = lv.CompareTo(rv);
                return true;
            case double rv:
                comparison = ((double)lv).CompareTo(rv);
                return true;
            case float rv:
                comparison = lv.CompareTo((decimal)rv);
                return true;
            case int rv:
                comparison = lv.CompareTo((decimal)rv);
                return true;
            case long rv:
                comparison = lv.CompareTo((decimal)rv);
                return true;
            case short rv:
                comparison = lv.CompareTo((decimal)rv);
                return true;
            case byte rv:
                comparison = lv.CompareTo((decimal)rv);
                return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareFloatWith(float lv, object r, out int comparison)
    {
        switch (r)
        {
            case float rv:
                comparison = lv.CompareTo(rv);
                return true;
            case double rv:
                comparison = ((double)lv).CompareTo(rv);
                return true;
            case int rv:
                comparison = lv.CompareTo((float)rv);
                return true;
            case long rv:
                comparison = lv.CompareTo((float)rv);
                return true;
            case decimal rv:
                comparison = lv.CompareTo((float)rv);
                return true;
            case short rv:
                comparison = lv.CompareTo((float)rv);
                return true;
            case byte rv:
                comparison = lv.CompareTo((float)rv);
                return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareShortWith(short lv, object r, out int comparison)
    {
        switch (r)
        {
            case short rv:
                comparison = lv.CompareTo(rv);
                return true;
            case double rv:
                comparison = ((double)lv).CompareTo(rv);
                return true;
            case float rv:
                comparison = ((float)lv).CompareTo(rv);
                return true;
            case long rv:
                comparison = ((long)lv).CompareTo(rv);
                return true;
            case decimal rv:
                comparison = ((decimal)lv).CompareTo(rv);
                return true;
            case int rv:
                comparison = ((int)lv).CompareTo(rv);
                return true;
            case byte rv:
                comparison = lv.CompareTo((short)rv);
                return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareByteWith(byte lv, object r, out int comparison)
    {
        switch (r)
        {
            case byte rv:
                comparison = lv.CompareTo(rv);
                return true;
            case double rv:
                comparison = ((double)lv).CompareTo(rv);
                return true;
            case float rv:
                comparison = ((float)lv).CompareTo(rv);
                return true;
            case long rv:
                comparison = ((long)lv).CompareTo(rv);
                return true;
            case decimal rv:
                comparison = ((decimal)lv).CompareTo(rv);
                return true;
            case int rv:
                comparison = ((int)lv).CompareTo(rv);
                return true;
            case short rv:
                comparison = ((short)lv).CompareTo(rv);
                return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareWithInt(object l, int r, out int comparison)
    {
        switch (l)
        {
            case double ld:
                comparison = ld.CompareTo((double)r);
                return true;
            case int li:
                comparison = li.CompareTo(r);
                return true;
            case long ll:
                comparison = ll.CompareTo((long)r);
                return true;
            case decimal lm:
                comparison = lm.CompareTo((decimal)r);
                return true;
            case float lf:
                comparison = lf.CompareTo((float)r);
                return true;
            case short ls:
                comparison = ((int)ls).CompareTo(r);
                return true;
            case byte lb:
                comparison = ((int)lb).CompareTo(r);
                return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareWithLong(object l, long r, out int comparison)
    {
        switch (l)
        {
            case double ld:
                comparison = ld.CompareTo((double)r);
                return true;
            case int li:
                comparison = ((long)li).CompareTo(r);
                return true;
            case long ll:
                comparison = ll.CompareTo(r);
                return true;
            case decimal lm:
                comparison = lm.CompareTo((decimal)r);
                return true;
            case float lf:
                comparison = lf.CompareTo((float)r);
                return true;
            case short ls:
                comparison = ((long)ls).CompareTo(r);
                return true;
            case byte lb:
                comparison = ((long)lb).CompareTo(r);
                return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareWithFloat(object l, float r, out int comparison)
    {
        switch (l)
        {
            case double ld:
                comparison = ld.CompareTo((double)r);
                return true;
            case int li:
                comparison = ((float)li).CompareTo(r);
                return true;
            case long ll:
                comparison = ((float)ll).CompareTo(r);
                return true;
            case decimal lm:
                comparison = lm.CompareTo((decimal)r);
                return true;
            case float lf:
                comparison = lf.CompareTo(r);
                return true;
            case short ls:
                comparison = ((float)ls).CompareTo(r);
                return true;
            case byte lb:
                comparison = ((float)lb).CompareTo(r);
                return true;
        }

        comparison = 0;
        return false;
    }

    private static bool TryCompareWithDouble(object l, double r, out int comparison)
    {
        switch (l)
        {
            case double ld:
                comparison = ld.CompareTo(r);
                return true;
            case int li:
                comparison = ((double)li).CompareTo(r);
                return true;
            case long ll:
                comparison = ((double)ll).CompareTo(r);
                return true;
            case decimal lm:
                comparison = ((double)lm).CompareTo(r);
                return true;
            case float lf:
                comparison = ((double)lf).CompareTo(r);
                return true;
            case short ls:
                comparison = ((double)ls).CompareTo(r);
                return true;
            case byte lb:
                comparison = ((double)lb).CompareTo(r);
                return true;
        }

        comparison = 0;
        return false;
    }
}