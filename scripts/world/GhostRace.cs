using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using static RiderModel;

internal sealed class GhostRace
{
    internal int Turn = 1;
    internal readonly List<RacePose> Trace = new();
    internal readonly List<RacePose> Previous = new();
    internal int FirstTicks;
    internal TrialRecord PersonalBest;
    internal bool Solo;
    internal bool AutoStart;
    internal int Index;
    internal long Seed;
    // Bump when route generation or the recorded skeleton changes.
    private const int Format = 1;
    internal int Day;
    internal LandingArea Area;
    internal string Path;
    internal string Verdict;

    // Keep bulky per-tick joint data out of campaign saves and transaction
    // snapshots. A missing, stale or damaged recording leaves the time usable.
    internal void Write(TrialRecord record)
    {
        using var file = File.Create(Path+".tmp");
        using var compressed = new DeflateStream(file,CompressionLevel.Fastest);
        using var w = new BinaryWriter(compressed);
        w.Write(Format);
        w.Write(Seed);
        w.Write(record.TickRate);
        w.Write(record.Recording.ToByteArray());
        void V(Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
        void B(Basis b) { V(b.X); V(b.Y); V(b.Z); }
        void T(Transform3D t) { B(t.Basis); V(t.Origin); }
        void Arm(ArmPose a)
        {
            w.Write(a.Arm);
            w.Write(a.Elbow.X); w.Write(a.Elbow.Y); w.Write(a.Elbow.Z); w.Write(a.Elbow.W);
            w.Write(a.Length); w.Write(a.Wrist); w.Write(a.Fingers); w.Write(a.Vane);
        }
        foreach (var p in Trace)
        {
            w.Write(p.Center.X); w.Write(p.Center.Y); B(p.Body); T(p.Deck); T(p.Torso);
            V(p.Head); w.Write(p.Antenna); w.Write(p.Pack); Arm(p.Left); Arm(p.Right); w.Write(p.Powered);
        }
    }

    internal void Load(TrialRecord record)
    {
        try
        {
            if (!File.Exists(Path)) return;
            using var file = File.OpenRead(Path);
            using var compressed = new DeflateStream(file,CompressionMode.Decompress);
            using var r = new BinaryReader(compressed);
            if (r.ReadInt32()!=Format || r.ReadInt64()!=Seed || r.ReadInt32()!=record.TickRate ||
                !r.ReadBytes(16).AsSpan().SequenceEqual(record.Recording.ToByteArray())) return;
            float F(float limit = 128)
            {
                float value = r.ReadSingle();
                return Math.Abs(value)<=limit ? value : throw new InvalidDataException();
            }
            Vector3 V(float limit = 128) => new(F(limit),F(limit),F(limit));
            Basis B() => new(V(5),V(5),V(5));
            Transform3D T() => new(B(),V(100000));
            ArmPose Arm() => new(F(),new(F(1.01f),F(1.01f),F(1.01f),F(1.01f)),F(),F(),F(),F());
            for (int i=0;i<=record.Ticks;i++)
                Previous.Add(new(new(F(100000),F(100000)),B(),T(),T(),V(),F(),F(),Arm(),Arm(),r.ReadBoolean()));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Previous.Clear();
        }
    }
}
