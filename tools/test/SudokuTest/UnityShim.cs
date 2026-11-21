// Minimal stand-ins for the few UnityEngine members SudokuBoard uses, so its logic can be
// tested with plain dotnet.
using System;
using System.Collections.Generic;
namespace UnityEngine
{
	public static class Application { public static string streamingAssetsPath = Environment.GetEnvironmentVariable("PUZZLE_ROOT") ?? "."; }
	public static class Debug { public static void Log(object o) { Console.WriteLine(o); } }
	public static class Random
	{
		static readonly System.Random r = new System.Random(1234);
		public static int Range(int a, int b) { return r.Next(a, b); }
	}
	public static class PlayerPrefs
	{
		static readonly Dictionary<string, object> d = new Dictionary<string, object>();
		public static int GetInt(string k, int def) { return d.TryGetValue(k, out var v) ? (int)v : def; }
		public static float GetFloat(string k, float def) { return d.TryGetValue(k, out var v) ? (float)v : def; }
		public static string GetString(string k, string def) { return d.TryGetValue(k, out var v) ? (string)v : def; }
		public static void SetInt(string k, int v) { d[k] = v; }
		public static void SetFloat(string k, float v) { d[k] = v; }
		public static void SetString(string k, string v) { d[k] = v; }
		public static void Save() { }
	}
}
