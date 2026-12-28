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

    static List<double> Run(byte[] pcm, int pauseMs = 1200, int sensitivity = 3)
    {
        var rec = new Recorder();
        var chunks = new List<double>();
        rec.ChunkReady += c => chunks.Add(c.Length / (double)Recorder.Rate);
        rec.Reset(pauseMs, sensitivity);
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
    public void LangeRedeWirdSpaetestensNach30SekundenGeteilt()
    {
        var chunks = Run(Signal((65, true)));
        Assert.True(chunks.Count >= 3);
        Assert.All(chunks, c => Assert.True(c <= 30));
    }
}
