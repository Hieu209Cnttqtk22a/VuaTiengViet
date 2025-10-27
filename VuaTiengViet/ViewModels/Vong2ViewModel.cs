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
    public class Vong2ViewModel : INotifyPropertyChanged
    {
    public enum AiUseResult { Failed, NotEnoughCoins, Pushed, AutoSkipped, LimitReached }
        // ===== Services & player =====
        private readonly PlayerDataStore _playerStore = new();
        private PlayerData? _player = new();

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

        // ===== Texts =====
        public string PlayerText => PlayerName;
        public string PlayerSubtitle => IsAdmin ? "Admin" : "Người chơi";
        public string ScoreText => $"{Score:N0}";
        public string HighScoreText => $"{HighScore:N0}";
        public string CoinsText => $"{Coins:N0}";
        public string QuestionIndexText => $"Câu {QuestionIndex + 1}/{TotalQuestions}";
    public string TimerText => $"{TimeLeft}s";

        private void RaisePlayerTexts()
        {
            OnPropertyChanged(nameof(PlayerText));
            OnPropertyChanged(nameof(PlayerSubtitle));
            OnPropertyChanged(nameof(ScoreText));
            OnPropertyChanged(nameof(HighScoreText));
            OnPropertyChanged(nameof(CoinsText));
        }

        // ===== Game state =====
    public int Score { get; private set; }
        public int HighScore => _player?.HighestScore ?? 0;
        public int Coins => _player?.Coins ?? 0;

        private int _questionIndex;
        public int QuestionIndex
        {
            get => _questionIndex;
            private set
            {
                _questionIndex = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(QuestionIndexText));
            }
        }

        public int TotalQuestions { get; private set; }

        // ===== Timer =====
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) }; // ~60 FPS
        private DateTime _lastTick;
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

        public int TimeLeft => (int)Math.Ceiling(Math.Max(0, RemainingSeconds));

    public double TotalSeconds { get; private set; } = 30;
    public IReadOnlyList<double> TimerMarkers { get; } = new double[] { 5, 10, 16, 22 };

        // ===== Question =====
        private Question? _currentQuestion;
        public string QuestionText => _currentQuestion?.Q ?? "";
        public string TipsText => _currentQuestion?.Tips ?? "";

    private List<Question> _questions = new();
        private string _selectedDifficulty = "Dễ";

        // ===== Sorting game (preserve slot positions) =====
        public class CharSlot : INotifyPropertyChanged
        {
            private bool _isTaken;
            public char Value { get; }
            public int OriginalIndex { get; }
            public bool IsTaken
            {
                get => _isTaken;
                set
                {
                    if (_isTaken == value) return;
                    _isTaken = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsTaken)));
                }
            }

            public CharSlot(char v, int idx)
            {
                Value = v;
                OriginalIndex = idx;
                _isTaken = false;
            }

            public event PropertyChangedEventHandler? PropertyChanged;
        }

        public ObservableCollection<CharSlot> Characters { get; } = new ObservableCollection<CharSlot>();
        public ObservableCollection<CharSlot> CurrentAnswerChars { get; } = new ObservableCollection<CharSlot>();
        public ObservableCollection<AnswerSlot> AnswerSlots { get; } = new ObservableCollection<AnswerSlot>();

        // Build answer from AnswerSlots in order (not CurrentAnswerChars which may be out of order after remove/add)
        public string CurrentAnswer => new string(AnswerSlots.Where(s => !s.IsEmpty).Select(s => s.CharSlot!.Value).ToArray());
        
        // Placeholder for answer slots
        public class AnswerSlot : INotifyPropertyChanged
        {
            public int Index { get; set; }
            
            private CharSlot? _charSlot;
            public CharSlot? CharSlot
            {
                get => _charSlot;
                set
                {
                    if (_charSlot != value)
                    {
                        _charSlot = value;
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CharSlot)));
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEmpty)));
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayValue)));
                    }
                }
            }
            
            public bool IsEmpty => CharSlot == null;
            public string DisplayValue => CharSlot?.Value.ToString() ?? "";
            
            public event PropertyChangedEventHandler? PropertyChanged;
        }

        // Commands
        public ICommand AddCharacterCommand { get; }
        public ICommand RemoveCharacterCommand { get; }
        public ICommand RemoveLastCharacterCommand { get; }
        public ICommand ConfirmCommand { get; }
        public ICommand UndoCommand { get; }
        public ICommand SkipCommand { get; }

        // Controls whether skip is available for the current question
    public bool CanSkip { get; private set; } = true;
    public bool Can5050 { get; private set; } = false; // Not applicable in Vòng 2, keep for binding compatibility
    private const int MaxAiUsesPerRound = 5;
    private int _aiUses = 0;
    public int AiUsesLeft => Math.Max(0, MaxAiUsesPerRound - _aiUses);
    public bool CanUseAI => !Answered && _aiUses < MaxAiUsesPerRound;
    public string AiTooltip => $"AI còn {AiUsesLeft} lần";

        // State for view/control flow
        public bool Answered { get; private set; } = false;
    // Track consecutive correct answers to award coins
    private int _correctStreak = 0;

        // Events similar to Vòng 1 for UI to react
        public event Action? OnGameEnded;
        public event Action<string>? OnToast;

        private List<Question> _poolEasy = new();
        private List<Question> _poolNormal = new();
        private List<Question> _poolHard = new();

        public Vong2ViewModel()
        {
            AddCharacterCommand = new RelayCommand(p => AddCharacter((CharSlot)p!));
            RemoveCharacterCommand = new RelayCommand(p => RemoveCharacter((CharSlot)p!));
            RemoveLastCharacterCommand = new RelayCommand(p => RemoveLastCharacter((AnswerSlot)p!));
            ConfirmCommand = new RelayCommand(_ => ConfirmAnswer());
            UndoCommand = new RelayCommand(_ => UndoLast());
            SkipCommand = new RelayCommand(_ => Skip(), _ => CanSkip);

            // Read admin flag from application properties (set by LoginWindow)
            try
            {
                IsAdmin = System.Windows.Application.Current.Properties["IsAdmin"] as bool? ?? false;
            }
            catch { IsAdmin = false; }

            // Load selected difficulty
            try
            {
                var prefs = UserPrefsStore.Load();
                _selectedDifficulty = string.IsNullOrWhiteSpace(prefs.SelectedDifficulty) ? "Dễ" : prefs.SelectedDifficulty;
            }
            catch { _selectedDifficulty = "Dễ"; }

            // Load questions from file
            LoadQuestions();

            // Timer tick hookup
            _timer.Tick += (_, __) => TickTimer();

            // Start game
            StartGame();
        }

        public void StartGame()
        {
            Score = 0;
                _correctStreak = 0;
            QuestionIndex = -1;
            _aiUses = 0;
            OnPropertyChanged(nameof(AiUsesLeft));
            OnPropertyChanged(nameof(CanUseAI));
            OnPropertyChanged(nameof(AiTooltip));
            NextQuestion();
        }

        // Allow continuing from a carried score (e.g., after Vòng 1)
        public void SetCarryScore(int baseScore)
        {
            if (baseScore < 0) baseScore = 0;
            Score = baseScore;
            OnPropertyChanged(nameof(Score));
            OnPropertyChanged(nameof(ScoreText));
        }

        public void NextQuestion()
        {
            _timer.Stop();
            Answered = false;
            CanSkip = true;
            OnPropertyChanged(nameof(Answered));
            OnPropertyChanged(nameof(CanSkip));
            OnPropertyChanged(nameof(CanUseAI));

            QuestionIndex++;
            if (QuestionIndex >= TotalQuestions)
            {
                EndGame();
                return;
            }

            LoadQuestion();

            RemainingSeconds = TotalSeconds;
            _lastTick = DateTime.Now;
            _timer.Start();
        }

        private void LoadQuestion()
        {
            if (_questions.Count == 0 || QuestionIndex >= _questions.Count) return;

            _currentQuestion = _questions[QuestionIndex];
            Characters.Clear();
            var tips = _currentQuestion.Tips ?? "";
            var chars = tips.Replace("/", "").ToCharArray(); // Remove slashes and get chars
            for (int i = 0; i < chars.Length; i++)
            {
                Characters.Add(new CharSlot(chars[i], i));
            }
            CurrentAnswerChars.Clear();
            
            // Initialize answer slots based on correct answer length
            AnswerSlots.Clear();
            var correctAnswer = _currentQuestion.Answer ?? "";
            for (int i = 0; i < correctAnswer.Length; i++)
            {
                AnswerSlots.Add(new AnswerSlot { Index = i });
            }
            
            OnPropertyChanged(nameof(QuestionText));
            OnPropertyChanged(nameof(TipsText));
            OnPropertyChanged(nameof(CurrentAnswer));
            OnPropertyChanged(nameof(CanSkip));
        }

        public void Skip()
        {
            if (!CanSkip) return;

            // Reset the current answer for the sorting task and mark skip used
            foreach (var c in Characters) c.IsTaken = false;
            CurrentAnswerChars.Clear();
            
            // Clear answer slots
            foreach (var answerSlot in AnswerSlots)
            {
                answerSlot.CharSlot = null;
            }

            CanSkip = false;
            OnPropertyChanged(nameof(CanSkip));
            Answered = true;
            // Skipping breaks the correct streak
            _correctStreak = 0;
            OnPropertyChanged(nameof(Answered));
            OnPropertyChanged(nameof(CanUseAI));
        }

        // Admin-only: Skip to specific question
        public bool SkipToQuestion(int targetIndex)
        {
            if (!IsAdmin) return false;
            if (targetIndex < 0 || targetIndex >= TotalQuestions) return false;
            if (targetIndex == QuestionIndex) return false;

            // Jump directly to the target question
            QuestionIndex = targetIndex;
            LoadQuestion();
            
            return true;
        }

        private static string QuestionKey(Question q)
        {
            if (q == null) return string.Empty;
            return ($"{q.Q ?? string.Empty}|{q.Answer ?? string.Empty}|{q.AnswerIndex}").Trim();
        }

        private List<Question> GetPoolForCurrentDifficulty()
        {
            var diff = (_selectedDifficulty ?? "Dễ").Trim();
            if (string.Equals(diff, "Khó", StringComparison.OrdinalIgnoreCase)) return _poolHard;
            if (string.Equals(diff, "Trung Bình", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(diff, "TrungBình", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(diff, "TrungBinh", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(diff, "Normal", StringComparison.OrdinalIgnoreCase)) return _poolNormal;
            return _poolEasy;
        }

        public void ReshuffleCurrentQuestion()
        {
            if (_questions.Count == 0) return;
            if (QuestionIndex < 0 || QuestionIndex >= _questions.Count) return;

            var pool = GetPoolForCurrentDifficulty();
            if (pool == null || pool.Count == 0) return;

            var currentKey = QuestionKey(_questions[QuestionIndex]);
            Question? next = null;
            int guard = 0;
            while (guard++ < 16)
            {
                var candidate = pool[_rng.Next(pool.Count)];
                if (candidate == null)
                {
                    next = candidate;
                    break;
                }
                if (!string.Equals(QuestionKey(candidate), currentKey, StringComparison.Ordinal))
                {
                    next = candidate;
                    break;
                }
            }

            if (next == null) return;

            _questions[QuestionIndex] = next;
            Answered = false;
            CanSkip = true;
            OnPropertyChanged(nameof(Answered));
            OnPropertyChanged(nameof(CanSkip));
            OnPropertyChanged(nameof(CanUseAI));

            LoadQuestion();

            RemainingSeconds = TotalSeconds;
            _lastTick = DateTime.Now;
            _timer.Stop();
        }

        // ===== AI Assist (replaces 50:50): costs 30 coins, pushes 1 correct char; if >60% filled then auto-skip (no points)
        public AiUseResult UseAI()
        {
            if (_aiUses >= MaxAiUsesPerRound)
            {
                OnToast?.Invoke($"AI đã dùng hết {MaxAiUsesPerRound} lần trong ván này.");
                return AiUseResult.LimitReached;
            }
            if (_player == null) return AiUseResult.Failed;
            // Admins bypass coin cost for AI
            if (!IsAdmin)
            {
                if (_player.Coins < 30)
                {
                    OnToast?.Invoke("Không đủ coins để dùng AI (cần 30).");
                    return AiUseResult.NotEnoughCoins;
                }
            }

            var correct = _currentQuestion?.Answer ?? string.Empty;
            if (string.IsNullOrWhiteSpace(correct)) return AiUseResult.Failed;

            // Next index to fill is current answer length
            int idxToFill = CurrentAnswerChars.Count;
            if (idxToFill >= correct.Length) idxToFill = correct.Length - 1;
            if (idxToFill < 0) return AiUseResult.Failed;

            char needed = correct[idxToFill];
            var slot = Characters
                .Where(c => !c.IsTaken && c.Value == needed)
                .OrderBy(c => c.OriginalIndex)
                .FirstOrDefault();
            if (slot == null)
            {
                // Cannot find a matching free character to push
                OnToast?.Invoke("AI không thể đẩy ký tự phù hợp lúc này.");
                return AiUseResult.Failed;
            }

            // Spend coins (skip for admins)
            if (!IsAdmin)
            {
                _player.Coins -= 30;
                SavePlayer();
                RaisePlayerTexts();
            }

            _aiUses++;
            OnPropertyChanged(nameof(AiUsesLeft));
            OnPropertyChanged(nameof(CanUseAI));
            OnPropertyChanged(nameof(AiTooltip));

            // Push character and update answer slot
            slot.IsTaken = true;
            CurrentAnswerChars.Add(slot);
            
            // Update corresponding answer slot
            var emptySlot = AnswerSlots.FirstOrDefault(s => s.IsEmpty);
            if (emptySlot != null)
            {
                emptySlot.CharSlot = slot;
            }
            
            OnPropertyChanged(nameof(CurrentAnswer));

            // Check fill ratio after push
            double fillRatio = (double)CurrentAnswerChars.Count / Math.Max(1, correct.Length);
            if (fillRatio > 0.6)
            {
                _correctStreak = 0; // using AI to this extent breaks the streak
                Answered = true;
                CanSkip = false;
                OnPropertyChanged(nameof(Answered));
                OnPropertyChanged(nameof(CanSkip));
                OnPropertyChanged(nameof(CanUseAI));
                return AiUseResult.AutoSkipped;
            }

            return AiUseResult.Pushed;
        }

        private void AddCharacter(CharSlot slot)
        {
            if (slot == null) return;
            if (slot.IsTaken) return;
            
            // Find next empty answer slot
            var emptySlot = AnswerSlots.FirstOrDefault(s => s.IsEmpty);
            if (emptySlot == null) return; // No more space
            
            // mark taken and add to answer
            slot.IsTaken = true;
            CurrentAnswerChars.Add(slot);
            emptySlot.CharSlot = slot;
            
            OnPropertyChanged(nameof(CurrentAnswer));
        }

        private void RemoveCharacter(CharSlot slot)
        {
            if (slot == null) return;
            if (!slot.IsTaken) return;
            
            slot.IsTaken = false;
            CurrentAnswerChars.Remove(slot);
            
            // Find and clear the corresponding answer slot
            var answerSlot = AnswerSlots.FirstOrDefault(s => s.CharSlot == slot);
            if (answerSlot != null)
            {
                answerSlot.CharSlot = null;
            }
            
            OnPropertyChanged(nameof(CurrentAnswer));
        }

        private void RemoveLastCharacter(AnswerSlot clickedSlot)
        {
            // When clicking on an answer slot, remove the character from this specific slot
            if (clickedSlot == null) return;
            
            // Only remove if this slot is filled
            if (clickedSlot.IsEmpty) return;
            
            var charSlot = clickedSlot.CharSlot;
            if (charSlot != null)
            {
                charSlot.IsTaken = false;
                CurrentAnswerChars.Remove(charSlot);
                clickedSlot.CharSlot = null;
                OnPropertyChanged(nameof(CurrentAnswer));
            }
        }

        public bool ConfirmAnswer()
        {
            // Dừng timer ngay khi trả lời
            _timer.Stop();
            
            // Check if correct
            var answer = new string(CurrentAnswerChars.Select(s => s.Value).ToArray());
            var correct = _currentQuestion?.Answer ?? "";
            bool isCorrect = string.Equals(answer, correct, StringComparison.Ordinal);
            if (isCorrect)
            {
                // Giống Vòng 1: điểm theo mốc thời gian và nhân hệ số độ khó
                int basePts = ComputeTimeBracketPoints(RemainingSeconds);
                double mult = DifficultyMultiplier; // Easy=1.0, Normal=1.2, Hard=1.5
                int gained = (int)Math.Round(basePts * mult, MidpointRounding.AwayFromZero);
                Score += gained;
                // Update correct streak and award coins every 3
                _correctStreak++;
                if (_correctStreak % 3 == 0 && _player != null)
                {
                    _player.Coins += 10;
                    SavePlayer();
                }
                if (_player != null && Score > _player.HighestScore)
                {
                    _player.HighestScore = Score;
                }
                
                // Cập nhật điểm theo mức độ
                if (_player != null)
                {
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
                }
                
                OnPropertyChanged(nameof(Score));
                OnPropertyChanged(nameof(ScoreText));
            }
            else
            {
                // Wrong -> reset streak
                _correctStreak = 0;
            }

            Answered = true;
            CanSkip = false;
            OnPropertyChanged(nameof(Answered));
            OnPropertyChanged(nameof(CanSkip));
            OnPropertyChanged(nameof(CanUseAI));
            return isCorrect;
        }

        private void UndoLast()
        {
            // Reset: mark all answer slots as not taken and clear the answer
            if (!CurrentAnswerChars.Any()) return;
            var returning = CurrentAnswerChars.ToArray();
            foreach (var slot in returning)
            {
                slot.IsTaken = false;
            }
            CurrentAnswerChars.Clear();
            
            // Clear all answer slots
            foreach (var answerSlot in AnswerSlots)
            {
                answerSlot.CharSlot = null;
            }
            
            OnPropertyChanged(nameof(CurrentAnswer));
        }

        private static readonly Random _rng = new Random();

        private static List<T> TakeRandom<T>(List<T> pool, int n)
        {
            var take = Math.Min(n, pool.Count);
            var selected = new List<T>(take);
            for (int i = 0; i < take; i++)
            {
                int idx = _rng.Next(pool.Count);
                selected.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            return selected;
        }

        private static void ShuffleInPlace<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void LoadQuestions()
        {
            // New logic: always load all pools, then compose according to the selected difficulty
            var dataDir = PathHelpers.FindDataFolder();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            try
            {
                var jsonE = File.ReadAllText(Path.Combine(dataDir, "vong2_question_easy.json"));
                _poolEasy = JsonSerializer.Deserialize<List<Question>>(jsonE, options) ?? new List<Question>();
            }
            catch { _poolEasy = new List<Question>(); }
            try
            {
                var jsonN = File.ReadAllText(Path.Combine(dataDir, "vong2_question_normal.json"));
                _poolNormal = JsonSerializer.Deserialize<List<Question>>(jsonN, options) ?? new List<Question>();
            }
            catch { _poolNormal = new List<Question>(); }
            try
            {
                var jsonH = File.ReadAllText(Path.Combine(dataDir, "vong2_question_hard.json"));
                _poolHard = JsonSerializer.Deserialize<List<Question>>(jsonH, options) ?? new List<Question>();
            }
            catch { _poolHard = new List<Question>(); }

            // Target distributions (exact counts and order by blocks)
            int targetTotal, needEasy, needNormal, needHard;
            var diff = (_selectedDifficulty ?? "Dễ").Trim();
            if (string.Equals(diff, "Khó", StringComparison.OrdinalIgnoreCase))
            {
                // Hard: 30 total → 12 easy, 12 normal, 6 hard
                targetTotal = 30; needEasy = 12; needNormal = 12; needHard = 6;
            }
            else if (string.Equals(diff, "Trung Bình", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(diff, "TrungBình", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(diff, "TrungBinh", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(diff, "Normal", StringComparison.OrdinalIgnoreCase))
            {
                // Medium: 25 total → 15 easy, 8 normal, 2 hard
                targetTotal = 25; needEasy = 15; needNormal = 8; needHard = 2;
            }
            else
            {
                // Easy: 20 total → 15 easy, 5 normal, 0 hard
                targetTotal = 20; needEasy = 15; needNormal = 5; needHard = 0;
            }
            // Compose blocks with de-duplication and order preserved: Easy → Normal → Hard
            List<Question> TakeDistinct(List<Question> src, int n, HashSet<string> used)
            {
                var uniq = src.Where(q => q != null)
                              .GroupBy(q => (q.Q ?? "") + "|" + (q.Answer ?? q.AnswerIndex.ToString()))
                              .Select(g => g.First()).ToList();
                ShuffleInPlace(uniq);
                var take = new List<Question>();
                foreach (var q in uniq)
                {
                    if (take.Count >= n) break;
                    var key = (q.Q ?? "") + "|" + (q.Answer ?? q.AnswerIndex.ToString());
                    if (used.Add(key)) take.Add(q);
                }
                return take;
            }

            var usedKeys = new HashSet<string>();
            var easyList = TakeDistinct(_poolEasy, needEasy, usedKeys);
            var normalList = TakeDistinct(_poolNormal, needNormal, usedKeys);
            var hardList = TakeDistinct(_poolHard, needHard, usedKeys);

            // Backfill shortages by priority Easy→Normal→Hard (for round 2 it's acceptable)
            int total = easyList.Count + normalList.Count + hardList.Count;
            if (total < targetTotal)
            {
                int need = targetTotal - total;
                var backfillPools = new List<List<Question>> { _poolEasy, _poolNormal, _poolHard };
                foreach (var p in backfillPools)
                {
                    if (need <= 0) break;
                    var add = TakeDistinct(p, need, usedKeys);
                    hardList.AddRange(add); // append to the end to keep order of blocks before
                    need -= add.Count;
                }
            }

            // Shuffle inside each block for randomness but keep block order
            ShuffleInPlace(easyList);
            ShuffleInPlace(normalList);
            ShuffleInPlace(hardList);

            var ordered = new List<Question>(targetTotal);
            ordered.AddRange(easyList);
            ordered.AddRange(normalList);
            ordered.AddRange(hardList);
            if (ordered.Count > targetTotal) ordered = ordered.Take(targetTotal).ToList();

            _questions = ordered;
            TotalQuestions = _questions.Count;
            OnPropertyChanged(nameof(TotalQuestions));
        }

        // ===== Difficulty exposure (for UI/score) =====
        public string SelectedDifficulty
        {
            get => _selectedDifficulty;
            set
            {
                var v = (value ?? "Dễ").Trim();
                if (_selectedDifficulty == v) return;
                _selectedDifficulty = v;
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

        // ===== Timer ticking =====
        private void TickTimer()
        {
            var now = DateTime.Now;
            if (_lastTick == default) _lastTick = now;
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
                    CanSkip = false;
                    OnPropertyChanged(nameof(Answered));
                    OnPropertyChanged(nameof(CanSkip));
                    // Time up breaks the correct streak
                    _correctStreak = 0;
                }
            }
        }

        public void PauseTimer() => _timer.Stop();
        public void ResumeTimer()
        {
            _lastTick = DateTime.Now;
            _timer.Start();
        }

        private void EndGame()
        {
            _timer.Stop();
            if (_player != null && Score > _player.HighestScore)
            {
                _player.HighestScore = Score;
            }
            
            // Cập nhật điểm theo mức độ
            if (_player != null)
            {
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
            }
            
            OnGameEnded?.Invoke();
        }

        private int ComputeTimeBracketPoints(double t)
        {
            // Vòng 2: dùng mốc cố định theo giây còn lại
            // 22–30s → 30 điểm; 16–22s → 22 điểm; 10–16s → 16 điểm; 5–10s → 10 điểm; 0–5s → 5 điểm; hết giờ → 0
            if (t > 22) return 30;
            if (t > 16) return 22;
            if (t > 10) return 16;
            if (t > 5)  return 10;
            if (t > 0)  return 5;
            return 0;
        }

        // ===== INotifyPropertyChanged =====
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}