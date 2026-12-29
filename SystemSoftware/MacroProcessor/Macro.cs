using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using SystemSoftware.Common;

namespace SystemSoftware.MacroProcessor
{
    public class Macro
    {
        public string Name { get; set; }
        public int LineNumber { get; set; }
        public List<CodeEntity> Body { get; } = new List<CodeEntity>();
        public List<MacroParameter> Parameters { get; set; }

        private const int MaxJumps = 10000;
        private const string Literal = @"[CX]?(?:'(?:''|[^'])*'|""(?:""""|[^""])*"")";
        private const string Operand = "(" + Literal + @"|[^\s<>=!'""]+)";
        private static readonly Regex Condition = new Regex(
            "^" + Operand + @"\s*(==|!=|<=|>=|<|>)\s*" + Operand + "$");
        private static readonly Regex StringLiteral = new Regex("^" + Literal + "$");
        private static readonly Regex DecimalInteger = new Regex(@"^[+-]?[0-9]+$");
        private static readonly Regex Target = new Regex(@"^%[A-Z][A-Z0-9_]*$");
        private readonly Dictionary<int, Match> conditions = new Dictionary<int, Match>();
        private readonly Dictionary<string, int> labels = new Dictionary<string, int>();
        private readonly Dictionary<int, string> branches = new Dictionary<int, string>();
        private readonly Dictionary<int, int> jumps = new Dictionary<int, int>();

        // Идентификатор ветви — индекс открывающей её строки IF или ELSE.
        private int scope = -1;
        private readonly List<int> scopes = new List<int>();

        public void Append(CodeEntity line)
        {
            int index = Body.Count;
            string op = line.Operation;
            int count = line.Operands.Count;
            scopes.Add(scope);
            if (line.Label != null)
            {
                if (!Target.IsMatch(line.Label) || op.In("ELSE", "ENDIF"))
                    throw Processor.Error(line, "В макросе допустима только отметка перехода %ИМЯ");
                if (labels.ContainsKey(line.Label))
                    throw Processor.Error(line, "Повтор отметки " + line.Label);
                labels.Add(line.Label, index);
            }
            if (op == "AGO" && count != 1 || op == "AIF" && count < 2 ||
                op.In("ELSE", "ENDIF") && count != 0)
                throw Processor.Error(line, "Неверное число операндов " + op);
            if (op.In("AIF", "AGO"))
            {
                string target = line.Operands.Last();
                if (!Target.IsMatch(target)) throw Processor.Error(line, "Ожидается цель %ИМЯ");
                branches.Add(index, target);
            }
            if (op.In("IF", "AIF"))
            {
                int length = op == "IF" ? count : count - 1;
                var match = Condition.Match(string.Join(" ", line.Operands.Take(length)));
                if (!match.Success) throw Processor.Error(line, "Неверное условие " + op);
                CheckOperand(line, match.Groups[1].Value);
                CheckOperand(line, match.Groups[3].Value);
                conditions.Add(index, match);
                if (op == "IF") scope = index;
            }
            else if (op.In("ELSE", "ENDIF"))
            {
                if (scope < 0 || op == "ELSE" && Body[scope].Operation != "IF")
                    throw Processor.Error(line, op + " без соответствующего IF");
                jumps[scope] = index + 1;
                scopes[index] = scopes[scope];
                scope = op == "ELSE" ? index : scopes[index];
            }
            Body.Add(line);
        }

        public void CheckComplete()
        {
            if (scope >= 0) throw Processor.Error(Body[scope], "Отсутствует ENDIF");
            foreach (var branch in branches)
            {
                if (!labels.TryGetValue(branch.Value, out int target))
                    throw Processor.Error(Body[branch.Key], "Отметка не найдена " + branch.Value);
                // Можно выйти из блока, но нельзя попасть внутрь другой ветви.
                int current = scopes[branch.Key];
                while (current >= 0 && current != scopes[target]) current = scopes[current];
                if (current != scopes[target])
                    throw Processor.Error(Body[branch.Key], "Недоступная отметка " + branch.Value);
                jumps[branch.Key] = target;
            }
        }

        private static void CheckOperand(CodeEntity line, string token)
        {
            if (token.StartsWith("$"))
                Processor.CheckReference(line, token);
            else if (!StringLiteral.IsMatch(token))
                ReadInteger(line, token);
        }

        private static int ReadInteger(CodeEntity line, string value)
        {
            if (int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number))
                return number;
            if (DecimalInteger.IsMatch(value))
                throw Processor.Error(line, "Число вне диапазона Int32: " + value);
            throw Processor.Error(line, "Недопустимый операнд " + line.Operation + ": " + value);
        }

        // Только для сравнения. В выходном коде сохраняется исходная запись константы.
        private static string CharacterValue(string literal)
        {
            int quoteIndex = literal[0] == 'C' ? 1 : 0;
            string quote = literal[quoteIndex].ToString();
            string text = literal.Substring(quoteIndex + 1, literal.Length - quoteIndex - 2);
            return text.Replace(quote + quote, quote);
        }

        private bool Test(int index, Dictionary<string, string> values)
        {
            var parts = conditions[index].Groups;
            string left = Processor.Resolve(Body[index], parts[1].Value, values);
            string right = Processor.Resolve(Body[index], parts[3].Value, values);
            string op = parts[2].Value;
            // Сравнивать как текст можно только две явные строковые константы.
            if (StringLiteral.IsMatch(left) && StringLiteral.IsMatch(right))
            {
                if (op != "==" && op != "!=")
                    throw Processor.Error(Body[index], "Для сравнения " + op + " нужны целые числа");

                // Для шестнадцатеричных констант сохраняем сравнение полной записи.
                bool equal = left[0] == 'X' || right[0] == 'X'
                    ? left == right
                    : CharacterValue(left) == CharacterValue(right);
                return op == "==" ? equal : !equal;
            }
            int a = ReadInteger(Body[index], left);
            int b = ReadInteger(Body[index], right);
            switch (op)
            {
                case "==": return a == b;
                case "!=": return a != b;
                case "<": return a < b;
                case "<=": return a <= b;
                case ">": return a > b;
                default: return a >= b;
            }
        }

        public void Expand(Processor processor, CodeEntity call)
        {
            var values = KeyMacroParametersParser.Bind(this, call);
            int jumpsTaken = 0;
            for (int i = 0; i < Body.Count;)
            {
                var line = Body[i];
                switch (line.Operation)
                {
                    case "IF": i = Test(i, values) ? i + 1 : jumps[i]; break;
                    case "ELSE": i = jumps[i]; break;
                    case "ENDIF": i++; break;
                    case "AIF":
                        if (!Test(i, values)) { i++; break; }
                        goto case "AGO";
                    case "AGO":
                        if (++jumpsTaken > MaxJumps)
                            throw Processor.Error(line, "Превышен предел переходов AIF/AGO");
                        i = jumps[i];
                        break;
                    default:
                        processor.Execute(line, values);
                        i++;
                        break;
                }
            }
        }
    }
}
