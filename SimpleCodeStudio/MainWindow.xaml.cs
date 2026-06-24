using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;
using SimpleCodeStudio.AST;
using SimpleCodeStudio.Interpreter;
using SimpleCodeStudio.Lexer;
using SimpleCodeStudio.Parser;

namespace SimpleCodeStudio
{
    public partial class MainWindow : Window
    {
        private Interpreter.Interpreter _interpreter;
        private bool _isRunning;
        private bool _isLightTheme = true;

        private ObservableCollection<LineInfo> _lines = new ObservableCollection<LineInfo>();
        private ObservableCollection<VariableInfo> _variables = new ObservableCollection<VariableInfo>();
        private ObservableCollection<string> _callStack = new ObservableCollection<string>();
        private ObservableCollection<FunctionInfo> _functions = new ObservableCollection<FunctionInfo>();

        public MainWindow()
        {
            InitializeComponent();

            LineNumbers.ItemsSource = _lines;
            VariablesDataGrid.ItemsSource = _variables;
            CallStackListBox.ItemsSource = _callStack;
            FunctionsTreeView.ItemsSource = _functions;

            // Пример кода
            EditorTextEditor.Text = @"fn fib(n) {
    if (n <= 1) {
        return n
    }
    return fib(n - 1) + fib(n - 2)
}

var count = input()
var i = 0
while (i < count) {
    print ""Число "" + i + "" : "" + fib(i)
    i = i + 1
}";

            // Применяем светлую тему по умолчанию
            ApplyAvalonEditTheme(true);

            UpdateLines();
            UpdateFunctions();

            this.KeyDown += Window_KeyDown;
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.S)
            {
                SaveCode();
                e.Handled = true;
            }
            else if (e.Key == Key.F5)
            {
                RunCode();
                e.Handled = true;
            }
        }

        private void UpdateLines()
        {
            var lines = EditorTextEditor.Text.Split('\n');
            _lines.Clear();
            for (int i = 0; i < lines.Length; i++)
            {
                _lines.Add(new LineInfo { Number = i + 1, Text = lines[i] });
            }
            if (_lines.Count == 0)
            {
                _lines.Add(new LineInfo { Number = 1, Text = "" });
            }
        }

        private void UpdateFunctions()
        {
            try
            {
                var lexer = new Lexer.Lexer(EditorTextEditor.Text);
                var tokens = lexer.Tokenize();
                var parser = new Parser.Parser(tokens);
                var program = parser.Parse();

                _functions.Clear();
                foreach (var stmt in program.Statements)
                {
                    if (stmt is FunctionDeclarationNode func)
                    {
                        _functions.Add(new FunctionInfo
                        {
                            Name = func.Name,
                            Parameters = string.Join(", ", func.Parameters)
                        });
                    }
                }
            }
            catch
            {
                // Игнорируем ошибки
            }
        }

        private void EditorTextEditor_TextChanged(object sender, EventArgs e)
        {
            UpdateLines();
            UpdateFunctions();
        }

        private void RunButton_Click(object sender, RoutedEventArgs e)
        {
            RunCode();
        }

        private void RunCode()
        {
            try
            {
                _isRunning = true;
                OutputTextBox.Text = "";
                _variables.Clear();
                _callStack.Clear();

                _interpreter = new Interpreter.Interpreter();
                _interpreter.OnOutput += OnOutput;
                _interpreter.OnVariablesUpdated += OnVariablesUpdated;
                _interpreter.OnCallStackUpdated += OnCallStackUpdated;

                var lexer = new Lexer.Lexer(EditorTextEditor.Text);
                var tokens = lexer.Tokenize();
                var parser = new Parser.Parser(tokens);
                var program = parser.Parse();

                _interpreter.Execute(program);
                UpdateFunctions();

                if (string.IsNullOrEmpty(OutputTextBox.Text))
                {
                    OutputTextBox.Text = "✅ Программа выполнена успешно!";
                }
            }
            catch (Exception ex)
            {
                OutputTextBox.Text = $"❌ Ошибка: {ex.Message}";
            }
            finally
            {
                _isRunning = false;
            }
        }

        private void OnOutput(string output)
        {
            Dispatcher.Invoke(() =>
            {
                OutputTextBox.Text += output + "\n";
                OutputTextBox.ScrollToEnd();
            });
        }

        private void OnVariablesUpdated(Dictionary<string, object> variables)
        {
            Dispatcher.Invoke(() =>
            {
                _variables.Clear();
                foreach (var kvp in variables)
                {
                    _variables.Add(new VariableInfo
                    {
                        Name = kvp.Key,
                        Value = kvp.Value?.ToString() ?? "null"
                    });
                }
            });
        }

        private void OnCallStackUpdated(Stack<string> callStack)
        {
            Dispatcher.Invoke(() =>
            {
                _callStack.Clear();
                foreach (var frame in callStack.Reverse())
                {
                    _callStack.Add(frame);
                }
                if (callStack.Count == 0)
                {
                    _callStack.Add("(главная)");
                }
            });
        }

        private void InputButton_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(InputTextBox.Text) && _isRunning && _interpreter != null)
            {
                _interpreter.SetInput(InputTextBox.Text);
                InputTextBox.Text = "";
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            SaveCode();
        }

        private void SaveCode()
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "SimpleCode files (*.sc)|*.sc|All files (*.*)|*.*",
                DefaultExt = ".sc"
            };

            if (dialog.ShowDialog() == true)
            {
                System.IO.File.WriteAllText(dialog.FileName, EditorTextEditor.Text);
                OutputTextBox.Text = $"💾 Файл сохранен: {dialog.FileName}";
            }
        }

        private void ThemeButton_Click(object sender, RoutedEventArgs e)
        {
            _isLightTheme = !_isLightTheme;
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            string themeName = _isLightTheme ? "Themes/LightTheme.xaml" : "Themes/DarkTheme.xaml";

            try
            {
                var uri = new Uri(themeName, UriKind.Relative);
                var dict = new ResourceDictionary { Source = uri };

                Application.Current.Resources.MergedDictionaries.Clear();
                Application.Current.Resources.MergedDictionaries.Add(dict);

                // Применяем тему для AvalonEdit
                ApplyAvalonEditTheme(_isLightTheme);
            }
            catch (Exception ex)
            {
                OutputTextBox.Text = $"Ошибка загрузки темы: {ex.Message}";
            }
        }

        private void ApplyAvalonEditTheme(bool isLight)
        {
            if (isLight)
            {
                // Светлая тема
                EditorTextEditor.Background = new SolidColorBrush(Color.FromRgb(250, 250, 250));
                EditorTextEditor.Foreground = new SolidColorBrush(Colors.Black);
                EditorTextEditor.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("C#");
            }
            else
            {
                // Тёмная тема - наши красивые цвета
                EditorTextEditor.Background = new SolidColorBrush(Color.FromRgb(30, 30, 30));
                EditorTextEditor.Foreground = new SolidColorBrush(Color.FromRgb(212, 212, 212));

                // Создаём свою подсветку
                var highlighting = CreateCustomHighlighting();
                EditorTextEditor.SyntaxHighlighting = highlighting;
            }
        }

        private IHighlightingDefinition CreateCustomHighlighting()
        {
            // Создаём XML с определением подсветки
            string xshd = @"<?xml version='1.0' encoding='utf-8'?>
            <SyntaxDefinition name='SimpleCode' 
                xmlns='http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008'>
                
                <Color name='Keyword' foreground='#FF79C6' fontWeight='bold' />
                <Color name='String' foreground='#F1FA8C' />
                <Color name='Comment' foreground='#6272A4' />
                <Color name='Number' foreground='#BD93F9' />
                <Color name='Operator' foreground='#FF79C6' />
                
                <RuleSet>
                    <Span color='String' begin='&quot;' end='&quot;' />
                    <Span color='Comment' begin='//' end='$' />
                    
                    <Keywords color='Keyword'>
                        <Word>fn</Word>
                        <Word>if</Word>
                        <Word>else</Word>
                        <Word>while</Word>
                        <Word>return</Word>
                        <Word>var</Word>
                        <Word>print</Word>
                        <Word>true</Word>
                        <Word>false</Word>
                    </Keywords>
                    
                    <Rule color='Number'>
                        \b[0-9]+\b
                    </Rule>
                    
                    <Rule color='Operator'>
                        \+|\-|\*|/|=|==|!=|&lt;|&gt;|&lt;=|&gt;=|\&amp;\&amp;|\|\|
                    </Rule>
                </RuleSet>
            </SyntaxDefinition>";

            using (var reader = new StringReader(xshd))
            using (var xmlReader = XmlReader.Create(reader))
            {
                return HighlightingLoader.Load(xmlReader, HighlightingManager.Instance);
            }
        }

        public class LineInfo { public int Number { get; set; } public string Text { get; set; } }
        public class VariableInfo { public string Name { get; set; } public string Value { get; set; } }
        public class FunctionInfo { public string Name { get; set; } public string Parameters { get; set; } }
    }
}
