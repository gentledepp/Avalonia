using System;
using System.Threading;
using Avalonia.Controls.Platform;
using Avalonia.Diagnostics;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Logging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Avalonia.Controls;

internal partial class PresentationSource
{
    public IInputRoot InputRoot => this;
    
    /// <summary>
    /// Handles input from <see cref="ITopLevelImpl.Input"/>.
    /// </summary>
    private void HandleInputCore(object? state)
    {
        using var _ = Diagnostic.BeginLayoutInputPass();

        var e = (RawInputEventArgs)state!;
        if (e is RawPointerEventArgs pointerArgs)
        {
            var hitTestElement = RootElement.InputHitTest(pointerArgs.Position, enabledElementsOnly: false);

            pointerArgs.InputHitTestResult = (hitTestElement, RawInputHelpers.GetFirstEnabledAncestorOrSelf(hitTestElement));
        }
        else if (e is RawKeyEventArgs keyArgs)
        {
            keyArgs.IsInputPaneOpen = PlatformImpl?.TryGetFeature<IInputPane>()?.State == InputPaneState.Open;
        }

        _inputManager?.ProcessInput(e);
    }

    private SendOrPostCallback _handleInputCore;
    
    private void HandleInput(RawInputEventArgs e)
    {
        if (PlatformImpl != null)
        {
            Dispatcher.UIThread.Send(_handleInputCore, e);
        }
        else
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(
                this,
                "PlatformImpl is null, couldn't handle input.");
        }
    }
    
    public InputElement FocusRoot { get; }
}