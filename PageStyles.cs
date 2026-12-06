using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.ApplicationModel;

namespace OneRugbyNavi2;

public static class PageStyles
{
    public static readonly Color Background = Color.FromArgb(UiSemanticColors.Background);
    public static readonly Color Surface = Color.FromArgb(UiSemanticColors.Surface);
    public static readonly Color Blue = Color.FromArgb(UiSemanticColors.Primary);
    public static readonly Color BlueStrong = Color.FromArgb("#0B376D");
    public static readonly Color Navy = Color.FromArgb(UiSemanticColors.Navy);
    public static readonly Color Text = Color.FromArgb(UiSemanticColors.Text);
    public static readonly Color Muted = Color.FromArgb(UiSemanticColors.Muted);
    public static readonly Color Stroke = Color.FromArgb(UiSemanticColors.Stroke);
    public static readonly Color ChipBackground = Color.FromArgb(UiSemanticColors.ChipBackground);
    public static readonly Color InformationBackground = Color.FromArgb(UiSemanticColors.InformationBackground);
    public static readonly Color InformationStroke = Color.FromArgb(UiSemanticColors.InformationStroke);
    public static readonly Color WarningBackground = Color.FromArgb(UiSemanticColors.WarningBackground);
    public static readonly Color WarningStroke = Color.FromArgb(UiSemanticColors.WarningStroke);
    public static readonly Color WarningText = Color.FromArgb(UiSemanticColors.WarningText);
    public static readonly Color SuccessBackground = Color.FromArgb(UiSemanticColors.SuccessBackground);
    public static readonly Color SuccessText = Color.FromArgb(UiSemanticColors.SuccessText);
    public static readonly Color ErrorBackground = Color.FromArgb(UiSemanticColors.ErrorBackground);
    public static readonly Color ErrorText = Color.FromArgb(UiSemanticColors.ErrorText);
    private static readonly Color DarkBackground = Color.FromArgb(UiSemanticColors.DarkBackground);
    private static readonly Color DarkSurface = Color.FromArgb(UiSemanticColors.DarkSurface);
    private static readonly Color DarkText = Color.FromArgb(UiSemanticColors.DarkText);
    private static readonly Color DarkNavy = Color.FromArgb(UiSemanticColors.DarkNavy);
    private static readonly Color DarkBlue = Color.FromArgb(UiSemanticColors.DarkPrimary);
    private static readonly Color DarkMuted = Color.FromArgb(UiSemanticColors.DarkMuted);
    private static readonly Color DarkStroke = Color.FromArgb(UiSemanticColors.DarkStroke);
    private static readonly Color DarkChipBackground = Color.FromArgb(UiSemanticColors.DarkChipBackground);
    private static readonly Color DarkInformationBackground = Color.FromArgb(UiSemanticColors.DarkInformationBackground);
    private static readonly Color DarkInformationStroke = Color.FromArgb(UiSemanticColors.DarkInformationStroke);
    private static readonly Color DarkWarningBackground = Color.FromArgb(UiSemanticColors.DarkWarningBackground);
    private static readonly Color DarkWarningStroke = Color.FromArgb(UiSemanticColors.DarkWarningStroke);
    private static readonly Color DarkWarningText = Color.FromArgb(UiSemanticColors.DarkWarningText);
    private static readonly Color DarkSuccessBackground = Color.FromArgb(UiSemanticColors.DarkSuccessBackground);
    private static readonly Color DarkSuccessText = Color.FromArgb(UiSemanticColors.DarkSuccessText);
    private static readonly Color DarkErrorBackground = Color.FromArgb(UiSemanticColors.DarkErrorBackground);
    private static readonly Color DarkErrorText = Color.FromArgb(UiSemanticColors.DarkErrorText);

    public static void ApplyTheme(ContentPage page, View? root = null)
    {
        page.SetAppThemeColor(VisualElement.BackgroundColorProperty, Background, DarkBackground);
        ApplyThemeToView(root ?? page.Content);
    }

    private static void ApplyThemeToView(View? view)
    {
        if (view is null) return;
        if (TryGetThemePair(view.BackgroundColor, isForeground: false, out var viewBackgroundLight, out var viewBackgroundDark))
            view.SetAppThemeColor(VisualElement.BackgroundColorProperty, viewBackgroundLight, viewBackgroundDark);
        if (view is Label label && TryGetThemePair(label.TextColor, isForeground: true, out var labelLight, out var labelDark))
            label.SetAppThemeColor(Label.TextColorProperty, labelLight, labelDark);
        if (view is Microsoft.Maui.Controls.Picker picker)
        {
            if (TryGetThemePair(picker.TextColor, isForeground: true, out var textLight, out var textDark))
                picker.SetAppThemeColor(Microsoft.Maui.Controls.Picker.TextColorProperty, textLight, textDark);
            if (TryGetThemePair(picker.TitleColor, isForeground: true, out var titleLight, out var titleDark))
                picker.SetAppThemeColor(Microsoft.Maui.Controls.Picker.TitleColorProperty, titleLight, titleDark);
        }
        if (view is Microsoft.Maui.Controls.Entry entry)
        {
            if (TryGetThemePair(entry.TextColor, isForeground: true, out var textLight, out var textDark))
                entry.SetAppThemeColor(Microsoft.Maui.Controls.Entry.TextColorProperty, textLight, textDark);
            if (TryGetThemePair(entry.PlaceholderColor, isForeground: true, out var placeholderLight, out var placeholderDark))
                entry.SetAppThemeColor(Microsoft.Maui.Controls.Entry.PlaceholderColorProperty, placeholderLight, placeholderDark);
        }
        if (view is Editor editor)
        {
            if (TryGetThemePair(editor.TextColor, isForeground: true, out var textLight, out var textDark))
                editor.SetAppThemeColor(Editor.TextColorProperty, textLight, textDark);
            if (TryGetThemePair(editor.PlaceholderColor, isForeground: true, out var placeholderLight, out var placeholderDark))
                editor.SetAppThemeColor(Editor.PlaceholderColorProperty, placeholderLight, placeholderDark);
        }
        if (view is DatePicker datePicker && TryGetThemePair(datePicker.TextColor, isForeground: true, out var dateTextLight, out var dateTextDark))
            datePicker.SetAppThemeColor(DatePicker.TextColorProperty, dateTextLight, dateTextDark);
        if (view is SearchBar searchBar)
        {
            if (TryGetThemePair(searchBar.TextColor, isForeground: true, out var textLight, out var textDark))
                searchBar.SetAppThemeColor(SearchBar.TextColorProperty, textLight, textDark);
            if (TryGetThemePair(searchBar.PlaceholderColor, isForeground: true, out var placeholderLight, out var placeholderDark))
                searchBar.SetAppThemeColor(SearchBar.PlaceholderColorProperty, placeholderLight, placeholderDark);
        }
        if (view is RadioButton radioButton && TryGetThemePair(radioButton.TextColor, isForeground: true, out var radioTextLight, out var radioTextDark))
            radioButton.SetAppThemeColor(RadioButton.TextColorProperty, radioTextLight, radioTextDark);
        if (view is Border border)
        {
            if (border.Stroke is SolidColorBrush strokeBrush && TryGetThemePair(strokeBrush.Color, isForeground: false, out var strokeLight, out var strokeDark))
                border.SetAppThemeColor(Border.StrokeProperty, strokeLight, strokeDark);
            ApplyThemeToView(border.Content);
        }
        if (view is Button button)
        {
            if (TryGetThemePair(button.BackgroundColor, isForeground: false, out var buttonBackgroundLight, out var buttonBackgroundDark))
                button.SetAppThemeColor(VisualElement.BackgroundColorProperty, buttonBackgroundLight, buttonBackgroundDark);
            if (TryGetThemePair(button.TextColor, isForeground: true, out var buttonTextLight, out var buttonTextDark))
                button.SetAppThemeColor(Button.TextColorProperty, buttonTextLight, buttonTextDark);
        }
        if (view is ScrollView scroll) ApplyThemeToView(scroll.Content);
        else if (view is ContentView contentView) ApplyThemeToView(contentView.Content);
        else if (view is Layout layout)
            foreach (var child in layout.Children)
                if (child is View childView) ApplyThemeToView(childView);
    }

    private static bool TryGetThemePair(Color? current, bool isForeground, out Color light, out Color dark)
    {
        if (current is null)
        {
            light = Colors.Transparent;
            dark = Colors.Transparent;
            return false;
        }
        (light, dark) = (current, current);
        (Color Light, Color Dark)[] pairs = isForeground
            ? [(Text, DarkText), (Navy, DarkNavy), (Blue, DarkBlue), (Muted, DarkMuted), (WarningText, DarkWarningText),
                (SuccessText, DarkSuccessText), (ErrorText, DarkErrorText)]
            : [(Blue, Blue), (Background, DarkBackground), (Surface, DarkSurface), (Stroke, DarkStroke), (ChipBackground, DarkChipBackground),
                (InformationBackground, DarkInformationBackground), (InformationStroke, DarkInformationStroke),
                (WarningBackground, DarkWarningBackground), (WarningStroke, DarkWarningStroke),
                (SuccessBackground, DarkSuccessBackground), (ErrorBackground, DarkErrorBackground)];
        foreach (var pair in pairs)
        {
            if (current.Equals(pair.Light) || current.Equals(pair.Dark))
            {
                light = pair.Light;
                dark = pair.Dark;
                return true;
            }
        }
        return false;
    }

    public static T ThemeSemanticView<T>(T view) where T : View
    {
        ApplyThemeToView(view);
        return view;
    }

    public static Border Card(View content)
    {
        var card = new Border
        {
            BackgroundColor = Surface,
            Stroke = Stroke,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = 14,
            Margin = new Thickness(14, 6),
            Content = content
        };
        ApplyThemeToView(card);
        return card;
    }

    public static View WithBottomNavigation(
        ContentPage page,
        View content,
        BottomNavigationSection selected,
        bool isModal = false,
        Func<Task>? moreAction = null)
    {
        // TabBar is the single navigation surface. Kept as a compatibility wrapper for pages
        // being migrated so they do not render a second, competing navigation bar.
        return content;
    }

    public static View CreateBottomNavigation(
        ContentPage page,
        BottomNavigationSection selected,
        bool isModal = false,
        Func<Task>? moreAction = null)
    {
        moreAction ??= async () =>
        {
            if (isModal)
            {
                await page.Navigation.PopModalAsync();
            }

            var menuPage = Shell.Current.CurrentPage as ContentPage ?? page;
            await ShowNavigationMenuAsync(menuPage);
        };

        var navigation = new Grid
        {
            HeightRequest = 66,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 2,
            Padding = new Thickness(4, 3),
            BackgroundColor = Navy
        };

        AddNavigationButton(navigation, page, BottomNavigationSection.Schedule, "日程", "nav_calendar.svg", selected, isModal, 0);
        AddNavigationButton(navigation, page, BottomNavigationSection.Teams, "チーム", "nav_teams.svg", selected, isModal, 1);
        AddNavigationButton(navigation, page, BottomNavigationSection.Players, "選手", "nav_jersey.svg", selected, isModal, 2);
        AddNavigationButton(navigation, page, BottomNavigationSection.More, "その他", "nav_more.svg", selected, isModal, 3, moreAction);
        return navigation;
    }

    private static void AddNavigationButton(
        Grid navigation,
        ContentPage page,
        BottomNavigationSection section,
        string label,
        string icon,
        BottomNavigationSection selected,
        bool isModal,
        int column,
        Func<Task>? moreAction = null)
    {
        var button = new Button
        {
            Text = label,
            ImageSource = icon,
            ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Top, 2),
            CornerRadius = 12,
            FontAttributes = FontAttributes.Bold,
            FontSize = 12,
            BorderWidth = 0,
            MinimumHeightRequest = 58,
            Padding = new Thickness(4, 2),
            BackgroundColor = selected == section ? Blue : Colors.Transparent,
            TextColor = Colors.White
        };
        SemanticProperties.SetDescription(button, label);
        SemanticProperties.SetHint(button, $"{label}画面へ移動します");
        button.Clicked += async (_, _) =>
        {
            if (section == BottomNavigationSection.More && moreAction is not null)
            {
                await moreAction();
                return;
            }

            await NavigateFromBottomAsync(page, section, isModal);
        };
        navigation.Add(button, column, 0);
    }

    private static async Task NavigateFromBottomAsync(
        ContentPage page,
        BottomNavigationSection section,
        bool isModal)
    {
        if (isModal)
        {
            await page.Navigation.PopModalAsync();
        }

        var route = BottomNavigationRoute.RouteFor(section);
        await Shell.Current.GoToAsync(route);
    }

    public static View NavigationTitle(string text)
    {
        var title = new Label
        {
            Text = text,
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Navy,
            FontFamily = "OpenSansSemibold",
            VerticalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.WordWrap
        };
        return new Grid
        {
            Margin = new Thickness(16, 8, 16, 8),
            Children = { title }
        };
    }

    public static View NavigationBackTitle(string text)
    {
        var backButton = SecondaryButton("戻る");
        backButton.MinimumWidthRequest = 76;
        backButton.MinimumHeightRequest = 48;
        SemanticProperties.SetDescription(backButton, "前の画面へ戻る");
        SemanticProperties.SetHint(backButton, "ひとつ前の画面を表示します");
        backButton.Clicked += async (_, _) =>
        {
            if (Shell.Current is { } shell)
                await shell.GoToAsync("..");
        };

        var title = new Label
        {
            Text = text,
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Navy,
            FontFamily = "OpenSansSemibold",
            VerticalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.WordWrap
        };
        return new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 8,
            Margin = new Thickness(16, 8, 16, 8),
            Children = { backButton.Column(0), title.Column(1) }
        };
    }

    public static async Task ShowNavigationMenuAsync(
        ContentPage page,
        IReadOnlyDictionary<string, Func<Task>>? additionalActions = null)
    {
        var items = SecondaryNavigationMenu.BuildItems(additionalActions?.Keys);
        var choice = await page.DisplayActionSheetAsync("メニュー", "閉じる", null, items);
        if (string.IsNullOrEmpty(choice)) return;

        if (additionalActions is not null && additionalActions.TryGetValue(choice, out var action))
        {
            await action();
            return;
        }

        if (choice == "順位表")
        {
            await Browser.Default.OpenAsync("https://league-one.jp/standings/");
            return;
        }

        var route = choice switch
        {
            "ランキング" => nameof(RankingPage),
            "アプリ情報" => nameof(InfoPage),
            _ => null
        };
        if (route is null) return;

        await Shell.Current.GoToAsync(route);
    }

    public static Label MutedLabel(string text = "") => new()
    {
        Text = text,
        FontSize = 13,
        FontFamily = "OpenSansRegular",
        TextColor = Muted
    };

    public static Label Chip(string text) => new()
    {
        Text = text,
        FontSize = 12,
        FontAttributes = FontAttributes.Bold,
        TextColor = Blue,
        BackgroundColor = ChipBackground,
        FontFamily = "OpenSansSemibold",
        Padding = new Thickness(8, 4)
    };

    public static Picker Picker(string title) => new()
    {
        Title = title,
        TextColor = Navy,
        TitleColor = Muted,
        FontFamily = "OpenSansRegular",
        BackgroundColor = Surface
    };

    public static Button SecondaryButton(string text) => new()
    {
        Text = text,
        TextColor = Blue,
        BackgroundColor = ChipBackground,
        FontFamily = "OpenSansSemibold",
        FontSize = 13,
        CornerRadius = 12,
        Padding = new Thickness(10, 8),
        MinimumHeightRequest = 48,
        BorderWidth = 0
    };

    public static Entry Entry(string placeholder) => new()
    {
        Placeholder = placeholder,
        TextColor = Navy,
        PlaceholderColor = Muted,
        FontFamily = "OpenSansRegular",
        BackgroundColor = Surface
    };
}
