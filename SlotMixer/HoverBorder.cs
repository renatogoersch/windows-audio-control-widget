using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace SlotMixer;

/// <summary>A rounded button on the taskbar strip, with the hover and press feedback of the taskbar's own icons.</summary>
internal abstract class HoverBorder : Border
{
    bool _hover;
    bool _down;

    /// <summary>Waits to see whether a middle click is followed by a second one before it counts as a single.</summary>
    DispatcherTimer? _middleTimer;

    bool _middleWaiting;

    /// <summary>The longest a single middle click waits for its second click, whatever the system's double-click time is.</summary>
    const int MaxMiddleWaitMs = 350;

    protected HoverBorder(double width, double height)
    {
        Width = width;
        Height = height;
        CornerRadius = new CornerRadius(6);
        Background = Theme.HitTest;
        UseLayoutRounding = true;

        MouseEnter += (_, _) => { _hover = true; UpdateBackground(); OnHoverChanged(true); };
        MouseLeave += (_, _) => { _hover = false; _down = false; UpdateBackground(); OnHoverChanged(false); };
        MouseLeftButtonDown += (_, _) => { _down = true; UpdateBackground(); };
        MouseLeftButtonUp += (_, _) =>
        {
            var click = _down;
            _down = false;
            UpdateBackground();
            if (click)
                OnClicked();
        };
        MouseRightButtonUp += (_, _) => OnContextRequested();
        MouseUp += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Middle)
                MiddleClick();
        };
    }

    /// <summary>
    /// A middle click is a single one only once the double-click time has passed with no second click; a second click
    /// inside it makes it a double click instead (and the single one never happens).
    /// </summary>
    void MiddleClick()
    {
        if (_middleWaiting)
        {
            _middleTimer?.Stop();
            _middleWaiting = false;
            OnMiddleDoubleClicked();
            return;
        }

        _middleTimer ??= new DispatcherTimer();
        _middleTimer.Tick -= OnMiddleWaitOver;
        _middleTimer.Tick += OnMiddleWaitOver;
        _middleTimer.Interval = TimeSpan.FromMilliseconds(Math.Min(Native.GetDoubleClickTime(), MaxMiddleWaitMs));
        _middleWaiting = true;
        _middleTimer.Start();
    }

    void OnMiddleWaitOver(object? sender, EventArgs e)
    {
        _middleTimer?.Stop();
        _middleWaiting = false;
        OnMiddleClicked();
    }

    protected virtual void OnHoverChanged(bool hovered) { }

    protected virtual void OnClicked() { }

    protected virtual void OnContextRequested() { }

    protected virtual void OnMiddleClicked() { }

    protected virtual void OnMiddleDoubleClicked() { }

    void UpdateBackground()
    {
        var theme = Theme.Current;
        Background = _down ? theme.Press : _hover ? theme.Hover : Theme.HitTest;
    }
}
