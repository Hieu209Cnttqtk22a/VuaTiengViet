using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using VuaTiengViet.DomainModels;
using VuaTiengViet.Services;
using VuaTiengViet.ViewModels;
using VuaTiengViet.Views;

namespace VuaTiengViet.VongViews
{
    public partial class Vong3 : Window
    {
        private readonly Vong3ViewModel _vm = null!;
        private bool _isPaused = false;
        private bool _popupActive = false;

    private const int PopupCooldownMs = 1600;
    private const int PopupInMs = 160;
    private const int PopupOutMs = 110;

        private readonly Random _rand = new();
        private double _lastRemaining = double.NaN;
        private readonly HashSet<double> _firedMarks = new();
        private bool _timeUpShown = false;
        private DispatcherTimer? _scoreAnimTimer;
        private EventHandler? _scoreAnimHandler;
        private Stopwatch? _scoreAnimSw;
        private bool _returnToMenu;

        public Vong3() : this(new Vong3ViewModel()) { }
        public Vong3(Vong3ViewModel vm)
        {
            InitializeComponent();
            _vm = vm ?? throw new ArgumentNullException(nameof(vm));
            DataContext = _vm;

            try { var p = Application.Current.Properties["PlayerProfile"] as PlayerData; if (p != null) _vm.SetPlayerProfile(p); } catch {}

            Loaded += (_, __) => Dispatcher.BeginInvoke(new Action(() =>
            {
                ResetTimerFxForNewQuestion();
                RedrawMarkers();
            }));
            Closing += Window_Closing;

            BtnConfirm.Click += (_, __) => OnConfirm();
            BtnUndo.Click += (_, __) => _vm.Undo();
            if (FindName("BtnTips") is Button tipsButton)
                tipsButton.Click += (_, __) => OnTips();
            BtnSkip.Click += (_, __) => OnSkip();
            BtnPause.Click += (_, __) => OnPause();
            BtnResume.Click += (_, __) => OnResume();
            BtnReplay.Click += (_, __) => OnReplay();
            BtnExit.Click += (_, __) => OnExitToMenu();
            BtnSkipTo.Click += (_, __) => OnSkipTo();
            BtnSkipToConfirm.Click += (_, __) => OnSkipToConfirm();
            BtnSkipToCancel.Click += (_, __) => OnSkipToCancel();

            RefreshActionButtons();

            TimerTrack.SizeChanged += (_, __) =>
            {
                FxLayer?.Children.Clear();
                RedrawMarkers();
            };

            if (_vm is INotifyPropertyChanged inpc)
                inpc.PropertyChanged += VmOnPropertyChanged;

            _vm.OnGameEnded += () => Dispatcher.BeginInvoke(new Action(() =>
            {
                ShowEndRoundPopup(_vm.Score);
            }));
        }

        private void Window_Closing(object? sender, CancelEventArgs e)
        {
            try { _vm?.PauseTimer(); } catch { }
            StopScoreAnimation();
        }

        // ===== Selection input from cells =====
        private bool _dragging = false;
        private bool _hasMoved = false;
        private bool _ignoreClick = false;
        private Vong3ViewModel.Cell? _dragStartCell = null;
        
        private void Cell_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_isPaused || _vm.Answered) return;
            
            if (e.LeftButton != MouseButtonState.Pressed) return;
            
            if (sender is Button btn && btn.Tag is Vong3ViewModel.Cell cell)
            {
                _dragging = true;
                _hasMoved = false;
                _ignoreClick = false;
                _dragStartCell = cell;
                btn.CaptureMouse();
            }
            e.Handled = true;
        }
        
        private void Cell_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging || _isPaused || _vm.Answered) return;
            
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                _dragging = false;
                _hasMoved = false;
                _dragStartCell = null;
                return;
            }
            
            if (sender is Button btn && btn.Tag is Vong3ViewModel.Cell cell)
            {
                if (!_hasMoved && _dragStartCell != null && !ReferenceEquals(cell, _dragStartCell))
                {
                    BeginDragPath();
                }
                else if (!_hasMoved && ReferenceEquals(cell, _dragStartCell))
                {
                    // still on starting cell, defer until we enter another cell
                    return;
                }
                // Drag selection: add connected cells
                _vm.ToggleSelect(cell, isDrag: true);
            }
        }
        
        private void Cell_MouseEnter(object sender, MouseEventArgs e)
        {
            if (!_dragging || _isPaused || _vm.Answered) return;
            
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                _dragging = false;
                _hasMoved = false;
                _dragStartCell = null;
                return;
            }
            
            if (sender is Button btn && btn.Tag is Vong3ViewModel.Cell cell)
            {
                if (!_hasMoved && _dragStartCell != null)
                {
                    BeginDragPath();
                }
                // Drag selection: add connected cells
                _vm.ToggleSelect(cell, isDrag: true);
            }
        }
        
        private void Cell_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is Button btn)
            {
                btn.ReleaseMouseCapture();
            }
            _dragging = false;
            _hasMoved = false;
            _dragStartCell = null;
        }

        private void Cell_Click(object sender, RoutedEventArgs e)
        {
            if (_isPaused || _vm.Answered) return;
            if (_ignoreClick)
            {
                _ignoreClick = false;
                return;
            }
            if (sender is Button btn && btn.Tag is Vong3ViewModel.Cell cell)
            {
                _vm.ToggleSelect(cell, isDrag: false);
            }
        }

        private void BeginDragPath()
        {
            if (_dragStartCell == null) return;
            _hasMoved = true;
            _ignoreClick = true;
            _vm.ClearSelection();
            _vm.ToggleSelect(_dragStartCell, isDrag: true);
        }

        // ===== Actions =====
        private void OnSkip()
        {
            if (_isPaused || _popupActive) return;
            try { _vm.PauseTimer(); } catch { }
            ShowPopup("Đã bỏ qua câu này", Colors.SlateBlue, after: () => _vm.SkipCurrentQuestion(), iconOverride: "⏭");
        }

        private void OnTips()
        {
            if (_popupActive) return;

            bool hasTipOption;
            bool enoughCoins;
            try
            {
                hasTipOption = _vm?.HasTipOption ?? false;
            }
            catch { hasTipOption = false; }

            if (!hasTipOption)
            {
                int solutionLength = _vm?.SolutionPath?.Count ?? 0;
                string unavailableMsg = solutionLength == 0
                    ? "Chức năng gợi ý không khả dụng cho câu này."
                    : "Bạn đã dùng gợi ý cho câu này rồi.";
                ShowPopup(unavailableMsg, Color.FromRgb(148, 163, 184), after: () => { }, iconOverride: "ℹ");
                return;
            }

            try
            {
                enoughCoins = _vm?.HasEnoughCoinsForTip ?? false;
            }
            catch { enoughCoins = false; }

            if (!enoughCoins)
            {
                int cost = 0;
                try { cost = _vm?.TipCost ?? 50; } catch { cost = 50; }
                ShowPopup($"Không đủ coins để dùng gợi ý (cần {cost}).", Color.FromRgb(239, 68, 68), after: () => { }, iconOverride: "⚠");
                return;
            }

            string tip;
            Vong3ViewModel.Cell? hintedCell = null;
            int prevCoins = 0;
            try
            {
                tip = _vm?.TipsText ?? string.Empty;
                prevCoins = _vm?.Coins ?? 0;
                hintedCell = _vm?.ApplyTipSelection();
            }
            catch
            {
                tip = string.Empty;
            }

            bool applied = hintedCell != null;

            if (!applied && string.IsNullOrWhiteSpace(tip))
            {
                ShowPopup("Chức năng gợi ý chưa khả dụng.", Color.FromRgb(148, 163, 184), after: () => { }, iconOverride: "ℹ");
                return;
            }

            if (applied)
            {
                var hintedChar = hintedCell?.Ch.ToString() ?? "?";
                tip = string.IsNullOrWhiteSpace(tip)
                    ? $"Đã tô sáng 1 ký tự gợi ý: '{hintedChar}'."
                    : $"{tip}\nĐã tô sáng 1 ký tự gợi ý: '{hintedChar}'.";
                RefreshActionButtons();
            }

            bool shouldResume = !_isPaused;
            if (shouldResume)
            {
                try { _vm?.PauseTimer(); } catch { }
            }

            int coinDelta = 0;
            try { coinDelta = (_vm?.Coins ?? 0) - prevCoins; }
            catch { coinDelta = 0; }

            var accent = Color.FromRgb(96, 165, 250);
            ShowPopup(tip, accent, after: () =>
            {
                RefreshActionButtons();
                if (shouldResume)
                {
                    try { _vm?.ResumeTimer(); } catch { }
                }
            }, iconOverride: "💡", coinDelta: coinDelta);
        }

        private void OnSkipTo()
        {
            if (_isPaused || _popupActive) return;
            if (!_vm.IsAdmin)
            {
                ShowPopup("Chức năng này chỉ dành cho quản trị viên.", Color.FromRgb(148, 163, 184), after: () => { }, iconOverride: "ℹ");
                return;
            }
            try { _vm.PauseTimer(); } catch { }

            SkipToOverlay.Visibility = Visibility.Visible;
            TxtSkipToQuestion.Text = string.Empty;
            TxtSkipToQuestion.Focus();

            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            var scaleX = new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            var scaleY = new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            SkipToCard.BeginAnimation(OpacityProperty, fade);
            (SkipToCard.RenderTransform as ScaleTransform)?.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
            (SkipToCard.RenderTransform as ScaleTransform)?.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
        }

        private void OnSkipToConfirm()
        {
            if (!_vm.IsAdmin)
            {
                OnSkipToCancel();
                return;
            }

            string input = TxtSkipToQuestion.Text.Trim();
            if (!int.TryParse(input, out int target) || target < 1 || target > _vm.TotalQuestions)
            {
                MessageBox.Show(this, $"Vui lòng nhập số trong khoảng 1 - {_vm.TotalQuestions}", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                TxtSkipToQuestion.Focus();
                TxtSkipToQuestion.SelectAll();
                return;
            }

            bool ok = _vm.SkipToQuestion(target - 1);
            OnSkipToCancel();
            if (ok)
            {
                ShowPopup($"Đã chuyển tới câu {target}", Colors.MediumPurple, after: () => { }, iconOverride: "✨", highlightToken: target.ToString());
            }
        }

        private void OnSkipToCancel()
        {
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(120)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
            fade.Completed += (_, __) =>
            {
                SkipToOverlay.Visibility = Visibility.Collapsed;
                try { _vm.ResumeTimer(); } catch { }
            };
            SkipToCard.BeginAnimation(OpacityProperty, fade);
            (SkipToCard.RenderTransform as ScaleTransform)?.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, 0.96, TimeSpan.FromMilliseconds(120)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } });
            (SkipToCard.RenderTransform as ScaleTransform)?.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 0.96, TimeSpan.FromMilliseconds(120)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } });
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
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            blur.BeginAnimation(BlurEffect.RadiusProperty, blurIn);

            PauseOverlay.Visibility = Visibility.Visible;
            var cardInOpacity = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var cardInSx = new DoubleAnimation(0.98, 1.0, TimeSpan.FromMilliseconds(160))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var cardInSy = new DoubleAnimation(0.98, 1.0, TimeSpan.FromMilliseconds(160))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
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
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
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
            try { _vm.StartGame(resample: true); } catch { }
            ResetTimerFxForNewQuestion();

            var blur = MainLayer.Effect as BlurEffect;
            var blurOut = new DoubleAnimation((blur?.Radius) ?? 20, 0, TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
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
            ReturnToMenu();
        }

        private void ReturnToMenu()
        {
            if (_returnToMenu) return;
            _returnToMenu = true;
            StopScoreAnimation();

            try
            {
                var menu = Application.Current.Windows.OfType<UserMenuWindow>().FirstOrDefault();
                if (menu != null)
                {
                    NavigationService.SafeShow(menu);
                    try { menu.Activate(); } catch { }
                }
                else
                {
                    var appPlayer = Application.Current.Properties["PlayerProfile"] as PlayerData;
                    var appUser = Application.Current.Properties["AuthUser"] as AuthUser;
                    if (appPlayer != null && appUser != null)
                    {
                        var newMenu = new UserMenuWindow(appUser, appPlayer);
                        NavigationService.SafeShow(newMenu);
                    }
                }
            }
            catch { }
            finally
            {
                try { Close(); } catch { }
            }
        }

        private void OnConfirm()
        {
            if (_isPaused || _popupActive) return;
            int prevCoins;
            try { prevCoins = _vm.Coins; }
            catch { prevCoins = 0; }

            bool ok = _vm.ConfirmAnswer();
            if (ok)
            {
                int gained = Math.Max(0, _vm.LastGain);
                int coinDelta;
                try { coinDelta = Math.Max(0, _vm.Coins - prevCoins); }
                catch { coinDelta = 0; }

                ShowPopup(
                    text: "Trả lời đúng!",
                    accentColor: Colors.MediumSeaGreen,
                    after: () => _vm.NextQuestion(),
                    iconOverride: "ok",
                    highlightToken: null,
                    subline: null,
                    animateScoreTo: gained,
                    coinDelta: coinDelta);
            }
            else
            {
                ShowPopup("Chưa đúng, thử lại!", Colors.IndianRed, after: () => { }, iconOverride: "fail");
            }
        }

    private void ShowPopup(string text, Color accentColor, Action? after = null, string? iconOverride = null, string? highlightToken = null, string? subline = null, int? animateScoreTo = null, int? coinDelta = null, int? customHoldMs = null)
    {
            if (_popupActive) return;
            _popupActive = true;

            if (AnswerPopup == null || PopupCard == null || PopupText == null)
            {
                _popupActive = false;
                after?.Invoke();
                return;
            }

            StopScoreAnimation();

            AnswerPopup.Visibility = Visibility.Visible;
            AnswerPopup.IsHitTestVisible = true;

            int holdMs = customHoldMs ?? PopupCooldownMs;

            string icon = iconOverride ?? string.Empty;
            if (string.IsNullOrWhiteSpace(icon))
            {
                if (accentColor == Colors.MediumSeaGreen || accentColor == Colors.LimeGreen)
                    icon = "ok";
                else if (accentColor == Colors.IndianRed || accentColor == Colors.Red)
                    icon = "fail";
                else
                    icon = "ℹ";
            }

            var iconCorrectObj = this.FindName("IconCorrect") as UIElement;
            var iconWrongObj = this.FindName("IconWrong") as UIElement;
            var iconEmojiObj = this.FindName("IconEmoji") as TextBlock;
            var iconContainer = this.FindName("PopupIconContainer") as UIElement;

            if (iconCorrectObj != null) iconCorrectObj.Visibility = Visibility.Collapsed;
            if (iconWrongObj != null) iconWrongObj.Visibility = Visibility.Collapsed;
            if (iconEmojiObj != null)
            {
                iconEmojiObj.Visibility = Visibility.Collapsed;
                iconEmojiObj.Text = string.Empty;
            }

            bool showIcon = !string.IsNullOrWhiteSpace(icon);
            if (iconContainer != null)
                iconContainer.Visibility = showIcon ? Visibility.Visible : Visibility.Collapsed;

            if (showIcon)
            {
                bool isOk = icon.Equals("ok", StringComparison.OrdinalIgnoreCase) || icon == "✓" || icon == "✔";
                bool isFail = icon.Equals("fail", StringComparison.OrdinalIgnoreCase) || icon == "✗" || icon == "✖" || icon == "✕";
                if (isOk && iconCorrectObj != null) iconCorrectObj.Visibility = Visibility.Visible;
                else if (isFail && iconWrongObj != null) iconWrongObj.Visibility = Visibility.Visible;
                else if (iconEmojiObj != null)
                {
                    iconEmojiObj.Text = icon;
                    iconEmojiObj.Visibility = Visibility.Visible;
                }
            }

            PopupText.Inlines.Clear();
            var baseBrush = new SolidColorBrush(Color.FromRgb(15, 23, 42));
            if (!string.IsNullOrEmpty(highlightToken) && text.Contains(highlightToken, StringComparison.Ordinal))
            {
                int idx = text.IndexOf(highlightToken, StringComparison.Ordinal);
                string before = text[..idx];
                string token = text.Substring(idx, highlightToken.Length);
                string afterText = text[(idx + highlightToken.Length)..];

                if (!string.IsNullOrEmpty(before))
                    PopupText.Inlines.Add(new Run(before) { Foreground = baseBrush });
                PopupText.Inlines.Add(new Run(token)
                {
                    Foreground = new SolidColorBrush(accentColor),
                    FontWeight = FontWeights.SemiBold
                });
                if (!string.IsNullOrEmpty(afterText))
                    PopupText.Inlines.Add(new Run(afterText) { Foreground = baseBrush });
            }
            else
            {
                PopupText.Text = text;
                PopupText.Foreground = baseBrush;
            }

            var subDefault = this.FindName("PopupSubDefault") as TextBlock;
            var subScore = this.FindName("PopupScoreLine") as TextBlock;
            var subCoins = this.FindName("PopupCoinsLine") as TextBlock;

            if (subDefault != null)
            {
                subDefault.Visibility = Visibility.Collapsed;
                subDefault.Text = string.Empty;
            }
            if (subScore != null)
            {
                subScore.Visibility = Visibility.Collapsed;
                subScore.Text = string.Empty;
            }
            if (subCoins != null)
            {
                subCoins.Visibility = Visibility.Collapsed;
                subCoins.Text = string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(subline) && subDefault != null)
            {
                subDefault.Text = subline;
                subDefault.Visibility = Visibility.Visible;
            }

            if (subScore != null)
            {
                if (animateScoreTo.HasValue)
                {
                    int targetScore = animateScoreTo.Value;
                    if (targetScore > 0)
                    {
                        subScore.Text = "+0.00 điểm";
                        subScore.Visibility = Visibility.Visible;
                        StartScoreAnimation(subScore, targetScore, holdMs);
                    }
                    else
                    {
                        subScore.Text = $"+{targetScore} điểm";
                        subScore.Visibility = Visibility.Visible;
                    }
                }
            }

            if (subCoins != null && coinDelta.HasValue && coinDelta.Value != 0)
            {
                subCoins.Text = coinDelta.Value > 0
                    ? $"+{coinDelta.Value} coins"
                    : $"{coinDelta.Value} coins";
                subCoins.Visibility = Visibility.Visible;
            }

            var accentBrush = new SolidColorBrush(accentColor);
            var cooldownFill = this.FindName("CooldownFill") as Rectangle;
            if (cooldownFill != null)
            {
                cooldownFill.Fill = accentBrush;
                if (cooldownFill.RenderTransform is ScaleTransform st)
                {
                    st.ScaleX = 0;
                    st.ScaleY = 1;
                }
            }

            PopupCard.Opacity = 0;
            PopupCard.BorderBrush = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
            PopupCard.Background = new SolidColorBrush(Colors.White);

            if (icon == "ok" || icon == "✓" || icon == "✔")
            {
                PopupCard.BorderBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                PopupCard.Background = new SolidColorBrush(Color.FromRgb(236, 253, 245));
            }
            else if (icon == "fail" || icon == "✗" || icon == "✖" || icon == "✕")
            {
                PopupCard.BorderBrush = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                PopupCard.Background = new SolidColorBrush(Color.FromRgb(254, 242, 242));
            }
            else if (icon == "🏆")
            {
                PopupCard.BorderBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                PopupCard.Background = new SolidColorBrush(Color.FromRgb(255, 251, 235));
            }
            else if (!string.IsNullOrEmpty(icon) && icon != "ℹ" && icon != "ℹ️")
            {
                PopupCard.BorderBrush = accentBrush;
                PopupCard.Background = new SolidColorBrush(Color.FromArgb(255, 245, 243, 255));
            }

            if (PopupCard.RenderTransform is TransformGroup group)
            {
                var tt = group.Children.OfType<TranslateTransform>().FirstOrDefault();
                tt?.BeginAnimation(TranslateTransform.YProperty, null);
                if (tt != null)
                {
                    var push = new DoubleAnimation(16, 0, TimeSpan.FromMilliseconds(PopupInMs))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    tt.BeginAnimation(TranslateTransform.YProperty, push);
                }
            }

            var storyboard = new Storyboard { FillBehavior = FillBehavior.Stop };

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(PopupInMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(fadeIn, PopupCard);
            Storyboard.SetTargetProperty(fadeIn, new PropertyPath(UIElement.OpacityProperty));
            storyboard.Children.Add(fadeIn);

            var scaleX = new DoubleAnimation(0.95, 1.0, TimeSpan.FromMilliseconds(PopupInMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(scaleX, PopupCard);
            Storyboard.SetTargetProperty(scaleX, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleX)"));
            storyboard.Children.Add(scaleX);

            var scaleY = new DoubleAnimation(0.95, 1.0, TimeSpan.FromMilliseconds(PopupInMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(scaleY, PopupCard);
            Storyboard.SetTargetProperty(scaleY, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleY)"));
            storyboard.Children.Add(scaleY);

            if (cooldownFill != null)
            {
                var cooldownAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(holdMs))
                {
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseIn }
                };
                Storyboard.SetTarget(cooldownAnim, cooldownFill);
                Storyboard.SetTargetProperty(cooldownAnim, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
                storyboard.Children.Add(cooldownAnim);
            }

            storyboard.Completed += (_, __) =>
            {
                var fadeOut = new Storyboard { FillBehavior = FillBehavior.Stop };
                var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(PopupOutMs))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
                };
                Storyboard.SetTarget(fade, PopupCard);
                Storyboard.SetTargetProperty(fade, new PropertyPath(UIElement.OpacityProperty));
                fadeOut.Children.Add(fade);

                fadeOut.Completed += (_, __2) =>
                {
                    StopScoreAnimation();
                    AnswerPopup.Visibility = Visibility.Collapsed;
                    AnswerPopup.IsHitTestVisible = false;
                    _popupActive = false;
                    Dispatcher.BeginInvoke(new Action(() => after?.Invoke()));
                };

                fadeOut.Begin();
            };

            storyboard.Begin();
        }

        private void StopScoreAnimation()
        {
            if (_scoreAnimTimer != null)
            {
                if (_scoreAnimHandler != null)
                    _scoreAnimTimer.Tick -= _scoreAnimHandler;
                _scoreAnimTimer.Stop();
            }

            _scoreAnimSw?.Stop();
            _scoreAnimTimer = null;
            _scoreAnimHandler = null;
            _scoreAnimSw = null;
        }

        private void StartScoreAnimation(TextBlock target, int targetScore, int holdMs)
        {
            if (target == null) return;
            if (targetScore <= 0)
            {
                target.Text = $"+{targetScore} điểm";
                return;
            }

            StopScoreAnimation();

            _scoreAnimSw = Stopwatch.StartNew();
            var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            double totalMs = PopupInMs + holdMs + PopupOutMs;
            double runUpMs = Math.Max(300.0, totalMs * 0.7);

            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
            EventHandler handler = null!;
            handler = (_, __) =>
            {
                double elapsed = _scoreAnimSw?.Elapsed.TotalMilliseconds ?? 0;
                double progress = Math.Min(1.0, elapsed / runUpMs);
                double eased = ease.Ease(progress);
                double value = targetScore * eased;
                target.Text = $"+{value:0.00} điểm";

                if (progress >= 1.0)
                {
                    timer.Stop();
                    timer.Tick -= handler;
                    target.Text = $"+{targetScore} điểm";
                    _scoreAnimTimer = null;
                    _scoreAnimHandler = null;
                    _scoreAnimSw = null;
                }
            };

            _scoreAnimTimer = timer;
            _scoreAnimHandler = handler;
            timer.Tick += handler;
            timer.Start();
        }

        private void ShowEndRoundPopup(int totalScore)
        {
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

            var amber = Color.FromRgb(245, 158, 11);
            ShowPopup(
                text: "Tổng điểm Vòng 3",
                accentColor: amber,
                after: () => ReturnToMenu(),
                iconOverride: "🏆",
                highlightToken: null,
                subline: null,
                animateScoreTo: totalScore,
                coinDelta: null,
                customHoldMs: 5000);
        }

        private void VmOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!IsLoaded) return;

            if (e.PropertyName == nameof(Vong3ViewModel.RemainingSeconds))
            {
                Dispatcher.BeginInvoke(new Action(CheckMarkersAndSpawnFx));

                if (!_popupActive && !_timeUpShown && !_vm.Answered && _vm.RemainingSeconds <= 0)
                {
                    _timeUpShown = true;
                    var accent = Color.FromRgb(245, 158, 11);
                    ShowPopup("Hết thời gian!", accent, after: () =>
                    {
                        try { _vm.SkipCurrentQuestion(); } catch { }
                    }, iconOverride: "⏰");
                }
            }
            else if (e.PropertyName == nameof(Vong3ViewModel.TotalSeconds) ||
                     e.PropertyName == nameof(Vong3ViewModel.QuestionIndex))
            {
                ResetTimerFxForNewQuestion();
                Dispatcher.BeginInvoke(new Action(RedrawMarkers));
            }
            else if (e.PropertyName == nameof(Vong3ViewModel.IsTipAvailable))
            {
                Dispatcher.BeginInvoke(new Action(RefreshActionButtons));
            }
            else if (e.PropertyName == nameof(Vong3ViewModel.Answered))
            {
                Dispatcher.BeginInvoke(new Action(RefreshActionButtons));
            }
        }

        private void RefreshActionButtons()
        {
            bool answered = false;
            try { answered = _vm?.Answered ?? false; } catch { answered = false; }

            try
            {
                if (BtnPause != null)
                    BtnPause.IsEnabled = !answered;
            }
            catch { }

            try
            {
                bool tipEnabled = !answered && (_vm?.IsTipAvailable ?? false);
                if (BtnTips != null)
                    BtnTips.IsEnabled = tipEnabled;
            }
            catch { }

            try
            {
                bool skipEnabled = !answered && (_vm?.IsAdmin ?? false);
                if (BtnSkip != null)
                    BtnSkip.IsEnabled = skipEnabled;
            }
            catch { }
        }

        private void ResetTimerFxForNewQuestion()
        {
            _lastRemaining = double.NaN;
            _firedMarks.Clear();
            _timeUpShown = false;
            FxLayer?.Children.Clear();
        }

        private void RedrawMarkers()
        {
            if (MarkLayer == null || TimerTrack == null) return;

            double width = TimerTrack.ActualWidth;
            double height = TimerTrack.ActualHeight;
            MarkLayer.Children.Clear();
            if (width <= 0 || height <= 0) return;

            double total = Math.Max(0.0001, Convert.ToDouble(_vm.TotalSeconds));
            var marks = (_vm.TimerMarkers ?? Array.Empty<double>())
                .Where(m => m >= 0 && m <= total)
                .Distinct()
                .OrderBy(m => m);

            foreach (var mk in marks)
            {
                double x = width * mk / total;

                var tick = new Rectangle
                {
                    Width = 2,
                    Height = Math.Max(10, height - 6),
                    RadiusX = 1,
                    RadiusY = 1,
                    Fill = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)),
                    Opacity = 0.85
                };
                Canvas.SetLeft(tick, x - tick.Width / 2);
                Canvas.SetTop(tick, (height - tick.Height) / 2);
                MarkLayer.Children.Add(tick);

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
                MarkLayer.Children.Add(glow);
            }
        }

        private void CheckMarkersAndSpawnFx()
        {
            if (_isPaused) return;
            if (TimerTrack == null) return;

            double width = TimerTrack.ActualWidth;
            if (width <= 0) return;

            double current = _vm.RemainingSeconds;

            if (!double.IsNaN(_lastRemaining) && current > _lastRemaining)
            {
                _firedMarks.Clear();
                FxLayer?.Children.Clear();
            }

            var marks = (_vm.TimerMarkers ?? Array.Empty<double>())
                .Where(m => m >= 0 && m <= Convert.ToDouble(_vm.TotalSeconds))
                .Distinct()
                .OrderBy(m => m)
                .ToArray();

            if (!double.IsNaN(_lastRemaining))
            {
                foreach (var mark in marks)
                {
                    bool crossed = _lastRemaining > mark && current <= mark && !_firedMarks.Contains(mark);
                    if (crossed)
                    {
                        _firedMarks.Add(mark);
                        SpawnExplosionAtSecond(mark);
                    }
                }
            }

            _lastRemaining = current;
        }

        private void SpawnExplosionAtSecond(double second)
        {
            if (TimerTrack == null || FxLayer == null) return;

            double width = TimerTrack.ActualWidth;
            double height = TimerTrack.ActualHeight;
            if (width <= 0 || height <= 0) return;

            double step = 26 + _rand.NextDouble() * 12;
            for (double x = 0; x <= width; x += step)
            {
                double y = height * _rand.NextDouble();
                SpawnParticleAt(x, y);
            }

            ShakeTimerTrack();
            FlashOverlay();
        }

        private void FlashOverlay()
        {
            if (FxOverlay == null) return;

            FxOverlay.BeginAnimation(UIElement.OpacityProperty, null);

            var sb = new Storyboard { FillBehavior = FillBehavior.Stop };
            var fadeIn = new DoubleAnimation(0, 0.9, TimeSpan.FromMilliseconds(100))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var fadeOut = new DoubleAnimation(0.9, 0, TimeSpan.FromMilliseconds(360))
            {
                BeginTime = TimeSpan.FromMilliseconds(100),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };

            Storyboard.SetTarget(fadeIn, FxOverlay);
            Storyboard.SetTargetProperty(fadeIn, new PropertyPath(UIElement.OpacityProperty));
            Storyboard.SetTarget(fadeOut, FxOverlay);
            Storyboard.SetTargetProperty(fadeOut, new PropertyPath(UIElement.OpacityProperty));

            sb.Children.Add(fadeIn);
            sb.Children.Add(fadeOut);
            sb.Completed += (_, __) => FxOverlay.Opacity = 0;
            sb.Begin();
        }

        private void SpawnParticleAt(double x, double y)
        {
            if (FxLayer == null) return;

            var container = new Canvas { Width = 0, Height = 0, IsHitTestVisible = false };
            Canvas.SetLeft(container, x);
            Canvas.SetTop(container, y);
            FxLayer.Children.Add(container);

            double size = 4 + _rand.NextDouble() * 4;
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
            container.Children.Add(dot);

            double dx = (_rand.NextDouble() - 0.5) * 20;
            double dy = (_rand.Next(2) == 0 ? -1 : 1) * (20 + _rand.NextDouble() * 24);
            TimeSpan duration = TimeSpan.FromMilliseconds(900 + _rand.NextDouble() * 500);
            var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };

            var animX = new DoubleAnimation(0, dx, duration) { EasingFunction = ease };
            Storyboard.SetTarget(animX, dot);
            Storyboard.SetTargetProperty(animX, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.X)"));

            var animY = new DoubleAnimation(0, dy, duration) { EasingFunction = ease };
            Storyboard.SetTarget(animY, dot);
            Storyboard.SetTargetProperty(animY, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));

            var animOpacity = new DoubleAnimation(1, 0, duration)
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(animOpacity, dot);
            Storyboard.SetTargetProperty(animOpacity, new PropertyPath(UIElement.OpacityProperty));

            var sb = new Storyboard { FillBehavior = FillBehavior.Stop };
            sb.Children.Add(animX);
            sb.Children.Add(animY);
            sb.Children.Add(animOpacity);
            sb.Completed += (_, __) => FxLayer.Children.Remove(container);
            sb.Begin();
        }

        private void ShakeTimerTrack()
        {
            if (TimerTrack == null) return;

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
    }
}
