using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SystemSoftware.Common;
using SystemSoftware.Interface;
using SystemSoftware.MacroProcessor;
using SystemSoftware.Resources;

namespace SystemSoftware
{
	public class Program
	{
		#region Поля для скрытия/открытия консоли

		const int SW_HIDE = 0;
		const int SW_SHOW = 5;

		[DllImport("kernel32.dll")]
		static extern IntPtr GetConsoleWindow();

		[DllImport("user32.dll")]
		static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

		#endregion

		/// <summary>
		/// Главная точка входа для приложения.
		/// </summary>
		[STAThread]
		static void Main(string[] args)
		{
			var handle = GetConsoleWindow();

			if (args.Length == 0)
			{
				ShowWindow(handle, SW_HIDE);

				Application.EnableVisualStyles();
				Application.SetCompatibleTextRenderingDefault(false);
				Application.Run(new MainForm());
			}
			else
			{
				ShowWindow(handle, SW_SHOW);
				try
				{
					if (Console.IsOutputRedirected) Console.OutputEncoding = new System.Text.UTF8Encoding(false);
					ConsoleProgram program = new ConsoleProgram(args);
					Helpers.WriteInConsole(ConsoleProgram.GetProgramGuide());
					string ch = "";
					while ((ch = (Console.ReadLine() ?? "0").ToUpper().Trim()) != "0")
					{
						switch (ch)
						{
							case "1":
								if (!program.IsProcessingEnded)
								{
									if (program.IsFirstRunEnded == true)
									{
										Helpers.WriteInConsole(ConsoleMessages.FirstRunEnded);
										break;
									}
									program.IsProcessingBySteps = true;
									program.NextStep();
                                    if (!program.Failed && !program.Completed)
                                        Helpers.WriteInConsole(ConsoleMessages.StepExecuted);
								}
								else
								{
									Helpers.WriteInConsole(program.Completed ? ConsoleMessages.ApplicationRunEnded : "После ошибки выполните сброс.");
								}
								break;
							case "2":
								if (!program.IsProcessingEnded)
								{
									program.FirstRun();
									Console.WriteLine();
								}
								else
								{
									Helpers.WriteInConsole(program.Completed ? ConsoleMessages.ApplicationRunEnded : "После ошибки выполните сброс.");
								}
								break;
							case "3":
								Helpers.WriteInConsole(ConsoleMessages.Menu_PrintSourceCode);
								foreach (string str in program.SourceStrings)
								{
									Console.WriteLine(str);
								}
								Console.WriteLine();
								break;
							case "4":
								Helpers.WriteInConsole(ConsoleMessages.Menu_PrintAssemblerCode);
								program.PrintAssemblerCode();
								Console.WriteLine();
								break;
							case "5":
								Helpers.WriteInConsole(ConsoleMessages.Menu_PrintVariablesTable);
								program.PrintVariablesTable();
								Console.WriteLine();
								break;
							case "6":
								Helpers.WriteInConsole(ConsoleMessages.Menu_PrintMacrosTable);
								program.PrintTmo();
								Console.WriteLine();
								break;
							case "8":
								program.Refresh();
                                Helpers.WriteInConsole(ConsoleMessages.ApplicationRefreshed);
                                Console.WriteLine();
								break;

							case "9":
								Helpers.WriteInConsole("Распечатать таблицу имен макросов");
								program.PrintMacroNameTable();
								Console.WriteLine();
								break;
							case "7":
								try
								{
									program.SaveResult(program.OutputFile);
									Helpers.WriteInConsole(ConsoleMessages.SaveIntoFileSuccess);
									if (!Console.IsInputRedirected) Process.Start("notepad.exe", program.OutputFile);
								}
                                catch (CustomException ex)
                                {
                                    Helpers.WriteInConsole("Ошибка. " + ex.Message);
                                }
                                catch
                                {
									Helpers.WriteInConsole(ConsoleMessages.Error_OutputFileNotFound);
								}
								break;
							default:
								Helpers.WriteInConsole(ConsoleMessages.WrongKeyEntered);
								break;
						}
						Helpers.WriteInConsole(ConsoleProgram.GetProgramGuide());
					}
				}
				catch (CustomException ex)
				{
					Helpers.WriteInConsole($"{ConsoleMessages.ErrorPrefix}: {ex.Message}");
					Helpers.WriteInConsole(ConsoleProgram.GetUserGuide());
					
				}
				catch (Exception ex)
				{
					Helpers.WriteInConsole($"{ConsoleMessages.ErrorPrefix}: {ex.Message}");
					Helpers.WriteInConsole(ConsoleProgram.GetUserGuide());
					
				}
			}
		}
	}
}
