using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class ScriptTypeCheckerTests
    {
        static Dictionary<string, ScriptVariableType> Infer(string[] scripts, string[] conditions = null, Dictionary<string, ScriptType> declared = null, bool final = true)
        {
            var variableTypes = new Dictionary<string, ScriptVariableType>();
            if (declared != null)
            {
                foreach (var pair in declared)
                {
                    variableTypes.Add(pair.Key, new ScriptVariableType(pair.Value, true));
                }
            }
            ScriptTypeChecker.Infer(
                (conditions ?? new string[0]).Select(text => ScriptParser.ParseCondition(text, "t.xml", null)).ToList(),
                scripts.Select(text => ScriptParser.ParseStatements(text, "t.xml", null)).ToList(),
                variableTypes,
                final);
            return variableTypes;
        }

        static string ErrorOf(string[] scripts, string[] conditions = null, Dictionary<string, ScriptType> declared = null, bool final = true) =>
            Assert.Throws<KodamaBuildException>(() => Infer(scripts, conditions, declared, final)).Message;

        static ScriptType TypeOf(Dictionary<string, ScriptVariableType> variableTypes, string name) => variableTypes[name].Type;

        [Test]
        public void InfersTypesFromAssignedValues()
        {
            var variableTypes = Infer(new[] { "i := 1; f := 1.5; b := true; s := 'a'; c := IsReady(); n := -i * 2 % 3; t := i < f" });
            Assert.That(TypeOf(variableTypes, "i"), Is.EqualTo(ScriptType.Integer));
            Assert.That(TypeOf(variableTypes, "f"), Is.EqualTo(ScriptType.Float));
            Assert.That(TypeOf(variableTypes, "b"), Is.EqualTo(ScriptType.Boolean));
            Assert.That(TypeOf(variableTypes, "s"), Is.EqualTo(ScriptType.String));
            Assert.That(TypeOf(variableTypes, "c"), Is.EqualTo(ScriptType.Boolean));
            Assert.That(TypeOf(variableTypes, "n"), Is.EqualTo(ScriptType.Integer));
            Assert.That(TypeOf(variableTypes, "t"), Is.EqualTo(ScriptType.Boolean));
        }

        [Test]
        public void InfersRegardlessOfTheOrderOfScripts()
        {
            var variableTypes = Infer(new[] { "a := b + 1", "b := c", "c := 2" });
            Assert.That(TypeOf(variableTypes, "a"), Is.EqualTo(ScriptType.Integer));
            Assert.That(TypeOf(variableTypes, "b"), Is.EqualTo(ScriptType.Integer));
        }

        [TestCase("x := 1; x := 0.5")]
        [TestCase("x := 0.5; x := 1")]
        [TestCase("x := 1; x += 0.5")]
        [TestCase("x := 1; x /= 2.0")]
        [TestCase("x := true ? 1 : 2.5")]
        [TestCase("x := 1 + 0.5")]
        public void WidensIntToFloat(string script)
        {
            Assert.That(TypeOf(Infer(new[] { script }), "x"), Is.EqualTo(ScriptType.Float));
        }

        [Test]
        public void WideningPropagatesToReaders()
        {
            var variableTypes = Infer(new[] { "y := x * 2", "x := 1", "x := 0.5" });
            Assert.That(TypeOf(variableTypes, "y"), Is.EqualTo(ScriptType.Float));
        }

        [Test]
        public void KeepsDeclaredTypes()
        {
            var declared = new Dictionary<string, ScriptType> { { "x", ScriptType.Float }, { "n", ScriptType.Integer } };
            var variableTypes = Infer(new[] { "x := 1; x += 2; y := n" }, null, declared);
            Assert.That(TypeOf(variableTypes, "x"), Is.EqualTo(ScriptType.Float));
            Assert.That(TypeOf(variableTypes, "y"), Is.EqualTo(ScriptType.Integer));

            Assert.That(
                ErrorOf(new[] { "n := 2.5" }, null, declared),
                Is.EqualTo("t.xml:1:6: cannot assign float to 'n' (int)"));
            Assert.That(
                ErrorOf(new[] { "n *= 0.5" }, null, declared),
                Is.EqualTo("t.xml:1:6: cannot apply float to 'n' (int)"));
            Assert.That(
                ErrorOf(new[] { "v := 1" }, null, new Dictionary<string, ScriptType> { { "v", ScriptType.Boolean } }),
                Is.EqualTo("t.xml:1:6: cannot assign int to 'v' (bool)"));
        }

        [TestCase("i < f && i == f && f != 1 && -f >= 0.5")]
        [TestCase("s == 'a' && s != t")]
        [TestCase("b == true && !b != b")]
        [TestCase("(b ? i : f) > 0 && (b ? s : t) == ''")]
        [TestCase("IsReady(x: i) || IsReady()")]
        public void AcceptsWellTypedConditions(string condition)
        {
            Assert.DoesNotThrow(() => Infer(new[] { "i := 1; f := 1.5; b := true; s := 'a'; t := 'b'" }, new[] { condition }));
        }

        [TestCase("i + 2", "t.xml:1:3: condition must be bool, got int")]
        [TestCase("s", "t.xml:1:1: condition must be bool, got string")]
        [TestCase("-b", "t.xml:1:1: cannot negate bool")]
        [TestCase("-s == ''", "t.xml:1:1: cannot negate string")]
        [TestCase("!i", "t.xml:1:1: '!' needs bool, got int")]
        [TestCase("s + 1 > 0", "t.xml:1:3: arithmetic on string and int")]
        [TestCase("i * b > 0", "t.xml:1:3: arithmetic on int and bool")]
        [TestCase("f % 2 > 0", "t.xml:1:3: '%' needs int operands")]
        [TestCase("i % 2.0 > 0", "t.xml:1:3: '%' needs int operands")]
        [TestCase("b < 1", "t.xml:1:3: cannot order bool and int")]
        [TestCase("s >= s", "t.xml:1:3: cannot order string and string")]
        [TestCase("i == b", "t.xml:1:3: cannot compare int with bool")]
        [TestCase("s != f", "t.xml:1:3: cannot compare string with float")]
        [TestCase("b && i", "t.xml:1:6: '&&' needs bool, got int")]
        [TestCase("s || b", "t.xml:1:1: '||' needs bool, got string")]
        [TestCase("(i ? b : b)", "t.xml:1:2: condition must be bool, got int")]
        [TestCase("(b ? i : s) == 1", "t.xml:1:2: branches have different types: int and string")]
        public void ReportsTypeErrorsInConditions(string condition, string expected)
        {
            Assert.That(ErrorOf(new[] { "i := 1; f := 1.5; b := true; s := 'a'" }, new[] { condition }), Is.EqualTo(expected));
        }

        static ScriptExpression CaseCondition(string variable, string caseValue)
        {
            var location = new Location("t.xml", 1, 1);
            return new ScriptBinaryExpression(location, ScriptBinaryOperator.Equal, new ScriptVariableExpression(location, variable), new ScriptCaseLiteralExpression(location, caseValue));
        }

        // Switch の case の値は、比べる相手の型で読む
        [TestCase("i", "-3")]
        [TestCase("f", "1.5")]
        [TestCase("f", "2")]
        [TestCase("b", "true")]
        [TestCase("s", "1")]
        [TestCase("s", "true")]
        public void ReadsCaseValuesAsTheTypeOfTheVariable(string variable, string caseValue)
        {
            var variableTypes = Infer(new[] { "i := 1; f := 1.5; b := true; s := 'a'" });
            Assert.DoesNotThrow(() => ScriptTypeChecker.Infer(new List<ScriptExpression> { CaseCondition(variable, caseValue) }, new List<List<ScriptStatement>>(), variableTypes, true));
        }

        [TestCase("i", "1.5", "t.xml:1:1: cannot read case '1.5' as int")]
        [TestCase("i", "a", "t.xml:1:1: cannot read case 'a' as int")]
        [TestCase("f", "a", "t.xml:1:1: cannot read case 'a' as float")]
        [TestCase("b", "1", "t.xml:1:1: cannot read case '1' as bool")]
        public void ReportsCaseValuesThatCannotBeRead(string variable, string caseValue, string expected)
        {
            var variableTypes = Infer(new[] { "i := 1; f := 1.5; b := true; s := 'a'" });
            var exception = Assert.Throws<KodamaBuildException>(() =>
                ScriptTypeChecker.Infer(new List<ScriptExpression> { CaseCondition(variable, caseValue) }, new List<List<ScriptStatement>>(), variableTypes, true));
            Assert.That(exception.Message, Is.EqualTo(expected));
        }

        [TestCase("n := 1; n := 'a'", "t.xml:1:14: cannot assign string to 'n' (int)")]
        [TestCase("b := true; b := 1.5", "t.xml:1:17: cannot assign float to 'b' (bool)")]
        [TestCase("b := true; b += 1", "t.xml:1:12: 'b' is bool, not a number")]
        [TestCase("s := 'a'; s += 'b'", "t.xml:1:11: 's' is string, not a number")]
        [TestCase("n := 1; n -= 'a'", "t.xml:1:14: cannot apply string to 'n' (int)")]
        [TestCase("f := 1.5; f *= true", "t.xml:1:16: cannot apply bool to 'f' (float)")]
        [TestCase("x := 1 + 'a'", "t.xml:1:8: arithmetic on int and string")]
        public void ReportsTypeErrorsInScripts(string script, string expected)
        {
            Assert.That(ErrorOf(new[] { script }), Is.EqualTo(expected));
        }

        [Test]
        public void ReportsVariablesNothingDefines()
        {
            const string hint = " (declare it with <Variable> if it is set from outside the tree)";
            Assert.That(ErrorOf(new string[0], new[] { "typo > 0" }), Is.EqualTo("t.xml:1:1: nothing defines 'typo'" + hint));
            Assert.That(ErrorOf(new[] { "x := 1; y := x + z" }), Is.EqualTo("t.xml:1:18: nothing defines 'z'" + hint));
            Assert.That(ErrorOf(new[] { "n += 1" }), Is.EqualTo("t.xml:1:1: nothing defines 'n'" + hint));
        }

        // 検査ツールは登録内容を知らないので、未登録の葉のポートが定義しているかもしれない変数を保留する
        [Test]
        public void LeavesUndefinedVariablesWhenNotFinal()
        {
            var variableTypes = Infer(new[] { "y := u + 1; n += 1; b := !w" }, new[] { "u > 0 && w || v == 'a'" }, null, false);
            Assert.That(variableTypes.ContainsKey("y"), Is.False);
            Assert.That(variableTypes.ContainsKey("n"), Is.False);
            Assert.That(TypeOf(variableTypes, "b"), Is.EqualTo(ScriptType.Boolean));

            Assert.That(
                ErrorOf(new[] { "s := 'a'" }, new[] { "u > s" }, null, false),
                Is.EqualTo("t.xml:1:3: cannot order unknown and string"));
        }
    }
}
