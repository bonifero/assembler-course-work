using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SystemSoftware.Tests
{
    public partial class MacroProcessorTests
    {
        private static IEnumerable<TestCaseData> ControlCases()
        {
            yield return Case("C001_ByteMacroLabelWithSpaces",
                new[] { "P START 100", "M MACRO", "%T BYTE C'Hello World'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'Hello World'", "END" },
                macros: "M=1");

            yield return Case("C002_ByteMacroLabelSingleWord",
                new[] { "P START 100", "M MACRO", "%T BYTE C'Hello'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'Hello'", "END" },
                macros: "M=1");

            yield return Case("C003_AgoSkipsAddBeforeByte",
                new[] { "P START 100", "M MACRO", "AGO %T", "ADD R1 R2", "%T BYTE C'Ab cD'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'Ab cD'", "END" },
                macros: "M=3");

            yield return Case("C004_ByteMixedCase",
                new[] { "P START 100", "BYTE C'aBc'", "END" },
                new[] { "P START 100", "BYTE C'aBc'", "END" });

            yield return Case("C005_ByteAssemblerLabel",
                new[] { "P START 100", "L: BYTE C'aBc 123'", "END" },
                new[] { "P START 100", "L: BYTE C'aBc 123'", "END" });

            yield return Case("C006_JumpToMacroLabel",
                new[] { "P START 100", "M MACRO", "JMP %T", "%T ADD R1 R2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Макрометка %T недопустима в JMP", steps: 3, macros: "M=0", issue: 3);

            yield return Case("C007_JumpToUnknownMacroLabel",
                new[] { "P START 100", "M MACRO", "JMP %MISSING", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Макрометка %MISSING недопустима в JMP", steps: 3, macros: "M=0", issue: 3);

            yield return Case("C008_AifBareEqualNames",
                new[] { "P START 100", "M MACRO", "AIF BANANA==BANANA %YES", "ADD 1 1", "%YES ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд AIF: BANANA", steps: 3, macros: "M=0", issue: 1);

            yield return Case("C009_IfEqualNumbers",
                new[] { "P START 100", "M MACRO", "IF 1==1", "ADD 1 1", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 1", "END" },
                macros: "M=3");

            yield return Case("C010_IfSingleEquals",
                new[] { "P START 100", "M MACRO", "IF 1=1", "ADD 1 1", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Неверное условие IF", steps: 3, macros: "M=0");

            yield return Case("C011_IfAngleBrackets",
                new[] { "P START 100", "M MACRO", "IF 1<>2", "ADD 1 1", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Неверное условие IF", steps: 3, macros: "M=0");

            yield return Case("C012_IfSkipsUndefinedReference",
                new[] { "P START 100", "M MACRO", "IF 1==2", "ADD $MISSING 1", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "END" },
                macros: "M=3");

            yield return Case("C013_IfBareNamesCase",
                new[] { "P START 100", "M MACRO", "IF x==X", "ADD 1 2", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд IF: X", steps: 3, macros: "M=0", issue: 1);

            yield return Case("C014_SetShadowsGlobal",
                new[] { "P START 100", "VAR X 1", "M MACRO X=5", "SET X 8", "ADD $X 0", "MEND", "M", "ADD $X 0", "END" },
                new[] { "P START 100", "ADD 8 0", "ADD 1 0", "END" },
                variables: "X=1", macros: "M=2");

            yield return Case("C015_SetLocalParameter",
                new[] { "P START 100", "M MACRO X=1", "SET X 9", "ADD $X 0", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 9 0", "END" },
                macros: "M=2");

            yield return Case("C016_RepeatMacroDeclaringGlobal",
                new[] { "P START 100", "M MACRO", "VAR X 1", "ADD $X 0", "MEND", "M", "M", "END" },
                new[] { "P START 100", "ADD 1 0" },
                error: "Строка 3. Имя уже занято X", steps: 7, variables: "X=1", macros: "M=2");

            yield return Case("C017_ErrorKeepsPartialOutput",
                new[] { "P START 100", "VAR X 0", "M MACRO", "INC X", "ADD $X 1", "ADD $Y 1", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 1" },
                error: "Строка 6. Не задано значение $Y", steps: 8, variables: "X=1", macros: "M=3");

            yield return Case("C018_IncrementGlobal",
                new[] { "P START 100", "VAR X 0", "INC X", "ADD $X R1", "END" },
                new[] { "P START 100", "ADD 1 R1", "END" },
                variables: "X=1");

            yield return Case("C019_UnderscoreInVariable",
                new[] { "P START 100", "VAR X_Y 7", "ADD $X_Y 1", "END" },
                new[] { "P START 100", "ADD 7 1", "END" },
                variables: "X_Y=7");

            yield return Case("C020_CommaInsideValue",
                new[] { "P START 100", "M MACRO A=3", "ADD $A $A", "MEND", "M A=7,8", "END" },
                new[] { "P START 100", "ADD 7,8 7,8", "END" },
                macros: "M=1");

            yield return Case("C021_SemicolonInsideValue",
                new[] { "P START 100", "M MACRO A=3", "ADD $A $A", "MEND", "M A=7;hello", "END" },
                new[] { "P START 100", "ADD 7;HELLO 7;HELLO", "END" },
                macros: "M=1");

            yield return Case("C022_KeywordAsValue",
                new[] { "P START 100", "M MACRO A=3", "ADD $A $A", "MEND", "M A=MACRO", "END" },
                new[] { "P START 100", "ADD MACRO MACRO", "END" },
                macros: "M=1");

            yield return Case("C023_IfOverflowLeadingZero",
                new[] { "P START 100", "M MACRO", "IF 2147483648==02147483648", "ADD 1 1", "ELSE", "ADD 2 2", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Число вне диапазона Int32: 2147483648", steps: 3, macros: "M=0", issue: 6);

            yield return Case("C024_IfOverflowGreater",
                new[] { "P START 100", "M MACRO", "IF 2147483648>0", "ADD 1 1", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Число вне диапазона Int32: 2147483648", steps: 3, macros: "M=0", issue: 6);

            yield return Case("C025_InfiniteAifLimit",
                new[] { "P START 100", "M MACRO", "%X ADD 1 2", "AIF 1==1 %X", "MEND", "M", "END" },
                new[] { "P START 100" }.Concat(Enumerable.Repeat("ADD 1 2", 10001)).ToArray(),
                error: "Строка 4. Превышен предел переходов AIF/AGO", steps: 6, macros: "M=2");

            yield return Case("C026_FiniteLoopExceedsLimit",
                new[] { "P START 100", "VAR I 0", "M MACRO", "%T INC I", "AIF $I<10002 %T", "ADD $I 1", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Превышен предел переходов AIF/AGO", steps: 8, variables: "I=10001", macros: "M=3");

            yield return Case("C027_UnknownSecondParameter",
                new[] { "P START 100", "M MACRO A=3", "ADD $A 0", "MEND", "M A=7, B=9", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Неизвестный параметр B", steps: 5, macros: "M=1");

            yield return Case("C028_CommaJoinedKeys",
                new[] { "P START 100", "M MACRO A=3", "ADD $A 0", "MEND", "M A=7,A=9", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Ожидается ИМЯ=значение, получено A=7,A=9", steps: 5, macros: "M=1");

            yield return Case("C029_CommaInFirstOperand",
                new[] { "P START 100", "M MACRO A=3", "ADD $A 0", "MEND", "M A=7,9", "END" },
                new[] { "P START 100", "ADD 7,9 0", "END" },
                macros: "M=1");

            yield return Case("C030_EmptyReference",
                new[] { "P START 100", "M MACRO A=3", "ADD $A 0", "MEND", "M A=$", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Неверное имя после $", steps: 5, macros: "M=1");

            yield return Case("C031_DefaultReferencesMissingGlobal",
                new[] { "P START 100", "M MACRO A=1 B=$A", "ADD $B $A", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Не задано значение $A", steps: 5, macros: "M=1");

            yield return Case("C032_DefaultUsesGlobalDespiteOverride",
                new[] { "P START 100", "VAR A 9", "M MACRO A=1 B=$A", "ADD $B $A", "MEND", "M A=7", "END" },
                new[] { "P START 100", "ADD 9 7", "END" },
                variables: "A=9", macros: "M=1");

            yield return Case("C033_NestedFalseInner",
                new[] { "P START 100", "M MACRO", "IF 1==1", "IF 2==3", "ADD 1 1", "ELSE", "ADD 2 2", "ENDIF", "ELSE", "ADD 3 3", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 2 2", "END" },
                macros: "M=9");

            yield return Case("C034_AgoIntoElse",
                new[] { "P START 100", "M MACRO", "IF 1==1", "AGO %S", "ELSE", "%S ADD 1 1", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Недоступная отметка %S", steps: 8, macros: "M=5");

            yield return Case("C035_NestedSkippedOuter",
                new[] { "P START 100", "M MACRO", "IF 0==1", "IF 2==2", "ADD 1 1", "ENDIF", "ELSE", "ADD 2 2", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 2 2", "END" },
                macros: "M=7");

            yield return Case("C036_AgoIntoClosedBlock",
                new[] { "P START 100", "M MACRO", "IF 1==1", "%T ADD 1 2", "ENDIF", "AGO %T", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 6. Недоступная отметка %T", steps: 7, macros: "M=4");

            yield return Case("C037_LabelOnIf",
                new[] { "P START 100", "M MACRO", "%T IF 1==1", "ADD 1 2", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 2", "END" },
                macros: "M=3");

            yield return Case("C038_ByteLabelWithColon",
                new[] { "P START 100", "M MACRO", "%T: BYTE C'Hello World'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'Hello World'", "END" },
                macros: "M=1");

            yield return Case("C039_AgoToByte",
                new[] { "P START 100", "M MACRO", "AGO %T", "%T BYTE C'AB CD'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'AB CD'", "END" },
                macros: "M=2");

            yield return Case("C040_IfLabelledByte",
                new[] { "P START 100", "M MACRO", "IF 1==1", "%T BYTE C'AB CD'", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'AB CD'", "END" },
                macros: "M=3");

            yield return Case("C041_RepeatedLabelledByte",
                new[] { "P START 100", "M MACRO", "%T BYTE C'AB CD'", "MEND", "M", "M", "END" },
                new[] { "P START 100", "BYTE C'AB CD'", "BYTE C'AB CD'", "END" },
                macros: "M=1");

            yield return Case("C042_MacroAndDirectByte",
                new[] { "P START 100", "M MACRO", "%T BYTE C'AB CD'", "MEND", "M", "BYTE C'AB CD'", "END" },
                new[] { "P START 100", "BYTE C'AB CD'", "BYTE C'AB CD'", "END" },
                macros: "M=1");

            yield return Case("C043_AifNameWithoutDollar",
                new[] { "P START 100", "VAR X 5", "M MACRO", "AIF X==5 %T", "ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Недопустимый операнд AIF: X", steps: 4, variables: "X=5", macros: "M=0", issue: 1);

            yield return Case("C044_AifGlobalReference",
                new[] { "P START 100", "VAR X 5", "M MACRO", "AIF $X==5 %T", "ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 2 2", "END" },
                variables: "X=5", macros: "M=3");

            yield return Case("C045_DuplicateElse",
                new[] { "P START 100", "M MACRO", "IF 1==1", "ADD 1 1", "ELSE", "ADD 2 2", "ELSE", "ADD 3 3", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 7. ELSE без соответствующего IF", steps: 7, macros: "M=4");

            yield return Case("C046_NestedTrueInner",
                new[] { "P START 100", "M MACRO", "IF 1==1", "IF 1==1", "ADD 1 1", "ELSE", "ADD 2 2", "ENDIF", "ELSE", "ADD 3 3", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 1", "END" },
                macros: "M=9");

            yield return Case("C047_DuplicateMacroLabel",
                new[] { "P START 100", "M MACRO", "%T ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Повтор отметки %T", steps: 4, macros: "M=1");

            yield return Case("C048_RepeatedCallsIncrementGlobal",
                new[] { "P START 100", "VAR G 1", "M MACRO", "ADD $G 0", "INC G", "MEND", "M", "M", "END" },
                new[] { "P START 100", "ADD 1 0", "ADD 2 0", "END" },
                variables: "G=3", macros: "M=2");

            yield return Case("C049_RepeatedGlobalDeclaration",
                new[] { "P START 100", "M MACRO", "VAR X 0", "INC X", "ADD $X 0", "MEND", "M", "M", "END" },
                new[] { "P START 100", "ADD 1 0" },
                error: "Строка 3. Имя уже занято X", steps: 8, variables: "X=1", macros: "M=3");

            yield return Case("C050_MacroAndAssemblerLabelSameName",
                new[] { "P START 100", "M MACRO X=3", "ADD $X 0", "MEND", "M: ADD R1 R2", "M", "END" },
                new[] { "P START 100", "M: ADD R1 R2", "ADD 3 0", "END" },
                macros: "M=1");

            yield return Case("C051_JumpToForwardMacroLabel",
                new[] { "P START 100", "M MACRO", "JMP %GO", "%GO ADD 1 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Макрометка %GO недопустима в JMP", steps: 3, macros: "M=0", issue: 3);

            yield return Case("C052_MissingEndifBeforeMend",
                new[] { "P START 100", "M MACRO", "IF 1==1", "ADD 1 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Отсутствует ENDIF", steps: 5, macros: "M=2");

            yield return Case("C053_AifBareGreater",
                new[] { "P START 100", "M MACRO", "AIF ABC>ABC %T", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд AIF: ABC", steps: 3, macros: "M=0", issue: 1);

            yield return Case("C054_AifBareNamesEqual",
                new[] { "P START 100", "M MACRO", "AIF ABC==ABC %T", "ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд AIF: ABC", steps: 3, macros: "M=0", issue: 1);

            yield return Case("C055_AifSingleEquals",
                new[] { "P START 100", "M MACRO", "AIF 1=1 %T", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Неверное условие AIF", steps: 3, macros: "M=0");

            yield return Case("C056_ByteCaseDifference",
                new[] { "P START 100", "BYTE C'a b'", "BYTE C'A B'", "END" },
                new[] { "P START 100", "BYTE C'a b'", "BYTE C'A B'", "END" });

            yield return Case("C057_AssemblerOperandsPassThrough",
                new[] { "P START 100", "LOADR1 1 2 3", "SAVER1 1 2 3 4", "RESB", "RESW -1", "BYTE", "WORD", "END" },
                new[] { "P START 100", "LOADR1 1 2 3", "SAVER1 1 2 3 4", "RESB", "RESW -1", "BYTE", "WORD", "END" });

            yield return Case("C058_VariableBeforeDeclaration",
                new[] { "P START 100", "ADD $X $X", "VAR X 1", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Не задано значение $X", steps: 2);

            yield return Case("C059_IncrementUnknown",
                new[] { "P START 100", "M MACRO", "INC X", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Не объявлена переменная X", steps: 5, macros: "M=1");

            yield return Case("C060_MissingAifTargetEvenWhenFalse",
                new[] { "P START 100", "M MACRO", "AIF 1==2 %BAD", "ADD 1 1", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Отметка не найдена %BAD", steps: 5, macros: "M=2");

            yield return Case("C061_RepeatIfMacro",
                new[] { "P START 100", "M MACRO", "IF 1==1", "ADD R1 R2", "ENDIF", "MEND", "M", "M", "END" },
                new[] { "P START 100", "ADD R1 R2", "ADD R1 R2", "END" },
                macros: "M=3");

            yield return Case("C062_IncrementShadowsGlobal",
                new[] { "P START 100", "VAR X 1", "M MACRO X=5", "INC X", "ADD $X 0", "MEND", "M", "ADD $X 0", "END" },
                new[] { "P START 100", "ADD 6 0", "ADD 1 0", "END" },
                variables: "X=1", macros: "M=2");

            yield return Case("C063_UnclosedIfWithoutCall",
                new[] { "P START 100", "M MACRO", "IF 1==1", "MEND", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Отсутствует ENDIF", steps: 4, macros: "M=1");

            yield return Case("C064_SetUnknownVariable",
                new[] { "P START 100", "M MACRO", "SET X 1", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Не объявлена переменная X", steps: 5, macros: "M=1");

            yield return Case("C065_SetOverridesDefault",
                new[] { "P START 100", "M MACRO X=5", "SET X 1", "ADD $X 0", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 0", "END" },
                macros: "M=2");

            yield return Case("C066_SemicolonAsArgument",
                new[] { "P START 100", "VAR X 5", "M MACRO", "ADD $X 1", "MEND", "M ;test", "END" },
                new[] { "P START 100" },
                error: "Строка 6. Ожидается ИМЯ=значение, получено ;TEST", steps: 6, variables: "X=5", macros: "M=1");

            yield return Case("C067_InstructionAfterEnd",
                new[] { "P START 100", "M MACRO A=1", "ADD $A 1", "MEND", "M A=7", "END", "M", "END" },
                new[] { "P START 100", "ADD 7 1", "END" },
                error: "Строка 7. После END обнаружена команда", steps: 7, macros: "M=1");

            yield return Case("C068_SameLabelDifferentMacros",
                new[] { "P START 100", "M MACRO", "%T ADD 1 1", "MEND", "N MACRO", "%T ADD 2 2", "MEND", "M", "N", "END" },
                new[] { "P START 100", "ADD 1 1", "ADD 2 2", "END" },
                macros: "M=1 N=1");

            yield return Case("C069_CrossMacroAgo",
                new[] { "P START 100", "M MACRO", "%T ADD 1 1", "MEND", "N MACRO", "AGO %T", "MEND", "M", "N", "END" },
                new[] { "P START 100" },
                error: "Строка 6. Отметка не найдена %T", steps: 7, macros: "M=1 N=1");

            yield return Case("C070_DuplicateMacro",
                new[] { "P START 100", "M MACRO", "ADD R1 R2", "MEND", "M MACRO", "ADD R3 R4", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Недопустимое или повторное имя макроса", steps: 5, macros: "M=1");

            yield return Case("C071_VariableNameCaseCollision",
                new[] { "P START 100", "VAR ABC 10", "VAR Abc 20", "ADD $ABC 0", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Имя уже занято ABC", steps: 3, variables: "ABC=10");

            yield return Case("C072_LoopAtJumpLimit",
                new[] { "P START 100", "VAR X 0", "M MACRO", "%T INC X", "AIF $X<10001 %T", "ADD $X 1", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 10001 1", "END" },
                variables: "X=10001", macros: "M=3");

            yield return Case("C073_CommaAfterFirstValue",
                new[] { "P START 100", "M MACRO A=1 B=2", "ADD $A $B", "MEND", "M A=7, B=9", "END" },
                new[] { "P START 100", "ADD 7, 9", "END" },
                macros: "M=1");

            yield return Case("C074_ReorderedKeys",
                new[] { "P START 100", "M MACRO A=1 B=2", "ADD $A $B", "MEND", "M B=9 A=7", "END" },
                new[] { "P START 100", "ADD 7 9", "END" },
                macros: "M=1");

            yield return Case("C075_IfTrailingCommaEquality",
                new[] { "P START 100", "M MACRO X=1", "IF $X==1", "ADD 1 1", "ELSE", "ADD 2 2", "ENDIF", "MEND", "M X=1,", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд IF: 1,", steps: 9, macros: "M=5", issue: 1);

            yield return Case("C076_IfTrailingCommaGreater",
                new[] { "P START 100", "M MACRO X=1", "IF $X>0", "ADD 1 1", "ELSE", "ADD 2 2", "ENDIF", "MEND", "M X=1,", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд IF: 1,", steps: 9, macros: "M=5", issue: 1);

            yield return Case("C077_IfGlobalVariable",
                new[] { "P START 100", "VAR X 1", "M MACRO", "IF $X==1", "ADD 1 1", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 1", "END" },
                variables: "X=1", macros: "M=3");

            yield return Case("C078_AifMissingGlobal",
                new[] { "P START 100", "M MACRO", "AIF $ABC==$ABC %T", "ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Не задано значение $ABC", steps: 7, macros: "M=3");

            yield return Case("C079_IfTrueElseSkipped",
                new[] { "P START 100", "M MACRO", "IF 1==1", "ADD 1 1", "ELSE", "ADD 2 2", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 1", "END" },
                macros: "M=5");

            yield return Case("C080_AifLeadingZero",
                new[] { "P START 100", "M MACRO", "AIF 001==1 %T", "ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 2 2", "END" },
                macros: "M=3");

            yield return Case("C081_AifOverflowLeadingZero",
                new[] { "P START 100", "M MACRO", "AIF 2147483648==02147483648 %T", "ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Число вне диапазона Int32: 2147483648", steps: 3, macros: "M=0", issue: 6);

            yield return Case("C082_RegisterArguments",
                new[] { "P START 100", "M MACRO A=1", "ADD $A 1", "MEND", "M A=R1", "M A=R2", "END" },
                new[] { "P START 100", "ADD R1 1", "ADD R2 1", "END" },
                macros: "M=1");

            yield return Case("C083_ExpressionAsArgument",
                new[] { "P START 100", "M MACRO A=1", "ADD $A 1", "MEND", "M A=3+4", "END" },
                new[] { "P START 100", "ADD 3+4 1", "END" },
                macros: "M=1");

            yield return Case("C084_EmbeddedDollar",
                new[] { "P START 100", "M MACRO A=1", "ADD $A 1", "MEND", "M A=R1$UNDEF", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Ссылка $UNDEF должна быть отдельным операндом", steps: 5, macros: "M=1", issue: 2);

            yield return Case("C085_MacroLabelAsValue",
                new[] { "P START 100", "M MACRO A=1", "ADD $A 1", "MEND", "M A=%T", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Макрометка %T недопустима в ADD", steps: 5, macros: "M=1", issue: 3);

            yield return Case("C086_LoopUntilFour",
                new[] { "P START 100", "VAR X 1", "M MACRO", "%T ADD $X 1", "INC X", "AIF $X<4 %T", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 1", "ADD 2 1", "ADD 3 1", "END" },
                variables: "X=4", macros: "M=3");

            yield return Case("C087_JumpToEarlierMacroLabel",
                new[] { "P START 100", "M MACRO", "%T ADD R1 R2", "JMP %T", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Макрометка %T недопустима в JMP", steps: 4, macros: "M=1", issue: 3);

            yield return Case("C088_ByteLabelNoColon",
                new[] { "P START 100", "M MACRO", "%T BYTE C'AB CD'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'AB CD'", "END" },
                macros: "M=1");

            yield return Case("C089_ByteLabelColon",
                new[] { "P START 100", "M MACRO", "%T: BYTE C'AB CD'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'AB CD'", "END" },
                macros: "M=1");

            yield return Case("C090_LabelledCompactByte",
                new[] { "P START 100", "M MACRO", "%T BYTE C'ABCD'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'ABCD'", "END" },
                macros: "M=1");

            yield return Case("C091_MendWithComment",
                new[] { "P START 100", "M MACRO", "ADD 1 2", "MEND ; test", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Неверное число операндов MEND", steps: 4, macros: "M=1");

            yield return Case("C092_RepeatLoad",
                new[] { "P START 100", "M MACRO", "LOADR1", "MEND", "M", "M", "END" },
                new[] { "P START 100", "LOADR1", "LOADR1", "END" },
                macros: "M=1");

            yield return Case("C093_OverrideThenDefault",
                new[] { "P START 100", "M MACRO X=1", "IF $X==1", "ADD 1 2", "ENDIF", "MEND", "M X=2", "M", "END" },
                new[] { "P START 100", "ADD 1 2", "END" },
                macros: "M=3");

            yield return Case("C094_MissingRequiredKey",
                new[] { "P START 100", "M MACRO A= B=2", "ADD $A $B", "MEND", "M B=7", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Пропущен обязательный параметр A", steps: 5, macros: "M=1");

            yield return Case("C095_DuplicateKey",
                new[] { "P START 100", "M MACRO A=1", "ADD $A 2", "MEND", "M A=2 A=3", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Повтор параметра A", steps: 5, macros: "M=1");

            yield return Case("C096_DuplicateKeyCase",
                new[] { "P START 100", "M MACRO A=1", "ADD $A 2", "MEND", "M A=2 a=3", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Повтор параметра A", steps: 5, macros: "M=1");

            yield return Case("C097_EmptyBody",
                new[] { "P START 100", "M MACRO", "MEND", "M", "END" },
                new[] { "P START 100", "END" },
                macros: "M=0");

            yield return Case("C098_SetGlobalFromMacro",
                new[] { "P START 100", "VAR X 1", "M MACRO", "SET X 9", "ADD $X 0", "MEND", "M", "ADD $X 0", "END" },
                new[] { "P START 100", "ADD 9 0", "ADD 9 0", "END" },
                variables: "X=9", macros: "M=2");

            yield return Case("C099_LabelledByteLowercase",
                new[] { "P START 100", "M MACRO", "%T BYTE C'a b'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'a b'", "END" },
                macros: "M=1");

            yield return Case("C100_IfNameWithoutDollar",
                new[] { "P START 100", "VAR X 1", "M MACRO", "IF X==1", "ADD 1 1", "ELSE", "ADD 2 2", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Недопустимый операнд IF: X", steps: 4, variables: "X=1", macros: "M=0", issue: 1);

            yield return Case("C101_RepeatIfElse",
                new[] { "P START 100", "M MACRO", "IF 1==1", "ADD 1 1", "ELSE", "ADD 2 2", "ENDIF", "MEND", "M", "M", "END" },
                new[] { "P START 100", "ADD 1 1", "ADD 1 1", "END" },
                macros: "M=5");

            yield return Case("C102_AifUnevaluatedSum",
                new[] { "P START 100", "M MACRO", "AIF 1+1==2 %T", "ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд AIF: 1+1", steps: 3, macros: "M=0", issue: 1);

            yield return Case("C103_AifSumGreater",
                new[] { "P START 100", "M MACRO", "AIF 1+1>2 %T", "ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд AIF: 1+1", steps: 3, macros: "M=0", issue: 1);

            yield return Case("C104_DefinitionBeforeCall",
                new[] { "P START 100", "M1 MACRO", "ADD R1 R2", "MEND", "M1", "END" },
                new[] { "P START 100", "ADD R1 R2", "END" },
                macros: "M1=1");

            yield return Case("C105_CallBeforeDefinition",
                new[] { "P START 100", "M1", "M1 MACRO", "ADD R1 R2", "MEND", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Макрос должен быть описан до вызова M1", steps: 2);

            yield return Case("C106_TwoCalls",
                new[] { "P START 100", "M1 MACRO", "ADD R1 R2", "MEND", "M1", "M1", "END" },
                new[] { "P START 100", "ADD R1 R2", "ADD R1 R2", "END" },
                macros: "M1=1");

            yield return Case("C107_UnusedDefinition",
                new[] { "P START 100", "M1 MACRO", "ADD R1 R2", "MEND", "END" },
                new[] { "P START 100", "END" },
                macros: "M1=1");

            yield return Case("C108_SelfCall",
                new[] { "P START 100", "M1 MACRO", "M1", "MEND", "M1", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Макровызовы внутри макроса запрещены", steps: 3, macros: "M1=0");

            yield return Case("C109_SecondMacroForwardReference",
                new[] { "P START 100", "M1 MACRO", "ADD R1 R2", "MEND", "M1", "M2", "M2 MACRO", "ADD 1 1", "MEND", "END" },
                new[] { "P START 100", "ADD R1 R2" },
                error: "Строка 6. Макрос должен быть описан до вызова M2", steps: 6, macros: "M1=1");

            yield return Case("C110_TwoOrderedDefinitions",
                new[] { "P START 100", "M1 MACRO", "ADD R1 R2", "MEND", "M1", "M2 MACRO", "ADD 1 1", "MEND", "M2", "END" },
                new[] { "P START 100", "ADD R1 R2", "ADD 1 1", "END" },
                macros: "M1=1 M2=1");

            yield return Case("C111_SimpleAdd",
                new[] { "P START 100", "ADD R1 R2", "END" },
                new[] { "P START 100", "ADD R1 R2", "END" });

            yield return Case("C112_MessageWithSpace",
                new[] { "P START 100", "M MACRO MSG=", "BYTE $MSG", "MEND", "M MSG=C'AB CD'", "END" },
                new[] { "P START 100", "BYTE C'AB CD'", "END" },
                macros: "M=1");

            yield return Case("C113_MessageContainsKey",
                new[] { "P START 100", "M MACRO MSG= N=0", "BYTE $MSG", "WORD $N", "MEND", "M MSG=C'AB N=5'", "END" },
                new[] { "P START 100", "BYTE C'AB N=5'", "WORD 0", "END" },
                macros: "M=2");

            yield return Case("C114_MessageWithEquals",
                new[] { "P START 100", "M MACRO MSG=", "BYTE $MSG", "MEND", "M MSG=C'AB=CD'", "END" },
                new[] { "P START 100", "BYTE C'AB=CD'", "END" },
                macros: "M=1");

            yield return Case("C115_DefaultMessageWithSpace",
                new[] { "P START 100", "M MACRO MSG=C'AB CD'", "BYTE $MSG", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'AB CD'", "END" },
                macros: "M=1");

            yield return Case("C116_DefaultMessageWithEquals",
                new[] { "P START 100", "M MACRO MSG=C'AB=CD'", "BYTE $MSG", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'AB=CD'", "END" },
                macros: "M=1");

            yield return Case("C117_IfBareNamesEqual",
                new[] { "P START 100", "M MACRO", "IF ABC==ABC", "ADD 1 1", "ELSE", "ADD 2 2", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд IF: ABC", steps: 3, macros: "M=0", issue: 1);

            yield return Case("C118_AifTextGreater",
                new[] { "P START 100", "M MACRO", "AIF ABC>ABC %T", "ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 3. Недопустимый операнд AIF: ABC", steps: 3, macros: "M=0", issue: 1);

            yield return Case("C119_AgoLabelColon",
                new[] { "P START 100", "M MACRO", "AGO %T", "%T: BYTE C'AB CD'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'AB CD'", "END" },
                macros: "M=2");

            yield return Case("C120_AgoCompactByte",
                new[] { "P START 100", "M MACRO", "AGO %T", "%T BYTE C'ABCD'", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'ABCD'", "END" },
                macros: "M=2");

            yield return Case("C121_IntMaxLeadingZero",
                new[] { "P START 100", "M MACRO", "IF 2147483647==02147483647", "ADD 1 1", "ELSE", "ADD 2 2", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 1", "END" },
                macros: "M=5");

            yield return Case("C122_ExplicitNumberAfterMessage",
                new[] { "P START 100", "M MACRO MSG= N=0", "BYTE $MSG", "WORD $N", "MEND", "M MSG=C'AB' N=5", "END" },
                new[] { "P START 100", "BYTE C'AB'", "WORD 5", "END" },
                macros: "M=2");

            yield return Case("C123_DefaultNumberAfterMessage",
                new[] { "P START 100", "M MACRO MSG= N=0", "BYTE $MSG", "WORD $N", "MEND", "M MSG=C'AB'", "END" },
                new[] { "P START 100", "BYTE C'AB'", "WORD 0", "END" },
                macros: "M=2");

            yield return Case("C124_ByteContainsKey",
                new[] { "P START 100", "BYTE C'AB N=5'", "END" },
                new[] { "P START 100", "BYTE C'AB N=5'", "END" });

            yield return Case("C125_MessageMixedCase",
                new[] { "P START 100", "M MACRO MSG=", "BYTE $MSG", "MEND", "M MSG=C'aB'", "END" },
                new[] { "P START 100", "BYTE C'aB'", "END" },
                macros: "M=1");

            yield return Case("C126_DefaultDoesNotDeclareEmbeddedKey",
                new[] { "P START 100", "M MACRO MSG=C'AB N=5'", "BYTE $MSG", "WORD $N", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'AB N=5'" },
                error: "Строка 4. Не задано значение $N", steps: 6, macros: "M=2");

            yield return Case("C127_AgoRemovesMacroLabel",
                new[] { "P START 100", "M MACRO", "AGO %GO", "%GO ADD 1 2", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 2", "END" },
                macros: "M=2");

            yield return Case("C128_SetGlobalDifferentParameterName",
                new[] { "P START 100", "VAR X 1", "M MACRO Y=5", "SET X 8", "ADD $X 0", "MEND", "M", "ADD $X 0", "END" },
                new[] { "P START 100", "ADD 8 0", "ADD 8 0", "END" },
                variables: "X=8", macros: "M=2");

            yield return Case("C129_LowercaseReorderedKeys",
                new[] { "p start 100", "m macro a=1 b=2", "add $a $b", "mend", "m b=8 a=7", "end" },
                new[] { "P START 100", "ADD 7 8", "END" },
                macros: "M=1");

            yield return Case("C130_MultipleEquals",
                new[] { "P START 100", "M MACRO A=3", "ADD $A 1", "MEND", "M A=7=8", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Ожидается ИМЯ=значение, получено A=7=8", steps: 5, macros: "M=1");

            yield return Case("C131_ColonAfterMacroName",
                new[] { "P START 100", "M: MACRO X=1", "MEND", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Недопустимое или повторное имя макроса", steps: 2);

            yield return Case("C132_EmptyActual",
                new[] { "P START 100", "M MACRO X=", "MEND", "M X=", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Ожидается ИМЯ=значение, получено X=", steps: 4, macros: "M=0");

            yield return Case("C133_DoubleEqualsActual",
                new[] { "P START 100", "M MACRO X=1", "MEND", "M X==", "END" },
                new[] { "P START 100" },
                error: "Строка 4. Ожидается ИМЯ=значение, получено X==", steps: 4, macros: "M=0");

            yield return Case("C134_SpacedComparison",
                new[] { "P START 100", "VAR X 2", "M MACRO", "IF $X == 2", "ADD R1 R2", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD R1 R2", "END" },
                variables: "X=2", macros: "M=3");

            yield return Case("C135_PreserveWhitespaceAndEscapedQuote",
                new[] { "p start 100", "m macro msg= n=0", "byte $msg", "word $n", "mend", "m msg=c'  a  b    N=5  ' n=7", "m msg=C'Don''t a=b'", "end" },
                new[] { "P START 100", "BYTE C'  a  b    N=5  '", "WORD 7", "BYTE C'Don''t a=b'", "WORD 0", "END" },
                macros: "M=2");

            yield return Case("C136_DefaultWithColonAndRepeatedCalls",
                new[] { "P START 100", "M MACRO MSG=C'Time: 12:34  N=7' N=0", "BYTE $MSG", "WORD $N", "MEND", "M", "M N=11 MSG=C'  '", "M", "END" },
                new[] { "P START 100", "BYTE C'Time: 12:34  N=7'", "WORD 0", "BYTE C'  '", "WORD 11", "BYTE C'Time: 12:34  N=7'", "WORD 0", "END" },
                macros: "M=2");

            yield return Case("C137_EmptyAndEqualsLiterals",
                new[] { "P START 100", "M MACRO X=", "BYTE $X", "MEND", "M X=C''", "M X=C'='", "M X=C'abc==def'", "END" },
                new[] { "P START 100", "BYTE C''", "BYTE C'='", "BYTE C'abc==def'", "END" },
                macros: "M=1");

            yield return Case("C138_QuotedSymbolsUnicodeTab",
                new[] { "P START 100", "BYTE C'$MiX %T MACRO MEND'", "l: byte C'Я жду   ответ!\tAa'", "END" },
                new[] { "P START 100", "BYTE C'$MiX %T MACRO MEND'", "L: BYTE C'Я жду   ответ!\tAa'", "END" });

            yield return Case("C139_SecondKeyInsideFirstValue",
                new[] { "P START 100", "M MACRO A= B=", "BYTE $A", "BYTE $B", "MEND", "M B=C'2' A=C'first B= C'", "END" },
                new[] { "P START 100", "BYTE C'first B= C'", "BYTE C'2'", "END" },
                macros: "M=2");

            yield return Case("C140_GlobalStringDefault",
                new[] { "P START 100", "VAR S C'Test a=b'", "M MACRO MSG=$S", "%T BYTE $MSG", "MEND", "M", "SET S C'O''Neil'", "M", "END" },
                new[] { "P START 100", "BYTE C'Test a=b'", "BYTE C'O''Neil'", "END" },
                variables: "S=C'O''Neil'", macros: "M=1");

            yield return Case("C141_DoubleQuotedEscapes",
                new[] { "P START 100", "M MACRO X=\"hello a=b\"", "BYTE $X", "MEND", "M", "M X=\"He said \"\"Hi\"\".\"", "END" },
                new[] { "P START 100", "BYTE \"hello a=b\"", "BYTE \"He said \"\"Hi\"\".\"", "END" },
                macros: "M=1");

            yield return Case("C142_MixedQuoteStyles",
                new[] { "P START 100", "M MACRO X=", "BYTE $X", "MEND", "M X=C'abc \"DeF\" ghi'", "END" },
                new[] { "P START 100", "BYTE C'abc \"DeF\" ghi'", "END" },
                macros: "M=1");

            yield return Case("C143_StringInsideLoop",
                new[] { "P START 100", "VAR I 0", "M MACRO A=C'hi there'", "%NEXT BYTE $A", "INC I", "AIF $I<2 %NEXT", "MEND", "M", "END" },
                new[] { "P START 100", "BYTE C'hi there'", "BYTE C'hi there'", "END" },
                variables: "I=2", macros: "M=3");

            yield return Case("C144_StringsBothIfBranches",
                new[] { "P START 100", "M MACRO X=1", "IF $X == 1", "BYTE C'Yes  ok'", "ELSE", "BYTE C'No thanks'", "ENDIF", "MEND", "M", "M X=0", "END" },
                new[] { "P START 100", "BYTE C'Yes  ok'", "BYTE C'No thanks'", "END" },
                macros: "M=5");

            yield return Case("C145_UnclosedByte",
                new[] { "P START 100", "BYTE C'not closed", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Незакрытая кавычка '", steps: 2);

            yield return Case("C146_UnclosedDefault",
                new[] { "P START 100", "M MACRO X=C'a b", "BYTE $X", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 2. Незакрытая кавычка '", steps: 2);

            yield return Case("C147_UnclosedActualAfterBlank",
                new[] { "P START 100", "M MACRO X=", "BYTE $X", "MEND", "", "M X=C'a b", "END" },
                new[] { "P START 100" },
                error: "Строка 6. Незакрытая кавычка '", steps: 5, macros: "M=1");

            yield return Case("C148_EqualsAfterLiteral",
                new[] { "P START 100", "M MACRO X=", "BYTE $X", "MEND", "M X=C'abc'=7", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Лишние символы после закрывающей кавычки", steps: 5, macros: "M=1");

            yield return Case("C149_DuplicateStringKey",
                new[] { "P START 100", "M MACRO X=", "BYTE $X", "MEND", "M X=C'abc' x=C'def'", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Повтор параметра X", steps: 5, macros: "M=1");

            yield return Case("C150_MissingStringKey",
                new[] { "P START 100", "M MACRO X=", "BYTE $X", "MEND", "M", "END" },
                new[] { "P START 100" },
                error: "Строка 5. Пропущен обязательный параметр X", steps: 5, macros: "M=1");

            yield return Case("C151_IfAdjacentStringComparison",
                new[] { "P START 100", "M MACRO", "IF C'a'==C'a'", "ADD 1 1", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 1", "END" },
                macros: "M=3");

            yield return Case("C152_AifStringInequality",
                new[] { "P START 100", "M MACRO", "AIF C'ABC'!=C'XYZ' %T", "ADD 1 1", "%T ADD 2 2", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 2 2", "END" },
                macros: "M=3");

            yield return Case("C153_LabelledStringComparison",
                new[] { "P START 100", "M MACRO", "%LABEL IF C'x'==C'x'", "ADD 1 1", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 1", "END" },
                macros: "M=3");

            yield return Case("C154_IfSpacedStringComparison",
                new[] { "P START 100", "M MACRO", "IF C'x' == C'x'", "ADD 1 1", "ENDIF", "MEND", "M", "END" },
                new[] { "P START 100", "ADD 1 1", "END" },
                macros: "M=3");

            yield return Case("C155_StringAndRegister",
                new[] { "P START 100", "ADD C'Z' R1", "END" },
                new[] { "P START 100", "ADD C'Z' R1", "END" });

            yield return Case("C156_ShortStringActual",
                new[] { "P START 100", "M MACRO MSG=", "BYTE $MSG", "MEND", "M MSG=C'ab'", "END" },
                new[] { "P START 100", "BYTE C'ab'", "END" },
                macros: "M=1");
        }
    }
}
