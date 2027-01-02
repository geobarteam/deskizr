using System.Collections;
using System.Globalization;
using System.Resources;
using Deskizr.Contracts.Localization.DesignSystem;
using Deskizr.Contracts.Localization.Views.Shared;
using Deskizr.Host.TicketDesk.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>Spec DesignSystem, BR-12: no English in between. The texts of the converted parts, Deskizr's and MudBlazor's, in the three languages; no browser is needed.</summary>
public sealed class TextTests
{
    /// <summary>A key left out of a translation would show the English text.</summary>
    [Theory]
    [Trait("AC", "AC-6")]
    [InlineData("de-DE")]
    [InlineData("pt-BR")]
    public void Every_text_of_the_frame_is_translated(string culture)
    {
        string[] missing = [.. Missing(Strings.ResourceManager, culture), .. Missing(_Layout.ResourceManager, culture)];

        missing.ShouldBeEmpty();
    }

    /// <summary>MudBlazor's own words on the converted parts; a slice that brings another of its parts adds its keys here.</summary>
    [Theory]
    [Trait("AC", "AC-6")]
    [InlineData("de-DE", "MudInput_Clear", "Leeren")]
    [InlineData("pt-BR", "MudInput_Clear", "Limpar")]
    [InlineData("de-DE", "MudBaseDatePicker_PrevMonth", "Vorheriger Monat {0}")]
    [InlineData("pt-BR", "MudBaseDatePicker_PrevMonth", "Mês anterior {0}")]
    [InlineData("de-DE", "MudBaseDatePicker_NextMonth", "Nächster Monat {0}")]
    [InlineData("pt-BR", "MudBaseDatePicker_NextMonth", "Próximo mês {0}")]
    [InlineData("de-DE", "MudBaseDatePicker_PrevYear", "Vorheriges Jahr {0}")]
    [InlineData("pt-BR", "MudBaseDatePicker_PrevYear", "Ano anterior {0}")]
    [InlineData("de-DE", "MudBaseDatePicker_NextYear", "Nächstes Jahr {0}")]
    [InlineData("pt-BR", "MudBaseDatePicker_NextYear", "Próximo ano {0}")]
    public void Each_word_of_MudBlazor_the_pages_use_is_in_the_chosen_language(string culture, string key, string text)
    {
        Translated(culture, key).ShouldBe((text, false));
    }

    /// <summary>A key Deskizr has no text for is said to be missing, so MudBlazor falls back on its own word and not on the key.</summary>
    [Fact]
    [Trait("AC", "AC-6")]
    public void A_word_of_MudBlazor_without_a_text_is_said_to_be_missing()
    {
        Translated("de-DE", "MudCarousel_Next").ShouldBe(("MudCarousel_Next", true));
    }

    private static (string? Text, bool Missing) Translated(string culture, string key)
    {
        var services = new ServiceCollection();
        services.AddClient(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build());
        using var provider = services.BuildServiceProvider();
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var text = provider.GetService<MudLocalizer>()?[key];
            return (text?.Value, text?.ResourceNotFound ?? true);
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    private static IEnumerable<string> Missing(ResourceManager texts, string culture)
    {
        var translated = Keys(texts, CultureInfo.GetCultureInfo(culture));
        return Keys(texts, CultureInfo.InvariantCulture).Except(translated);
    }

    /// <summary>The keys with a text in the culture's own file, without falling back on another language.</summary>
    private static string[] Keys(ResourceManager texts, CultureInfo culture) =>
        [.. texts.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!.Cast<DictionaryEntry>() // each language has its file
            .Where(text => !string.IsNullOrWhiteSpace((string?)text.Value)).Select(text => (string)text.Key)];
}
