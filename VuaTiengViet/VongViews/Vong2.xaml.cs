using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Documents;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Threading;
using VuaTiengViet.DomainModels;
using VuaTiengViet.ViewModels;
using VuaTiengViet.Services;
using VuaTiengViet.Views;

namespace VuaTiengViet.VongViews
{
    public partial class Vong2 : Window
    {
        private readonly Vong2ViewModel _vm;

        public bool ReturnToMenu { get; private set; } = false;
    public bool LaunchedVong3 { get; private set; } = false;

        // FX (timer markers)
        private readonly Random _rand = new Random();
        private double _lastRemaining = double.NaN;
        private readonly HashSet<double> _firedMarks = new HashSet<double>();

        private const double FxSpeedRatio = 0.15;
        private static readonly TimeSpan FxBurstDuration = TimeSpan.FromMilliseconds(600);
        private static readonly TimeSpan FxTextDuration = TimeSpan.FromMilliseconds(2200);

        // Popup
    private const int PopupCooldownMs = 1600;
        private const int PopupInMs = 160;
        private const int PopupOutMs = 110;
        private bool _popupActive = false;
        private bool _timeUpShown = false;

        // Pause state
        private bool _isPaused = false;

    // Popup score animation timer
    private DispatcherTimer? _scoreAnimTimer;
    private System.Diagnostics.Stopwatch? _scoreAnimSw;

        public Vong2() : this(new Vong2ViewModel()) { }

        public Vong2(Vong2ViewModel vm)
        {
            InitializeComponent();
            _vm = vm;
            DataContext = _vm;

            // Ensure ViewModel has the current PlayerProfile (when opened from menu)
            try
            {
                var appPlayer = System.Windows.Application.Current.Properties["PlayerProfile"] as PlayerData;
                if (appPlayer != null)
                    _vm.SetPlayerProfile(appPlayer);
            }
            catch { }

            // Surface simple toasts from VM to user using the built-in in-app popup (avoid MessageBox duplicates)
            try
            {
                _vm.OnToast += msg =>
                {
                    try
                    {
                        var sky = new SolidColorBrush(Color.FromRgb(14, 165, 233));
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            ShowPopup(msg, "ℹ", sky, afterAction: () => { }, hideIcon: false, highlightToken: null, subline: null, colorizeIcon: false);
                        }));
                    }
                    catch { }
                };
            }
            catch { }

            Loaded += Window_Loaded;
            Closing += Window_Closing;

            // Hook up buttons from XAML
            BtnConfirm.Click += (_, __) => OnConfirm();
            BtnUndo.Click += (_, __) => OnUndo();
            BtnSkip.Click += (_, __) => OnSkip();
            BtnSkipTo.Click += (_, __) => OnSkipToShow();
            BtnSkipToConfirm.Click += (_, __) => OnSkipToConfirm();
            BtnSkipToCancel.Click += (_, __) => OnSkipToCancel();
            BtnPause.Click += (_, __) => OnPause();
            BtnResume.Click += (_, __) => OnResume();
            BtnReplay.Click += (_, __) => OnReplay();
            BtnExit.Click += (_, __) => OnExitToMenu();
            // Repurpose 50:50 button as AI assist
            Btn5050.Click += (_, __) => OnAI();

            if (_vm is INotifyPropertyChanged inpc)
                inpc.PropertyChanged += VmOnPropertyChanged;

            TimerTrack.SizeChanged += (_, __) => { FxLayer?.Children.Clear(); RedrawMarkers(); };

            // Show end-of-round popup with total score (5s), then return to menu
            _vm.OnGameEnded += () =>
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    // Ensure pause overlay is not covering the popup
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
        }

        private void Window_Loaded(object? sender, RoutedEventArgs e)
        {
            // Ready
            RedrawMarkers();
        }

        private void Window_Closing(object? sender, CancelEventArgs e)
        {
            // Cleanup
            try { _vm?.PauseTimer(); } catch { }
            
            // When closing, return to menu
            if (ReturnToMenu)
            {
                try
                {
                    // Find and show the UserMenuWindow
                    var menuWindow = Application.Current.Windows.OfType<UserMenuWindow>().FirstOrDefault();
                    if (menuWindow != null)
                    {
                        NavigationService.SafeShow(menuWindow);
                        try { menuWindow.Activate(); } catch { }
                    }
                    else
                    {
                        // If menu doesn't exist, create a new one
                        DebugLog.Info("Vong2: UserMenuWindow not found, creating new one");
                        var appPlayer = Application.Current.Properties["PlayerProfile"] as PlayerData;
                        var appUser = Application.Current.Properties["AuthUser"] as AuthUser;
                        
                        if (appPlayer != null && appUser != null)
                        {
                            var newMenu = new UserMenuWindow(appUser, appPlayer);
                            NavigationService.SafeShow(newMenu);
                        }
                        else
                        {
                            DebugLog.Info("Vong2: Cannot create menu, missing player/user data");
                        }
                    }
                }
                catch (Exception ex)
                {
                    DebugLog.Error("Vong2: Failed to return to menu", ex);
                }
            }
        }

        // ===== Actions =====
        private void OnConfirm()
        {
            if (_isPaused || _popupActive) return;

            // compute base points like V1 for animation
            int basePts = ComputeBracketPoints(_vm.RemainingSeconds);
            double mult = 1.0;
            try { mult = _vm.DifficultyMultiplier; } catch { }
            int gained = (int)Math.Round(basePts * mult, MidpointRounding.AwayFromZero);

            // capture previous coins to detect any coin gain during ConfirmAnswer()
            int prevCoins = 0;
            try { prevCoins = _vm.Coins; } catch { prevCoins = 0; }

            bool ok = _vm.ConfirmAnswer();

            Dispatcher.BeginInvoke(new Action(() =>
            {
                var color = (Brush)FindResource(ok ? "AnsCorrectBd" : "AnsWrongBd");
                string icon = ok ? "🎉" : "✗";
                string title = ok ? "Trả lời đúng!" : "Trả lời sai!";
                // Build subline: show animated points and coins if increased
                string? sub = null;
                int coinDelta = 0;
                try { coinDelta = Math.Max(0, _vm.Coins - prevCoins); } catch { coinDelta = 0; }
                if (ok)
                {
                    const string sep = " \u00B7 "; // middle dot separator
                    if (gained > 0 && coinDelta > 0) sub = $"+0.00 điểm{sep}+{coinDelta} coins";
                    else if (gained > 0) sub = "+0.00 điểm";
                    else if (coinDelta > 0) sub = $"+{coinDelta} coins";
                }

                ShowPopup(title, icon, color,
                    afterAction: () => _vm.NextQuestion(),
                    hideIcon: false, highlightToken: null, subline: sub, colorizeIcon: false);

                // animate score line if applicable
                if (ok && gained > 0)
                {
                    try
                    {
                        var tb = PopupScoreLine ?? (this.FindName("PopupScoreLine") as TextBlock);
                        if (tb != null)
                        {
                            tb.Visibility = Visibility.Visible;
                            double from = 0.0, to = gained;
                            double timeToNextMs = PopupInMs + PopupCooldownMs + PopupOutMs;
                            double runUpMs = Math.Max(300.0, (timeToNextMs / 2.5) * 0.7);
                            _scoreAnimTimer?.Stop();
                            _scoreAnimTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
                            _scoreAnimSw = System.Diagnostics.Stopwatch.StartNew();
                            EventHandler? tick = null;
                            tick = (_, __) =>
                            {
                                double p = Math.Min(1.0, (_scoreAnimSw?.Elapsed.TotalMilliseconds ?? 0) / runUpMs);
                                var eased = new QuadraticEase { EasingMode = EasingMode.EaseOut }.Ease(p);
                                double val = from + (to - from) * eased;
                                tb.Text = $"+{val:0.00} điểm";
                                if (p >= 1.0)
                                {
                                    _scoreAnimTimer!.Stop();
                                    _scoreAnimTimer!.Tick -= tick;
                                    tb.Text = $"+{gained} điểm";
                                }
                            };
                            _scoreAnimTimer.Tick += tick;
                            _scoreAnimTimer.Start();
                        }
                    }
                    catch { }
                }
            }));
        }

        private void OnUndo()
        {
            if (_isPaused || _popupActive) return;
            try { _vm.UndoCommand.Execute(null); } catch { }
        }

        private void OnSkip()
        {
            if (_isPaused || _popupActive || !_vm.CanSkip) return;
            var violet = new SolidColorBrush(Color.FromRgb(139, 92, 246));
            ShowPopup("Bỏ qua!", "⏭", violet, afterAction: () =>
            {
                try { _vm.Skip(); } catch { }
                try { _vm.NextQuestion(); } catch { }
            },
            hideIcon: false, highlightToken: null, subline: null, colorizeIcon: true);
        }

        // ===== AI Assist (replaces 50:50) =====
        private void OnAI()
        {
            if (_isPaused || _popupActive) return;
            var sky = new SolidColorBrush(Color.FromRgb(14, 165, 233)); // info color

            var result = Vong2ViewModel.AiUseResult.Failed;
            try { result = _vm.UseAI(); } catch { result = Vong2ViewModel.AiUseResult.Failed; }

            switch (result)
            {
                case Vong2ViewModel.AiUseResult.NotEnoughCoins:
                    ShowPopup("Không đủ coins để dùng AI (30)", "⚠", new SolidColorBrush(Color.FromRgb(245, 158, 11)),
                        afterAction: () => { }, hideIcon: false, highlightToken: null, subline: null, colorizeIcon: false);
                    break;
                case Vong2ViewModel.AiUseResult.Pushed:
                    ShowPopup("AI đã gợi ý 1 ký tự", "🤖", sky, afterAction: () => { },
                        hideIcon: false, highlightToken: null, subline: _vm.IsAdmin ? "Miễn phí (Admin)" : "-30 coins", colorizeIcon: false);
                    break;
                case Vong2ViewModel.AiUseResult.AutoSkipped:
                    ShowPopup("AI đã hỗ trợ >60% • Tự động bỏ qua", "🤖", new SolidColorBrush(Color.FromRgb(139, 92, 246)),
                        afterAction: () => { try { _vm.NextQuestion(); } catch { } },
                        hideIcon: false, highlightToken: ">60%", subline: "Không tính điểm", colorizeIcon: false);
                    break;
                case Vong2ViewModel.AiUseResult.LimitReached:
                    ShowPopup("AI đã dùng hết 5 lần trong ván này", "🤖", new SolidColorBrush(Color.FromRgb(245, 158, 11)),
                        afterAction: () => { }, hideIcon: false, highlightToken: null, subline: null, colorizeIcon: false);
                    break;
                default:
                    ShowPopup("AI không thể đẩy ký tự lúc này", "🤖", new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                        afterAction: () => { }, hideIcon: false, highlightToken: null, subline: null, colorizeIcon: false);
                    break;
            }
        }

        private void OnPause()
        {
            if (_isPaused) return;
            _isPaused = true;

            try { _vm.PauseTimer(); } catch { }
            try { _vm.ReshuffleCurrentQuestion(); } catch { }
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

        private void OnReplay()
        {
            // restart current round from first question
            try { _vm.StartGame(); } catch { }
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

                if (targetIndex == _vm.QuestionIndex)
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

        // ===== Popup core (mirrors V1) =====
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

            var iconCorrectObj = this.FindName("IconCorrect") as UIElement;
            var iconWrongObj = this.FindName("IconWrong") as UIElement;
            var iconEmoji = this.FindName("IconEmoji") as TextBlock;
            if (iconCorrectObj != null) iconCorrectObj.Visibility = Visibility.Collapsed;
            if (iconWrongObj != null) iconWrongObj.Visibility = Visibility.Collapsed;
            if (iconEmoji != null) { iconEmoji.Visibility = Visibility.Collapsed; iconEmoji.Text = string.Empty; }

            var iconContainer = this.FindName("PopupIconContainer") as UIElement;
            bool showIcon = !hideIcon && !string.IsNullOrEmpty(icon);
            if (!showIcon)
            {
                if (iconContainer != null) iconContainer.Visibility = Visibility.Collapsed;
            }
            else
            {
                if (iconContainer != null) iconContainer.Visibility = Visibility.Visible;
                bool showOk = icon == "ok" || icon == "🎉" || icon == "✓" || icon == "✔";
                bool showFail = icon == "fail" || icon == "✗" || icon == "✖" || icon == "✕";
                if (showOk && iconCorrectObj != null) iconCorrectObj.Visibility = Visibility.Visible;
                else if (showFail && iconWrongObj != null) iconWrongObj.Visibility = Visibility.Visible;
                else if (!string.IsNullOrEmpty(icon) && iconEmoji != null)
                {
                    iconEmoji.Text = icon;
                    iconEmoji.Visibility = Visibility.Visible;
                }
            }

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

            PopupSubDefault.Visibility = Visibility.Collapsed;
            PopupScoreLine.Visibility = Visibility.Collapsed;
            PopupCoinsLine.Visibility = Visibility.Collapsed;
            PopupSubDefault.Text = PopupScoreLine.Text = PopupCoinsLine.Text = string.Empty;

            if (!string.IsNullOrWhiteSpace(subline))
            {
                PopupScoreLine.Text = subline;
                PopupScoreLine.Visibility = Visibility.Visible;
            }

            CooldownFill.Fill = colorBrush;
            if (CooldownFill.RenderTransform is ScaleTransform st) st.ScaleX = 0;

            var popupCard = this.FindName("PopupCard") as Border;
            if (popupCard != null)
            {
                popupCard.BorderBrush = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
                popupCard.BorderThickness = new Thickness(2);
                if (icon == "ok" || icon == "🎉" || icon == "✓" || icon == "✔")
                {
                    popupCard.BorderBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                    popupCard.Background = new SolidColorBrush(Color.FromRgb(236, 253, 245));
                }
                else if (icon == "fail" || icon == "✗" || icon == "✖" || icon == "✕")
                {
                    popupCard.BorderBrush = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                    popupCard.Background = new SolidColorBrush(Color.FromRgb(254, 242, 242));
                }
            }

            AnswerPopup.Visibility = Visibility.Visible;
            AnswerPopup.IsHitTestVisible = true;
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

        // ===== VM PropertyChanged =====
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

        // ===== Timer FX =====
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

            double step = 25 + _rand.NextDouble() * 10;
            for (double x = 0; x < width; x += step)
            {
                double y = height * _rand.NextDouble();
                SpawnParticleAt(x, y);
            }
            ShakeTimerTrack();
            FlashOverlay();
        }

        private void FlashOverlay()
        {
            var overlay = this.FindName("FxOverlay") as Border;
            if (overlay == null) return;
            overlay.BeginAnimation(UIElement.OpacityProperty, null);

            var sb = new Storyboard { FillBehavior = FillBehavior.Stop };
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
            sb.Completed += (_, __) => overlay.Opacity = 0;
            sb.Begin();
        }

        private void SpawnParticleAt(double x, double y)
        {
            var root = new Canvas { Width = 0, Height = 0, IsHitTestVisible = false };
            Canvas.SetLeft(root, x);
            Canvas.SetTop(root, y);
            FxLayer.Children.Add(root);

            double size = 4.0 + _rand.NextDouble() * 4.0;
            var dot = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(Color.FromRgb(251, 191, 36)),
                Opacity = 1,
                RenderTransform = new TranslateTransform(0, 0)
            };
            Canvas.SetLeft(dot, -size / 2);
            Canvas.SetTop(dot, -size / 2);
            root.Children.Add(dot);

            bool goUp = _rand.Next(2) == 0;
            double dist = 20 + _rand.NextDouble() * 30;
            double dy = goUp ? -dist : dist;
            double dx = (_rand.NextDouble() - 0.5) * 15;

            TimeSpan dur = TimeSpan.FromMilliseconds(1500);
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

            var aop = new DoubleAnimation(1, 0, dur);
            Storyboard.SetTarget(aop, dot);
            Storyboard.SetTargetProperty(aop, new PropertyPath(UIElement.OpacityProperty));
            sb.Children.Add(aop);

            sb.Completed += (_, __) => FxLayer.Children.Remove(root);
            sb.Begin();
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
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(-3, KeyTime.FromPercent(0.15)) { EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut } });
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(3, KeyTime.FromPercent(0.35)) { EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseIn } });
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(-2, KeyTime.FromPercent(0.55)));
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(2, KeyTime.FromPercent(0.75)));
            xKeys.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1.0)));
            Storyboard.SetTarget(xKeys, TimerTrack);
            Storyboard.SetTargetProperty(xKeys, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.X)"));
            sb.Children.Add(xKeys);

            var yKeys = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(220) };
            yKeys.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromPercent(0)));
            yKeys.KeyFrames.Add(new DiscreteDoubleKeyFrame(-1, KeyTime.FromPercent(0.25)));
            yKeys.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromPercent(0.5)));
            yKeys.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromPercent(1.0)));
            Storyboard.SetTarget(yKeys, TimerTrack);
            Storyboard.SetTargetProperty(yKeys, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));
            sb.Children.Add(yKeys);

            sb.Begin();
        }

        // Compute bracket points: fixed thresholds to match ViewModel logic
        private int ComputeBracketPoints(double t)
        {
            // 22–30s → 30; 16–22s → 22; 10–16s → 16; 5–10s → 10; 0–5s → 5; <=0 → 0
            if (t > 22) return 30;
            if (t > 16) return 22;
            if (t > 10) return 16;
            if (t > 5)  return 10;
            if (t > 0)  return 5;
            return 0;
        }

        // ===== End-of-round popup (5s) with animated total points =====
        private void ShowEndRoundPopup(int totalScore)
        {
            if (_popupActive) return;
            _popupActive = true;

            // Make sure the pause overlay is hidden if it was shown previously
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
            PopupText.Text = "Tổng điểm Vòng 2";
            PopupText.Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42));

            // Sub lines
            PopupSubDefault.Visibility = Visibility.Collapsed;
            PopupCoinsLine.Visibility = Visibility.Collapsed;
            PopupScoreLine.Visibility = Visibility.Visible;
            PopupScoreLine.Text = "+0.00 điểm";

            // Style popup card border tint (gold-ish)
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

            // Show popup
            AnswerPopup.Visibility = Visibility.Visible;
            AnswerPopup.IsHitTestVisible = true;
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

            int popupCooldownMs = 5000; // 5 seconds hold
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

            var bar = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(popupCooldownMs));
            Storyboard.SetTarget(bar, CooldownFill);
            Storyboard.SetTargetProperty(bar, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
            sb.Children.Add(bar);

            // Start animated counting from 0.00 to totalScore during approx 3.5s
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
                    double val = 0 + (totalScore - 0) * eased;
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
                    AnswerPopup.IsHitTestVisible = false;
                    _popupActive = false;

                    var carryPlayerName = _vm?.PlayerName ?? "Guest";
                    int carryScore = 0;
                    try { carryScore = _vm?.Score ?? 0; } catch { carryScore = 0; }

                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            DebugLog.Info("Vong2: launching Vong3 after end-round popup");

                            var appPlayer = Application.Current.Properties["PlayerProfile"] as PlayerData;
                            if (appPlayer == null)
                            {
                                appPlayer = new PlayerData
                                {
                                    Email = "guest@local",
                                    Username = carryPlayerName
                                };
                            }

                            var v3vm = new Vong3ViewModel();
                            try { v3vm.SetPlayerProfile(appPlayer); } catch { }
                            try { v3vm.SetCarryScore(carryScore); } catch { }

                            var v3 = new Vong3(v3vm);
                            EventHandler? onRendered = null;
                            onRendered = (_, __3) =>
                            {
                                try { v3.ContentRendered -= onRendered; } catch { }
                                LaunchedVong3 = true;
                                ReturnToMenu = false;
                                Close();
                            };
                            try { v3.ContentRendered += onRendered; } catch { }

                            if (!NavigationService.SafeShow(v3))
                            {
                                ReturnToMenu = true;
                                try { MessageBox.Show(this, "Không thể mở Vòng 3.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error); } catch { }
                                Close();
                            }
                        }
                        catch (Exception ex)
                        {
                            ReturnToMenu = true;
                            try { DebugLog.Error("Vong2: failed to open Vong3", ex); } catch { }
                            try { MessageBox.Show(this, "Không thể mở Vòng 3: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error); } catch { }
                            Close();
                        }
                    }), DispatcherPriority.Background);
                };

                outSb.Begin();
            };

            sb.Begin();
        }

        // ===== Timer markers redraw =====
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
    }
}