// ----- EDITABLE SETTINGS -----

"08_Yu_HuangCheng.wav" => string filename;

8192 => int fftSize;
512 => int hopSize;

250.0 => float bassBoundary;
2000.0 => float highBoundary;

// Limit which frequencies contribute to chroma.
65.0 => float chromaLow;
2000.0 => float chromaHigh;

// Higher = smoother, slower changes.
0.85 => float smoothing;

0.5 => float playbackVolume;

// ----- AUDIO AND ANALYSIS -----

SndBuf music => Gain output => dac;
music => FFT fft => blackhole;

playbackVolume => output.gain;

fftSize => fft.size;
Windowing.hann(fftSize) => fft.window;

me.dir() + filename => music.read;
1 => music.loop;

second / samp => float sampleRate;

// Shared with Unity:
// 0 = bass energy
// 1 = midrange energy
// 2 = high-frequency energy
// 3 through 14 = C, C#, D ... B
// 15 = time-domain RMS amplitude after playback gain
global float paintData[16];

// Unity supplies the RMS measurement window in seconds.
0.2 => float windowSeconds;
if (me.args() > 0) Std.atof(me.arg(0)) => windowSeconds;

// RMS = square root of the mean of squared audio samples.
// This is time-domain measurement, independent of FFT band analysis.
fun void measureRms()
{
    Math.max(1.0, Math.ceil(windowSeconds * sampleRate)) $ int => int sampleCount;
    float history[sampleCount];
    0.0 => float sumSquares;
    0 => int index;
    0 => int count;
    0 => int sincePublish;
    while (true)
    {
        1::samp => now;
        output.last() => float value;
        value * value => float squared;
        sumSquares - history[index] + squared => sumSquares;
        squared => history[index];
        (index + 1) % sampleCount => index;
        if (count < sampleCount) count++;
        sincePublish++;
        if (sincePublish >= hopSize)
        {
            Math.sqrt(Math.max(0.0, sumSquares / count)) => paintData[15];
            0 => sincePublish;
        }
    }
}
spork ~ measureRms();

float bands[3];
float chroma[12];

while (true)
{
    for (0 => int b; b < 3; b++)
        0.0 => bands[b];

    for (0 => int p; p < 12; p++)
        0.0 => chroma[p];

    fft.upchuck();

    // Skip bin zero: it represents the DC component.
    for (1 => int i; i < fftSize / 2; i++)
    {
        i * sampleRate / fftSize => float hz;
        fft.fval(i) => float magnitude;
        magnitude * magnitude => float energy;

        if (hz < bassBoundary)
            energy +=> bands[0];
        else if (hz < highBoundary)
            energy +=> bands[1];
        else
            energy +=> bands[2];

        if (hz >= chromaLow && hz <= chromaHigh)
        {
            Math.round(Std.ftom(hz)) $ int => int midi;
            midi % 12 => int pitchClass;
            energy +=> chroma[pitchClass];
        }
    }

    // FFT bands affect opacity only. Their smoothing is independent of RMS.
    for (0 => int b; b < 3; b++)
    {
        smoothing * paintData[b] + (1.0 - smoothing) * bands[b] => paintData[b];
    }

    // Normalize chroma into relative strengths.
    0.0 => float totalChroma;

    for (0 => int p; p < 12; p++)
        chroma[p] +=> totalChroma;

    for (0 => int p; p < 12; p++)
    {
        0.0 => float strength;

        // Avoid dividing by zero during silence.
        if (totalChroma > 0.0)
            chroma[p] / totalChroma => strength;

        smoothing * paintData[p + 3]
            + (1.0 - smoothing) * strength
            => paintData[p + 3];
    }

    hopSize::samp => now;
}