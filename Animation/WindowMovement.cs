using System;
using System.Windows;
using System.Windows.Threading;

namespace DesktopCompanion.Animation;

/// <summary>
/// Handles window movement - random walking, smooth movement.
/// Safe: uses DispatcherTimer, respects screen bounds.
/// </summary>
public sealed class WindowMovement : IDisposable
{
    private readonly Window _window;
    private DispatcherTimer? _moveTimer;
    private bool _disposed;

    private int _movementSpeed = 2;
    private int _movementDistance = 50;
    private double _targetX;
    private double _targetY;
    private bool _isMoving;
    private Random _random = new();

    public WindowMovement(Window window)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
    }

    /// <summary>
    /// Start random movement system.
    /// </summary>
    public void Start(int speed = 2, int distance = 50)
    {
        if (_disposed || _moveTimer != null) return;

        _movementSpeed = Math.Max(1, Math.Min(10, speed)); // Clamp 1-10
        _movementDistance = Math.Max(20, Math.Min(200, distance)); // Clamp 20-200

        _moveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(50) // Update every 50ms for smooth movement
        };
        _moveTimer.Tick += OnMovementTick;
        _moveTimer.Start();
    }

    /// <summary>
    /// Stop movement.
    /// </summary>
    public void Stop()
    {
        if (_moveTimer == null) return;

        _moveTimer.Stop();
        _moveTimer = null;
        _isMoving = false;
    }

    private void OnMovementTick(object? sender, EventArgs e)
    {
        if (_disposed || _window == null) return;

        try
        {
            if (!_isMoving)
            {
                // Pick a random target nearby
                PickRandomTarget();
            }

            // Move towards target
            MoveTowardTarget();

            // Check if reached target
            if (Math.Abs(_window.Left - _targetX) < _movementSpeed &&
                Math.Abs(_window.Top - _targetY) < _movementSpeed)
            {
                _isMoving = false;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Movement failed: {ex.Message}");
        }
    }

    private void PickRandomTarget()
    {
        // Get screen bounds
        var screen = System.Windows.Forms.Screen.FromPoint(
            new System.Drawing.Point((int)_window.Left, (int)_window.Top));

        double screenWidth = screen.WorkingArea.Width;
        double screenHeight = screen.WorkingArea.Height;

        // Random direction and distance
        double angle = _random.NextDouble() * Math.PI * 2;
        double distance = _random.Next(_movementDistance / 2, _movementDistance);

        _targetX = _window.Left + Math.Cos(angle) * distance;
        _targetY = _window.Top + Math.Sin(angle) * distance;

        // Clamp to screen bounds (with padding for window size)
        _targetX = Math.Max(screen.WorkingArea.Left,
            Math.Min(screen.WorkingArea.Right - _window.Width, _targetX));
        _targetY = Math.Max(screen.WorkingArea.Top,
            Math.Min(screen.WorkingArea.Bottom - _window.Height, _targetY));

        _isMoving = true;
    }

    private void MoveTowardTarget()
    {
        double dx = _targetX - _window.Left;
        double dy = _targetY - _window.Top;
        double distance = Math.Sqrt(dx * dx + dy * dy);

        if (distance < 1) return;

        // Normalize direction and apply speed
        double moveX = (dx / distance) * _movementSpeed;
        double moveY = (dy / distance) * _movementSpeed;

        _window.Left += moveX;
        _window.Top += moveY;
    }

    public void Dispose()
    {
        if (_disposed) return;

        _moveTimer?.Stop();
        _moveTimer = null;
        _disposed = true;
    }
}
