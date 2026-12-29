using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NUnitLite;
using SystemSoftware.Common;
using SystemSoftware.Interface;
using SystemSoftware.MacroProcessor;

namespace SystemSoftware.Tests
{
    // Таблицы макропроцессора и Console.Out общие для всего процесса.
    [TestFixture, NonParallelizable]
    public partial class MacroProcessorTests
    {
        public static int Main(string[] args)
        {
            return new AutoRun().Execute(args);
        }

        private static TestCaseData Case(string name, string[] source, string[] output,
            string error = null, int? steps = null, string variables = "", string macros = "",
            int? issue = null)
        {
            var data = new TestCaseData(source, output, error,
                steps ?? source.Count(s => !string.IsNullOrWhiteSpace(s)), variables, macros);
            data.SetName(name).SetCategory(name.StartsWith("C") ? "Control" : "Boundary");
            if (issue.HasValue)
                data.SetCategory("KnownIssue").SetCategory("Issue" + issue.Value);
            return data;
        }

        [TestCaseSource("ControlCases")]
        [TestCaseSource("BoundaryCases")]
        [Timeout(15000)]
        public void Process(string[] source, string[] output, string error, int steps,
            string variables, string macros)
        {
            var visual = new VisualApp(source);
            string diagnostic = null;
            try
            {
                for (int i = 0; i < source.Length && !visual.Completed; i++)
                    visual.Step();
            }
            catch (CustomException ex)
            {
                diagnostic = ex.Message;
            }

            Assert.That(diagnostic, Is.EqualTo(error), "Пошаговая диагностика");
            CheckState(visual, output, error, steps, variables, macros);

            // Консольный режим читает файл и сам перехватывает CustomException.
            string input = Path.GetTempFileName();
            try
            {
                File.WriteAllLines(input, source);
                var console = new ConsoleProgram(new[] { "-input_file", input });
                using (var log = new StringWriter())
                {
                    var previous = Console.Out;
                    try
                    {
                        Console.SetOut(log);
                        console.FirstRun();
                    }
                    finally
                    {
                        Console.SetOut(previous);
                    }
                    if (error != null)
                        Assert.That(log.ToString().Trim(), Is.EqualTo("Ошибка. " + error), "Консольная диагностика");
                }
                CheckState(console, output, error, steps, variables, macros);
            }
            finally
            {
                File.Delete(input);
            }
        }

        private static void CheckState(AbstractApp app, string[] output, string error,
            int steps, string variables, string macros)
        {
            string mode = app.GetType().Name;
            Assert.That(app.Completed, Is.EqualTo(error == null), mode + " — завершение");
            Assert.That(app.Failed, Is.EqualTo(error != null), mode + " — признак ошибки");
            Assert.That(app.SourceCodeIndex, Is.EqualTo(steps), mode + " — количество шагов");
            Assert.That(app.SourceCode.AssemblerCode.Select(line => line.ToString()).ToArray(),
                Is.EqualTo(output), mode + " — результат");
            Assert.That(string.Join(" ", VariablesStorage.Entities.Select(v => v.Name + "=" + v.Value)),
                Is.EqualTo(variables), mode + " — глобальные переменные");
            Assert.That(string.Join(" ", MacrosStorage.Entities.Select(m => m.Name + "=" + m.Body.Count)),
                Is.EqualTo(macros), mode + " — имена и длины макросов");
        }
    }
}
