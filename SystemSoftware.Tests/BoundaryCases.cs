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

            yield return Case("B023_JumpToAssemblerLabel",
                new[] { "P START 100", "M MACRO DEST=DONE", "JMP $DEST", "MEND", "M", "DONE: ADD 1 2", "END" },
                new[] { "P START 100", "JMP DONE", "DONE: ADD 1 2", "END" },
                macros: "M=1", issue: 3);

            yield return Case("B024_JumpToMacroLabelFromParameter",
                new[] { "P START 100", "M MACRO DEST=", "JMP $DEST", "MEND", "M DEST=%NO", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Макрометка %NO недопустима в JMP", steps: 5, macros: "M=1", issue: 3);

            yield return Case("B025_JumpToMacroLabelFromVariable",
                new[] { "P START 100", "VAR TARGET %GO", "JMP $TARGET", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Макрометка %GO недопустима в JMP", steps: 3, variables: "TARGET=%GO", issue: 3);

            yield return Case("B026_QuotedMacroLabelAndOperator",
                new[] { "P START 100", "M MACRO TEXT=C'%GO == $X'", "IF $TEXT==C'%GO == $X'", "BYTE $TEXT", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'%GO == $X'", "END" },
                macros: "M=3", issue: 1);

            yield return Case("B027_BareRightOperandWithoutCall",
                new[] { "P START 100", "M MACRO", "IF 1!=ABC", "ENDIF", "MEND", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд IF: ABC", steps: 3, macros: "M=0", issue: 1);

            yield return Case("B028_InvalidAifOperandFromVariable",
                new[] { "P START 100", "VAR VALUE ABC", "M MACRO", "AIF $VALUE!=1 %T", "%T ADD 1 1", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Недопустимый операнд AIF: ABC", steps: 7, variables: "VALUE=ABC", macros: "M=2", issue: 1);

            yield return Case("B029_Int32Endpoints",
                new[] { "P START 100", "M MACRO V=-2147483648", "IF $V<+2147483647", "WORD $V", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "WORD -2147483648", "END" },
                macros: "M=3", issue: 6);

            yield return Case("B030_Int32UnderflowInParameter",
                new[] { "P START 100", "M MACRO V=", "IF 1!=$V", "WORD $V", "ENDIF", "MEND", "M V=-2147483649", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Число вне диапазона Int32: -2147483649", steps: 7, macros: "M=3", issue: 6);

            yield return Case("B031_Int32OverflowInAifVariable",
                new[] { "P START 100", "VAR V 2147483648", "M MACRO", "AIF $V==1 %T", "%T ADD 1 1", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Число вне диапазона Int32: 2147483648", steps: 7, variables: "V=2147483648", macros: "M=2", issue: 6);

            yield return Case("B032_ValidMacroJumps",
                new[] { "P START 100", "M MACRO", "AIF 1==1 %T", "ADD 1 1", "%T AGO %OUT", "ADD 2 2", "%OUT BYTE C'%T'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'%T'", "END" },
                macros: "M=5", issue: 3);

            yield return Case("B033_ByteSuffixAfterArgument",
                new[] { "P START 100", "M MACRO S=", "BYTE $S 1", "MEND", "M S=C'Hello world'", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Лишние символы после закрывающей кавычки", steps: 5, macros: "M=1");

            yield return Case("B034_ByteSuffixAfterDefault",
                new[] { "P START 100", "M MACRO S=\"a b\"", "%T BYTE $S XYZ", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Лишние символы после закрывающей кавычки", steps: 5, macros: "M=1");

            yield return Case("B035_ByteSuffixAfterVariable",
                new[] { "P START 100", "VAR S C''", "L: BYTE $S XYZ", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Лишние символы после закрывающей кавычки", steps: 3, variables: "S=C''");

            yield return Case("B036_ByteSuffixAfterSet",
                new[] { "P START 100", "VAR S", "SET S C'it''s ok'", "BYTE $S 1", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Лишние символы после закрывающей кавычки", steps: 4, variables: "S=C'it''s ok'");

            yield return Case("B037_IfAsAddOperand",
                new[] { "P START 100", "ADD IF C'abc'==1", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Лишние символы после закрывающей кавычки", steps: 2);

            yield return Case("B038_AifAsLabelledAddOperand",
                new[] { "P START 100", "M MACRO", "%T ADD AIF \"abc\"!=1", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Лишние символы после закрывающей кавычки", steps: 3, macros: "M=0");

            yield return Case("B039_LabelledStringConditions",
                new[] { "P START 100", "M MACRO S=C'a b'", "%T: IF C'a b'==$S", "%U AIF C'x'!=$S %OUT", "WORD 0", "%OUT BYTE $S", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'a b'", "END" },
                macros: "M=5");

            yield return Case("B040_ByteSuffixInsideQuotes",
                new[] { "P START 100", "M MACRO S=", "BYTE $S", "MEND", "M S=C'Hello world 1'", "M S=\"IF == AIF\"", "END" },
                new[] { "P START 100", "BYTE C'Hello world 1'", "BYTE \"IF == AIF\"", "END" },
                macros: "M=1");
        }
    }
}
