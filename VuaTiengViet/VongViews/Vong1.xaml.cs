using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;   // BlurEffect
using System.Windows.Documents;       // Run/Inlines
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Threading;
using VuaTiengViet.DomainModels;
using VuaTiengViet.ViewModels;
using VuaTiengViet.Services;

namespace VuaTiengViet.VongViews
{
    public partial class Vong1 : Window
    {
        private readonly Vong1ViewModel _vm;

        public bool ReturnToMenu { get; private set; } = false;
        // Set to true when Vong1 successfully launches Vong2 so callers can avoid shutting down the app
        public bool LaunchedVong2 { get; private set; } = false;

        // FX (timer markers)
        private readonly Random _rand = new Random();
        private double _lastRemaining = double.NaN;
    private readonly HashSet<double> _firedMarks = new HashSet<double>();

    private const double FxSpeedRatio = 0.15;
    // Shorter burst duration so explosion visuals clear faster
    private static readonly TimeSpan FxBurstDuration = TimeSpan.FromMilliseconds(600);
    private static readonly TimeSpan FxTextDuration = TimeSpan.FromMilliseconds(2200);

        // Popup
    // Keep popup visible long enough to complete the score animation
    private const int PopupCooldownMs = 2000;
        private const int PopupInMs = 160;
        private const int PopupOutMs = 110;
        private bool _popupActive = false;
        private bool _timeUpShown = false;

        // Pause state
        private bool _isPaused = false;

    // Popup score animation timer (kept as a field to avoid GC)
    private DispatcherTimer? _scoreAnimTimer;
    private System.Diagnostics.Stopwatch? _scoreAnimSw;

    public Vong1() : this(new Vong1ViewModel()) { }

        public Vong1(Vong1ViewModel vm)
        {
            try
            {
                DebugLog.Info("Vong1 InitializeComponent start");
                InitializeComponent();
                DebugLog.Info("Vong1 InitializeComponent done");
            }
            catch (Exception ex)
            {
                DebugLog.Error("Vong1 InitializeComponent failed", ex);
                throw;
            }

            _vm = vm;
            try
            {
                DataContext = _vm;
                DebugLog.Info("Vong1 DataContext set");
            }
            catch (Exception ex)
            {
                DebugLog.Error("Vong1 set DataContext failed", ex);
                throw;
            }

            BtnA.Click += (_, __) => OnAnswered(0);
            BtnB.Click += (_, __) => OnAnswered(1);
            BtnC.Click += (_, __) => OnAnswered(2);
            BtnD.Click += (_, __) => OnAnswered(3);

            Btn5050.Click += (_, __) => On5050();
            BtnSkip.Click += (_, __) => OnSkip();
            BtnSkipTo.Click += (_, __) => OnSkipToShow();
            BtnSkipToConfirm.Click += (_, __) => OnSkipToConfirm();
            BtnSkipToCancel.Click += (_, __) => OnSkipToCancel();

            BtnPause.Click += (_, __) => OnPause();
            BtnResume.Click += (_, __) => OnResume();
            BtnReplay.Click += (_, __) => OnReplay();
            BtnExit.Click += (_, __) => OnExitToMenu();

            // Surface simple toasts from VM to user using the in-app popup (avoid MessageBox duplicates)
            _vm.OnToast += msg =>
            {
                try
                {
                    var info = new SolidColorBrush(Color.FromRgb(14, 165, 233));
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        ShowPopup(msg, "ℹ", info, afterAction: () => { }, hideIcon: false, highlightToken: null, subline: null, colorizeIcon: false);
                    }));
                }
                catch { }
            };

            _vm.OnGameEnded += () =>
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    // Đảm bảo overlay tạm dừng không che popup
                    try
                    {
                        if (PauseOverlay.Visibility == Visibility.Visible)
                        {
                            PauseOverlay.Visibility = Visibility.Collapsed;
                            MainLayer.IsEnabled = true;
                            _isPaused = false;
                        }
                    }
                    catch { }

                    ShowEndRoundPopup(_vm.Score);
                }));
            };

            if (_vm is INotifyPropertyChanged inpc)
                inpc.PropertyChanged += VmOnPropertyChanged;

            TimerTrack.SizeChanged += (_, __) => { FxLayer?.Children.Clear(); RedrawMarkers(); };
        }

        // ===== Answered =====
        private void OnAnswered(int index)
        {
            if (_isPaused) return;

            // Tính điểm cơ bản theo thời gian còn lại trước khi câu bị đổi
            int baseGained = ComputeBracketPoints(_vm.RemainingSeconds);
            // Áp dụng hệ số theo độ khó để hiển thị đồng nhất với ViewModel
            double mult = 1.0;
            try { mult = _vm.DifficultyMultiplier; } catch { mult = 1.0; }
            int gained = (int)Math.Round(baseGained * mult, MidpointRounding.AwayFromZero);

            // capture previous coins to detect any coin gain during Answer()
            int prevCoins = 0;
            try { prevCoins = _vm.Coins; } catch { prevCoins = 0; }

            _vm.Answer(index);

            int coinDelta = 0;
            try { coinDelta = Math.Max(0, _vm.Coins - prevCoins); } catch { coinDelta = 0; }

            Dispatcher.BeginInvoke(new Action(() =>
            {
                bool isCorrect = false;
                try
                {
                    isCorrect = _vm.OptionStates != null &&
                                _vm.OptionStates.Length > index &&
                                _vm.OptionStates[index] == OptionVisualState.Correct;
                }
                catch { }

                Brush color = (Brush)FindResource(isCorrect ? "AnsCorrectBd" : "AnsWrongBd");
                string icon = isCorrect ? "🎉" : "✗";  // emoji mặc định, không tô màu
                string title = isCorrect ? "Trả lời đúng!" : "Trả lời sai!";
                // build subline: include points and coins if applicable (no multiplier text)
                string? sub = null;
                if (isCorrect)
                {
                    // use a lighter middle-dot separator (U+00B7) for visual balance
                    const string sep = " \u00B7 ";
                    if (gained > 0 && coinDelta > 0)
                        sub = $"+0.00 điểm{sep}+{coinDelta} coins"; // always animate from 0.00 for all difficulties
                    else if (gained > 0)
                        sub = "+0.00 điểm"; // always animate from 0.00 for all difficulties
                    else if (coinDelta > 0)
                        sub = $"+{coinDelta} coins";
                }

                // Với độ khó Trung Bình, chạy animation tăng điểm trong popup
                // (Hiệu ứng: đếm từ +0.00 lên +gained với 2 chữ số thập phân)

                ShowPopup(title, icon, color,
                          afterAction: () => _vm.NextQuestion(),
                          hideIcon: false, highlightToken: null,
                          subline: sub,
                          colorizeIcon: false); // KHÔNG tô màu icon -> giữ màu mặc định

                // Fire animation for all difficulties if applicable (safe timer-based)
                if (isCorrect && gained > 0)
                {
                    try
                    {
                        // Prefer direct field if generated; fallback to FindName when needed
                        var tb = PopupScoreLine ?? (this.FindName("PopupScoreLine") as TextBlock);
                        if (tb != null)
                        {
                            // Ensure it's visible during animation
                            tb.Visibility = Visibility.Visible;
                            double from = 0.0, to = gained;
                            // Duration rule: animation runs 2.5x faster than time to next question
                            // timeToNext = PopupInMs + PopupCooldownMs + PopupOutMs
                            double timeToNextMs = PopupInMs + PopupCooldownMs + PopupOutMs;
                            // Apply extra 0.7x speedup vs current configuration
                            double runUpMs = Math.Max(300.0, (timeToNextMs / 2.5) * 0.7); // clamp to a reasonable minimum
                            // Stop any previous animation timer
                            _scoreAnimTimer?.Stop();
                            _scoreAnimTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
                            _scoreAnimSw = System.Diagnostics.Stopwatch.StartNew();
                            EventHandler? tick = null;
                            tick = (_, __) =>
                            {
                                // Run-up lasts ~timeToNext/2.5 seconds total
                                double p = Math.Min(1.0, (_scoreAnimSw?.Elapsed.TotalMilliseconds ?? 0) / runUpMs);
                                // ease-out
                                var eased = new QuadraticEase { EasingMode = EasingMode.EaseOut }.Ease(p);
                                double val = from + (to - from) * eased;
                                tb.Text = $"+{val:0.00} điểm";
                                if (p >= 1.0)
                                {
                                    _scoreAnimTimer!.Stop();
                                    _scoreAnimTimer!.Tick -= tick;
                                    // Snap to the exact final achieved integer at the end
                                    tb.Text = $"+{gained} điểm";
                                }
                            };
                            _scoreAnimTimer.Tick += tick;
                            _scoreAnimTimer.Start();

                            // (popup background shake removed per request)
                        }
                    }
                    catch { }
                }
            }));
        }

        // ===== 50:50 =====
        private void On5050()
        {
            if (_popupActive || _isPaused) return;

            // Apply the 50:50 effect immediately so the UI updates without waiting for the popup cooldown.
            // Only show the activation popup when the action actually took effect (e.g. enough coins, valid state).
            bool prevCan5050 = false;
            try { prevCan5050 = _vm.Can5050; } catch { prevCan5050 = false; }

            try { _vm.FiftyFifty(); } catch { }

            // If the action didn't change Can5050 from true->false, assume it failed (insufficient coins or invalid)
            try
            {
                if (!prevCan5050 || _vm.Can5050)
                {
                    // No-op: do not show activation popup when FiftyFifty had no effect
                    return;
                }
            }
            catch { /* conservative: if we can't read state, skip showing popup */ return; }

            var sky = new SolidColorBrush(Color.FromRgb(14, 165, 233)); // #0EA5E9
            ShowPopup("50/50 đã kích hoạt", "", sky,
                afterAction: () => { /* already applied; no further action */ },
                hideIcon: true, highlightToken: "50/50",
                subline: null, colorizeIcon: false);
        }

        // ===== Skip =====
        private void OnSkip()
        {
            if (_popupActive || _isPaused) return;
            var violet = new SolidColorBrush(Color.FromRgb(139, 92, 246)); // #8B5CF6
            ShowPopup("Bỏ qua!", "⏭", violet, afterAction: () =>
            {
                try { _vm.Skip(); } catch { }
                try { _vm.NextQuestion(); } catch { }
            },
            hideIcon: false, highlightToken: null, subline: null, colorizeIcon: true);
        }

        private void OnSkipToShow()
        {
            if (_isPaused || _popupActive) return;
            if (!_vm.IsAdmin) return;

            try { _vm.PauseTimer(); } catch { }

            // Show skip to overlay
            SkipToOverlay.Visibility = Visibility.Visible;
            TxtSkipToQuestion.Text = "";
            TxtSkipToQuestion.Focus();

            // Animate in
            var cardInOpacity = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var cardInSx = new DoubleAnimation(0.98, 1.0, TimeSpan.FromMilliseconds(160))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var cardInSy = new DoubleAnimation(0.98, 1.0, TimeSpan.FromMilliseconds(160))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            SkipToCard.BeginAnimation(UIElement.OpacityProperty, cardInOpacity);
            SkipToCard.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, cardInSx);
            SkipToCard.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, cardInSy);
        }

        private void OnSkipToConfirm()
        {
            try
            {
                string input = TxtSkipToQuestion.Text.Trim();
                if (string.IsNullOrEmpty(input))
                {
                    MessageBox.Show(this, "Vui lòng nhập số câu hỏi!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(input, out int questionNumber))
                {
                    MessageBox.Show(this, "Vui lòng nhập một số hợp lệ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Convert from 1-based to 0-based index
                int targetIndex = questionNumber - 1;

                if (targetIndex < 0 || targetIndex >= _vm.TotalQuestions)
                {
                    MessageBox.Show(this, $"Số câu hỏi phải từ 1 đến {_vm.TotalQuestions}!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (targetIndex == _vm.CurrentIndex)
                {
                    MessageBox.Show(this, "Đây là câu hỏi hiện tại!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    OnSkipToCancel();
                    return;
                }

                // Perform the skip
                bool success = _vm.SkipToQuestion(targetIndex);
                if (success)
                {
                    OnSkipToCancel();
                }
                else
                {
                    MessageBox.Show(this, "Không thể skip đến câu hỏi này!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                DebugLog.Error("OnSkipToConfirm failed", ex);
                MessageBox.Show(this, $"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnSkipToCancel()
        {
            try { _vm.ResumeTimer(); } catch { }

            var cardOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(110));
            cardOut.Completed += (_, __) =>
            {
                SkipToOverlay.Visibility = Visibility.Collapsed;
            };
            SkipToCard.BeginAnimation(UIElement.OpacityProperty, cardOut);
        }

        // ===== Pause / Resume =====
        private void OnPause()
        {
            if (_isPaused) return;
            _isPaused = true;

            try { _vm.PauseTimer(); } catch { }
            MainLayer.IsEnabled = false;

            var blur = MainLayer.Effect as BlurEffect;
            if (blur == null)
            {
                blur = new BlurEffect { Radius = 0, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Performance };
                MainLayer.Effect = blur;
            }
            var blurIn = new DoubleAnimation(0, 20, TimeSpan.FromMilliseconds(140))
            { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            blur.BeginAnimation(BlurEffect.RadiusProperty, blurIn);

            PauseOverlay.Visibility = Visibility.Visible;
            var cardInOpacity = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var cardInSx = new DoubleAnimation(0.98, 1.0, TimeSpan.FromMilliseconds(160))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var cardInSy = new DoubleAnimation(0.98, 1.0, TimeSpan.FromMilliseconds(160))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            PauseCard.BeginAnimation(UIElement.OpacityProperty, cardInOpacity);
            PauseCard.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, cardInSx);
            PauseCard.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, cardInSy);
        }

        private void OnResume()
        {
            if (!_isPaused) return;

            try { _vm.ReplaceCurrentQuestion(); } catch { }
            ResetTimerFxForNewQuestion();

            try { _vm.ResumeTimer(); } catch { }

            var blur = MainLayer.Effect as BlurEffect;
            var blurOut = new DoubleAnimation((blur?.Radius) ?? 20, 0, TimeSpan.FromMilliseconds(140))
            { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
            if (blur != null)
                blur.BeginAnimation(BlurEffect.RadiusProperty, blurOut);

            var cardOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(110));
            cardOut.Completed += (_, __) =>
            {
                PauseOverlay.Visibility = Visibility.Collapsed;
                MainLayer.IsEnabled = true;
                _isPaused = false;
            };
            PauseCard.BeginAnimation(UIElement.OpacityProperty, cardOut);
        }

        // ===== End-of-round popup (5s) with animated total points for Vòng 1 =====
        private void ShowEndRoundPopup(int totalScore)
        {
            if (_popupActive) return;
            _popupActive = true;

            // Hide pause overlay if visible
            try
            {
                if (PauseOverlay.Visibility == Visibility.Visible)
                {
                    PauseOverlay.Visibility = Visibility.Collapsed;
                    MainLayer.IsEnabled = true;
                    _isPaused = false;
                }
            }
            catch { }

            // Configure icon/text
            var iconCorrectObj = this.FindName("IconCorrect") as UIElement;
            var iconWrongObj = this.FindName("IconWrong") as UIElement;
            var iconEmoji = this.FindName("IconEmoji") as TextBlock;
            if (iconCorrectObj != null) iconCorrectObj.Visibility = Visibility.Collapsed;
            if (iconWrongObj != null) iconWrongObj.Visibility = Visibility.Collapsed;
            if (iconEmoji != null) { iconEmoji.Visibility = Visibility.Visible; iconEmoji.Text = "🏆"; }

            var iconContainer = this.FindName("PopupIconContainer") as UIElement;
            if (iconContainer != null) iconContainer.Visibility = Visibility.Visible;

            // Title
            PopupText.Inlines.Clear();
            PopupText.Text = "Tổng điểm Vòng 1";
            PopupText.Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42));

            // Sub lines
            PopupSubDefault.Visibility = Visibility.Collapsed;
            PopupCoinsLine.Visibility = Visibility.Collapsed;
            PopupScoreLine.Visibility = Visibility.Visible;
            PopupScoreLine.Text = "+0.00 điểm";

            // Style popup card border tint (amber)
            var popupCard = this.FindName("PopupCard") as Border;
            if (popupCard != null)
            {
                popupCard.BorderBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11)); // amber-500
                popupCard.Background = new SolidColorBrush(Color.FromRgb(255, 251, 235));  // amber-50
            }

            // Cooldown bar (5s)
            var colorBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11));
            CooldownFill.Fill = colorBrush;
            if (CooldownFill.RenderTransform is ScaleTransform st) st.ScaleX = 0;

            // Show popup card with small push-up
            AnswerPopup.Visibility = Visibility.Visible;
            if (PopupCard.RenderTransform is TransformGroup tg)
            {
                var tt = tg.Children.OfType<TranslateTransform>().FirstOrDefault();
                if (tt != null)
                {
                    var push = new DoubleAnimation(16, 0, TimeSpan.FromMilliseconds(PopupInMs)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                    tt.BeginAnimation(TranslateTransform.YProperty, null);
                    tt.BeginAnimation(TranslateTransform.YProperty, push);
                }
            }

            int popupCooldownMs = 5000; // 5 seconds
            var sb = new Storyboard { FillBehavior = FillBehavior.Stop };
            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(PopupInMs))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTarget(fadeIn, PopupCard);
            Storyboard.SetTargetProperty(fadeIn, new PropertyPath(UIElement.OpacityProperty));
            sb.Children.Add(fadeIn);

            var sx = new DoubleAnimation(0.95, 1.0, TimeSpan.FromMilliseconds(PopupInMs))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTarget(sx, PopupCard);
            // PopupCard.RenderTransform is a TransformGroup [0]=Scale, [1]=Translate
            Storyboard.SetTargetProperty(sx, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleX)"));
            sb.Children.Add(sx);

            var sy = new DoubleAnimation(0.95, 1.0, TimeSpan.FromMilliseconds(PopupInMs))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTarget(sy, PopupCard);
            Storyboard.SetTargetProperty(sy, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleY)"));
            sb.Children.Add(sy);

            var bar = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(popupCooldownMs));
            Storyboard.SetTarget(bar, CooldownFill);
            Storyboard.SetTargetProperty(bar, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
            sb.Children.Add(bar);

            // Start animated counting from 0.00 to totalScore (~3.5s)
            try
            {
                _scoreAnimTimer?.Stop();
                _scoreAnimTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
                _scoreAnimSw = System.Diagnostics.Stopwatch.StartNew();
                double runUpMs = 3500.0;
                EventHandler? tick = null;
                tick = (_, __) =>
                {
                    double p = Math.Min(1.0, (_scoreAnimSw?.Elapsed.TotalMilliseconds ?? 0) / runUpMs);
                    var eased = new QuadraticEase { EasingMode = EasingMode.EaseOut }.Ease(p);
                    double val = totalScore * eased;
                    PopupScoreLine.Text = $"+{val:0.00} điểm";
                    if (p >= 1.0)
                    {
                        _scoreAnimTimer!.Stop();
                        _scoreAnimTimer!.Tick -= tick;
                        PopupScoreLine.Text = $"+{totalScore} điểm";
                    }
                };
                _scoreAnimTimer.Tick += tick;
                _scoreAnimTimer.Start();
            }
            catch { }

            sb.Completed += (_, __) =>
            {
                var outSb = new Storyboard { FillBehavior = FillBehavior.Stop };
                var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(PopupOutMs));
                Storyboard.SetTarget(fade, PopupCard);
                Storyboard.SetTargetProperty(fade, new PropertyPath(UIElement.OpacityProperty));
                outSb.Children.Add(fade);

                outSb.Completed += (_, __2) =>
                {
                    AnswerPopup.Visibility = Visibility.Collapsed;
                    _popupActive = false;

                    // After V1 popup finishes, create and show V2 asynchronously to avoid blocking animation threads
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            DebugLog.Info("V1: launching Vong2 after end-round popup");

                            // Build a simple PlayerData to pass if App.Properties missing
                            var currentPlayer = new VuaTiengViet.DomainModels.PlayerData
                            {
                                Email = _vm?.PlayerText?.StartsWith("Player:") == true ?
                                            (System.Windows.Application.Current.Properties["PlayerProfile"] as VuaTiengViet.DomainModels.PlayerData)?.Email ?? "guest@local"
                                          : (System.Windows.Application.Current.Properties["PlayerProfile"] as VuaTiengViet.DomainModels.PlayerData)?.Email ?? "guest@local",
                                Username = (_vm?.PlayerText ?? "").Replace("Player:", "").Trim()
                            };

                            var v2vm = new VuaTiengViet.ViewModels.Vong2ViewModel();
                            try
                            {
                                var appPlayer = System.Windows.Application.Current.Properties["PlayerProfile"] as VuaTiengViet.DomainModels.PlayerData;
                                if (appPlayer != null)
                                    v2vm.SetPlayerProfile(appPlayer);
                                else
                                    v2vm.SetPlayerProfile(currentPlayer);
                            }
                            catch (Exception ex)
                            {
                                DebugLog.Error("V1: failed to set V2 player profile", ex);
                                try { v2vm.SetPlayerProfile(currentPlayer); } catch { }
                            }

                            v2vm.SetCarryScore(_vm?.Score ?? 0);

                            // Show Vong2 non-modally so we don't block the animation thread or rely on modal dialogs.
                            // Do NOT set Owner = this - closing this window should not automatically close V2.
                            var v2 = new VuaTiengViet.VongViews.Vong2(v2vm);
                            DebugLog.Info("V1: showing Vong2 non-modally and waiting for it to render before closing V1");

                            // Attach a one-time handler to ensure V2 has rendered content and is visible
                            EventHandler? onRendered = null;
                            onRendered = (_, __) =>
                            {
                                try
                                {
                                    v2.ContentRendered -= onRendered;
                                }
                                catch { }

                                try
                                {
                                    LaunchedVong2 = true;
                                    ReturnToMenu = false;
                                    // Close V1 now that V2 is up and running
                                    Close();
                                }
                                catch (Exception ex)
                                {
                                    DebugLog.Error("V1: error while closing after V2 rendered", ex);
                                }
                            };

                            try
                            {
                                v2.ContentRendered += onRendered;
                            }
                            catch { }

                            // Show V2 (non-modal). The ContentRendered handler will close V1 once visible.
                            if (!VuaTiengViet.Services.NavigationService.SafeShow(v2))
                            {
                                MessageBox.Show(this, "Không thể mở Vòng 2.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                                ReturnToMenu = true;
                                Close();
                                return;
                            }
                        }
                        catch (Exception ex)
                        {
                            DebugLog.Error("V1: failed to open Vong2", ex);
                            MessageBox.Show(this, "Không thể mở Vòng 2: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            ReturnToMenu = true;
                            Close();
                        }
                    }), System.Windows.Threading.DispatcherPriority.Background);
                };

                outSb.Begin();
            };

            sb.Begin();
        }

        private void OnReplay()
        {
            // Bắt đầu ván mới với bộ câu hỏi ngẫu nhiên mới,
            // đảm bảo câu đầu khác ván trước
            try { _vm.StartGame(resample: true); } catch { }
            ResetTimerFxForNewQuestion();

            var blur = MainLayer.Effect as BlurEffect;
            var blurOut = new DoubleAnimation((blur?.Radius) ?? 20, 0, TimeSpan.FromMilliseconds(140))
            { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
            if (blur != null)
                blur.BeginAnimation(BlurEffect.RadiusProperty, blurOut);

            var cardOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(110));
            cardOut.Completed += (_, __) =>
            {
                PauseOverlay.Visibility = Visibility.Collapsed;
                MainLayer.IsEnabled = true;
                _isPaused = false;
            };
            PauseCard.BeginAnimation(UIElement.OpacityProperty, cardOut);
        }


        private void OnExitToMenu()
        {
            try { _vm.PauseTimer(); } catch { }
            ReturnToMenu = true;
            Close();
        }

        // ===== Popup core =====
        private void ShowPopup(
            string text,
            string icon,
            Brush colorBrush,
            Action afterAction,
            bool hideIcon = false,
            string? highlightToken = null,
            string? subline = null,
            bool colorizeIcon = false)
        {
            if (_popupActive || _isPaused) return;
            _popupActive = true;

            // Icon
            // Use FindName() - new vector icons may not generate direct fields in the partial class
            var iconCorrectObj = this.FindName("IconCorrect") as UIElement;
            var iconWrongObj = this.FindName("IconWrong") as UIElement;
            var iconEmoji = this.FindName("IconEmoji") as TextBlock;
            if (iconCorrectObj != null) iconCorrectObj.Visibility = Visibility.Collapsed;
            if (iconWrongObj != null) iconWrongObj.Visibility = Visibility.Collapsed;
            if (iconEmoji != null) { iconEmoji.Visibility = Visibility.Collapsed; iconEmoji.Text = string.Empty; }

            // If hideIcon is true or icon is empty, collapse the container entirely
            var iconContainer = this.FindName("PopupIconContainer") as UIElement;
            bool showIcon = !hideIcon && !string.IsNullOrEmpty(icon);
            if (!showIcon)
            {
                if (iconContainer != null) iconContainer.Visibility = Visibility.Collapsed;
            }
            else
            {
                if (iconContainer != null) iconContainer.Visibility = Visibility.Visible;
                // Determine which icon to show (vector icons preferred)
                bool showOk = icon == "ok" || icon == "🎉" || icon == "✓" || icon == "✔";
                bool showFail = icon == "fail" || icon == "✗" || icon == "✖" || icon == "✕";
                if (showOk && iconCorrectObj != null) iconCorrectObj.Visibility = Visibility.Visible;
                else if (showFail && iconWrongObj != null) iconWrongObj.Visibility = Visibility.Visible;
                else if (!string.IsNullOrEmpty(icon) && iconEmoji != null)
                {
                    // Fallback to emoji display when no vector icon matched
                    iconEmoji.Text = icon;
                    iconEmoji.Visibility = Visibility.Visible;
                }
            }

            // Title
            PopupText.Inlines.Clear();
            PopupText.Text = string.Empty;
            var baseColor = new SolidColorBrush(Color.FromRgb(15, 23, 42));

            if (!string.IsNullOrEmpty(highlightToken) && text.Contains(highlightToken))
            {
                int i = text.IndexOf(highlightToken, StringComparison.Ordinal);
                string before = text.Substring(0, i);
                string token = text.Substring(i, highlightToken.Length);
                string after = text.Substring(i + highlightToken.Length);

                if (!string.IsNullOrEmpty(before))
                    PopupText.Inlines.Add(new Run(before) { Foreground = baseColor });
                PopupText.Inlines.Add(new Run(token) { Foreground = colorBrush, FontWeight = FontWeights.SemiBold });
                if (!string.IsNullOrEmpty(after))
                    PopupText.Inlines.Add(new Run(after) { Foreground = baseColor });
            }
            else
            {
                PopupText.Foreground = baseColor;
                PopupText.Text = text;
            }

            // Subline (+điểm)
            // Clear all sublines
            PopupSubDefault.Visibility = Visibility.Collapsed;
            PopupScoreLine.Visibility = Visibility.Collapsed;
            PopupCoinsLine.Visibility = Visibility.Collapsed;
            PopupSubDefault.Text = PopupScoreLine.Text = PopupCoinsLine.Text = string.Empty;

            if (!string.IsNullOrWhiteSpace(subline))
            {
                // If subline contains a middle-dot separator used previously, split into score and coins
                const string sep = " \u00B7 ";
                if (subline.Contains(sep))
                {
                    var parts = subline.Split(new[] { sep }, StringSplitOptions.None);
                    if (parts.Length >= 1 && !string.IsNullOrWhiteSpace(parts[0]))
                    {
                        PopupScoreLine.Text = parts[0];
                        PopupScoreLine.Visibility = Visibility.Visible;
                    }
                    if (parts.Length >= 2 && !string.IsNullOrWhiteSpace(parts[1]))
                    {
                        PopupCoinsLine.Text = parts[1];
                        PopupCoinsLine.Visibility = Visibility.Visible;
                    }
                }
                else
                {
                    // If single token, try to detect numeric prefixes like +12 điểm or +5 coins
                    var trimmed = subline.Trim();
                    if (trimmed.Contains("điểm") || trimmed.StartsWith("+"))
                    {
                        PopupScoreLine.Text = trimmed;
                        PopupScoreLine.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        // Fallback: show as default subline
                        PopupSubDefault.Text = trimmed;
                        PopupSubDefault.Visibility = Visibility.Visible;
                    }
                }
            }

            // Cooldown bar
            CooldownFill.Fill = colorBrush;
            if (CooldownFill.RenderTransform is ScaleTransform st) st.ScaleX = 0;

            // Set popup border color: green if correct, red if wrong, otherwise transparent
            var popupCard = this.FindName("PopupCard") as Border;
            if (popupCard != null)
            {
                // default: transparent border
                popupCard.BorderBrush = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
                popupCard.BorderThickness = new Thickness(2);
                // apply highlight if one of our vector icons shown
                if (icon == "ok" || icon == "🎉" || icon == "✓" || icon == "✔")
                {
                    popupCard.BorderBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129)); // #10B981 green
                    // slightly tint background
                    popupCard.Background = new SolidColorBrush(Color.FromRgb(236, 253, 245)); // #ECFDF5
                }
                else if (icon == "fail" || icon == "✗" || icon == "✖" || icon == "✕")
                {
                    popupCard.BorderBrush = new SolidColorBrush(Color.FromRgb(239, 68, 68)); // #EF4444 red
                    popupCard.Background = new SolidColorBrush(Color.FromRgb(254, 242, 242)); // #FEF2F2
                }
            }

            // Prepare push-up animation: translate Y from 16 -> 0 and fade in
            AnswerPopup.Visibility = Visibility.Visible;
            AnswerPopup.IsHitTestVisible = true;
            AnswerPopup.IsHitTestVisible = true;
            if (PopupCard.RenderTransform is TransformGroup tg)
            {
                // get child TranslateTransform safely
                var tt = tg.Children.OfType<TranslateTransform>().FirstOrDefault();
                if (tt != null)
                {
                    // animate translate Y on the child TranslateTransform
                    var push = new DoubleAnimation(16, 0, TimeSpan.FromMilliseconds(PopupInMs)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                    // clear any existing animation then begin
                    tt.BeginAnimation(TranslateTransform.YProperty, null);
                    tt.BeginAnimation(TranslateTransform.YProperty, push);
                }
            }

            var sb = new Storyboard { FillBehavior = FillBehavior.Stop };

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(PopupInMs))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTarget(fadeIn, PopupCard);
            Storyboard.SetTargetProperty(fadeIn, new PropertyPath(UIElement.OpacityProperty));
            sb.Children.Add(fadeIn);

            var sx = new DoubleAnimation(0.95, 1.0, TimeSpan.FromMilliseconds(PopupInMs))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTarget(sx, PopupCard);
            Storyboard.SetTargetProperty(sx, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
            sb.Children.Add(sx);

            var sy = new DoubleAnimation(0.95, 1.0, TimeSpan.FromMilliseconds(PopupInMs))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTarget(sy, PopupCard);
            Storyboard.SetTargetProperty(sy, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleY)"));
            sb.Children.Add(sy);

            var bar = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(PopupCooldownMs));
            Storyboard.SetTarget(bar, CooldownFill);
            Storyboard.SetTargetProperty(bar,
                new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
            sb.Children.Add(bar);

            sb.Completed += (_, __) =>
            {
                var outSb = new Storyboard { FillBehavior = FillBehavior.Stop };
                var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(PopupOutMs));
                Storyboard.SetTarget(fade, PopupCard);
                Storyboard.SetTargetProperty(fade, new PropertyPath(UIElement.OpacityProperty));
                outSb.Children.Add(fade);

                outSb.Completed += (_, __2) =>
                {
                    AnswerPopup.Visibility = Visibility.Collapsed;
                    AnswerPopup.IsHitTestVisible = false;
                    _popupActive = false;
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        try { afterAction?.Invoke(); } catch { }
                        ResetTimerFxForNewQuestion();
                    }));
                };

                outSb.Begin();
            };

            sb.Begin();
        }

        private void ResetTimerFxForNewQuestion()
        {
            _lastRemaining = double.NaN;
            _firedMarks.Clear();
            FxLayer.Children.Clear();
            _timeUpShown = false;
        }

        // ===== VM change listener =====
        private void VmOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!IsLoaded || _isPaused) return;

            if (e.PropertyName == nameof(_vm.RemainingSeconds))
            {
                Dispatcher.Invoke(CheckMarkersAndSpawnFx);

                if (!_popupActive && !_timeUpShown && _vm.RemainingSeconds <= 0 && !_vm.Answered)
                {
                    _timeUpShown = true;
                    var orange = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                    void Advance()
                    {
                        try { if (_vm.CanSkip) _vm.Skip(); else _vm.NextQuestion(); }
                        catch { _vm.NextQuestion(); }
                    }
                    ShowPopup("Hết thời gian!", "⏰", orange, Advance,
                              hideIcon: false, highlightToken: null,
                              subline: null, colorizeIcon: true);
                }
            }
            else if (e.PropertyName == nameof(_vm.TotalSeconds))
            {
                ResetTimerFxForNewQuestion();
                RedrawMarkers();
            }
        }

        private void CheckMarkersAndSpawnFx()
        {
            if (_isPaused) return;
            if (TimerTrack.ActualWidth <= 0) return;

            double cur = _vm.RemainingSeconds;

            if (!double.IsNaN(_lastRemaining) && cur > _lastRemaining)
            {
                _firedMarks.Clear();
                FxLayer.Children.Clear();
            }

            var marks = (_vm.TimerMarkers ?? Array.Empty<double>())
                        .Where(m => m >= 0 && m <= Convert.ToDouble(_vm.TotalSeconds))
                        .Distinct()
                        .OrderBy(m => m)
                        .ToArray();

            if (!double.IsNaN(_lastRemaining) && marks.Length > 0)
            {
                foreach (var mk in marks)
                {
                    bool crossed = _lastRemaining > mk && cur <= mk && !_firedMarks.Contains(mk);
                    if (crossed)
                    {
                        _firedMarks.Add(mk);
                        SpawnExplosionAtSecond(mk);
                    }
                }
            }

            _lastRemaining = cur;
        }

        private void SpawnExplosionAtSecond(double sec)
        {
            double width = TimerTrack.ActualWidth;
            double height = TimerTrack.ActualHeight;
            if (width <= 0) return;

            // Create particles along the entire timerbar width, every 25-35 pixels for 5x fewer particles
            double step = 25 + _rand.NextDouble() * 10; // 25-35 pixel step
            for (double x = 0; x < width; x += step)
            {
                // Random y position within the bar height
                double y = height * _rand.NextDouble();
                SpawnParticleAt(x, y);
            }
            ShakeTimerTrack();
                FlashOverlay(); // Keep only the fade animation call
        }

        private void FlashOverlay()
        {
            var overlay = this.FindName("FxOverlay") as Border;
            if (overlay == null) return;

            // Clear any running animations to avoid stutter on rapid triggers
            overlay.BeginAnimation(UIElement.OpacityProperty, null);

            // Smoother easing and slightly longer duration for a more fluid flash
            var sb = new Storyboard { FillBehavior = FillBehavior.Stop };
            // Slightly stronger peak and smoother pacing: quick rise (ease-out) then slower fade (ease-in)
            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 0.95,
                Duration = TimeSpan.FromMilliseconds(100),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var fadeOut = new DoubleAnimation
            {
                From = 0.95,
                To = 0,
                BeginTime = TimeSpan.FromMilliseconds(100),
                Duration = TimeSpan.FromMilliseconds(420),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };

            Storyboard.SetTarget(fadeIn, overlay);
            Storyboard.SetTargetProperty(fadeIn, new PropertyPath(UIElement.OpacityProperty));
            Storyboard.SetTarget(fadeOut, overlay);
            Storyboard.SetTargetProperty(fadeOut, new PropertyPath(UIElement.OpacityProperty));

            sb.Children.Add(fadeIn);
            sb.Children.Add(fadeOut);

            // Ensure final state is transparent for clean subsequent flashes
            sb.Completed += (_, __) => overlay.Opacity = 0;
            sb.Begin();
        }

        private void SpawnParticleAt(double x, double y)
        {
            var root = new Canvas { Width = 0, Height = 0, IsHitTestVisible = false };
            Canvas.SetLeft(root, x);
            Canvas.SetTop(root, y);
            FxLayer.Children.Add(root);

            // Single particle flying up or down randomly
            double size = 4.0 + _rand.NextDouble() * 4.0; // larger dots 4–8px
            var dot = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(Color.FromRgb(251, 191, 36)), // #FBBF24 amber
                Opacity = 1,
                RenderTransform = new TranslateTransform(0, 0)
            };
            Canvas.SetLeft(dot, -size / 2);
            Canvas.SetTop(dot, -size / 2);
            root.Children.Add(dot);

            // Random direction: up or down
            bool goUp = _rand.Next(2) == 0;
            double dist = 20 + _rand.NextDouble() * 30; // 20-50 px (longer distance)
            double dy = goUp ? -dist : dist; // negative for up, positive for down
            double dx = (_rand.NextDouble() - 0.5) * 15; // slight horizontal jitter ±7.5px

            TimeSpan dur = TimeSpan.FromMilliseconds(1500); // slower animation (1.5x)
            var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            var sb = new Storyboard { FillBehavior = FillBehavior.Stop, SpeedRatio = 1.0 };

            var ax = new DoubleAnimation(0, dx, dur) { EasingFunction = ease };
            Storyboard.SetTarget(ax, dot);
            Storyboard.SetTargetProperty(ax, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.X)"));
            sb.Children.Add(ax);

            var ay = new DoubleAnimation(0, dy, dur) { EasingFunction = ease };
            Storyboard.SetTarget(ay, dot);
            Storyboard.SetTargetProperty(ay, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));
            sb.Children.Add(ay);

            // Fade out
            var aop = new DoubleAnimation(1, 0, dur);
            Storyboard.SetTarget(aop, dot);
            Storyboard.SetTargetProperty(aop, new PropertyPath(UIElement.OpacityProperty));
            sb.Children.Add(aop);

            sb.Completed += (_, __) => FxLayer.Children.Remove(root);
            sb.Begin();
        }

        private void SpawnFlyText(string text, double x, double y)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 16,
                FontWeight = FontWeights.ExtraBold,
                Foreground = new SolidColorBrush(Color.FromRgb(17, 24, 39)),
                Opacity = 1,
                RenderTransform = new TransformGroup
                {
                    Children = new TransformCollection
                    {
                        new TranslateTransform(0, 0),
                        new RotateTransform(0),
                        new ScaleTransform(1,1)
                    }
                }
            };

            Canvas.SetLeft(tb, x - 14);
            Canvas.SetTop(tb, y - 12);
            FxLayer.Children.Add(tb);

            // Make fly-text stay 0.5s longer than before (was ~1.5s -> now ~2.0s)
            var dur = TimeSpan.FromSeconds(2.0);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

            // Move up and outwards slightly (reduced height)
            var ay = new DoubleAnimation(0, -40, dur) { EasingFunction = ease };
            Storyboard.SetTarget(ay, tb);
            Storyboard.SetTargetProperty(ay, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(TranslateTransform.Y)"));

            // Slight horizontal drift
            var ax = new DoubleAnimation(0, (_rand.NextDouble() > 0.5 ? 20 : -20), dur) { EasingFunction = ease };
            Storyboard.SetTarget(ax, tb);
            Storyboard.SetTargetProperty(ax, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(TranslateTransform.X)"));

            // Fade out
            var aop = new DoubleAnimation(1, 0, dur);
            Storyboard.SetTarget(aop, tb);
            Storyboard.SetTargetProperty(aop, new PropertyPath(UIElement.OpacityProperty));

            // Scale up slightly (more subtle)
            var asx = new DoubleAnimation(1, 1.2, dur) { EasingFunction = ease };
            Storyboard.SetTarget(asx, tb);
            Storyboard.SetTargetProperty(asx, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[2].(ScaleTransform.ScaleX)"));
            var asy = new DoubleAnimation(1, 1.2, dur) { EasingFunction = ease };
            Storyboard.SetTarget(asy, tb);
            Storyboard.SetTargetProperty(asy, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[2].(ScaleTransform.ScaleY)"));

            // Rotation for a bit of life
            var rot = new DoubleAnimation(0, (_rand.NextDouble() > 0.5 ? 20 : -20), dur) { EasingFunction = ease };
            Storyboard.SetTarget(rot, tb);
            Storyboard.SetTargetProperty(rot, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[1].(RotateTransform.Angle)"));

            // Run text animation at normal speed so its visible time is ~dur
            var sb = new Storyboard { FillBehavior = FillBehavior.Stop, SpeedRatio = 1.0 };
            sb.Children.Add(ax);
            sb.Children.Add(ay);
            sb.Children.Add(aop);
            sb.Children.Add(asx);
            sb.Children.Add(asy);
            sb.Children.Add(rot);

            sb.Completed += (_, __) => FxLayer.Children.Remove(tb);
            sb.Begin();
        }

        // Điểm theo mốc thời gian còn lại (đồng bộ với VM)
        private int ComputeBracketPoints(double t)
        {
            if (t > 18) return 20;
            if (t > 14) return 18;
            if (t > 10) return 14;
            if (t > 5) return 10;
            if (t > 0) return 5;
            return 0;
        }

        public void SetPlayer(PlayerData p) => _vm.SetPlayerProfile(p);

        // ===== Timer visual helpers =====
        private void RedrawMarkers()
        {
            var markLayer = this.FindName("MarkLayer") as Canvas;
            if (markLayer == null || TimerTrack == null) return;
            double width = TimerTrack.ActualWidth;
            double height = TimerTrack.ActualHeight;
            markLayer.Children.Clear();
            if (width <= 0 || height <= 0) return;

            double total = Math.Max(0.0001, Convert.ToDouble(_vm.TotalSeconds));
            var marks = (_vm.TimerMarkers ?? Array.Empty<double>())
                        .Where(m => m >= 0 && m <= total)
                        .Distinct()
                        .OrderBy(m => m)
                        .ToArray();

            foreach (var mk in marks)
            {
                double x = width * mk / total;

                // thin bright tick
                var tick = new Rectangle
                {
                    Width = 2,
                    Height = Math.Max(10, height - 6),
                    RadiusX = 1,
                    RadiusY = 1,
                    Fill = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)),
                    Opacity = 0.85
                };
                Canvas.SetLeft(tick, x - tick.Width / 2);
                Canvas.SetTop(tick, (height - tick.Height) / 2);
                markLayer.Children.Add(tick);

                // subtle glow around tick
                var glow = new Rectangle
                {
                    Width = 6,
                    Height = Math.Max(10, height - 10),
                    RadiusX = 3,
                    RadiusY = 3,
                    Fill = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255))
                };
                Canvas.SetLeft(glow, x - glow.Width / 2);
                Canvas.SetTop(glow, (height - glow.Height) / 2);
                markLayer.Children.Add(glow);
            }
        }

        private void ShakeTimerTrack()
        {
            if (TimerTrack.RenderTransform is not TranslateTransform tt)
            {
                tt = new TranslateTransform(0, 0);
                TimerTrack.RenderTransform = tt;
            }

            var sb = new Storyboard { FillBehavior = FillBehavior.Stop };

            var xKeys = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(220) };
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(0)));
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(-8, KeyTime.FromPercent(0.15)) { EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut } });
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(8, KeyTime.FromPercent(0.35)) { EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseIn } });
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(-6, KeyTime.FromPercent(0.55)));
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(6, KeyTime.FromPercent(0.75)));
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1.0)));

            Storyboard.SetTarget(xKeys, TimerTrack);
            Storyboard.SetTargetProperty(xKeys, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.X)"));
            sb.Children.Add(xKeys);

            var yKeys = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(300) };
            yKeys.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromPercent(0)));
            yKeys.KeyFrames.Add(new DiscreteDoubleKeyFrame(-3, KeyTime.FromPercent(0.25)));
            yKeys.KeyFrames.Add(new DiscreteDoubleKeyFrame(3, KeyTime.FromPercent(0.5)));
            yKeys.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromPercent(1.0)));
            Storyboard.SetTarget(yKeys, TimerTrack);
            Storyboard.SetTargetProperty(yKeys, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));
            sb.Children.Add(yKeys);

            sb.Begin();
        }

        // (ShakePopupCard removed per request)
    }
}
