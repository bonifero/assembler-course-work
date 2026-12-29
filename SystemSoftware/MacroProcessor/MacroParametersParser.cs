using System.Collections.Generic;
using System.Linq;
using SystemSoftware.Common;

namespace SystemSoftware.MacroProcessor
{
    // В варианте 10 допускаются только ключевые параметры.
    public static class KeyMacroParametersParser
    {
        public static List<MacroParameter> Parse(CodeEntity line)
        {
            var parameters = new List<MacroParameter>();
            foreach (string token in line.Operands)
            {
                var pair = Processor.SplitOutsideQuotes(line, token, '=');
                if (pair.Count != 2 || !Processor.ValidName(pair[0]))
                    throw Processor.Error(line, "Ожидается ключевой параметр ИМЯ=значение или ИМЯ=");
                if (parameters.Any(p => p.Name == pair[0]))
                    throw Processor.Error(line, "Повтор параметра " + pair[0]);
                Processor.CheckReference(line, pair[1]);
                parameters.Add(new MacroParameter(pair[0], MacroParameterTypes.Key, pair[1]));
            }
            return parameters;
        }

        public static Dictionary<string, string> Bind(Macro macro, CodeEntity call)
        {
            var values = new Dictionary<string, string>();
            foreach (string token in call.Operands)
            {
                var pair = Processor.SplitOutsideQuotes(call, token, '=');
                if (pair.Count != 2 || pair[1].Length == 0)
                    throw Processor.Error(call, "Ожидается ИМЯ=значение, получено " + token);
                if (!macro.Parameters.Any(p => p.Name == pair[0]))
                    throw Processor.Error(call, "Неизвестный параметр " + pair[0]);
                if (values.ContainsKey(pair[0]))
                    throw Processor.Error(call, "Повтор параметра " + pair[0]);
                values.Add(pair[0], Processor.Resolve(call, pair[1], null));
            }
            foreach (var parameter in macro.Parameters)
            {
                if (values.ContainsKey(parameter.Name)) continue;
                if (string.IsNullOrEmpty(parameter.DefaultValue))
                    throw Processor.Error(call, "Пропущен обязательный параметр " + parameter.Name);
                values.Add(parameter.Name, Processor.Resolve(call, parameter.DefaultValue, null));
            }
            return values;
        }
    }
}
