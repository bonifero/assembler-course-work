using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SystemSoftware.MacroProcessor;
using SystemSoftware.Resources;
using static System.Net.Mime.MediaTypeNames;

namespace SystemSoftware.Common
{
    public static class Helpers
    {
        public static readonly string[] Symbols = {"%" ,"#", "$", "", "!", "@", "^", "&", "*", "-", "[", "\"", "*", "(", ")", "\\",
            "/", "?", "№", ";", ":", "+", "=", "[", "]", "{", "}", "|", "<", ">", "`", "~", ".", ",", "'", " " };
        public static readonly string[] AssemblerDirectives = { "BYTE", "RESB", "RESW", "WORD" };
        public static readonly string[] MacroGenerationDirectives = { "START", "END", "MACRO", "MEND" };
        public static readonly string[] ConditionDirectives = { Directives.If, Directives.Else, Directives.EndIf, Directives.Aif, Directives.Ago };
        public static readonly string[] VariableDirectives = { Directives.Variable, Directives.Set, Directives.Increment };
        public static readonly string[] Keywords = { "ADD", "SAVER1", "SAVER2", "LOADR1", "JMP" };
        public static readonly string[] AllKeywords = MacroGenerationDirectives.Concat(ConditionDirectives).Concat(VariableDirectives).Concat(Keywords).ToArray();
        public static readonly string RussianLetters = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ";
        public static readonly string[] ComparisonSigns = { "==", ">=", "<=", "!=", ">", "<" };
        public static readonly string CurrentDirectory = new DirectoryInfo(Environment.CurrentDirectory).FullName;

        /// <summary>
        /// Проверка на директивы препроцессора (ассемблера).
        /// </summary>
        /// <param name="operation">Строка для проверки.</param>
        /// <returns>Является ли операция директивой ассемблера.</returns>
        public static bool IsAssemblerDirective(string operation)
        {
            return operation != null && operation.In(AssemblerDirectives);
        }

        /// <summary>
        /// Проверка на директиву макрогенерации.
        /// </summary>
        /// <param name="operation">Строка для проверки.</param>
        /// <returns>Является ли операция директивой макрогенерации.</returns>
        public static bool IsMacrogenerationDirective(string operation)
        {
            return operation != null && operation.In(MacroGenerationDirectives);
        }

        /// <summary>
        /// Проверка на условные директивы.
        /// </summary>
        /// <param name="operation">Операция для проверки.</param>
        /// <returns>Является ли операция условной директивой.</returns>
        public static bool IsConditionDirective(string operation)
        {
            return operation != null && operation.In(ConditionDirectives);
        }

        /// <summary>
        /// Проверка на директиву для переменных.
        /// </summary>
        /// <param name="operation">Операция для проверки.</param>
        /// <returns>Является ли операция директивой для переменных.</returns>
        public static bool IsVariableDirective(string operation)
        {
            return operation != null && operation.ToUpper().In(VariableDirectives.Select(x => x.ToUpper()).ToArray());
        }

        /// <summary>
        /// Проверка на метку.
        /// </summary>
        public static bool IsLabel(string label)
        {
            if (!IsOperation(label))
            {
                return false;
            }
            if (AllKeywords.Contains(label))
            {
                return false;
            }
            if (!IsNotRussian(label))
            {
                return false;
            }
            if (VariablesStorage.IsInVariablesStorage(label))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Проверка на операцию.
        /// </summary>
        public static bool IsOperation(string operation)
        {
            if (string.IsNullOrEmpty(operation)) return false;

            // Should not begin with digit
            if (char.IsDigit(operation[0])) return false;

            // Should not contain incorrect symbols like #, $, ...
            if (operation.Any(x => x.ToString().In(Symbols))) return false;

            // Should not be a register
            if (IsRegister(operation)) return false;

            // Should not be a directive
            if (IsAssemblerDirective(operation)) return false;

            return true;
        }

        /// <summary> 
        /// Проверка на ключевое слово.
        /// </summary>
        /// <param name="operation">Операция для проверки.</param>
        /// <returns>Является ли операция ключевым словом.</returns>
        public static bool IsKeyWord(string operation)
        {
            return operation != null && operation.In(Keywords);
        }

        /// <summary> 
        /// Проверка на регистр.
        /// </summary>
        /// <param name="operation">Операция для проверки.</param>
        /// <returns>Является ли операция регистром.</returns>
        public static bool IsRegister(string operation)
        {
            for (int i = 0; i < 16; i++)
            {
                if ("R" + i.ToString() == operation.Trim().ToUpper())
                    return true;
            }
            return false;
        }

        public static bool IsMacroName(string operation)
        {
            for (int i = 0; i < 100; i++)
            {
                if ("M" + i.ToString() == operation.Trim().ToUpper() || "MAC" == operation.Trim().ToUpper() || "M" == operation.Trim().ToUpper() || "MAC" + i.ToString() == operation.Trim().ToUpper())
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Проверка на присутствие русских символов.
        /// </summary>
        public static bool IsNotRussian(string word)
        {
            return !word.Any(x => x.ToString().In(RussianLetters));
        }

        public static void WriteInConsole(string message)
        {
            Console.WriteLine($"{Environment.NewLine}{message}{Environment.NewLine}");
        }
    }

    public class CustomException : Exception
    {
        public CustomException(string message)
            : base(message)
        {
        }
    }
}
