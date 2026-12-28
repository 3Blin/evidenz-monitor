using Diktat;
using Xunit;

public class TextProcessorTests
{
    static string P(string raw, Settings? s = null) =>
        string.Join("|", TextProcessor.Process(raw, s ?? new Settings())
            .Select(a => a.Kind == ActionKind.Text ? a.Value : $"<{a.Kind}:{a.Value}>"));

    [Theory]
    [InlineData(" Das ist ein Test. ", "Das ist ein Test.")]
    [InlineData("Äh, ich wollte ähm sagen, dass hm alles passt.", "Ich wollte sagen, dass alles passt.")]
    [InlineData("Das ist der Punkt.", "Das ist der Punkt.")]
    [InlineData("Bitte die Anlage einfügen.", "Bitte die Anlage einfügen.")]
    [InlineData("Das ist sehr sehr gut.", "Das ist sehr sehr gut.")]
    public void NormalerText(string raw, string expected) => Assert.Equal(expected, P(raw));

    [Theory]
    [InlineData("Neuer Absatz.", "\n\n")]
    [InlineData("neue Zeile", "\n")]
    [InlineData("Lösch das!", "<DeleteLast:>")]
    [InlineData("Rückgängig.", "<Key:Strg+Z>")]
    [InlineData("Eingabe", "<Key:Enter>")]
    [InlineData("Speichern.", "<Key:Strg+S>")]
    [InlineData("Diktat beenden.", "<Stop:>")]
    public void Befehle(string raw, string expected) => Assert.Equal(expected, P(raw));

    [Fact]
    public void BefehleAbschaltbar() => Assert.Equal("Neuer Absatz.", P("Neuer Absatz.", new Settings { SpokenCommands = false }));

    [Theory]
    [InlineData("Erster Satz. Neuer Absatz. zweiter Satz.", "Erster Satz.\n\nZweiter Satz.")]
    [InlineData("Hallo Frau Müller, neue Zeile vielen Dank.", "Hallo Frau Müller\nVielen Dank.")]
    public void UmbruchImSatz(string raw, string expected) => Assert.Equal(expected, P(raw));

    [Theory]
    [InlineData("Untertitel im Auftrag des ZDF, 2021")]
    [InlineData("Vielen Dank fürs Zuschauen!")]
    [InlineData("[Musik]")]
    [InlineData("(lacht)")]
    public void FantasietexteWerdenVerworfen(string raw) => Assert.Equal("", P(raw));

    [Theory]
    [InlineData("Neuer Abmatz. Neuer Abmatz. Neuer Abmatz.", "Neuer Abmatz.")]
    [InlineData("Vielen Dank für Ihre Nachricht. Vielen Dank für Ihre Nachricht.", "Vielen Dank für Ihre Nachricht.")]
    public void WiederholungenWerdenEntfernt(string raw, string expected) => Assert.Equal(expected, P(raw));

    [Fact]
    public void SatzzeichenAnsagen() =>
        Assert.Equal("Hallo, wie geht es dir? Mir geht es gut.",
            P("Hallo Komma wie geht es dir Fragezeichen mir geht es gut Punkt", new Settings { SpokenPunctuation = true }));

    [Fact]
    public void Ersetzungen()
    {
        var s = new Settings { Replacements = { new() { From = "S G B", To = "SGB" }, new() { From = "Hartz vier", To = "Hartz IV" } } };
        Assert.Equal("Nach dem SGB zwei gilt Hartz IV nicht mehr.", P("Nach dem S G B zwei gilt Hartz Vier nicht mehr.", s));
    }

    [Fact]
    public void ErsetzungNurGanzeWoerter()
    {
        var s = new Settings { Replacements = { new() { From = "AG", To = "Arbeitgeber" } } };
        Assert.Equal("Der Arbeitgeber sagt: Tage zählen.", P("Der AG sagt: Tage zählen.", s));
    }

    [Fact]
    public void GemeinsameErsetzungenGreifen()
    {
        var s = new Settings();
        s.Shared.Replacements.Add(new() { From = "eAkte", To = "E-Akte" });
        Assert.Equal("Bitte in die E-Akte.", P("Bitte in die eAkte.", s));
    }

    [Fact]
    public void Baustein() => Assert.Equal("Mit freundlichen Grüßen\n", P("Baustein Grußformel."));

    [Fact]
    public void BausteinMitPlatzhalter() => Assert.Equal(DateTime.Now.ToString("dd.MM.yyyy"), P("Textbaustein Datum"));

    [Fact]
    public void BausteinUnbekannt() => Assert.StartsWith("<Info:", P("Baustein Unbekannt"));

    [Theory]
    [InlineData("Hallo.", "Wie geht's?", " Wie geht's?")]
    [InlineData("Hallo", ", du", ", du")]
    [InlineData("Hallo\n", "Du", "Du")]
    [InlineData(null, "Du", "Du")]
    [InlineData("(", "Klammer", "Klammer")]
    public void LeerzeichenZwischenDiktaten(string? prev, string next, string expected) =>
        Assert.Equal(expected, TextProcessor.JoinWithPrevious(prev, next));

    [Fact]
    public void SichtbareLaengeFuerLoeschen() => Assert.Equal(8, TextProcessor.VisibleLength("Grüße 👍\n"));
}

public class BeispielDateienTests
{
    static string Pfad(string name) => Path.Combine(AppContext.BaseDirectory, "../../../../docs/beispiele", name);

    [Fact]
    public void StandardEinstellungenSindLesbar()
    {
        var s = Settings.Import(File.ReadAllText(Pfad("diktat-standard.json")));
        Assert.NotNull(s);
        Assert.Equal(EngineKind.Parakeet, s!.Engine);
        Assert.Equal(0x13, s.HotkeyVk);
        Assert.Contains(s.Profiles, p => p.Process == "wfica32");
    }

    [Fact]
    public void GemeinsameListenSindLesbar()
    {
        var s = new Settings { SharedFile = Pfad("diktat-gemeinsam.json") };
        s.LoadShared();
        Assert.Equal(3, s.Shared.Vocabulary.Count);
        Assert.Equal("Mit freundlichen Grüßen\n", TextProcessor.Process("Baustein Grußformel", s).Single().Value);
        Assert.Equal("Bitte in die E-Akte.", TextProcessor.Process("Bitte in die E Akte.", s).Single().Value);
    }
}
