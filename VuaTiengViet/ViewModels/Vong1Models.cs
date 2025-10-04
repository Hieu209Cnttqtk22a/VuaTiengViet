using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Threading;
using VuaTiengViet.DomainModels;
using VuaTiengViet.Services;
using static VuaTiengViet.Services.DebugLog;

namespace VuaTiengViet.ViewModels
{
    public enum OptionVisualState { Normal, Correct, Wrong, Disabled }

    public class Vong1ViewModel : INotifyPropertyChanged
    {
        // ===== Services & player =====
        private readonly PlayerDataStore _playerStore = new();
        private PlayerData _player = new();

        public bool IsAdmin { get; private set; }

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
                    _player.Username = newName;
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

            IsAdmin = System.Windows.Application.Current.Properties["IsAdmin"] as bool? ?? false;
            OnPropertyChanged(nameof(IsAdmin));
        }

        private void LoadPlayerFromApp()
        {
            var p = System.Windows.Application.Current.Properties["PlayerProfile"] as PlayerData;
            _player = p != null
                ? _playerStore.GetOrCreate(p.Email, p.Username)
                : _playerStore.GetOrCreate("guest@local", "Guest");

            IsAdmin = System.Windows.Application.Current.Properties["IsAdmin"] as bool? ?? false;
            OnPropertyChanged(nameof(IsAdmin));

            RaisePlayerTexts();
        }

        private void SavePlayer()
        {
            _player.UpdatedUtc = DateTime.UtcNow;
            _playerStore.Upsert(_player);
            RaisePlayerTexts();
        }

        private void RaisePlayerTexts()
        {
            OnPropertyChanged(nameof(PlayerText));
            OnPropertyChanged(nameof(CoinsText));
            OnPropertyChanged(nameof(Coins));
            OnPropertyChanged(nameof(HighScoreText));
        }

        public string PlayerText => $"Player: {_player?.Username ?? "—"}";
        public string CoinsText => $"Coins: {_player?.Coins ?? 0}";
        public int Coins => _player?.Coins ?? 0;
        public string HighScoreText => $"Highest: {_player?.HighestScore ?? 0}";

        // ===== Game state =====
        private readonly Random _rng = new();

    // Pool gốc theo độ khó và danh sách dùng trong trận
    private List<Question> _easyPool = new();
    private List<Question> _normalPool = new();
    private List<Question> _hardPool = new();

    // Hợp nhất tất cả câu hỏi (phục vụ thay câu, vv.)
    private List<Question> _allQuestions = new();
    private List<Question> _questions = new();

        // Lưu khóa câu đầu ván trước để đảm bảo ván mới câu đầu khác
        private string? _lastFirstKey;

        // Timer 60 FPS
    private readonly DispatcherTimer _timer;
        private DateTime _lastTick;
        public bool IsPaused { get; private set; }

        // Thời gian
        public double TotalSeconds { get; set; } = 20;
        private double _remainingSeconds;
        public double RemainingSeconds
        {
            get => _remainingSeconds;
            private set
            {
                if (Math.Abs(_remainingSeconds - value) > 0.0001)
                {
                    _remainingSeconds = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(TimeLeft));
                    OnPropertyChanged(nameof(TimerText));
                }
            }
        }

        public IReadOnlyList<double> TimerMarkers { get; } = new double[] { 5, 10, 14, 18 };

    private int _maxQuestions = 20;
        public bool ShuffleQuestions { get; set; } = true;
        public bool ShuffleOptions { get; set; } = true;

    // Độ khó được chọn từ màn menu ("Dễ", "Trung Bình", "Khó")
    private string _selectedDifficulty = "Dễ";

        public int CurrentIndex { get; private set; } = -1;
        public int Score { get; private set; } = 0;

        public int TimeLeft => (int)Math.Ceiling(Math.Max(0, RemainingSeconds));

        public bool Answered { get; private set; } = false;

        public OptionVisualState[] OptionStates { get; } = new OptionVisualState[4];
    public bool CanNext { get; private set; }
    public bool Can5050 { get; private set; }
        public bool CanSkip { get; private set; }
        public string FeedbackText { get; private set; } = "";

        private string[] _displayOptions = new string[4];
        private int _displayCorrectIndex = -1;
        private int _correctStreak = 0;

    private const int MaxFiftyFiftyUsesPerRound = 5;
    private int _fiftyFiftyUses = 0;

        public event PropertyChangedEventHandler? PropertyChanged;
        public event Action? OnGameEnded;
        public event Action<string>? OnToast;

        public Vong1ViewModel(string? jsonPath = null)
        {
            Info("Vong1ViewModel ctor start");
            LoadPlayerFromApp();

            // Nhận độ khó đã chọn từ App.Properties (mặc định: "Dễ")
            try
            {
                var appDiff = System.Windows.Application.Current.Properties["SelectedDifficulty"] as string;
                if (!string.IsNullOrWhiteSpace(appDiff))
                {
                    _selectedDifficulty = appDiff!;
                }
                else
                {
                    // fallback to persisted prefs
                    var prefs = UserPrefsStore.Load();
                    _selectedDifficulty = string.IsNullOrWhiteSpace(prefs.SelectedDifficulty) ? "Dễ" : prefs.SelectedDifficulty;
                }
            }
            catch { _selectedDifficulty = "Dễ"; }

            Info($"V1 difficulty selected: {_selectedDifficulty}");

            // Tải 3 pool theo file dữ liệu mới
            var dataDir = PathHelpers.FindDataFolder();
            var easyPath = Path.Combine(dataDir, "vong1_questions_easy.json");
            var normalPath = Path.Combine(dataDir, "vong1_questions_normal.json");
            var hardPath = Path.Combine(dataDir, "vong1_questions_hard.json");

            _easyPool = LoadQuestionsFromJson(easyPath, out var easyUsed);
            _normalPool = LoadQuestionsFromJson(normalPath, out var normalUsed);
            _hardPool = LoadQuestionsFromJson(hardPath, out var hardUsed);
            Info($"V1 data loaded: easy={_easyPool.Count} ({easyUsed}), normal={_normalPool.Count} ({normalUsed}), hard={_hardPool.Count} ({hardUsed})");

            // Hợp nhất để dùng cho ReplaceCurrentQuestion
            _allQuestions = _easyPool.Concat(_normalPool).Concat(_hardPool)
                                     .Where(q => q != null)
                                     .GroupBy(q => KeyFor(q))
                                     .Select(g => g.First())
                                     .ToList();
            Info($"V1 merged pool: {_allQuestions.Count} unique");

            // Xây danh sách câu hỏi theo độ khó đã chọn
            SetDistributionFor(_selectedDifficulty);
            _questions = BuildQuestionListForDifficulty(avoidFirstKey: null);
            Info($"V1 round built: {_questions.Count} questions (dist total={_distTotal}, e={_distEasy}, n={_distNormal}, h={_distHard})");

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _timer.Tick += (_, __) => TickHighFps();

            if (_questions.Count == 0)
            {
                FeedbackText = "Không có dữ liệu câu hỏi.";
                Error("V1 has zero questions after build");
                return;
            }

            try
            {
                StartGame(); // ván đầu tiên, không cần resample
                Info("V1 StartGame invoked");
            }
            catch (System.Exception ex)
            {
                Error("V1 StartGame failed", ex);
                throw;
            }
        }

        // ===== Helper: key nhận diện 1 câu =====
        private static string KeyFor(Question q) =>
            $"{q.Q}|{(q.Options is null ? "" : string.Join("|", q.Options))}|{q.AnswerIndex}";

        // ===== Helper: bốc & xáo danh sách dùng trong trận (cũ: cho 1 pool) =====
        private List<Question> BuildQuestionListShuffled(string? avoidFirstKey)
        {
            var list = _allQuestions.Where(q => q != null).ToList();
            if (ShuffleQuestions) list = list.OrderBy(_ => _rng.Next()).ToList();
            if (list.Count > _maxQuestions) list = list.Take(_maxQuestions).ToList();

            if (!string.IsNullOrEmpty(avoidFirstKey) && list.Count > 0 && KeyFor(list[0]) == avoidFirstKey)
            {
                for (int i = 1; i < list.Count; i++)
                {
                    if (KeyFor(list[i]) != avoidFirstKey)
                    {
                        (list[0], list[i]) = (list[i], list[0]);
                        break;
                    }
                }
            }
            return list;
        }

        // ===== Helper: phân phối số lượng theo độ khó đã chọn =====
        private void SetDistributionFor(string difficulty)
        {
            // Chuẩn hóa
            var d = (difficulty ?? "Dễ").Trim();
            if (string.Equals(d, "Khó", StringComparison.OrdinalIgnoreCase))
            {
                // Hard: 30 (12 easy, 12 normal, 6 hard)
                _maxQuestions = 30;
                _distTotal = 30; _distEasy = 12; _distNormal = 12; _distHard = 6;
            }
            else if (string.Equals(d, "Trung Bình", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(d, "TrungBình", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(d, "TrungBinh", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(d, "Normal", StringComparison.OrdinalIgnoreCase))
            {
                // Normal: 25 (15 easy, 8 normal, 2 hard)
                _maxQuestions = 25;
                _distTotal = 25; _distEasy = 15; _distNormal = 8; _distHard = 2;
            }
            else
            {
                // Easy: 20 (15 easy, 5 normal)
                _maxQuestions = 20;
                _distTotal = 20; _distEasy = 15; _distNormal = 5; _distHard = 0;
            }
        }

        // Lưu cấu hình phân phối hiện tại
        private int _distTotal = 20, _distEasy = 15, _distNormal = 5, _distHard = 0;

        // Lấy ngẫu nhiên n câu từ source, đảm bảo không trùng theo KeyFor
        private List<Question> SampleDistinct(List<Question> source, int count, HashSet<string> exclude)
        {
            var picks = new List<Question>();
            if (source == null || source.Count == 0 || count <= 0) return picks;

            var pool = source.Where(q => q != null && !exclude.Contains(KeyFor(q)))
                             .GroupBy(KeyFor).Select(g => g.First()).ToList();
            if (pool.Count <= count)
            {
                picks.AddRange(pool);
                return picks;
            }

            // Fisher-Yates style sampling without full shuffle for efficiency
            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                int idx = _rng.Next(pool.Count);
                picks.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            return picks;
        }

        // Xây danh sách câu hỏi theo phân phối độ khó, GIỮ THỨ TỰ KHỐI:
        // - Dễ trước, rồi Trung bình, cuối cùng Khó
        // - Mỗi khối có thể trộn ngẫu nhiên nội bộ (ShuffleQuestions), nhưng không trộn lẫn giữa các khối
        // - Đảm bảo không trùng câu (theo KeyFor) giữa toàn bộ danh sách; nếu thiếu thì bù theo ưu tiên
        private List<Question> BuildQuestionListForDifficulty(string? avoidFirstKey)
        {
            var used = new HashSet<string>();

            // Hàm chọn n câu theo thứ tự ưu tiên từ nhiều pool, không trùng used
            List<Question> TakeFromPoolsDistinct(int n, params List<Question>[] pools)
            {
                var block = new List<Question>(n);
                if (n <= 0) return block;

                foreach (var rawPool in pools)
                {
                    if (block.Count >= n) break;
                    if (rawPool == null || rawPool.Count == 0) continue;

                    // Lọc các câu chưa dùng và unique theo KeyFor
                    var pool = rawPool.Where(q => q != null && !used.Contains(KeyFor(q)))
                                      .GroupBy(KeyFor).Select(g => g.First()).ToList();

                    // Xáo nội bộ pool để đảm bảo ngẫu nhiên khi lấy
                    for (int i = pool.Count - 1; i > 0; i--)
                    {
                        int j = _rng.Next(i + 1);
                        (pool[i], pool[j]) = (pool[j], pool[i]);
                    }

                    foreach (var q in pool)
                    {
                        if (block.Count >= n) break;
                        var k = KeyFor(q);
                        if (used.Add(k)) block.Add(q);
                    }
                }

                return block;
            }

            // Số lượng cho từng khối theo độ khó đã đặt ở _dist*
            var easyBlock = TakeFromPoolsDistinct(_distEasy, _easyPool, _normalPool, _hardPool);   // ưu tiên dễ → thiếu mượn trung bình/hard
            var normalBlock = TakeFromPoolsDistinct(_distNormal, _normalPool, _easyPool, _hardPool); // ưu tiên trung bình
            var hardBlock = TakeFromPoolsDistinct(_distHard, _hardPool, _normalPool, _easyPool);   // ưu tiên khó

            // Nếu thiếu tổng so với _distTotal (thiếu dữ liệu), bù theo thứ tự khối để vẫn giữ cấu trúc
            int currentTotal = easyBlock.Count + normalBlock.Count + hardBlock.Count;
            if (currentTotal < _distTotal)
            {
                int need = _distTotal - currentTotal;
                var backfill = TakeFromPoolsDistinct(need, _easyPool, _normalPool, _hardPool);
                // bơm thêm vào cuối danh sách (sau khối hard) để không phá thứ tự các khối hiện có
                hardBlock.AddRange(backfill);
            }

            // Trộn NGẪU NHIÊN NỘI BỘ từng khối nếu bật ShuffleQuestions
            void ShuffleInPlace(List<Question> list)
            {
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = _rng.Next(i + 1);
                    (list[i], list[j]) = (list[j], list[i]);
                }
            }
            if (ShuffleQuestions)
            {
                ShuffleInPlace(easyBlock);
                ShuffleInPlace(normalBlock);
                ShuffleInPlace(hardBlock);
            }

            // Ghép theo THỨ TỰ KHỐI yêu cầu: Easy → Normal → Hard
            var result = new List<Question>(_distTotal);
            result.AddRange(easyBlock);
            result.AddRange(normalBlock);
            result.AddRange(hardBlock);

            // Cắt nếu thừa (trong trường hợp backfill vượt quá)
            if (result.Count > _distTotal) result = result.Take(_distTotal).ToList();

            // Đảm bảo câu đầu không trùng avoidFirstKey (khi chơi lại)
            if (!string.IsNullOrEmpty(avoidFirstKey) && result.Count > 1 && KeyFor(result[0]) == avoidFirstKey)
            {
                // tìm phần tử khác trong cùng khối easy trước, nếu không có thì swap với phần tử bất kỳ phía sau
                int swapIdx = -1;
                int easyEnd = easyBlock.Count; // ranh giới khối easy
                for (int i = 1; i < Math.Min(result.Count, easyEnd); i++)
                {
                    if (KeyFor(result[i]) != avoidFirstKey) { swapIdx = i; break; }
                }
                if (swapIdx == -1)
                {
                    for (int i = 1; i < result.Count; i++)
                    {
                        if (KeyFor(result[i]) != avoidFirstKey) { swapIdx = i; break; }
                    }
                }
                if (swapIdx > 0)
                    (result[0], result[swapIdx]) = (result[swapIdx], result[0]);
            }

            return result;
        }

        // ===== Public API =====
        public void StartGame(bool resample = false)
        {
            Info($"V1 StartGame(resample={resample})");
            // Khi chơi lại: resample để bộ câu hỏi mới, đảm bảo câu đầu khác ván trước
            if (resample)
            {
                string? avoid = (_questions.Count > 0) ? KeyFor(_questions[0]) : _lastFirstKey;
                // Giữ độ khó hiện tại và bốc lại theo phân phối
                SetDistributionFor(_selectedDifficulty);
                _questions = BuildQuestionListForDifficulty(avoid);
                Info($"V1 resampled: {_questions.Count} questions");
            }

            CurrentIndex = -1;
            Score = 0;
            _correctStreak = 0;
            _fiftyFiftyUses = 0;

            NextQuestion();
            Info("V1 NextQuestion called from StartGame");

            // lưu khóa câu đầu của ván hiện tại để tham chiếu lần sau
            _lastFirstKey = (_questions.Count > 0) ? KeyFor(_questions[0]) : null;
        }

        public void NextQuestion()
        {
            _timer.Stop();

            Array.Fill(OptionStates, OptionVisualState.Normal);
            Answered = false;
            CanNext = false;
            Can5050 = _fiftyFiftyUses < MaxFiftyFiftyUsesPerRound;
            CanSkip = true;

            CurrentIndex++;
            if (CurrentIndex >= _questions.Count)
            {
                EndGame();
                return;
            }

            PrepareDisplayForCurrentQuestion();

            RemainingSeconds = TotalSeconds;
            _lastTick = DateTime.Now;
            _timer.Start();

            RaiseAll();
        }

        // Expose difficulty info for UI/Code-behind
        public string SelectedDifficulty
        {
            get => _selectedDifficulty;
            set
            {
                var v = (value ?? "Dễ").Trim();
                if (_selectedDifficulty == v) return;
                _selectedDifficulty = v;
                // Update dependent state (distribution, multiplier display). Do not rebuild current round automatically to avoid mid-game disruption.
                SetDistributionFor(_selectedDifficulty);
                OnPropertyChanged();
                OnPropertyChanged(nameof(DifficultyMultiplier));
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

        public void Answer(int chosen)
        {
            if (Answered) return;
            _timer.Stop();

            if (HasValidAnswer)
            {
                if (chosen == CorrectIndex)
                {
                    int basePts = ComputeTimeBracketPoints(RemainingSeconds);
                    // Apply difficulty multiplier: Easy x1.0, Medium x1.2, Hard x1.5
                    var mult = DifficultyMultiplier;
                    int gained = (int)Math.Round(basePts * mult, MidpointRounding.AwayFromZero);
                    Score += gained;

                    _correctStreak++;
                    if (_correctStreak % 3 == 0)
                    {
                        _player.Coins += 5;
                        SavePlayer();
                    }

                    // Do not show bottom feedback text (popup already shows +points)
                    FeedbackText = string.Empty;
                    OptionStates[chosen] = OptionVisualState.Correct;
                }
                else
                {
                    _correctStreak = 0;
                    FeedbackText = string.Empty;
                    OptionStates[chosen] = OptionVisualState.Wrong;
                    OptionStates[CorrectIndex] = OptionVisualState.Correct;
                }
            }
            else
            {
                FeedbackText = string.Empty;
                OptionStates[chosen] = OptionVisualState.Wrong;
            }

            if (Score > _player.HighestScore)
            {
                _player.HighestScore = Score;
            }
            
            // Cập nhật điểm theo mức độ
            if (SelectedDifficulty == "Dễ" && Score > _player.HighestScoreEasy)
            {
                _player.HighestScoreEasy = Score;
            }
            else if (SelectedDifficulty == "Trung Bình" && Score > _player.HighestScoreNormal)
            {
                _player.HighestScoreNormal = Score;
            }
            else if (SelectedDifficulty == "Khó" && Score > _player.HighestScoreHard)
            {
                _player.HighestScoreHard = Score;
            }
            
            SavePlayer();

            Answered = true;
            CanNext = true;
            Can5050 = false;
            CanSkip = false;
            RaiseAll();
        }

        public void FiftyFifty()
        {
            if (!Can5050 || Answered || !HasValidAnswer)
            {
                if (!Answered && _fiftyFiftyUses >= MaxFiftyFiftyUsesPerRound)
                    OnToast?.Invoke($"50:50 đã dùng hết {MaxFiftyFiftyUsesPerRound} lần trong ván này.");
                return;
            }

            if (_fiftyFiftyUses >= MaxFiftyFiftyUsesPerRound)
            {
                OnToast?.Invoke($"50:50 đã dùng hết {MaxFiftyFiftyUsesPerRound} lần trong ván này.");
                Can5050 = false;
                RaiseAll();
                return;
            }

            if (!IsAdmin)
            {
                if (_player.Coins < 30)
                {
                    OnToast?.Invoke("Không đủ coins để dùng 50:50 (cần 30).");
                    RaiseAll();
                    return;
                }
                _player.Coins -= 30;
                SavePlayer();
            }

            var wrong = Enumerable.Range(0, 4)
                .Where(i => i != CorrectIndex && OptionStates[i] == OptionVisualState.Normal)
                .ToList();

            while (wrong.Count > 1)
            {
                int i = _rng.Next(wrong.Count);
                OptionStates[wrong[i]] = OptionVisualState.Disabled;
                wrong.RemoveAt(i);
            }

            _fiftyFiftyUses++;
            if (_fiftyFiftyUses >= MaxFiftyFiftyUsesPerRound)
                Can5050 = false;
            RaiseAll();
        }

        public void Skip()
        {
            if (!CanSkip) return;
            _timer.Stop();

            Answered = true;
            CanNext = true;
            Can5050 = false;
            CanSkip = false;

            if (HasValidAnswer)
                OptionStates[CorrectIndex] = OptionVisualState.Correct;

            _correctStreak = 0;
            RaiseAll();
        }

        // Admin-only: Skip to specific question
        public bool SkipToQuestion(int targetIndex)
        {
            if (!IsAdmin) return false;
            if (targetIndex < 0 || targetIndex >= _questions.Count) return false;
            if (targetIndex == CurrentIndex) return false;

            // Stop timer
            _timer.Stop();

            // Reset current question state
            Array.Fill(OptionStates, OptionVisualState.Normal);
            Answered = false;
            CanNext = false;
            Can5050 = _fiftyFiftyUses < MaxFiftyFiftyUsesPerRound;
            CanSkip = true;

            // Jump directly to the target question
            CurrentIndex = targetIndex;
            PrepareDisplayForCurrentQuestion();

            // Restart timer
            RemainingSeconds = TotalSeconds;
            _lastTick = DateTime.Now;
            _timer.Start();

            RaiseAll();
            return true;
        }

        // ===== Timer (high-FPS) =====
        private void TickHighFps()
        {
            var now = DateTime.Now;
            var dt = (now - _lastTick).TotalSeconds;
            _lastTick = now;

            RemainingSeconds -= dt;

            if (RemainingSeconds <= 0)
            {
                RemainingSeconds = 0;
                _timer.Stop();

                if (!Answered)
                {
                    Answered = true;
                    CanNext = true;
                    Can5050 = false;
                    CanSkip = false;

                    if (HasValidAnswer)
                        OptionStates[CorrectIndex] = OptionVisualState.Correct;

                    _correctStreak = 0;
                }
            }

            RaiseAll();
        }

        public void PauseTimer()
        {
            if (IsPaused) return;
            IsPaused = true;
            _timer?.Stop();
            OnPropertyChanged(nameof(IsPaused));
        }

        public void ResumeTimer()
        {
            if (!IsPaused) return;
            IsPaused = false;
            _timer?.Start();
            OnPropertyChanged(nameof(IsPaused));
        }

        /// <summary>
        /// Đổi sang câu hỏi khác ngay tại chỉ số hiện tại.
        /// Ưu tiên câu CHƯA dùng (0..CurrentIndex), nếu không có thì chọn ngẫu nhiên khác câu hiện tại.
        /// </summary>
        public void ReplaceCurrentQuestion()
        {
            if (CurrentIndex < 0 || CurrentIndex >= _questions.Count) return;

            var current = _questions[CurrentIndex];
            var usedKeys = new HashSet<string>(
                Enumerable.Range(0, CurrentIndex + 1)
                          .Where(i => i >= 0 && i < _questions.Count && _questions[i] != null)
                          .Select(i => KeyFor(_questions[i]))
            );

            var inListKeys = new HashSet<string>(_questions.Where(q => q != null).Select(KeyFor));

            var candidates = _allQuestions
                .Where(q => q != null)
                .Where(q => !usedKeys.Contains(KeyFor(q)) && !inListKeys.Contains(KeyFor(q)))
                .ToList();

            if (candidates.Count == 0)
            {
                candidates = _allQuestions.Where(q => q != null && KeyFor(q) != KeyFor(current)).ToList();
                if (candidates.Count == 0) return;
            }

            var chosen = candidates[_rng.Next(candidates.Count)];
            _questions[CurrentIndex] = chosen;

            Array.Fill(OptionStates, OptionVisualState.Normal);
            Answered = false;
            CanNext = false;
            Can5050 = _fiftyFiftyUses < MaxFiftyFiftyUsesPerRound;
            CanSkip = true;
            FeedbackText = "";

            PrepareDisplayForCurrentQuestion();
            RemainingSeconds = TotalSeconds;

            RaiseAll();
        }

        // ===== Computed / binding =====
        public Question? CurrentQuestion =>
            (CurrentIndex >= 0 && CurrentIndex < _questions.Count) ? _questions[CurrentIndex] : null;

        public int TotalQuestions => _questions?.Count ?? 0;

        private int CorrectIndex => _displayCorrectIndex;
        private bool HasValidAnswer => CorrectIndex is >= 0 and < 4;

        public string ScoreText => $"Score: {Score}";
        public string TimerText => $"Time: {TimeLeft}";
        public string QuestionIndexText => CurrentQuestion == null ? "" : $"Câu {CurrentIndex + 1}/{_questions.Count}";
        public string QuestionText => CurrentQuestion?.Q ?? "Invalid question data.";
        public string OptionAText => _displayOptions is { Length: 4 } ? $"A. {_displayOptions[0]}" : "";
        public string OptionBText => _displayOptions is { Length: 4 } ? $"B. {_displayOptions[1]}" : "";
        public string OptionCText => _displayOptions is { Length: 4 } ? $"C. {_displayOptions[2]}" : "";
        public string OptionDText => _displayOptions is { Length: 4 } ? $"D. {_displayOptions[3]}" : "";

        private void RaiseAll()
        {
            OnPropertyChanged(nameof(TotalQuestions));
            OnPropertyChanged(nameof(Answered));
            OnPropertyChanged(nameof(ScoreText));
            OnPropertyChanged(nameof(TimerText));
            OnPropertyChanged(nameof(TimeLeft));
            OnPropertyChanged(nameof(RemainingSeconds));
            OnPropertyChanged(nameof(QuestionIndexText));
            OnPropertyChanged(nameof(QuestionText));
            OnPropertyChanged(nameof(OptionAText));
            OnPropertyChanged(nameof(OptionBText));
            OnPropertyChanged(nameof(OptionCText));
            OnPropertyChanged(nameof(OptionDText));
            OnPropertyChanged(nameof(CanNext));
            OnPropertyChanged(nameof(Can5050));
            OnPropertyChanged(nameof(CanSkip));
            OnPropertyChanged(nameof(FeedbackText));
            OnPropertyChanged(nameof(OptionStates));
            OnPropertyChanged(nameof(FiftyFiftyUsesRemaining));
            OnPropertyChanged(nameof(FiftyFiftyTooltip));
            RaisePlayerTexts();
        }

        public int FiftyFiftyUsesRemaining => Math.Max(0, MaxFiftyFiftyUsesPerRound - _fiftyFiftyUses);
        public string FiftyFiftyTooltip => $"50/50 còn {FiftyFiftyUsesRemaining} lần";

        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // ===== Build đáp án hiển thị =====
        private void PrepareDisplayForCurrentQuestion()
        {
            _displayOptions = new string[4];
            _displayCorrectIndex = -1;

            var q = CurrentQuestion;
            if (q == null || q.Options == null || q.Options.Length != 4) return;

            if (!ShuffleOptions)
            {
                Array.Copy(q.Options, _displayOptions, 4);
                _displayCorrectIndex = q.AnswerIndex;
                return;
            }

            var idx = new[] { 0, 1, 2, 3 };
            for (int i = idx.Length - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (idx[i], idx[j]) = (idx[j], idx[i]);
            }

            for (int i = 0; i < 4; i++)
                _displayOptions[i] = q.Options[idx[i]];

            _displayCorrectIndex = (q.AnswerIndex >= 0 && q.AnswerIndex < 4)
                ? Array.IndexOf(idx, q.AnswerIndex)
                : -1;
        }

        // ===== JSON loader =====
        private static List<Question> LoadQuestionsFromJson(string path, out string usedPath)
        {
            usedPath = path;
            try
            {
                if (!File.Exists(path))
                {
                    // try to search upward from AppContext.BaseDirectory for Data/vong1_questions.json
                    var dir = new DirectoryInfo(AppContext.BaseDirectory);
                    for (int i = 0; i < 8 && dir != null; i++)
                    {
                        var candidate = Path.Combine(dir.FullName, "Data", Path.GetFileName(path));
                        if (File.Exists(candidate))
                        {
                            path = candidate;
                            usedPath = path;
                            break;
                        }
                        dir = dir.Parent;
                    }
                }

                if (!File.Exists(path)) return new();

                var json = File.ReadAllText(path);
                var opt = new JsonSerializerOptions
                {
                    ReadCommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true,
                    PropertyNameCaseInsensitive = true
                };
                var list = JsonSerializer.Deserialize<List<Question>>(json, opt) ?? new();
                return list
                    .Where(q => q != null && q.Options != null && q.Options.Length == 4 && !string.IsNullOrWhiteSpace(q.Q))
                    .ToList();
            }
            catch { return new(); }
        }

        private void EndGame()
        {
            _timer.Stop();
            if (Score > _player.HighestScore)
            {
                _player.HighestScore = Score;
            }
            
            // Cập nhật điểm theo mức độ
            if (SelectedDifficulty == "Dễ" && Score > _player.HighestScoreEasy)
            {
                _player.HighestScoreEasy = Score;
            }
            else if (SelectedDifficulty == "Trung Bình" && Score > _player.HighestScoreNormal)
            {
                _player.HighestScoreNormal = Score;
            }
            else if (SelectedDifficulty == "Khó" && Score > _player.HighestScoreHard)
            {
                _player.HighestScoreHard = Score;
            }
            
            SavePlayer();
            OnGameEnded?.Invoke();
        }

        private int ComputeTimeBracketPoints(double t)
        {
            if (t > 18) return 20;
            if (t > 14) return 18;
            if (t > 10) return 14;
            if (t > 5) return 10;
            if (t > 0) return 5;
            return 0;
        }
    }
}
