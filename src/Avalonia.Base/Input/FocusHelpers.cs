using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.VisualTree;

namespace Avalonia.Input
{
    internal static class FocusHelpers
    {
        public static IEnumerable<IInputElement> GetInputElementChildren(AvaloniaObject? parent)
        {
            // TODO: add control overrides to return custom focus list from control
            if (parent is Visual visual)
            {
                return visual.VisualChildren.OfType<IInputElement>();
            }

            return Array.Empty<IInputElement>();
        }

        public static bool CanHaveFocusableChildren(AvaloniaObject? parent)
        {
            if (parent == null)
                return false;

            var children = GetInputElementChildren(parent);

            bool hasFocusChildren = false;

            foreach (var child in children)
            {
                if (IsVisible(child))
                {
                    if (IsFocusable(child))
                    {
                        hasFocusChildren = true;
                    }
                    else if (CanHaveFocusableChildren(child as AvaloniaObject))
                    {
                        hasFocusChildren = true;
                    }
                }

                if (hasFocusChildren)
                    break;
            }

            return hasFocusChildren;
        }

        /// <summary>
        /// Whether <paramref name="parent"/> has a descendant that Tab can land on: visible, focusable and a tab stop.
        /// Unlike <see cref="CanHaveFocusableChildren"/>, a focusable element with IsTabStop=false does not count. (In
        /// WinUI, where this code comes from, IsTabStop=false makes a control unfocusable, so there the two are the same.)
        /// </summary>
        public static bool CanHaveTabStopChildren(AvaloniaObject? parent)
        {
            foreach (var child in GetInputElementChildren(parent))
            {
                if (IsVisible(child)
                    && (IsFocusable(child) && IsPotentialTabStop(child) || CanHaveTabStopChildren(child as AvaloniaObject)))
                    return true;
            }

            return false;
        }

        public static IInputElement? GetFocusParent(IInputElement? inputElement)
        {
            if (inputElement == null)
                return null;

            if (inputElement is Visual visual)
            {
                var rootVisual = visual.VisualRoot;
                if (inputElement != rootVisual)
                    return visual.VisualParent as IInputElement;
            }

            return null;
        }

        public static bool IsPotentialTabStop(IInputElement? element)
        {
            if (element is InputElement inputElement)
                return inputElement.IsTabStop;

            return false;
        }

        internal static bool IsVisible(IInputElement? element)
        {
            if(element is Visual visual)
                return visual.IsEffectivelyVisible;

            return false;
        }

        /// <summary>
        /// Whether keyboard navigation can move the focus to the element. A disabled element is never a target, even
        /// with <see cref="InputElement.AllowFocusWhenDisabled"/> (which lets it keep or get focus otherwise).
        /// </summary>
        internal static bool IsFocusable(IInputElement? element)
        {
            return element is not null && element.Focusable && element.IsEffectivelyEnabled;
        }

        /// <summary>
        /// Whether keyboard navigation (Tab, arrow keys, <see cref="IFocusManager.TryMoveFocus"/>) may move focus to the
        /// element: it can get focus (<see cref="FocusManager.CanFocus"/>) and it is enabled, even with
        /// <see cref="InputElement.AllowFocusWhenDisabled"/>.
        /// </summary>
        internal static bool CanNavigateTo(IInputElement element) =>
            element.IsEffectivelyEnabled && FocusManager.CanFocus(element);

        internal static bool CanHaveChildren(IInputElement? element)
        {
            // We don't currently have a flag to indicate a visual can have children, so we just return whether the element is a visual
            return element is Visual;
        }
    }
}
