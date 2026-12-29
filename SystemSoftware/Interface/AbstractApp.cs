using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SystemSoftware.Common;
using SystemSoftware.MacroProcessor;

namespace SystemSoftware.Interface
{
    public abstract class AbstractApp
    {
        /// <summary>
        /// Путь к файлу с исходным кодом.
        /// </summary>
        public static readonly string InitialInputFile = Helpers.CurrentDirectory + "\\input.txt";

        /// <summary>
        /// Путь к файлу с результирующим ассемблерным кодом.
        /// </summary>
        public static readonly string InitialOutputFile = Helpers.CurrentDirectory + "\\output.txt";

        /// <summary>
        /// Путь к файлу с исходным кодом.
        /// </summary>
        public virtual string InputFile { get; set; } = InitialInputFile;

        /// <summary>
        /// Путь к файлу с результирующим ассемблерным кодом.
        /// </summary>
        public virtual string OutputFile { get; set; } = InitialOutputFile;
        
        /// <summary>
        /// Текущий номер строки исходного кода.
        /// </summary>
        public int SourceCodeIndex { get; set; }
        public bool Completed { get; protected set; }
        public bool Failed { get; protected set; }

        public void Step()
        {
            if (Completed || Failed) return;
            try
            {
                var lines = SourceCode.SourceCodeLines;
                if (lines.Count == 0) throw new CustomException("Строка 1. Пустой исходный файл");
                SourceCode.FirstRunStep(lines[SourceCodeIndex++]);
                if (SourceCodeIndex == lines.Count)
                {
                    SourceCode.ValidateComplete();
                    Completed = true;
                }
            }
            catch (CustomException)
            {
                Failed = true;
                throw;
            }
        }

        public void SaveResult(string path)
        {
            if (!Completed) throw new CustomException("Обработка не завершена успешно");
            if (string.Equals(Path.GetFullPath(InputFile), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
                throw new CustomException("Нельзя перезаписывать входной файл");
            File.WriteAllLines(path, SourceCode.AssemblerCode.Select(line => line.ToString()));
        }

        /// <summary>
        /// Исходный код программы.
        /// </summary>
        public Processor SourceCode { get; set; }

        /// <summary>
        /// Список строк с исходным кодом программы.
        /// </summary>
        public List<string> SourceStrings { get; set; }

        /// <summary>
        /// Состояние программы в текущий момент (1/2 проход).
        /// </summary>
        [Obsolete("Всегда 1 проход")]
        public RunMode RunMode { get; } = RunMode.FirstRun;
    }
}
