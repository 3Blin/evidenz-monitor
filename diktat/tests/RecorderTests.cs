using Diktat;
using Xunit;

/// <summary>Pausenerkennung mit künstlichem Signal (ohne Mikrofon).</summary>
public class RecorderTests
{
    static byte[] Signal(params (double Seconds, bool Speech)[] parts)
    {
        var rnd = new Random(1);
        var ms = new MemoryStream();
        double t = 0;
        foreach (var (sec, speech) in parts)
        {
            int n = (int)(sec * Recorder.Rate);
            for (int i = 0; i < n; i++, t += 1.0 / Recorder.Rate)
            {
                double v = speech ? 0.25 * Math.Sin(2 * Math.PI * 220 * t) * (0.6 + 0.4 * Math.Sin(2 * Math.PI * 3 * t)) : (rnd.NextDouble() - 0.5) * 0.004;
                short s = (short)(v * 32767);
                ms.WriteByte((byte)s); ms.WriteByte((byte)(s >> 8));
            }
        }
        return ms.ToArray();
    }

    static List<double> Run(byte[] pcm, int pauseMs = 1200, bool silero = false)
    {
        var rec = new Recorder();
        if (silero) { rec.UseDetector(3); Assert.Equal("Silero", rec.DetectorName); }
        var chunks = new List<double>();
        rec.ChunkReady += c => chunks.Add(c.Length / (double)Recorder.Rate);
        rec.Reset(pauseMs);
        for (int i = 0; i < pcm.Length; i += 1600) rec.Feed(pcm[i..Math.Min(pcm.Length, i + 1600)], Math.Min(1600, pcm.Length - i));
        rec.Flush();
        return chunks;
    }

    [Fact]
    public void TeiltAnSprechpausen()
    {
        var chunks = Run(Signal((0.5, false), (2, true), (1.6, false), (3, true), (1.6, false), (1, true), (0.3, false)));
        Assert.Equal(3, chunks.Count);
        Assert.InRange(chunks[0], 2.0, 3.4);
        Assert.InRange(chunks[1], 3.0, 4.4);
    }

    [Fact]
    public void KurzePausenTeilenNicht()
    {
        var chunks = Run(Signal((2, true), (0.5, false), (2, true), (0.2, false)));
        Assert.Single(chunks);
    }

    [Fact]
    public void NurRauschenErgibtNichts() => Assert.Empty(Run(Signal((5, false))));

    [Fact]
    public void DurchgehendeRedeWirdSpaetestensNach20SekundenGeteilt()
    {
        var chunks = Run(Signal((65, true)));
        Assert.True(chunks.Count >= 3);
        Assert.All(chunks, c => Assert.True(c <= 20.1));
        Assert.InRange(chunks.Sum(), 64, 65.1);          // nichts geht verloren
    }

    [Fact]
    public void FluessigesDiktatMitKurzenPausenKommtInKleinenAbschnitten()
    {
        // 2 s, 3 s, 2,5 s, 3 s Sprache mit nur 0,4 s Pausen: ab 4 s genügt die kurze Pause
        var chunks = Run(Signal((2, true), (0.4, false), (3, true), (0.4, false), (2.5, true), (0.4, false), (3, true), (0.3, false)));
        Assert.True(chunks.Count >= 2);
        Assert.All(chunks, c => Assert.True(c < 8));
    }

    static byte[] Wav(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "daten", name))[44..];

    [Fact]
    public void EchteSpracheMitHintergrundrauschen_Silero()
    {
        // 6 Sätze (synthetische Stimme) mit 0,4 s Pausen und Rosa Rauschen, 28,6 s
        var chunks = Run(Wav("fliessend.wav"), silero: true);
        Assert.InRange(chunks.Count, 4, 8);
        Assert.All(chunks, c => Assert.True(c < 12));
        Assert.True(chunks.Sum() > 27, "Es darf keine Sprache verworfen werden");
    }

    [Fact]
    public void EchteSpracheMitHintergrundrauschen_Lautstaerke()
    {
        var chunks = Run(Wav("fliessend.wav"));
        Assert.True(chunks.Sum() > 27);
        Assert.All(chunks, c => Assert.True(c < 12));
    }
}
