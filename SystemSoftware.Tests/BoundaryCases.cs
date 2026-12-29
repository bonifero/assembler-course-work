using System.Collections.Generic;
using NUnit.Framework;

namespace SystemSoftware.Tests
{
    public partial class MacroProcessorTests
    {
        private static IEnumerable<TestCaseData> BoundaryCases()
        {
            yield return Case("B001_ByteSeparateSuffix",
                new[] { "P START 100", "BYTE C'abc' xyz", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Лишние символы после закрывающей кавычки", steps: 2);

            yield return Case("B002_ByteAdjacentLiteral",
                new[] { "P START 100", "BYTE C'abc'X'05'", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Лишние символы после закрывающей кавычки", steps: 2);

            yield return Case("B003_LabelEscapedSuffix",
                new[] { "P START 100", "L: BYTE C'it''s working'123", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Лишние символы после закрывающей кавычки", steps: 2);

            yield return Case("B004_DoubleQuoteSuffix",
                new[] { "P START 100", "BYTE \"ok\"junk", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Лишние символы после закрывающей кавычки", steps: 2);

            yield return Case("B005_DefaultSuffix",
                new[] { "P START 100", "M MACRO MSG=C'hello world'xyz", "BYTE $MSG", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Лишние символы после закрывающей кавычки", steps: 2);

            yield return Case("B006_ActualDoubleQuoteSuffix",
                new[] { "P START 100", "M MACRO MSG=", "BYTE $MSG", "MEND", "M MSG=\"ab cd\"extra", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Лишние символы после закрывающей кавычки", steps: 5, macros: "M=1");

            yield return Case("B007_MissingKeySeparator",
                new[] { "P START 100", "M MACRO MSG= N=0", "BYTE $MSG", "MEND", "M MSG=C'ab cd'N=7", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Лишние символы после закрывающей кавычки", steps: 5, macros: "M=1");

            yield return Case("B008_LabelAttachedSuffix",
                new[] { "P START 100", "M MACRO", "%T BYTE C'ab'xxx", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Лишние символы после закрывающей кавычки", steps: 3, macros: "M=0");

            yield return Case("B009_LabelSeparateSuffix",
                new[] { "P START 100", "M MACRO", "%T BYTE C'ab'  xyz", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Лишние символы после закрывающей кавычки", steps: 3, macros: "M=0");

            yield return Case("B010_AddSuffix",
                new[] { "P START 100", "ADD C'Z'bad R1", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Лишние символы после закрывающей кавычки", steps: 2);

            yield return Case("B011_EmptyStringSuffix",
                new[] { "P START 100", "BYTE C''abc", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Лишние символы после закрывающей кавычки", steps: 2);

            yield return Case("B012_BlankBeforeInvalidCall",
                new[] { "P START 100", "M MACRO MSG=", "BYTE $MSG", "MEND", "", "M MSG=C'it''s OK'xyz", "END" },
                new[] { "P START 100" },
                error: "Строка 6. Лишние символы после закрывающей кавычки", steps: 5, macros: "M=1");

            yield return Case("B013_VariableSuffix",
                new[] { "P START 100", "VAR A C'abc'xyz", "BYTE $A", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Лишние символы после закрывающей кавычки", steps: 2);

            yield return Case("B014_ActualComparisonSuffix",
                new[] { "P START 100", "M MACRO MSG=", "BYTE $MSG", "MEND", "M MSG=C'x'==3", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Лишние символы после закрывающей кавычки", steps: 5, macros: "M=1");

            yield return Case("B015_ByteComparisonSuffix",
                new[] { "P START 100", "BYTE C'x'==3", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Лишние символы после закрывающей кавычки", steps: 2);

            yield return Case("B016_TrailingWhitespace",
                new[] { "P START 100", "BYTE C'abc'\t   ", "END" },
                new[] { "P START 100", "BYTE C'abc'", "END" });

            yield return Case("B017_LabelEscapedApostrophe",
                new[] { "P START 100", "L: BYTE C'it''s  fine!'", "END" },
                new[] { "P START 100", "L: BYTE C'it''s  fine!'", "END" });

            yield return Case("B018_DoubleQuoteEscape",
                new[] { "P START 100", "BYTE \"He said \"\"Hi\"\"\"", "END" },
                new[] { "P START 100", "BYTE \"He said \"\"Hi\"\"\"", "END" });

            yield return Case("B019_TabBetweenKeys",
                new[] { "P START 100", "M MACRO MSG=C'abc' N=0", "BYTE $MSG", "WORD $N", "MEND", "M MSG=C'a''b  c=d'\tN=8", "M", "END" },
                new[] { "P START 100", "BYTE C'a''b  c=d'", "WORD 8", "BYTE C'abc'", "WORD 0", "END" },
                macros: "M=2");

            yield return Case("B020_FinalApostrophe",
                new[] { "P START 100", "M MACRO MSG=", "BYTE $MSG", "MEND", "M MSG=C'hi'''", "END" },
                new[] { "P START 100", "BYTE C'hi'''", "END" },
                macros: "M=1");

            yield return Case("B021_EmptyValue",
                new[] { "P START 100", "M MACRO MSG=", "BYTE $MSG", "MEND", "M MSG=C''", "END" },
                new[] { "P START 100", "BYTE C''", "END" },
                macros: "M=1");

            yield return Case("B022_LabelledByte",
                new[] { "P START 100", "M MACRO", "%T BYTE C'a b'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'a b'", "END" },
                macros: "M=1");
        }
    }
}
