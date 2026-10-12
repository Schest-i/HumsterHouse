using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite.Views
{
    // Views contain layout and navigation only. Commands and data live in ViewModels.
    internal static class GameUi
    {
        public static readonly Color Ink = Color.FromArgb("#27231E");
        public static readonly Color Green = Color.FromArgb("#42755C");
        public static readonly Color Paper = Color.FromArgb("#F7F3EB");
        public static Label Text(string text, double size = 14)
        {
            return new()
            {
                Text = text,
                FontSize = size,
                TextColor = Ink,
                LineBreakMode = LineBreakMode.WordWrap
            };
        }

        public static Label BoundText(string path, double size = 14)
        {
            var label = Text(string.Empty, size);
            label.SetBinding(Label.TextProperty, path);
            return label;
        }

        public static Button Button(string text, string command)
        {
            var button = new Button
            {
                Text = text,
                BackgroundColor = Green,
                TextColor = Colors.White,
                CornerRadius = 12,
                MinimumHeightRequest = 48,
                Padding = new Thickness(12, 8)
            };
            button.SetBinding(Microsoft.Maui.Controls.Button.CommandProperty, command);
            return button;
        }

        public static Label Status()
        {
            var label = BoundText("Status");
            label.TextColor = Color.FromArgb("#A0382F");
            label.Margin = new Thickness(16, 8);
            label.AutomationId = "StatusMessage";
            return label;
        }

        public static CollectionView Hamsters(string items)
        {
            var collection = new CollectionView
            {
                SelectionMode = SelectionMode.Single,
                EmptyView = Text(items == "Alive" ? "Загон пуст. Поймай первого хомяка!" : "Архив пока пуст."),
                Margin = new Thickness(16, 0),
                ItemTemplate = new DataTemplate(() =>
                {
                    var mood = BoundText("Mood");
                    var progress = new ProgressBar
                    {
                        ProgressColor = Green
                    };
                    progress.SetBinding(ProgressBar.ProgressProperty, "Happiness");
                    return new Border
                    {
                        Stroke = Color.FromArgb("#DAD3C6"),
                        BackgroundColor = Colors.White,
                        Padding = 14,
                        Margin = new Thickness(0, 0, 0, 10),
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle
                        {
                            CornerRadius = 14
                        },
                        Content = new VerticalStackLayout
                        {
                            Spacing = 6,
                            Children =
                            {
                                BoundText("Name", 21),
                                BoundText("Identity"),
                                mood,
                                progress,
                                BoundText("Care"),
                                BoundText("Pregnancy")
                            }
                        }
                    };
                })
            };
            collection.SetBinding(ItemsView.ItemsSourceProperty, items);
            return collection;
        }

        public static Grid Layout(View header, View list)
        {
            var grid = new Grid
            {
                RowDefinitions =
                {
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Star),
                    new RowDefinition(GridLength.Auto)
                },
                RowSpacing = 8
            };
            grid.Add(header, 0, 0);
            grid.Add(list, 0, 1);
            grid.Add(Status(), 0, 2);
            return grid;
        }
    }
}
