using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using VuaTiengViet.DomainModels;
using VuaTiengViet.Services;

namespace VuaTiengViet.Admin
{
    public partial class ManageQuestions : Window, INotifyPropertyChanged
    {
        public ObservableCollection<QuestionAdminRow> Rows { get; } = new();
        public ObservableCollection<Vong3Row> Vong3Rows { get; } = new();

        private readonly List<QuestionFileEntry> _questionFiles = new();
        private readonly List<QuestionFileEntry> _vong3Files = new();
        private QuestionFileEntry? _selectedFile;
        private QuestionFileEntry? _selectedVong3File;
        private readonly HashSet<QuestionAdminRow> _newRows = new();
        private readonly HashSet<Vong3Row> _newVong3Rows = new();
        private string _currentV3Chars = string.Empty;

        private readonly JsonSerializerOptions _serializerOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public ManageQuestions()
        {
            InitializeComponent();

            DataContext = this;

            BtnSave.Click += BtnSave_Click;
            BtnAdd.Click += BtnAdd_Click;
            BtnCancelNew.Click += BtnCancelNew_Click;
            BtnSelectAll.Click += BtnSelectAll_Click;
            BtnDelete.Click += BtnDelete_Click;
            FileCombo.SelectionChanged += FileCombo_SelectionChanged;

            // Vòng 3 handlers
            BtnSaveV3.Click += BtnSaveV3_Click;
            BtnAddV3.Click += BtnAddV3_Click;
            BtnCancelNewV3.Click += BtnCancelNewV3_Click;
            BtnSelectAllV3.Click += BtnSelectAllV3_Click;
            BtnDeleteV3.Click += BtnDeleteV3_Click;
            FileComboV3.SelectionChanged += FileComboV3_SelectionChanged;

            Loaded += ManageQuestions_Loaded;

            Rows.CollectionChanged += Rows_CollectionChanged;
            Vong3Rows.CollectionChanged += Vong3Rows_CollectionChanged;

            RefreshActionStates();
            RefreshVong3ActionStates();
        }

        private void Rows_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (var row in e.NewItems.OfType<QuestionAdminRow>())
                {
                    row.PropertyChanged += Row_PropertyChanged;
                }
            }

            if (e.OldItems != null)
            {
                foreach (var row in e.OldItems.OfType<QuestionAdminRow>())
                {
                    row.PropertyChanged -= Row_PropertyChanged;
                }
            }

            RefreshActionStates();
        }

        private void Row_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(QuestionAdminRow.IsSelected))
            {
                RefreshActionStates();
            }
        }

        private void ManageQuestions_Loaded(object sender, RoutedEventArgs e)
        {
            PopulateFileCombo();
            PopulateVong3FileCombo();
        }

        private void PopulateFileCombo()
        {
            _questionFiles.Clear();

            var dataDir = PathHelpers.FindDataFolder();
            if (!Directory.Exists(dataDir))
            {
                MessageBox.Show(this, "Không tìm thấy thư mục Data.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var patterns = new[]
            {
                "vong1_questions_*.json",
                "vong2_question_*.json",
                "questions_*.json"
            };

            var files = new List<string>();
            foreach (var pattern in patterns)
            {
                files.AddRange(Directory.GetFiles(dataDir, pattern, SearchOption.TopDirectoryOnly));
            }

            files = files.Distinct(StringComparer.OrdinalIgnoreCase)
                         .OrderBy(Path.GetFileName)
                         .ToList();

            if (files.Count == 0)
            {
                MessageBox.Show(this, "Không tìm thấy file câu hỏi trong thư mục Data.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            foreach (var file in files)
            {
                _questionFiles.Add(new QuestionFileEntry(file));
            }

            FileCombo.ItemsSource = _questionFiles;

            // Tự chọn file đầu tiên
            if (_questionFiles.Count > 0)
            {
                FileCombo.SelectedIndex = 0;
            }
        }

        private void FileCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedFile = FileCombo.SelectedItem as QuestionFileEntry;
            LoadQuestionsFromSelectedFile();
        }

        private void FileComboV3_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedVong3File = FileComboV3.SelectedItem as QuestionFileEntry;
            LoadVong3QuestionsFromSelectedFile();
        }

        private void LoadQuestionsFromSelectedFile()
        {
            ClearRows();

            if (_selectedFile == null)
            {
                BtnSave.IsEnabled = BtnAdd.IsEnabled = BtnDelete.IsEnabled = BtnSelectAll.IsEnabled = BtnCancelNew.IsEnabled = false;
                return;
            }

            BtnSave.IsEnabled = BtnAdd.IsEnabled = true;

            try
            {
                string json = File.Exists(_selectedFile.FullPath) ? File.ReadAllText(_selectedFile.FullPath) : "";
                List<Question>? questions = null;
                if (!string.IsNullOrWhiteSpace(json))
                {
                    questions = JsonSerializer.Deserialize<List<Question>>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        ReadCommentHandling = JsonCommentHandling.Skip,
                        AllowTrailingCommas = true
                    });
                }

                if (questions == null)
                    questions = new List<Question>();

                foreach (var q in questions)
                {
                    Rows.Add(QuestionAdminRow.FromQuestion(q));
                }

                if (Rows.Count == 0)
                {
                    // thêm một dòng trống để tiện nhập liệu
                    Rows.Add(new QuestionAdminRow());
                }

                _newRows.Clear();
                RefreshActionStates();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không đọc được file câu hỏi:\n" + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearRows()
        {
            foreach (var row in Rows)
            {
                row.PropertyChanged -= Row_PropertyChanged;
            }
            Rows.Clear();
            _newRows.Clear();
            RefreshActionStates();
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var newRow = new QuestionAdminRow();
            Rows.Insert(0, newRow);
            _newRows.Add(newRow);
            Grid.SelectedItem = newRow;
            Grid.ScrollIntoView(newRow);
            Grid.UpdateLayout();
            Grid.CurrentCell = new DataGridCellInfo(newRow, Grid.Columns[1]);
            Grid.BeginEdit();
            RefreshActionStates();
        }

        private void BtnCancelNew_Click(object sender, RoutedEventArgs e)
        {
            if (_newRows.Count == 0) return;

            foreach (var row in _newRows.ToList())
            {
                Rows.Remove(row);
            }

            _newRows.Clear();
            RefreshActionStates();
        }

        private void BtnSelectAll_Click(object sender, RoutedEventArgs e)
        {
            if (Rows.Count == 0) return;

            bool hasUnselected = Rows.Any(r => !r.IsSelected);

            foreach (var row in Rows)
            {
                row.IsSelected = hasUnselected;
            }

            RefreshActionStates();
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var selected = Rows.Where(r => r.IsSelected).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, "Vui lòng chọn câu hỏi để xóa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(this, $"Bạn có chắc muốn xóa {selected.Count} câu hỏi đã chọn?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes)
                return;

            foreach (var row in selected)
            {
                Rows.Remove(row);
                _newRows.Remove(row);
            }

            RefreshActionStates();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedFile == null)
                return;

            // Validate rows
            bool hasError = false;
            bool isVong2 = _selectedFile?.FullPath.Contains("vong2", StringComparison.OrdinalIgnoreCase) ?? false;
            foreach (var row in Rows)
            {
                row.Validate(isVong2);
                if (row.HasError) hasError = true;
            }

            if (hasError)
            {
                MessageBox.Show(this, "Vui lòng sửa các ô được tô đỏ trước khi lưu.", "Lỗi dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var questions = Rows
                    .Select(r => r.ToQuestion(isVong2))
                    .Where(q => q != null && !string.IsNullOrWhiteSpace(q.Q))
                    .Select(q => q!)
                    .ToList();

                var json = JsonSerializer.Serialize(questions, _serializerOptions);
                if (_selectedFile != null)
                    File.WriteAllText(_selectedFile.FullPath, json);

                _newRows.Clear();
                RefreshActionStates();

                MessageBox.Show(this, "Lưu dữ liệu thành công.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không lưu được dữ liệu:\n" + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshActionStates()
        {
            BtnDelete.IsEnabled = Rows.Any(r => r.IsSelected);
            BtnSelectAll.IsEnabled = Rows.Count > 0;
            BtnCancelNew.IsEnabled = _newRows.Count > 0;
        }

        // ============================ VÒNG 3 ============================
        private void PopulateVong3FileCombo()
        {
            _vong3Files.Clear();
            var dataDir = PathHelpers.FindDataFolder();
            if (!Directory.Exists(dataDir)) return;

            var patterns = new[]
            {
                "vong3_question_easy.json",
                "vong3_question_normal.json",
                "vong3_question_hard.json"
            };

            var files = new List<string>();
            foreach (var pattern in patterns)
            {
                files.AddRange(Directory.GetFiles(dataDir, pattern, SearchOption.TopDirectoryOnly));
            }

            files = files.Distinct(StringComparer.OrdinalIgnoreCase)
                         .OrderBy(Path.GetFileName)
                         .ToList();

            foreach (var file in files)
            {
                _vong3Files.Add(new QuestionFileEntry(file));
            }

            FileComboV3.ItemsSource = _vong3Files;
            if (_vong3Files.Count > 0)
                FileComboV3.SelectedIndex = 0;
        }

        private void LoadVong3QuestionsFromSelectedFile()
        {
            ClearVong3Rows();
            if (_selectedVong3File == null)
            {
                BtnSaveV3.IsEnabled = BtnAddV3.IsEnabled = BtnDeleteV3.IsEnabled = BtnSelectAllV3.IsEnabled = BtnCancelNewV3.IsEnabled = false;
                return;
            }

            BtnSaveV3.IsEnabled = BtnAddV3.IsEnabled = true;

            try
            {
                string json = File.Exists(_selectedVong3File.FullPath) ? File.ReadAllText(_selectedVong3File.FullPath) : string.Empty;
                _currentV3Chars = string.Empty;
                Vong3FileFormat? data = null;
                if (!string.IsNullOrWhiteSpace(json))
                {
                    data = JsonSerializer.Deserialize<Vong3FileFormat>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        ReadCommentHandling = JsonCommentHandling.Skip,
                        AllowTrailingCommas = true
                    });
                }

                if (data != null)
                {
                    _currentV3Chars = data.chars ?? string.Empty;
                    if (data.questions != null)
                    {
                        foreach (var q in data.questions)
                        {
                            if (q != null)
                                Vong3Rows.Add(new Vong3Row { Answer = q.Answers ?? string.Empty });
                        }
                    }
                }

                if (Vong3Rows.Count == 0)
                {
                    Vong3Rows.Add(new Vong3Row());
                }

                _newVong3Rows.Clear();
                RefreshVong3ActionStates();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không đọc được file câu hỏi vòng 3:\n" + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearVong3Rows()
        {
            foreach (var row in Vong3Rows)
            {
                row.PropertyChanged -= Vong3Row_PropertyChanged;
            }
            Vong3Rows.Clear();
            _newVong3Rows.Clear();
            RefreshVong3ActionStates();
        }

        private void Vong3Rows_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (var row in e.NewItems.OfType<Vong3Row>())
                {
                    row.PropertyChanged += Vong3Row_PropertyChanged;
                }
            }

            if (e.OldItems != null)
            {
                foreach (var row in e.OldItems.OfType<Vong3Row>())
                {
                    row.PropertyChanged -= Vong3Row_PropertyChanged;
                }
            }

            RefreshVong3ActionStates();
        }

        private void Vong3Row_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Vong3Row.IsSelected))
            {
                RefreshVong3ActionStates();
            }
        }

        private void BtnAddV3_Click(object sender, RoutedEventArgs e)
        {
            var newRow = new Vong3Row();
            Vong3Rows.Insert(0, newRow);
            _newVong3Rows.Add(newRow);
            GridV3.SelectedItem = newRow;
            GridV3.ScrollIntoView(newRow);
            GridV3.UpdateLayout();
            GridV3.CurrentCell = new DataGridCellInfo(newRow, GridV3.Columns.Count > 1 ? GridV3.Columns[1] : GridV3.Columns[0]);
            GridV3.BeginEdit();
            RefreshVong3ActionStates();
        }

        private void BtnCancelNewV3_Click(object sender, RoutedEventArgs e)
        {
            if (_newVong3Rows.Count == 0) return;
            foreach (var row in _newVong3Rows.ToList())
                Vong3Rows.Remove(row);
            _newVong3Rows.Clear();
            RefreshVong3ActionStates();
        }

        private void BtnSelectAllV3_Click(object sender, RoutedEventArgs e)
        {
            if (Vong3Rows.Count == 0) return;
            bool hasUnselected = Vong3Rows.Any(r => !r.IsSelected);
            foreach (var r in Vong3Rows)
                r.IsSelected = hasUnselected;
            RefreshVong3ActionStates();
        }

        private void BtnDeleteV3_Click(object sender, RoutedEventArgs e)
        {
            var selected = Vong3Rows.Where(r => r.IsSelected).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, "Vui lòng chọn câu hỏi để xóa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var confirm = MessageBox.Show(this, $"Bạn có chắc muốn xóa {selected.Count} câu hỏi đã chọn?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;
            foreach (var r in selected)
            {
                Vong3Rows.Remove(r);
                _newVong3Rows.Remove(r);
            }
            RefreshVong3ActionStates();
        }

        private void BtnSaveV3_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedVong3File == null) return;

            // Validate
            bool hasError = false;
            foreach (var r in Vong3Rows)
            {
                r.Validate();
                if (r.HasError) hasError = true;
            }
            if (hasError)
            {
                MessageBox.Show(this, "Vui lòng sửa các ô được tô đỏ trước khi lưu.", "Lỗi dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Preserve previous chars if present; otherwise leave empty
                string chars = _currentV3Chars;
                if (string.IsNullOrEmpty(chars))
                {
                    // Try load again and keep chars
                    try
                    {
                        var json = File.ReadAllText(_selectedVong3File.FullPath);
                        var tmp = JsonSerializer.Deserialize<Vong3FileFormat>(json);
                        chars = tmp?.chars ?? string.Empty;
                    }
                    catch { }
                }

                var payload = new Vong3FileFormat
                {
                    chars = chars,
                    questions = Vong3Rows
                        .Select(r => new Vong3Answer { Answers = r.Answer?.Trim() ?? string.Empty })
                        .Where(q => !string.IsNullOrWhiteSpace(q.Answers))
                        .ToList()
                };

                var jsonOut = JsonSerializer.Serialize(payload, _serializerOptions);
                File.WriteAllText(_selectedVong3File.FullPath, jsonOut);

                _newVong3Rows.Clear();
                RefreshVong3ActionStates();
                MessageBox.Show(this, "Lưu dữ liệu thành công.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không lưu được dữ liệu:\n" + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshVong3ActionStates()
        {
            BtnDeleteV3.IsEnabled = Vong3Rows.Any(r => r.IsSelected);
            BtnSelectAllV3.IsEnabled = Vong3Rows.Count > 0;
            BtnCancelNewV3.IsEnabled = _newVong3Rows.Count > 0;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public class QuestionAdminRow : INotifyPropertyChanged
    {
        private bool _isSelected;
        private bool _hasError;
        private string? _errorDetail;

        public string QuestionText { get; set; } = string.Empty;
        public string Option1 { get; set; } = string.Empty;
        public string Option2 { get; set; } = string.Empty;
        public string Option3 { get; set; } = string.Empty;
        public string Option4 { get; set; } = string.Empty;
        public int AnswerIndex { get; set; }
        public string AnswerText { get; set; } = string.Empty;
        public string Tips { get; set; } = string.Empty;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }

        public bool HasError
        {
            get => _hasError;
            private set
            {
                if (_hasError != value)
                {
                    _hasError = value;
                    OnPropertyChanged(nameof(HasError));
                }
            }
        }

        public string? ErrorDetail
        {
            get => _errorDetail;
            private set
            {
                if (_errorDetail != value)
                {
                    _errorDetail = value;
                    OnPropertyChanged(nameof(ErrorDetail));
                }
            }
        }

        public void Validate(bool isVong2 = false)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(QuestionText))
                errors.Add("Câu hỏi không được bỏ trống");

            if (!isVong2)
            {
                var options = new[] { Option1, Option2, Option3, Option4 };
                if (options.Any(string.IsNullOrWhiteSpace))
                    errors.Add("Cần nhập đủ 4 lựa chọn");

                if (AnswerIndex < 0 || AnswerIndex > 3)
                    errors.Add("Đáp án đúng phải nằm trong khoảng 0-3");

                if (!string.IsNullOrWhiteSpace(AnswerText) && options.All(o => !string.Equals(o?.Trim(), AnswerText.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    // không bắt buộc nhưng cảnh báo nếu AnswerText không trùng lựa chọn nào
                    errors.Add("Đáp án (Answer) nên trùng với một lựa chọn");
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(AnswerText))
                    errors.Add("Đáp án không được bỏ trống");

                if (string.IsNullOrWhiteSpace(Tips))
                    errors.Add("Gợi ý không được bỏ trống");
            }

            HasError = errors.Count > 0;
            ErrorDetail = errors.Count > 0 ? string.Join("; ", errors) : null;
        }

        public Question? ToQuestion(bool isVong2 = false)
        {
            if (string.IsNullOrWhiteSpace(QuestionText))
                return null;

            var q = new Question
            {
                Q = QuestionText?.Trim()
            };

            if (isVong2)
            {
                // Vòng 2: chỉ có Q, Answer, Tips
                q.Answer = string.IsNullOrWhiteSpace(AnswerText) ? null : AnswerText.Trim();
                q.Tips = string.IsNullOrWhiteSpace(Tips) ? null : Tips.Trim();
                q.AnswerIndex = 0; // Sẽ bị ignore vì JsonIgnore(WhenWritingDefault)
            }
            else
            {
                // Vòng 1: có Q, Options, AnswerIndex
                q.Options = new[]
                {
                    Option1?.Trim() ?? string.Empty,
                    Option2?.Trim() ?? string.Empty,
                    Option3?.Trim() ?? string.Empty,
                    Option4?.Trim() ?? string.Empty
                };
                q.AnswerIndex = Math.Max(0, Math.Min(3, AnswerIndex));
            }

            return q;
        }

        public static QuestionAdminRow FromQuestion(Question? question)
        {
            var row = new QuestionAdminRow();
            if (question == null)
                return row;

            row.QuestionText = question.Q ?? string.Empty;

            if (question.Options != null && question.Options.Length >= 4)
            {
                row.Option1 = question.Options.ElementAtOrDefault(0) ?? string.Empty;
                row.Option2 = question.Options.ElementAtOrDefault(1) ?? string.Empty;
                row.Option3 = question.Options.ElementAtOrDefault(2) ?? string.Empty;
                row.Option4 = question.Options.ElementAtOrDefault(3) ?? string.Empty;
            }
            else
            {
                row.Option1 = question.Options?.ElementAtOrDefault(0) ?? string.Empty;
                row.Option2 = question.Options?.ElementAtOrDefault(1) ?? string.Empty;
                row.Option3 = question.Options?.ElementAtOrDefault(2) ?? string.Empty;
                row.Option4 = question.Options?.ElementAtOrDefault(3) ?? string.Empty;
            }

            row.AnswerIndex = question.AnswerIndex;
            row.AnswerText = question.Answer ?? string.Empty;
            row.Tips = question.Tips ?? string.Empty;
            return row;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

    public class Vong3Row : INotifyPropertyChanged
    {
        private bool _isSelected;
        private bool _hasError;
        private string? _errorDetail;

        public string Answer { get; set; } = string.Empty;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }

        public bool HasError
        {
            get => _hasError;
            private set
            {
                if (_hasError != value)
                {
                    _hasError = value;
                    OnPropertyChanged(nameof(HasError));
                }
            }
        }

        public string? ErrorDetail
        {
            get => _errorDetail;
            private set
            {
                if (_errorDetail != value)
                {
                    _errorDetail = value;
                    OnPropertyChanged(nameof(ErrorDetail));
                }
            }
        }

        public void Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Answer))
                errors.Add("Đáp án không được bỏ trống");
            HasError = errors.Count > 0;
            ErrorDetail = errors.Count > 0 ? string.Join("; ", errors) : null;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public record QuestionFileEntry(string FullPath)
    {
        public string DisplayName => Path.GetFileName(FullPath);
    }

    public class Vong3FileFormat
    {
        public string? chars { get; set; }
        public List<Vong3Answer> questions { get; set; } = new();
    }

    public class Vong3Answer
    {
        public string? Answers { get; set; }
    }
}
