namespace LightKeeper.Core.Tests
{
    /// <summary>The tests' name for Core's JSON reader.</summary>
    static class MiniJson
    {
        public static object Parse(string s) => LightKeeper.Core.Data.Json.Parse(s);
    }
}
