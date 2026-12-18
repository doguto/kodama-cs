using UnityEngine;

namespace Kodama
{
    // "x,y"
    internal sealed class Vector2LiteralParser : LiteralParser<Vector2>
    {
        public override bool TryParse(string text, out Vector2 value)
        {
            var f = FloatList.Parse(text);
            var ok = f?.Length == 2;
            value = ok ? new Vector2(f[0], f[1]) : default;
            return ok;
        }
    }

    // "x,y,z"
    internal sealed class Vector3LiteralParser : LiteralParser<Vector3>
    {
        public override bool TryParse(string text, out Vector3 value)
        {
            var f = FloatList.Parse(text);
            var ok = f?.Length == 3;
            value = ok ? new Vector3(f[0], f[1], f[2]) : default;
            return ok;
        }
    }

    // "x,y,z,w"
    internal sealed class Vector4LiteralParser : LiteralParser<Vector4>
    {
        public override bool TryParse(string text, out Vector4 value)
        {
            var f = FloatList.Parse(text);
            var ok = f?.Length == 4;
            value = ok ? new Vector4(f[0], f[1], f[2], f[3]) : default;
            return ok;
        }
    }

    // "x,y,z,w"
    internal sealed class QuaternionLiteralParser : LiteralParser<Quaternion>
    {
        public override bool TryParse(string text, out Quaternion value)
        {
            var f = FloatList.Parse(text);
            var ok = f?.Length == 4;
            value = ok ? new Quaternion(f[0], f[1], f[2], f[3]) : default;
            return ok;
        }
    }

    // "r,g,b" または "r,g,b,a". a を省くと 1
    internal sealed class ColorLiteralParser : LiteralParser<Color>
    {
        public override bool TryParse(string text, out Color value)
        {
            var f = FloatList.Parse(text);
            var ok = f?.Length == 3 || f?.Length == 4;
            value = ok ? new Color(f[0], f[1], f[2], f.Length == 4 ? f[3] : 1f) : default;
            return ok;
        }
    }

    internal static class FloatList
    {
        static readonly FloatLiteralParser Float = new FloatLiteralParser();

        // カンマ区切りの小数. カンマの前後の空白は許す. 読めない要素があれば null
        public static float[] Parse(string text)
        {
            var items = text.Split(',');
            var values = new float[items.Length];
            for (var i = 0; i < items.Length; i++)
            {
                if (!Float.TryParse(items[i].Trim(' '), out values[i])) return null;
            }
            return values;
        }
    }
}
