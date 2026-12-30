using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace Shiyi;

internal static class Ui
{
    internal static readonly (string Code, string Name)[] Languages =
    [
        ("zh-Hans", "简体中文"), ("zh-Hant", "繁體中文"), ("en", "English"), ("ja", "日本語"),
        ("ko", "한국어"), ("fr", "Français"), ("de", "Deutsch"), ("es", "Español")
    ];

    // Translation requests and saved preferences keep the engine's original language identifiers.
    private static readonly Dictionary<string, string> LanguageKeys = new()
    {
        ["简体中文"] = "LangHans", ["繁體中文"] = "LangHant", ["英语"] = "LangEn", ["日语"] = "LangJa",
        ["韩语"] = "LangKo", ["法语"] = "LangFr", ["德语"] = "LangDe", ["西班牙语"] = "LangEs"
    };

    private static Dictionary<string, string> _strings = new();
    internal static string Code { get; private set; } = "";

    internal static void Apply(string? requested)
    {
        if (!Array.Exists(Languages, item => item.Code == requested))
        {
            var culture = CultureInfo.CurrentUICulture;
            requested = culture.TwoLetterISOLanguageName switch
            {
                "zh" => culture.Name is "zh-TW" or "zh-HK" or "zh-MO" or "zh-Hant" ? "zh-Hant" : "zh-Hans",
                "ja" or "ko" or "fr" or "de" or "es" => culture.TwoLetterISOLanguageName,
                _ => "en"
            };
        }
        if (Code == requested)
            return;

        using var stream = typeof(Ui).Assembly.GetManifestResourceStream($"Shiyi.Locales.{requested}.json")
            ?? throw new InvalidOperationException($"Missing UI resources for {requested}");
        _strings = JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
        Code = requested!;
        foreach (var (key, value) in _strings)
            Application.Current.Resources["Ui." + key] = value;
    }

    internal static string T(string key) => _strings[key];
    internal static string Format(string key, string value) => string.Format(T(key), value);
    internal static string LanguageName(string language) => T(LanguageKeys[language]);

    internal static ComboBoxItem Option(string key, object? value)
    {
        var item = new ComboBoxItem { Tag = value };
        item.SetResourceReference(ContentControl.ContentProperty, "Ui." + key);
        return item;
    }

    internal static void AddLanguages(ComboBox box)
    {
        box.SelectedValuePath = "Tag";
        foreach (string language in TranslationPopup.Languages)
            box.Items.Add(Option(LanguageKeys[language], language));
    }
}
