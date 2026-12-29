using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using SystemSoftware.Common;

namespace SystemSoftware.MacroProcessor
{
    public class Processor
    {
        public List<CodeEntity> SourceCodeLines { get; } = new List<CodeEntity>();
        public List<CodeEntity> AssemblerCode { get; } = new List<CodeEntity>();
        private Macro definition;
        private bool started, ended;

        public Processor(IEnumerable<string> source)
        {
            int number = 0;
            foreach (string raw in source)
            {
                number++;
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var line = new CodeEntity { LineNumber = number, SourceString = raw.Trim(), Sources = this };
                try
                {
                    ParseLine(line);
                }
                catch (CustomException ex)
                {
                    line.ParseError = ex.Message;
                }
                SourceCodeLines.Add(line);
            }
        }

        // Пробелы разделяют операнды, а '=' разделяет имя и значение параметра.
        // Внутри кавычек оба разделителя и регистр символов сохраняются.
        internal static List<string> SplitOutsideQuotes(CodeEntity line, string text, char? separator = null)
        {
            var parts = new List<string>();
            var token = new StringBuilder();
            char quote = '\0';
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (quote != '\0')
                {
                    token.Append(ch);
                    if (ch != quote) continue;
                    // Удвоенная кавычка остаётся в константе для ассемблера.
                    if (i + 1 < text.Length && text[i + 1] == quote)
                    {
                        token.Append(text[++i]);
                        continue;
                    }
                    quote = '\0';
                    if (i + 1 == text.Length || char.IsWhiteSpace(text[i + 1])) continue;

                    // Сравнение без пробела допустимо только в условии IF или AIF.
                    if (!separator.HasValue && IsConditionStart(parts) && "<>=!".IndexOf(text[i + 1]) >= 0)
                        continue;
                    throw Error(line, "Лишние символы после закрывающей кавычки");
                }
                else if (ch == '\'' || ch == '"')
                {
                    quote = ch;
                    token.Append(ch);
                }
                else if (separator.HasValue ? ch == separator.Value : char.IsWhiteSpace(ch))
                {
                    if (token.Length > 0 || separator.HasValue) parts.Add(token.ToString());
                    token.Clear();
                }
                else
                    token.Append(char.ToUpperInvariant(ch));
            }
            if (quote != '\0') throw Error(line, "Незакрытая кавычка " + quote);
            // Сохраняем пустое значение в объявлении обязательного параметра ИМЯ=.
            if (token.Length > 0 || separator.HasValue) parts.Add(token.ToString());
            return parts;
        }

        private static bool IsLabelToken(string token) => token.EndsWith(":") || token.StartsWith("%");

        private static bool IsConditionStart(List<string> parts)
        {
            int operation = parts.Count > 0 && IsLabelToken(parts[0]) ? 1 : 0;
            return parts.Count == operation + 1 && parts[operation].In("IF", "AIF");
        }

        private static void ParseLine(CodeEntity line)
        {
            var tokens = SplitOutsideQuotes(line, line.SourceString);
            if (IsLabelToken(tokens[0]))
            {
                line.Label = tokens[0].EndsWith(":") ? tokens[0].Substring(0, tokens[0].Length - 1) : tokens[0];
                tokens.RemoveAt(0);
            }
            else if (tokens.Count > 1 && tokens[1].In("MACRO", "START") && ValidName(tokens[0]))
            {
                line.Label = tokens[0];
                tokens.RemoveAt(0);
            }
            line.Operation = tokens.FirstOrDefault() ?? "";
            line.Operands = tokens.Skip(1).ToList();
        }

        internal static CustomException Error(CodeEntity line, string message) =>
            new CustomException($"Строка {line?.LineNumber ?? 1}. {message}");

        private static bool Forbidden(string name) => name.In("WHILE", "ENDW");

        internal static bool ValidName(string name) =>
            name != null && Regex.IsMatch(name, @"^[A-Z][A-Z0-9_]*$") &&
            !Helpers.IsRegister(name) && !Helpers.AllKeywords.Contains(name) &&
            !Helpers.IsAssemblerDirective(name) && !Forbidden(name);

        internal static void CheckReference(CodeEntity line, string token)
        {
            if (token.StartsWith("$") && !ValidName(token.Substring(1)))
                throw Error(line, "Неверное имя после $");
        }

        internal static string Resolve(CodeEntity line, string token, Dictionary<string, string> local)
        {
            if (!token.StartsWith("$")) return token;
            CheckReference(line, token);
            string name = token.Substring(1);
            if (local != null && local.TryGetValue(name, out string value)) return value;
            return VariablesStorage.Find(name)?.Value ?? throw Error(line, "Не задано значение " + token);
        }

        public void ValidateComplete()
        {
            if (definition != null)
            {
                definition.CheckComplete();
                throw new CustomException($"Строка {definition.LineNumber}. Отсутствует MEND");
            }
            if (!ended) throw Error(SourceCodeLines.LastOrDefault(), "Отсутствует END");
        }

        public void FirstRunStep(CodeEntity line)
        {
            if (ended) throw Error(line, "После END обнаружена команда");
            if (line.ParseError != null) throw new CustomException(line.ParseError);
            string op = line.Operation;
            int count = line.Operands.Count;
            if (op.Length == 0) throw Error(line, "Отсутствует операция");
            if (!started && op != "START") throw Error(line, "Ожидается START");
            if (Forbidden(op)) throw Error(line, "В варианте 10 запрещена директива " + op);
            if (op == "START")
            {
                if (started) throw Error(line, "Повторный START");
                if (line.Label != null && !ValidName(line.Label)) throw Error(line, "Неверное имя программы");
                if (count > 1 || count == 1 && (!int.TryParse(line.Operands[0], out int address) || address < 0))
                    throw Error(line, "Неверный адрес или число операндов START");
                started = true;
                AssemblerCode.Add(line);
                return;
            }
            if (op == "MACRO")
            {
                if (definition != null) throw Error(line, "Вложенные макроопределения запрещены");
                if (!ValidName(line.Label) || line.SourceString.StartsWith(line.Label + ":", StringComparison.OrdinalIgnoreCase) ||
                    MacrosStorage.IsInTMO(line.Label) || VariablesStorage.Find(line.Label) != null)
                    throw Error(line, "Недопустимое или повторное имя макроса");
                definition = new Macro { Name = line.Label, LineNumber = line.LineNumber,
                    Parameters = KeyMacroParametersParser.Parse(line) };
                MacrosStorage.Entities.Add(definition);
                return;
            }
            bool assembler = Helpers.IsKeyWord(op) || Helpers.IsAssemblerDirective(op);
            if (line.Label != null && (definition == null
                ? !assembler || !ValidName(line.Label)
                : !line.Label.StartsWith("%") || op.In("MEND", "END")))
                throw Error(line, "Метка недопустима");
            if (op.In("MEND", "END") && count != 0 ||
                op.In("ADD", "SET") && count != 2 || op.In("INC", "JMP") && count != 1 ||
                op == "VAR" && (count < 1 || count > 2))
                throw Error(line, "Неверное число операндов " + op);
            if (op == "MEND")
            {
                if (definition == null) throw Error(line, "MEND без MACRO");
                definition.CheckComplete();
                definition = null;
                return;
            }
            if (op == "END")
            {
                if (definition != null) ValidateComplete();
                ended = true;
                AssemblerCode.Add(line);
                return;
            }
            if (Helpers.IsVariableDirective(op) && !ValidName(line.Operands[0]))
                throw Error(line, "Недопустимое имя переменной");
            if (Helpers.IsConditionDirective(op))
            {
                if (definition == null) throw Error(line, op + " разрешена только внутри макроса");
                definition.Append(line);
                return;
            }
            if (!assembler && !Helpers.IsVariableDirective(op))
            {
                if (definition != null) throw Error(line, "Макровызовы внутри макроса запрещены");
                var macro = MacrosStorage.SearchInTMO(op);
                if (macro == null) throw Error(line, "Макрос должен быть описан до вызова " + op);
                macro.Expand(this, line);
                return;
            }
            foreach (string operand in line.Operands) CheckReference(line, operand);
            if (definition != null && assembler) CheckAssemblerOperands(line);
            if (definition != null) definition.Append(line);
            else Execute(line, null);
        }

        // В операнде ассемблера кавычки открывают константу до конца токена.
        // Ищем первый служебный символ только перед открывающей кавычкой.
        private static readonly Regex MacroSymbolInOperand = new Regex(@"^[^'""$%]*([$%][A-Z0-9_]*)");

        private static void CheckAssemblerOperands(CodeEntity line)
        {
            if (line.Operation == "BYTE" && line.Operands.Count > 1 &&
                (line.Operands[0].EndsWith("'") || line.Operands[0].EndsWith("\"")))
                throw Error(line, "Лишние символы после закрывающей кавычки");

            foreach (string operand in line.Operands)
            {
                var match = MacroSymbolInOperand.Match(operand);
                if (!match.Success) continue;

                var symbol = match.Groups[1];
                if (symbol.Value[0] == '%')
                    throw Error(line, "Макрометка " + symbol.Value + " недопустима в " + line.Operation);
                // Ссылку в начале операнда уже проверяет CheckReference целиком.
                if (symbol.Index != 0)
                    throw Error(line, "Ссылка " + symbol.Value + " должна быть отдельным операндом");
            }
        }

        internal void Execute(CodeEntity line, Dictionary<string, string> local)
        {
            if (!Helpers.IsVariableDirective(line.Operation))
            {
                var result = (CodeEntity)line.Clone();
                if (result.Label?.StartsWith("%") == true) result.Label = null;
                result.Operands = line.Operands.Select(token => Resolve(line, token, local)).ToList();
                // После подстановки операнд может стать строковой константой или макрометкой.
                CheckAssemblerOperands(result);
                AssemblerCode.Add(result);
                return;
            }
            string name = line.Operands[0];
            var global = VariablesStorage.Find(name);
            if (line.Operation == "VAR")
            {
                if (global != null || MacrosStorage.IsInTMO(name)) throw Error(line, "Имя уже занято " + name);
                string initial = line.Operands.Count == 1 ? null : Resolve(line, line.Operands[1], local);
                VariablesStorage.Entities.Add(new Variable(name, initial));
                return;
            }
            bool parameter = local != null && local.ContainsKey(name);
            if (!parameter && global == null) throw Error(line, "Не объявлена переменная " + name);
            string value;
            if (line.Operation == "INC")
            {
                if (!int.TryParse(parameter ? local[name] : global.Value, out int number))
                    throw Error(line, "Для INC требуется целое число");
                if (number == int.MaxValue) throw Error(line, "Переполнение INC");
                value = (number + 1).ToString();
            }
            else value = Resolve(line, line.Operands[1], local);
            if (parameter) local[name] = value;
            else global.Value = value;
        }
    }
}
