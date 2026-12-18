using System;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

namespace Kodama.Tests
{
    public class LiteralTests
    {
        static T Read<T>(string text)
        {
            Assert.That(Readable(text, out T value), Is.True, $"cannot read \"{text}\" as {typeof(T)}");
            return value;
        }

        static bool Readable<T>(string text) => Readable(text, out T _);

        static bool Readable<T>(string text, out T value)
        {
            var parser = LiteralParserRegistry.GetParser<T>();
            value = default;
            return parser != null && parser.TryParse(text, out value);
        }

        [Test]
        public void Integers()
        {
            Assert.That(Read<int>("42"), Is.EqualTo(42));
            Assert.That(Read<int>("-7"), Is.EqualTo(-7));
            Assert.That(Read<long>("9223372036854775807"), Is.EqualTo(long.MaxValue));
            Assert.That(Read<byte>("255"), Is.EqualTo(255));
        }

        [TestCase("")]
        [TestCase("4x")]
        [TestCase(" 1")]
        [TestCase("1 ")]
        [TestCase("1.5")]
        [TestCase("1,000")]
        [TestCase("0x10")]
        [TestCase("2147483648")]
        public void NotAnInt(string text) => Assert.That(Readable<int>(text), Is.False);

        [Test]
        public void NegativeUnsignedIsNotReadable() => Assert.That(Readable<uint>("-1"), Is.False);

        [Test]
        public void Reals()
        {
            Assert.That(Read<double>("-2.5"), Is.EqualTo(-2.5));
            Assert.That(Read<double>("1e3"), Is.EqualTo(1000.0));
            Assert.That(Read<float>("3"), Is.EqualTo(3f));
            Assert.That(Read<float>(".5"), Is.EqualTo(0.5f));
        }

        [TestCase("")]
        [TestCase("1,5")]
        [TestCase(" 1.5")]
        [TestCase("1.5f")]
        public void NotADouble(string text) => Assert.That(Readable<double>(text), Is.False);

        // 定義ファイルの意味は実行する環境の言語設定で変わらない
        [Test]
        public void DecimalPointIsAlwaysADot()
        {
            var original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                Assert.That(Read<double>("1.5"), Is.EqualTo(1.5));
                Assert.That(Read<Vector2>("1.5,2"), Is.EqualTo(new Vector2(1.5f, 2f)));
                Assert.That(Readable<double>("1,5"), Is.False);
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        [Test]
        public void Bools()
        {
            Assert.That(Read<bool>("true"), Is.True);
            Assert.That(Read<bool>("1"), Is.True);
            Assert.That(Read<bool>("false"), Is.False);
            Assert.That(Read<bool>("0"), Is.False);
        }

        [TestCase("True")]
        [TestCase("yes")]
        [TestCase("")]
        [TestCase("2")]
        public void NotABool(string text) => Assert.That(Readable<bool>(text), Is.False);

        [Test]
        public void StringIsTheTextAsIs()
        {
            Assert.That(Read<string>(" a, b "), Is.EqualTo(" a, b "));
            Assert.That(Read<string>(""), Is.EqualTo(""));
        }

        [Test]
        public void Vectors()
        {
            Assert.That(Read<Vector2>("1,2"), Is.EqualTo(new Vector2(1, 2)));
            Assert.That(Read<Vector3>("1,-2,3.5"), Is.EqualTo(new Vector3(1, -2, 3.5f)));
            Assert.That(Read<Vector3>("1, 2 ,3"), Is.EqualTo(new Vector3(1, 2, 3)));
            Assert.That(Read<Vector4>("1,2,3,4"), Is.EqualTo(new Vector4(1, 2, 3, 4)));
        }

        [TestCase("")]
        [TestCase("1,2")]
        [TestCase("1,2,3,4")]
        [TestCase("1,2,")]
        [TestCase("1,,3")]
        [TestCase("(1,2,3)")]
        [TestCase("1 2 3")]
        public void NotAVector3(string text) => Assert.That(Readable<Vector3>(text), Is.False);

        [Test]
        public void QuaternionIsXYZW() =>
            Assert.That(Read<Quaternion>("0,0,0,1"), Is.EqualTo(new Quaternion(0, 0, 0, 1)));

        [Test]
        public void ColorAlphaDefaultsToOne()
        {
            Assert.That(Read<Color>("1,0.5,0"), Is.EqualTo(new Color(1, 0.5f, 0, 1)));
            Assert.That(Read<Color>("1,0.5,0,0.25"), Is.EqualTo(new Color(1, 0.5f, 0, 0.25f)));
            Assert.That(Readable<Color>("1,0"), Is.False);
            Assert.That(Readable<Color>("1,0,0,0,0"), Is.False);
        }

        enum Move
        {
            Walk,
            Run = 5,
        }

        [Test]
        public void EnumIsReadByName()
        {
            Assert.That(Read<Move>("Walk"), Is.EqualTo(Move.Walk));
            Assert.That(Read<Move>("Run"), Is.EqualTo(Move.Run));
        }

        [TestCase("run")]
        [TestCase("5")]
        [TestCase("Walk, Run")]
        [TestCase(" Run")]
        [TestCase("Fly")]
        [TestCase("")]
        public void NotAMove(string text) => Assert.That(Readable<Move>(text), Is.False);

        struct NoParser
        {
        }

        [Test]
        public void TypeWithoutParserIsNotReadable() => Assert.That(Readable<NoParser>("anything"), Is.False);

        struct Range
        {
            public int Min;
            public int Max;
        }

        // "min..max"
        sealed class RangeLiteral : LiteralParser<Range>
        {
            public override bool TryParse(string text, out Range value)
            {
                value = default;
                var dots = text.IndexOf("..", StringComparison.Ordinal);
                return dots >= 0
                    && int.TryParse(text.Substring(0, dots), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value.Min)
                    && int.TryParse(text.Substring(dots + 2), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value.Max);
            }
        }

        sealed class LooseRangeLiteral : LiteralParser<Range>
        {
            public override bool TryParse(string text, out Range value)
            {
                value = default;
                return true;
            }
        }

        sealed class LooseIntLiteral : LiteralParser<int>
        {
            public override bool TryParse(string text, out int value) => int.TryParse(text, out value);
        }

        [Test]
        public void AddedParserReadsItsType()
        {
            LiteralParserRegistry.Add(new RangeLiteral());

            var range = Read<Range>("1..5");
            Assert.That((range.Min, range.Max), Is.EqualTo((1, 5)));
            Assert.That(Readable<Range>("1-5"), Is.False);
        }

        [Test]
        public void AddingTheSameParserClassAgainIsAllowed()
        {
            LiteralParserRegistry.Add(new RangeLiteral());
            Assert.DoesNotThrow(() => LiteralParserRegistry.Add(new RangeLiteral()));
        }

        [Test]
        public void AddingAnotherParserClassIsAnError()
        {
            LiteralParserRegistry.Add(new RangeLiteral());
            Assert.Throws<ArgumentException>(() => LiteralParserRegistry.Add(new LooseRangeLiteral()));
        }

        [Test]
        public void BuiltinParserCannotBeReplaced() =>
            Assert.Throws<ArgumentException>(() => LiteralParserRegistry.Add(new LooseIntLiteral()));
    }
}
