using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Threading;
using VuaTiengViet.DomainModels;
using VuaTiengViet.Services;

namespace VuaTiengViet.ViewModels
{
    public class Vong3ViewModel : INotifyPropertyChanged
    {
        // ===== Services & player =====
        private readonly PlayerDataStore _playerStore = new();
        private PlayerData? _player = new();

        public bool IsAdmin { get; private set; }

        public string PlayerText => PlayerName;
        public string PlayerSubtitle => IsAdmin ? "Admin" : "Người chơi";
        public string ScoreText => $"{Score:N0}";
        public string HighScoreText => $"{HighScore:N0}";
        public string CoinsText => $"{Coins:N0}";
        public string QuestionIndexText => $"Câu {QuestionIndex + 1}/{TotalQuestions}";
        public string TimerText => $"{TimeLeft}s";

        public string PlayerName
        {
            get => _player?.Username ?? "";
            set
            {
                var newName = (value ?? "").Trim();
                if ((_player?.Username ?? "") == newName) return;

                if (string.IsNullOrWhiteSpace(_player?.Email))
                    _player = _playerStore.GetOrCreate("guest@local", newName);
                else
                {
                    _player!.Username = newName;
                    SavePlayer();
                }
                RaisePlayerTexts();
                OnPropertyChanged();
            }
        }

        public void SetPlayerProfile(PlayerData p)
        {
            if (p == null) return;
            _player = _playerStore.GetOrCreate(p.Email, p.Username);
            RaisePlayerTexts();
            OnPropertyChanged(nameof(PlayerName));
        }
        private void SavePlayer()
        {
            if (_player != null)
            {
                _player.UpdatedUtc = DateTime.UtcNow;
                _playerStore.Upsert(_player);
                RaisePlayerTexts();
                try { System.Windows.Application.Current.Properties["PlayerProfile"] = _player; } catch { }
            }
        }
        private void RaisePlayerTexts()
        {
            OnPropertyChanged(nameof(PlayerText));
            OnPropertyChanged(nameof(PlayerSubtitle));
            OnPropertyChanged(nameof(ScoreText));
            OnPropertyChanged(nameof(HighScoreText));
            OnPropertyChanged(nameof(CoinsText));
            OnPropertyChanged(nameof(HasEnoughCoinsForTip));
            OnPropertyChanged(nameof(IsTipAvailable));
        }

        // ===== Game state =====
        public int Score { get; private set; }
        public int HighScore => _player?.HighestScore ?? 0;
        public int Coins => _player?.Coins ?? 0;

        private int _questionIndex;
        public int QuestionIndex
        {
            get => _questionIndex;
            private set { _questionIndex = value; OnPropertyChanged(); OnPropertyChanged(nameof(QuestionIndexText)); }
        }
        public int TotalQuestions { get; private set; }

        // ===== Timer =====
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
        private DateTime _lastTick;
        private double _remainingSeconds;
        public double RemainingSeconds
        {
            get => _remainingSeconds;
            private set { if (Math.Abs(_remainingSeconds - value) > 0.0001) { _remainingSeconds = value; OnPropertyChanged(); OnPropertyChanged(nameof(TimeLeft)); OnPropertyChanged(nameof(TimerText)); } }
        }
        public int TimeLeft => (int)Math.Ceiling(Math.Max(0, RemainingSeconds));
    public double TotalSeconds { get; private set; } = 30;
    public IReadOnlyList<double> TimerMarkers { get; } = new double[] { 5, 10, 16, 22 };

    // ===== Data from JSON =====
    private string _charPool = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    // Source pools per difficulty
    private List<string> _poolEasy = new();
    private List<string> _poolNormal = new();
    private List<string> _poolHard = new();
    // Composed per-round answers following distribution
    private List<string> _roundAnswers = new();
    private readonly Random _rng = new();

        // ===== Board =====
        public class Cell : INotifyPropertyChanged
        {
            public int Row { get; }
            public int Col { get; }
            private char _ch;
            public char Ch { get => _ch; set { if (_ch != value) { _ch = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Ch))); } } }
            private bool _selected;
            public bool IsSelected { get => _selected; set { if (_selected != value) { _selected = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected))); } } }
            public Cell(int r, int c, char ch) { Row = r; Col = c; _ch = ch; }
            public event PropertyChangedEventHandler? PropertyChanged;
        }
        public ObservableCollection<Cell> Cells { get; } = new();
        public int GridSize { get; private set; } = 10;
        public string TargetWord { get; private set; } = string.Empty;
        public string TipsText => "Chọn các ký tự liền nhau tạo thành từ mục tiêu";
        public string QuestionText => $"Tìm từ ({QuestionIndex + 1}/{TotalQuestions}):";

    private readonly List<(int row, int col)> _solutionCoords = new();
    private readonly List<Cell> _solutionPath = new();
    public IReadOnlyList<Cell> SolutionPath => _solutionPath;
    private bool _tipUsed;
    private const int TipCoinCost = 50;
    public int TipCost => TipCoinCost;
    public bool HasTipOption => !_tipUsed && _solutionPath.Count > 0;
    public bool HasEnoughCoinsForTip => IsAdmin || (_player?.Coins ?? 0) >= TipCoinCost;
    public bool IsTipAvailable => HasTipOption && HasEnoughCoinsForTip;
    private int _lastGain;
    public int LastGain => _lastGain;

    // Selection path (list preserves order player picked)
    private readonly List<Cell> _selection = new();
    public IEnumerable<Cell> Selection => _selection;

    public string SelectedWord => new string(_selection.Select(c => c.Ch).ToArray());

        // Commands
        public ICommand ConfirmCommand { get; }
        public ICommand UndoCommand { get; }

        // Flow
        public bool Answered { get; private set; }
        public event Action? OnGameEnded;
        public event Action<string>? OnToast;

        private string _selectedDifficulty = "Dễ";
        public string SelectedDifficulty
        {
            get => _selectedDifficulty;
            set
            {
                var normalized = string.IsNullOrWhiteSpace(value) ? "Dễ" : value.Trim();
                if (_selectedDifficulty == normalized) return;
                _selectedDifficulty = normalized;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DifficultyMultiplier));
                OnPropertyChanged(nameof(DifficultyDisplay));
            }
        }
        public double DifficultyMultiplier
        {
            get
            {
                var d = (_selectedDifficulty ?? "Dễ").Trim();
                if (string.Equals(d, "Khó", StringComparison.OrdinalIgnoreCase)) return 1.5;
                if (string.Equals(d, "Trung Bình", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(d, "TrungBình", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(d, "TrungBinh", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(d, "Normal", StringComparison.OrdinalIgnoreCase)) return 1.2;
                return 1.0; // Dễ
            }
        }

        public string DifficultyDisplay => $"{SelectedDifficulty} | x{DifficultyMultiplier:0.0}";

        public Vong3ViewModel()
        {
            ConfirmCommand = new RelayCommand(_ => ConfirmAnswer());
            UndoCommand = new RelayCommand(_ => ClearSelection());

            try { IsAdmin = System.Windows.Application.Current.Properties["IsAdmin"] as bool? ?? false; } catch { IsAdmin = false; }
            try { var prefs = UserPrefsStore.Load(); _selectedDifficulty = string.IsNullOrWhiteSpace(prefs.SelectedDifficulty) ? "Dễ" : prefs.SelectedDifficulty; } catch { _selectedDifficulty = "Dễ"; }

            LoadPools();
            OnPropertyChanged(nameof(SelectedDifficulty));
            OnPropertyChanged(nameof(DifficultyMultiplier));
            OnPropertyChanged(nameof(DifficultyDisplay));
            _timer.Tick += (_, __) => TickTimer();
            StartGame();
        }

        public void StartGame(bool resample = false)
        {
            if (resample || _roundAnswers.Count == 0)
            {
                ComposeRoundAnswers();
            }
            Score = 0; QuestionIndex = -1; Answered = false; NextQuestion();
        }
        public void SetCarryScore(int baseScore) { if (baseScore < 0) baseScore = 0; Score = baseScore; OnPropertyChanged(nameof(Score)); OnPropertyChanged(nameof(ScoreText)); }

        private void LoadPools()
        {
            // Load all pools; compose round answers separately
            var dataDir = PathHelpers.FindDataFolder();

            (string chars, List<string> answers) LoadOne(string file)
            {
                try
                {
                    var json = File.ReadAllText(Path.Combine(dataDir, file));
                    using var doc = JsonDocument.Parse(json);
                    string chars = doc.RootElement.TryGetProperty("chars", out var ch) ? (ch.GetString() ?? string.Empty) : string.Empty;
                    var answers = doc.RootElement.TryGetProperty("questions", out var qs)
                        ? qs.EnumerateArray()
                             .Select(e => e.TryGetProperty("Answers", out var a) ? a.GetString() ?? string.Empty : string.Empty)
                             .Where(s => !string.IsNullOrWhiteSpace(s))
                             .Select(s => Normalize(s))
                             .Distinct(StringComparer.Ordinal)
                             .ToList()
                        : new List<string>();
                    return (chars, answers);
                }
                catch
                {
                    return (string.Empty, new List<string>());
                }
            }

            var (charsE, ansE) = LoadOne("vong3_question_easy.json");
            var (charsN, ansN) = LoadOne("vong3_question_normal.json");
            var (charsH, ansH) = LoadOne("vong3_question_hard.json");
            _poolEasy = ansE; _poolNormal = ansN; _poolHard = ansH;

            string mergedChars = new string((charsE + charsN + charsH).ToUpperInvariant().Where(char.IsLetter).Distinct().ToArray());
            _charPool = string.IsNullOrWhiteSpace(mergedChars) ? "ABCDEFGHIJKLMNOPQRSTUVWXYZ" : mergedChars;

            // Initial composition
            ComposeRoundAnswers();
        }

        private static void ShuffleInPlace<T>(IList<T> list)
        {
            var rng = new Random();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void ComposeRoundAnswers()
        {
            int targetTotal, needEasy, needNormal, needHard;
            var diff = (_selectedDifficulty ?? "Dễ").Trim();
            if (string.Equals(diff, "Khó", StringComparison.OrdinalIgnoreCase))
            { targetTotal = 30; needEasy = 12; needNormal = 12; needHard = 6; }
            else if (string.Equals(diff, "Trung Bình", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(diff, "TrungBình", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(diff, "TrungBinh", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(diff, "Normal", StringComparison.OrdinalIgnoreCase))
            { targetTotal = 25; needEasy = 15; needNormal = 8; needHard = 2; }
            else
            { targetTotal = 20; needEasy = 15; needNormal = 5; needHard = 0; }

            List<string> TakeDistinct(List<string> src, int n, HashSet<string> used)
            {
                var uniq = src.Where(s => !string.IsNullOrWhiteSpace(s))
                              .Select(Normalize)
                              .Distinct(StringComparer.Ordinal)
                              .ToList();
                ShuffleInPlace(uniq);
                var take = new List<string>();
                foreach (var s in uniq)
                {
                    if (take.Count >= n) break;
                    if (used.Add(s)) take.Add(s);
                }
                return take;
            }

            var usedSet = new HashSet<string>(StringComparer.Ordinal);
            var blockEasy = TakeDistinct(_poolEasy, needEasy, usedSet);
            var blockNormal = TakeDistinct(_poolNormal, needNormal, usedSet);
            var blockHard = TakeDistinct(_poolHard, needHard, usedSet);

            int total = blockEasy.Count + blockNormal.Count + blockHard.Count;
            if (total < targetTotal)
            {
                int need = targetTotal - total;
                var backfillOrder = new List<List<string>> { _poolEasy, _poolNormal, _poolHard };
                foreach (var pool in backfillOrder)
                {
                    if (need <= 0) break;
                    var add = TakeDistinct(pool, need, usedSet);
                    blockHard.AddRange(add);
                    need -= add.Count;
                }
            }

            ShuffleInPlace(blockEasy);
            ShuffleInPlace(blockNormal);
            ShuffleInPlace(blockHard);
            var ordered = new List<string>(targetTotal);
            ordered.AddRange(blockEasy);
            ordered.AddRange(blockNormal);
            ordered.AddRange(blockHard);
            if (ordered.Count > targetTotal) ordered = ordered.Take(targetTotal).ToList();

            _roundAnswers = ordered;
            TotalQuestions = _roundAnswers.Count;
            OnPropertyChanged(nameof(TotalQuestions));
        }

        public void NextQuestion()
        {
            _timer.Stop();
            Answered = false;
            QuestionIndex++;
            if (QuestionIndex >= TotalQuestions) { EndGame(); return; }
            BuildBoard();
            RemainingSeconds = TotalSeconds;
            _lastTick = DateTime.Now;
            _timer.Start();
        }

        private void BuildBoard()
        {
            ClearSelection();
            Cells.Clear();
            _solutionCoords.Clear();
            _solutionPath.Clear();

            // Select from composed per-round list (block-distributed)
            if (_roundAnswers.Count == 0 || QuestionIndex < 0 || QuestionIndex >= _roundAnswers.Count) { TargetWord = ""; return; }
            var shown = (_roundAnswers[QuestionIndex] ?? string.Empty).Trim().ToUpperInvariant();
            TargetWord = Normalize(shown);
            // Publish header text
            OnPropertyChanged(nameof(TargetWord));
            OnPropertyChanged(nameof(QuestionText));
            OnPropertyChanged(nameof(TipsText));

            int n = Math.Max(3, shown.Length);
            GridSize = Math.Max(5, n + 2);
            OnPropertyChanged(nameof(GridSize));

            // Prepare board
            var board = new char[GridSize, GridSize];
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    board[r, c] = RandomChar();

            // Allow 4 directions: horizontal (left→right), vertical (top→bottom),
            // diagonal-right (top-left→bottom-right), diagonal-left (top-right→bottom-left)
            var dirs = new (int dr, int dc)[] { (0,1), (1,0), (1,1), (1,-1) };
            dirs = dirs.OrderBy(_ => _rng.Next()).ToArray();
            bool placed = false;
            foreach (var d in dirs)
            {
                var (dr, dc) = d;
                var starts = Enumerable.Range(0, GridSize * GridSize).Select(i => (i / GridSize, i % GridSize)).OrderBy(_ => _rng.Next());
                foreach (var (sr, sc) in starts)
                {
                    int er = sr + dr * (shown.Length - 1);
                    int ec = sc + dc * (shown.Length - 1);
                    if (er < 0 || er >= GridSize || ec < 0 || ec >= GridSize) continue;
                    // place
                    var coords = new List<(int row, int col)>(shown.Length);
                    for (int k = 0; k < shown.Length; k++)
                    {
                        int rr = sr + dr * k;
                        int cc = sc + dc * k;
                        board[rr, cc] = shown[k];
                        coords.Add((rr, cc));
                    }
                    _solutionCoords.Clear();
                    _solutionCoords.AddRange(coords);
                    placed = true; break;
                }
                if (placed) break;
            }

            // Emit cells
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                {
                    var cell = new Cell(r, c, board[r, c]);
                    Cells.Add(cell);
                }

            if (_solutionCoords.Count > 0)
            {
                _solutionPath.Clear();
                foreach (var (row, col) in _solutionCoords)
                {
                    var cell = Cells.FirstOrDefault(c => c.Row == row && c.Col == col);
                    if (cell != null)
                        _solutionPath.Add(cell);
                }
            }

            _tipUsed = false;
            _lastGain = 0;
            OnPropertyChanged(nameof(HasTipOption));
            OnPropertyChanged(nameof(HasEnoughCoinsForTip));
            OnPropertyChanged(nameof(IsTipAvailable));

            // Update top header target shown
            _currentShownTarget = shown;
            OnPropertyChanged(nameof(CurrentShownTarget));
        }

        private string _currentShownTarget = string.Empty;
        public string CurrentShownTarget => _currentShownTarget;

        private char RandomChar()
        {
            if (string.IsNullOrEmpty(_charPool)) return (char)('A' + _rng.Next(26));
            int idx = _rng.Next(_charPool.Length);
            return _charPool[idx];
        }

        public void ClearSelection()
        {
            foreach (var c in _selection) c.IsSelected = false;
            _selection.Clear();
            OnPropertyChanged(nameof(Selection));
            OnPropertyChanged(nameof(SelectedWord));
        }

        // Selection logic: allow free clicks, drag keeps contiguous convenience
        public void ToggleSelect(Cell cell, bool isDrag)
        {
            if (cell == null) return;

            if (_selection.Count == 0)
            {
                cell.IsSelected = true;
                _selection.Add(cell);
                OnPropertyChanged(nameof(Selection));
                OnPropertyChanged(nameof(SelectedWord));
                return;
            }

            if (_selection.Contains(cell))
            {
                if (!isDrag)
                {
                    cell.IsSelected = false;
                    _selection.Remove(cell);
                    OnPropertyChanged(nameof(Selection));
                    OnPropertyChanged(nameof(SelectedWord));
                }
                return;
            }

            var last = _selection[^1];
            int dr = cell.Row - last.Row;
            int dc = cell.Col - last.Col;

            if (!isDrag)
            {
                cell.IsSelected = true;
                _selection.Add(cell);
                OnPropertyChanged(nameof(Selection));
                OnPropertyChanged(nameof(SelectedWord));
                return;
            }

            if (Math.Abs(dr) > 1 || Math.Abs(dc) > 1 || (dr == 0 && dc == 0))
            {
                return;
            }

            cell.IsSelected = true;
            _selection.Add(cell);
            OnPropertyChanged(nameof(Selection));
            OnPropertyChanged(nameof(SelectedWord));
        }

        public bool ConfirmAnswer()
        {
            _timer.Stop();
            _lastGain = 0;
            if (!TryGetOrderedSelection(out var ordered))
            {
                // Keep timer paused; caller may decide to advance or resume
                return false;
            }

            var selectedWord = new string(ordered.Select(c => c.Ch).ToArray());
            var normalizedSelection = Normalize(selectedWord);
            var normalizedTarget = Normalize(_currentShownTarget);
            bool ok = string.Equals(normalizedSelection, normalizedTarget, StringComparison.Ordinal) ||
                      string.Equals(normalizedSelection, ReverseString(normalizedTarget), StringComparison.Ordinal);
            if (ok)
            {
                int basePts = ComputeTimeBracketPoints(RemainingSeconds);
                int gained = (int)Math.Round(basePts * DifficultyMultiplier, MidpointRounding.AwayFromZero);
                _lastGain = gained;
                Score += gained;
                if (_player != null && Score > _player.HighestScore) _player.HighestScore = Score;
                OnPropertyChanged(nameof(Score)); OnPropertyChanged(nameof(ScoreText));
                Answered = true;
            }
            else
            {
                // Wrong answer: do not resume timer here; view will auto-advance after showing feedback
            }
            return ok;
        }

        public void SkipCurrentQuestion()
        {
            _timer.Stop();
            NextQuestion();
        }

        public bool SkipToQuestion(int targetIndex)
        {
            if (targetIndex < 0 || targetIndex >= TotalQuestions) return false;
            _timer.Stop();
            QuestionIndex = targetIndex - 1;
            if (QuestionIndex < -1) QuestionIndex = -1;
            NextQuestion();
            return true;
        }

        public void ReshuffleCurrentQuestion()
        {
            if (QuestionIndex < 0 || QuestionIndex >= TotalQuestions) return;

            _timer.Stop();
            Answered = false;
            OnPropertyChanged(nameof(Answered));

            BuildBoard();
            RemainingSeconds = TotalSeconds;
            _lastTick = DateTime.Now;
        }

        public void Undo() => ClearSelection();

        public Cell? ApplyTipSelection()
        {
            if (!HasTipOption)
            {
                OnToast?.Invoke("Chức năng gợi ý không khả dụng cho câu này hoặc đã dùng rồi.");
                return null;
            }

            if (!HasEnoughCoinsForTip)
            {
                OnToast?.Invoke($"Không đủ coins để dùng gợi ý (cần {TipCoinCost}).");
                return null;
            }

            if (!IsAdmin)
            {
                if (_player == null)
                    return null;

                _player.Coins = Math.Max(0, _player.Coins - TipCoinCost);
                SavePlayer();
                OnPropertyChanged(nameof(Coins));
                OnPropertyChanged(nameof(CoinsText));
            }

            var targetCell = _solutionPath.FirstOrDefault(c => !_selection.Contains(c)) ?? _solutionPath[0];
            if (targetCell == null)
                return null;

            targetCell.IsSelected = true;
            if (!_selection.Contains(targetCell))
                _selection.Add(targetCell);

            _tipUsed = true;
            OnPropertyChanged(nameof(HasTipOption));
            OnPropertyChanged(nameof(HasEnoughCoinsForTip));
            OnPropertyChanged(nameof(IsTipAvailable));
            OnPropertyChanged(nameof(Selection));
            OnPropertyChanged(nameof(SelectedWord));
            return targetCell;
        }

        private static string Normalize(string s) => s?.Trim().ToUpperInvariant() ?? string.Empty;

        private static string ReverseString(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var arr = s.ToCharArray();
            Array.Reverse(arr);
            return new string(arr);
        }

        private bool TryGetOrderedSelection(out List<Cell> ordered)
        {
            ordered = new List<Cell>(_selection.Count);
            if (_selection.Count == 0) return false;
            if (_selection.Count == 1)
            {
                ordered.Add(_selection[0]);
                return true;
            }

            var map = new Dictionary<(int row, int col), Cell>(_selection.Count);
            foreach (var cell in _selection)
                map[(cell.Row, cell.Col)] = cell;

            var first = _selection[0];
            int dr = 0, dc = 0;
            foreach (var cell in _selection.Skip(1))
            {
                int diffRow = cell.Row - first.Row;
                int diffCol = cell.Col - first.Col;
                if (diffRow == 0 && diffCol == 0) continue;

                if (diffRow != 0 && diffCol != 0 && Math.Abs(diffRow) != Math.Abs(diffCol))
                    continue;

                dr = Math.Sign(diffRow);
                dc = Math.Sign(diffCol);
                break;
            }

            if (dr == 0 && dc == 0)
            {
                // All cells share row or column; determine direction explicitly
                bool sameRow = _selection.All(c => c.Row == first.Row);
                bool sameCol = _selection.All(c => c.Col == first.Col);
                if (sameRow && !sameCol)
                {
                    dr = 0;
                    dc = 1;
                }
                else if (sameCol && !sameRow)
                {
                    dr = 1;
                    dc = 0;
                }
                else
                {
                    return false;
                }
            }

            var lookup = new HashSet<(int row, int col)>(map.Keys);
            Cell? start = null;
            foreach (var cell in _selection)
            {
                if (!lookup.Contains((cell.Row - dr, cell.Col - dc)))
                {
                    start = cell;
                    break;
                }
            }

            if (start == null) return false;

            ordered.Add(start);
            for (int i = 1; i < _selection.Count; i++)
            {
                var prev = ordered[i - 1];
                int nextRow = prev.Row + dr;
                int nextCol = prev.Col + dc;
                if (!map.TryGetValue((nextRow, nextCol), out var nextCell))
                    return false;
                ordered.Add(nextCell);
            }

            return true;
        }

        private void TickTimer()
        {
            var now = DateTime.Now;
            if (_lastTick == default) _lastTick = now;
            var dt = (now - _lastTick).TotalSeconds;
            _lastTick = now;
            RemainingSeconds -= dt;
            if (RemainingSeconds <= 0)
            {
                RemainingSeconds = 0; _timer.Stop();
                if (!Answered) { Answered = true; }
            }
        }

        public void PauseTimer() => _timer.Stop();
        public void ResumeTimer() { _lastTick = DateTime.Now; _timer.Start(); }

        private int ComputeTimeBracketPoints(double t)
        {
            if (t > 22) return 30;
            if (t > 16) return 22;
            if (t > 10) return 16;
            if (t > 5)  return 10;
            if (t > 0)  return 5;
            return 0;
        }

        private void EndGame()
        {
            _timer.Stop();
            if (_player != null)
            {
                if (Score > _player.HighestScore) _player.HighestScore = Score;

                var diff = (SelectedDifficulty ?? "Dễ").Trim();
                if (diff.StartsWith("Kh", StringComparison.OrdinalIgnoreCase))
                {
                    if (Score > _player.HighestScoreHard) _player.HighestScoreHard = Score;
                }
                else if (diff.StartsWith("Tr", StringComparison.OrdinalIgnoreCase) || diff.StartsWith("No", StringComparison.OrdinalIgnoreCase))
                {
                    if (Score > _player.HighestScoreNormal) _player.HighestScoreNormal = Score;
                }
                else
                {
                    if (Score > _player.HighestScoreEasy) _player.HighestScoreEasy = Score;
                }

                SavePlayer();
            }
            OnGameEnded?.Invoke();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
