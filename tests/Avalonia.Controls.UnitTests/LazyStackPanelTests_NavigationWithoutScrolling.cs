using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Styling;
using Xunit;
using static Avalonia.Controls.UnitTests.LazyStackPanelTestTarget;

namespace Avalonia.Controls.UnitTests
{
    /// <summary>
    /// <see cref="INavigableContainer.GetControl"/> realizes a row outside the realized range without scrolling (as
    /// Compose's lazy lists), so that keyboard navigation can look for a focusable row cheaply. The focus brings the
    /// row into view; the next layout releases the rows that did not get it. 100 x 100 window, rows of 10 px, no cache.
    /// </summary>
    public class LazyStackPanelTests_NavigationWithoutScrolling : LazyStackPanelTestBase
    {
        [Fact]
        public void GetControl_Realizes_Rows_Beyond_The_Viewport_Without_Scrolling()
        {
            var (window, lb, sv) = ShowListBox(new ObservableCollection<int>(Enumerable.Range(0, 100)));
            var panel = (INavigableContainer)lb.ItemsPanelRoot!;

            var row = lb.ContainerFromIndex(9);
            for (var i = 10; i <= 40; i++)
            {
                row = (Control?)panel.GetControl(NavigationDirection.Next, row, wrap: false);
                Assert.NotNull(row);
                Assert.Equal(i, lb.IndexFromContainer(row!));
            }

            Assert.Equal(0, sv.Offset.Y);
            Assert.Same(row, lb.ContainerFromIndex(40));
            window.Close();
        }

        [Fact]
        public void The_Next_Layout_Releases_Probed_Rows_And_Keeps_The_Scroll_Position()
        {
            var (window, lb, sv) = ShowListBox(new ObservableCollection<int>(Enumerable.Range(0, 100)));
            var panel = (INavigableContainer)lb.ItemsPanelRoot!;
            var row = lb.ContainerFromIndex(9);
            for (var i = 10; i <= 30; i++)
                row = (Control?)panel.GetControl(NavigationDirection.Next, row, wrap: false);

            RunLayout(lb);

            Assert.Equal(0, sv.Offset.Y);
            Assert.Null(lb.ContainerFromIndex(30));
            Assert.Equal(10, lb.GetRealizedContainers().Count(c => c.IsVisible));
            window.Close();
        }

        [Fact]
        public void Focusing_A_Probed_Row_Brings_It_Into_View_In_The_Same_Container()
        {
            var (window, lb, sv) = ShowListBox(new ObservableCollection<int>(Enumerable.Range(0, 100)));
            var panel = (INavigableContainer)lb.ItemsPanelRoot!;
            var row = lb.ContainerFromIndex(9);
            for (var i = 10; i <= 30; i++)
                row = (Control?)panel.GetControl(NavigationDirection.Next, row, wrap: false);

            row!.Focus(NavigationMethod.Tab);
            RunLayout(lb);

            Assert.True(row.IsFocused);
            Assert.Same(row, lb.ContainerFromIndex(30));
            var top = row.TranslatePoint(default, sv)!.Value.Y;
            Assert.InRange(top, -0.5, sv.Viewport.Height - row.Bounds.Height + 0.5);
            window.Close();
        }

        [Fact]
        public void A_Focused_Probed_Row_Follows_Its_Item_Through_A_Collection_Change()
        {
            var items = new ObservableCollection<int>(Enumerable.Range(0, 100));
            var (window, lb, sv) = ShowListBox(items);
            var panel = (INavigableContainer)lb.ItemsPanelRoot!;
            var row = lb.ContainerFromIndex(9);
            for (var i = 10; i <= 30; i++)
                row = (Control?)panel.GetControl(NavigationDirection.Next, row, wrap: false);
            row!.Focus(NavigationMethod.Tab);

            items.Insert(0, -1);
            RunLayout(lb);

            Assert.True(row.IsFocused);
            Assert.Same(row, lb.ContainerFromIndex(31));
            window.Close();
        }

        [Fact]
        public void A_Probed_Row_That_Is_Not_Focused_Leaves_At_A_Collection_Change()
        {
            var items = new ObservableCollection<int>(Enumerable.Range(0, 100));
            var (window, lb, _) = ShowListBox(items);
            var panel = (INavigableContainer)lb.ItemsPanelRoot!;
            var row = lb.ContainerFromIndex(9);
            for (var i = 10; i <= 30; i++)
                row = (Control?)panel.GetControl(NavigationDirection.Next, row, wrap: false);

            items.Insert(0, -1);

            Assert.Null(lb.ContainerFromIndex(31));
            Assert.Equal(-1, lb.IndexFromContainer(row!));
            window.Close();
        }

        private static (Window, ListBox, ScrollViewer) ShowListBox(ObservableCollection<int> items)
        {
            var lb = new ListBox
            {
                ItemTemplate = new FuncDataTemplate<int>((_, _) => new Border { Height = 10 }),
                ItemContainerTheme = new ControlTheme(typeof(ListBoxItem))
                {
                    Setters =
                    {
                        new Setter(ListBoxItem.TemplateProperty, new FuncControlTemplate<ListBoxItem>((_, _) =>
                            new ContentPresenter
                            {
                                Name = "PART_ContentPresenter",
                                [~ContentPresenter.ContentProperty] = new TemplateBinding(ContentControl.ContentProperty),
                                [~ContentPresenter.ContentTemplateProperty] =
                                    new TemplateBinding(ContentControl.ContentTemplateProperty),
                            })),
                        new Setter(InputElement.FocusableProperty, true),
                    },
                },
            };
            var (window, sv) = Show(lb, items, lazy: true);
            return (window, lb, sv);
        }
    }
}
