using Godot;
using MegaCrit.Sts2.Core.Logging;

namespace GuZhenRenPilot;

internal static class PilotController
{
    private static bool _enabled;
    private static bool _f8Down;
    private static bool _f9Down;
    private static bool _singleStepRequested;
    private static CancellationTokenSource? _stepCts;
    private static Task? _stepTask;
    private static CanvasLayer? _statusLayer;
    private static Label? _statusLabel;

    public static bool Enabled => _enabled;

    public static void Tick()
    {
        EnsureStatusUi();
        PollHotkeys();
        ObserveStepCompletion();

        if (_stepTask is null && (_enabled || _singleStepRequested))
        {
            _singleStepRequested = false;
            _stepCts = new CancellationTokenSource();
            _stepTask = PilotLoop.RunOneStepAsync(_stepCts.Token);
        }

        UpdateStatusUi();
    }

    private static void PollHotkeys()
    {
        var f8Down = Input.IsKeyPressed(Key.F8);
        if (f8Down && !_f8Down)
        {
            SetEnabled(!_enabled);
        }
        _f8Down = f8Down;

        var f9Down = Input.IsKeyPressed(Key.F9);
        if (f9Down && !_f9Down && !_enabled && _stepTask is null)
        {
            _singleStepRequested = true;
            PilotLoop.LastAction = "single step requested";
        }
        _f9Down = f9Down;
    }

    private static void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        if (!enabled)
        {
            _stepCts?.Cancel();
            PilotLoop.LastAction = "paused; manual control available";
        }
        else
        {
            PilotLoop.LastAction = "automatic control enabled";
        }

        Log.Info($"[GuZhenRenPilot] enabled={enabled}");
    }

    private static void ObserveStepCompletion()
    {
        if (_stepTask is not { IsCompleted: true })
        {
            return;
        }

        if (_stepTask.IsFaulted)
        {
            var error = _stepTask.Exception?.GetBaseException();
            Log.Error($"[GuZhenRenPilot] step failed: {error}");
            PilotLoop.LastAction = "step failed; see game log";
            _enabled = false;
        }

        _stepTask.Dispose();
        _stepTask = null;
        _stepCts?.Dispose();
        _stepCts = null;
    }

    private static void EnsureStatusUi()
    {
        if (_statusLayer is not null && GodotObject.IsInstanceValid(_statusLayer))
        {
            return;
        }

        if (Engine.GetMainLoop() is not SceneTree tree)
        {
            return;
        }

        _statusLayer = new CanvasLayer
        {
            Name = "GuZhenRenPilotStatus",
            Layer = 100
        };

        var background = new ColorRect
        {
            Position = new Vector2(16, 16),
            Size = new Vector2(470, 42),
            Color = new Color(0.035f, 0.04f, 0.05f, 0.88f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };

        _statusLabel = new Label
        {
            Position = new Vector2(12, 10),
            Size = new Vector2(450, 24),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _statusLabel.AddThemeColorOverride("font_color", new Color(0.92f, 0.94f, 0.96f));
        _statusLabel.AddThemeFontSizeOverride("font_size", 16);

        background.AddChild(_statusLabel);
        _statusLayer.AddChild(background);
        tree.Root.AddChild(_statusLayer);
    }

    private static void UpdateStatusUi()
    {
        if (_statusLabel is null || !GodotObject.IsInstanceValid(_statusLabel))
        {
            return;
        }

        var mode = _enabled ? "AUTO" : "MANUAL";
        _statusLabel.Text = $"GZR Pilot: {mode} | F8 toggle | F9 step | {PilotLoop.LastAction}";
        _statusLabel.AddThemeColorOverride(
            "font_color",
            _enabled ? new Color(0.45f, 0.95f, 0.62f) : new Color(0.96f, 0.78f, 0.42f));
    }
}
