using System.Reflection;
using PixMeta.Models;
using PixMeta.Services;

var parse = typeof(MetadataReader).GetMethod("ParseA1111", BindingFlags.Static | BindingFlags.NonPublic)
    ?? throw new Exception("Parser not found");
void Check(string input, params (string Key, string Value)[] expected)
{
    var metadata = new ImageMetadata();
    parse.Invoke(null, new object[] { input, metadata });
    foreach (var (key, value) in expected)
        if (!metadata.Fields.TryGetValue(key, out var actual) || actual != value)
            throw new Exception($"{key}: expected {value}, got {actual}");
    if (metadata.Fields.Count != expected.Length)
        throw new Exception("Unexpected parameter count: " + metadata.Fields.Count);
}
Check("a portrait\nSteps: 8, Sampler: Euler, Seed: 42, ADetailer prompt: \"appearance of actress scarlett johansson, with bright red lipstick, and black mascara on my eyes.\", ADetailer confidence: 0.3",
    ("Steps","8"), ("Sampler","Euler"), ("Seed","42"), ("ADetailer prompt","\"appearance of actress scarlett johansson, with bright red lipstick, and black mascara on my eyes.\""), ("ADetailer confidence","0.3"));
Check("Steps: 8, Seed: 42, ADetailer prompt: \"say \\\"hello, friend\\\", color: red\", CFG scale: 1",
    ("Steps","8"), ("Seed","42"), ("ADetailer prompt","\"say \\\"hello, friend\\\", color: red\""), ("CFG scale","1"));
Check("Steps: 8, Seed: 42, Model: abc, Size: 720x1280, Version: neo-2.33.1",
    ("Steps","8"), ("Seed","42"), ("Model","abc"), ("Size","720x1280"), ("Version","neo-2.33.1"));
Check("Steps: 8, Seed: 42, ADetailer prompt: \"\", ADetailer negative prompt: \"bad, blur\", ADetailer confidence: 0.3",
    ("Steps","8"), ("Seed","42"), ("ADetailer prompt","\"\""), ("ADetailer negative prompt","\"bad, blur\""), ("ADetailer confidence","0.3"));
Check("Steps: 8, Seed: 42, Extra: \"unterminated, CFG scale: 1",
    ("Steps","8"), ("Seed","42"), ("Extra","\"unterminated"), ("CFG scale","1"));
Check("Steps: 8, Seed: 42, Extra: \"line one,\nline two: red\", CFG scale: 1",
    ("Steps","8"), ("Seed","42"), ("Extra","\"line one,\nline two: red\""), ("CFG scale","1"));
Console.WriteLine("All 6 parser regression tests passed.");
