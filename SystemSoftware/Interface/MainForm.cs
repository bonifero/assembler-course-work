using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using SystemSoftware.Common;
using SystemSoftware.MacroProcessor;

namespace SystemSoftware.Interface
{
    public partial class MainForm : Form
    {
        /// <summary>
        /// Объект визуального приложения, которое будет реализовывать логику макропроцессора.
        /// </summary>
        private VisualApp _program;
        private bool prepareFlag = false;
        public MainForm()
        {
            InitializeComponent();
            btn_save.Enabled = false;
        }

        private void OnNextStep(object sender, EventArgs e)
        {
            if (!prepareFlag)
            {
                tbError.Clear();
                _program = new VisualApp(tbSourceCode.Text.Split('\n')) { InputFile = tbInputFile.Text };
                prepareFlag = true;
                tbSourceCode.ReadOnly = true;
            }
            if (_program.Failed || _program.Completed) return;
            try
            {
                _program.Step();
            }
            catch (CustomException ex)
            {
                tbError.Text = ex.Message;
            }
            btnNextStep.Enabled = btnFirstRun.Enabled = !_program.Failed && !_program.Completed;
            btnRefreshAll.Enabled = true;
            btn_save.Enabled = _program.Completed;
            _program.PrintAssemblerCode(tbAssemblerCode);
            _program.PrintTmo(dgvTmo);
            _program.PrintVariablesTable(dgvVariables);
            _program.PrintMacroNameTable(dgvMacroNames);
        }

        private void OnFirstRun(object sender, EventArgs e)
        {
            do { OnNextStep(sender, e); }
            while (!_program.Completed && !_program.Failed);
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            tbInputFile.Text = _program?.InputFile ?? VisualApp.InitialInputFile;
            tbOutputFile.Text = _program?.OutputFile ?? VisualApp.InitialOutputFile;

            SetButtonsDisabled();

            if (!string.IsNullOrEmpty(tbInputFile.Text))
            {
                try
                {
                    FillSourceTextBoxFromFile(tbInputFile.Text, tbSourceCode);
                    SetButtonsDisabled(false);
                    tbError.Text = string.Empty;
                }
                catch (Exception ex)
                {
                    tbError.Text = ex.Message;
                    SetButtonsDisabled();
                }
            }
        }

        /// <summary>
        /// Обновить все данные, заново начать прогу
        /// </summary>
        private void OnRefreshAll(object sender, EventArgs e)
        {
            tbSourceCode.ReadOnly = false;
            
            
            prepareFlag = false;
            btn_save.Enabled = false;
            tbError.Clear();
            tbAssemblerCode.Clear();
            if (_program != null)
            {
                VariablesStorage.Refresh();
                MacrosStorage.Refresh();
                MacrosStorage.macros = new List<string>();
                _program.PrintTmo(dgvTmo);
                _program.PrintVariablesTable(dgvVariables);
                _program.PrintMacroNameTable(dgvMacroNames);
                _program = null;
            }
            SetButtonsDisabled(false);
        }

        /// <summary>
        /// Загрузить исходники из выбранного файла в TextBox
        /// </summary>
        private void LoadSource(string path)
        {
            string text = File.ReadAllText(path);
            OnRefreshAll(this, EventArgs.Empty);
            tbSourceCode.Text = text;
            tbInputFile.Text = path;
        }

        private void OnLoadFromFile(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Text Files (.txt)|*.txt";
                ofd.InitialDirectory = Helpers.CurrentDirectory;
                if (ofd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    LoadSource(ofd.FileName);
                }
                catch (Exception ex)
                {
                    tbError.Text = "Не удалось загрузить файл: " + ex.Message;
                }
            }
        }

        /// <summary>
        /// Записать результат в файл
        /// </summary>
        private void OnSaveIntoFile(object sender, EventArgs e)
        {
            if (!prepareFlag || !_program.Completed) return;
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Text Files (.txt)|*.txt";
                sfd.InitialDirectory = Helpers.CurrentDirectory;
                if (sfd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    _program.SaveResult(sfd.FileName);
                    tbOutputFile.Text = sfd.FileName;
                    tbError.Clear();
                }
                catch (Exception ex)
                {
                    tbError.Text = "Не удалось сохранить файл: " + ex.Message;
                }
            }
        }

        /// <summary>
        /// Заполнить TеxtBox исходных данных, считав их из заданного файла
        /// </summary>
        /// <param name="file">Имя файла с исходниками</param>
        /// <param name="tb">TеxtBox исходных данных</param>
        public void FillSourceTextBoxFromFile(string file, TextBox tb)
        {
            try
            {
                var temp = string.Empty;
                StreamReader sr = new StreamReader(file);
                while ((temp = sr.ReadLine()) != null)
                {
                    tb.AppendText(temp + Environment.NewLine);
                }
                sr.Close();
            }
            catch
            {
                throw new CustomException("Не удалось загрузить данные с файла. Возможно путь к файлу указан неверно");
            }
        }

        /// <summary>
        /// Заблокировать/разблокировать кнопки.
        /// </summary>
        /// <param name="disabled">Флаг блокировки.</param>
        private void SetButtonsDisabled(bool disabled = true)
        {
            btnNextStep.Enabled = !disabled;
            btnRefreshAll.Enabled = !disabled;
            btnFirstRun.Enabled = !disabled;
        }

    }
}
