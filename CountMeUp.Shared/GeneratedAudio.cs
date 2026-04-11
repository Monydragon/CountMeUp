using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace CountMeUp;

public static class GeneratedAudio
{
    private const int SampleRate = 22050;

    public static SoundEffect CreatePickUpSound()
    {
        return CreateToneSequence(
            new ToneSegment(392f, 0.045f, 0.12f),
            new ToneSegment(523.25f, 0.055f, 0.14f));
    }

    public static SoundEffect CreateHintSound()
    {
        return CreateToneSequence(
            new ToneSegment(349.23f, 0.06f, 0.10f),
            ToneSegment.Silence(0.02f),
            new ToneSegment(523.25f, 0.09f, 0.15f));
    }

    public static SoundEffect CreateMatchSound()
    {
        return CreateToneSequence(
            new ToneSegment(523.25f, 0.05f, 0.15f),
            new ToneSegment(659.25f, 0.07f, 0.17f),
            new ToneSegment(783.99f, 0.10f, 0.19f));
    }

    public static SoundEffect CreateOopsSound()
    {
        return CreateToneSequence(
            new ToneSegment(329.63f, 0.06f, 0.08f),
            new ToneSegment(261.63f, 0.09f, 0.08f));
    }

    public static SoundEffect CreateCelebrateSound()
    {
        return CreateToneSequence(
            new ToneSegment(523.25f, 0.05f, 0.16f),
            ToneSegment.Silence(0.01f),
            new ToneSegment(659.25f, 0.06f, 0.17f),
            ToneSegment.Silence(0.01f),
            new ToneSegment(783.99f, 0.08f, 0.18f),
            ToneSegment.Silence(0.01f),
            new ToneSegment(1046.50f, 0.16f, 0.20f));
    }

    private static SoundEffect CreateToneSequence(params ToneSegment[] segments)
    {
        var samples = new List<short>(4096);

        foreach (var segment in segments)
        {
            AppendSegment(samples, segment);
        }

        var pcm = samples.ToArray();
        var bytes = new byte[pcm.Length * sizeof(short)];
        Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
        return new SoundEffect(bytes, SampleRate, AudioChannels.Mono);
    }

    private static void AppendSegment(List<short> samples, ToneSegment segment)
    {
        var sampleCount = Math.Max(1, (int)(segment.DurationSeconds * SampleRate));
        var attackSamples = Math.Max(1, (int)(sampleCount * 0.18f));
        var releaseSamples = Math.Max(1, (int)(sampleCount * 0.28f));

        for (var i = 0; i < sampleCount; i++)
        {
            var envelope = GetEnvelope(i, sampleCount, attackSamples, releaseSamples);
            var sample = segment.Frequency <= 0f
                ? 0f
                : CreateSoftWave(segment.Frequency, i / (float)SampleRate) * envelope * segment.Volume;
            var clamped = Math.Clamp(sample, -1f, 1f);
            samples.Add((short)(clamped * short.MaxValue));
        }
    }

    private static float GetEnvelope(int sampleIndex, int sampleCount, int attackSamples, int releaseSamples)
    {
        if (sampleIndex < attackSamples)
        {
            return sampleIndex / (float)attackSamples;
        }

        var releaseStart = sampleCount - releaseSamples;
        if (sampleIndex > releaseStart)
        {
            return MathF.Max(0f, (sampleCount - sampleIndex) / (float)releaseSamples);
        }

        return 1f;
    }

    private static float CreateSoftWave(float frequency, float time)
    {
        var fundamental = MathF.Sin(MathHelper.TwoPi * frequency * time);
        var overtone = MathF.Sin(MathHelper.TwoPi * frequency * 2f * time) * 0.24f;
        var shimmer = MathF.Sin(MathHelper.TwoPi * frequency * 3f * time) * 0.09f;
        return (fundamental + overtone + shimmer) / 1.33f;
    }

    private readonly record struct ToneSegment(float Frequency, float DurationSeconds, float Volume)
    {
        public static ToneSegment Silence(float durationSeconds)
        {
            return new ToneSegment(0f, durationSeconds, 0f);
        }
    }
}
