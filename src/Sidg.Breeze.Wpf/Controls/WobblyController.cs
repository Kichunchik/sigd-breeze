using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace Sidg.Breeze.Wpf.Controls;

/// <summary>
/// KWin-style spring-damper physics engine for Wobbly Windows.
/// Tracks real window drag velocity via LocationChanged and runs on CompositionTarget.Rendering
/// only while active (automatically unsubscribes at rest for 0% idle CPU/GPU usage).
/// </summary>
internal sealed class WobblyController
{
    private readonly Window _window;
    private readonly Stopwatch _clock = new();

    private SkewTransform? _mainSkew;
    private ScaleTransform? _mainScale;
    private TranslateTransform? _mainTranslate;
    private TranslateTransform? _contentLag;

    private double _lastLeft;
    private double _lastTop;
    private bool _hasLastPos;
    private bool _rendering;
    private double _lastTime;

    // Spring states (x = displacement, v = velocity)
    private double _skewX, _vSkewX;
    private double _skewY, _vSkewY;
    private double _offX, _vOffX;
    private double _offY, _vOffY;
    private double _squash, _vSquash;

    // Pending drag impulses
    private double _pendingDx;
    private double _pendingDy;

    public bool IsEnabled { get; set; } = true;
    public double Intensity { get; set; } = 0.85;

    public WobblyController(Window window)
    {
        _window = window;
        _window.LocationChanged += OnLocationChanged;
        _window.Closed += (_, _) => StopRendering();
    }

    public void AttachTransforms(
        SkewTransform? mainSkew,
        ScaleTransform? mainScale,
        TranslateTransform? mainTranslate,
        TranslateTransform? contentLag)
    {
        _mainSkew = mainSkew;
        _mainScale = mainScale;
        _mainTranslate = mainTranslate;
        _contentLag = contentLag;
        Reset();
    }

    public void ResetPositionBaseline()
    {
        _lastLeft = _window.Left;
        _lastTop = _window.Top;
        _hasLastPos = true;
        _pendingDx = 0;
        _pendingDy = 0;
    }

    public void ApplyImpulse(double dx, double dy)
    {
        if (!IsEnabled || _window.WindowState == WindowState.Maximized) return;

        double k = Math.Clamp(Intensity, 0.2, 1.5);
        _vSkewX = Math.Clamp(_vSkewX - dx * 2.4 * k, -140, 140);
        _vSkewY = Math.Clamp(_vSkewY - dy * 1.4 * k, -100, 100);
        _vOffX = Math.Clamp(_vOffX - dx * 4.2 * k, -260, 260);
        _vOffY = Math.Clamp(_vOffY - dy * 3.8 * k, -220, 220);

        double speed = Math.Sqrt(dx * dx + dy * dy);
        _vSquash = Math.Clamp(_vSquash + (Math.Abs(dx) - Math.Abs(dy)) * 0.045 * k + speed * 0.004 * k, -1.6, 1.6);

        StartRendering();
    }

    public void Reset()
    {
        StopRendering();
        _skewX = _vSkewX = 0;
        _skewY = _vSkewY = 0;
        _offX = _vOffX = 0;
        _offY = _vOffY = 0;
        _squash = _vSquash = 0;
        _pendingDx = _pendingDy = 0;
        ApplyTransforms();
    }

    private void OnLocationChanged(object? sender, EventArgs e)
    {
        if (_window.WindowState != WindowState.Normal)
        {
            _hasLastPos = false;
            return;
        }

        if (!_hasLastPos)
        {
            _lastLeft = _window.Left;
            _lastTop = _window.Top;
            _hasLastPos = true;
            return;
        }

        double dx = _window.Left - _lastLeft;
        double dy = _window.Top - _lastTop;
        _lastLeft = _window.Left;
        _lastTop = _window.Top;

        if (!IsEnabled) return;
        if (Math.Abs(dx) < 0.1 && Math.Abs(dy) < 0.1) return;

        // Ignore huge jumps (e.g., monitor teleport / restore)
        if (Math.Abs(dx) > 180 || Math.Abs(dy) > 180) return;

        _pendingDx += dx;
        _pendingDy += dy;
        StartRendering();
    }

    private void StartRendering()
    {
        if (_rendering) return;
        _rendering = true;
        _clock.Restart();
        _lastTime = 0;
        CompositionTarget.Rendering += OnRenderFrame;
    }

    private void StopRendering()
    {
        if (!_rendering) return;
        _rendering = false;
        _clock.Stop();
        CompositionTarget.Rendering -= OnRenderFrame;
    }

    private void OnRenderFrame(object? sender, EventArgs e)
    {
        double now = _clock.Elapsed.TotalSeconds;
        double dt = Math.Clamp(now - _lastTime, 0.001, 0.033);
        _lastTime = now;

        if (Math.Abs(_pendingDx) > 0.001 || Math.Abs(_pendingDy) > 0.001)
        {
            double k = Math.Clamp(Intensity, 0.2, 1.5);
            double dx = Math.Clamp(_pendingDx, -60, 60);
            double dy = Math.Clamp(_pendingDy, -60, 60);
            _pendingDx = 0;
            _pendingDy = 0;

            _vSkewX = Math.Clamp(_vSkewX - dx * 2.2 * k, -130, 130);
            _vSkewY = Math.Clamp(_vSkewY - dy * 1.3 * k, -90, 90);
            _vOffX = Math.Clamp(_vOffX - dx * 3.8 * k, -240, 240);
            _vOffY = Math.Clamp(_vOffY - dy * 3.2 * k, -200, 200);
            _vSquash = Math.Clamp(_vSquash + (Math.Abs(dx) - Math.Abs(dy)) * 0.035 * k, -1.2, 1.2);
        }

        // Tuned KWin-like jelly spring parameters
        const double stiffness = 240.0;
        const double damping = 14.5;

        StepSpring(ref _skewX, ref _vSkewX, stiffness, damping, dt);
        StepSpring(ref _skewY, ref _vSkewY, stiffness, damping, dt);
        StepSpring(ref _offX, ref _vOffX, stiffness * 1.05, damping * 1.05, dt);
        StepSpring(ref _offY, ref _vOffY, stiffness * 1.05, damping * 1.05, dt);
        StepSpring(ref _squash, ref _vSquash, stiffness * 1.1, damping * 1.1, dt);

        _skewX = Math.Clamp(_skewX, -5.5, 5.5);
        _skewY = Math.Clamp(_skewY, -3.5, 3.5);
        _offX = Math.Clamp(_offX, -14.0, 14.0);
        _offY = Math.Clamp(_offY, -11.0, 11.0);
        _squash = Math.Clamp(_squash, -0.045, 0.045);

        ApplyTransforms();

        // Auto-sleep when settled (0% idle CPU/GPU)
        double energy =
            Math.Abs(_skewX) + Math.Abs(_vSkewX) * 0.02 +
            Math.Abs(_skewY) + Math.Abs(_vSkewY) * 0.02 +
            Math.Abs(_offX) + Math.Abs(_vOffX) * 0.02 +
            Math.Abs(_offY) + Math.Abs(_vOffY) * 0.02 +
            Math.Abs(_squash) * 20.0 + Math.Abs(_vSquash) * 0.4;

        if (energy < 0.015)
        {
            Reset();
        }
    }

    private static void StepSpring(ref double x, ref double v, double stiffness, double damping, double dt)
    {
        double a = -stiffness * x - damping * v;
        v += a * dt;
        x += v * dt;
    }

    private void ApplyTransforms()
    {
        if (_mainSkew is not null)
        {
            _mainSkew.AngleX = _skewX;
            _mainSkew.AngleY = _skewY;
        }
        if (_mainScale is not null)
        {
            _mainScale.ScaleX = 1.0 + _squash;
            _mainScale.ScaleY = 1.0 - _squash * 0.85;
        }
        if (_mainTranslate is not null)
        {
            _mainTranslate.X = _offX * 0.55;
            _mainTranslate.Y = _offY * 0.55;
        }
        if (_contentLag is not null)
        {
            _contentLag.X = _offX * 0.65;
            _contentLag.Y = _offY * 0.65;
        }
    }
}
