using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LightKeeper.Core.Data
{
    /// <summary>
    /// Tiny JSON reader for rules data and test fixtures (JsonUtility can't read nested arrays or maps).
    /// Objects → Dictionary&lt;string, object&gt;, arrays → List&lt;object&gt;, numbers → double.
    /// </summary>
    public static class Json
    {
        public static object Parse(string s) { int i = 0; var v = Value(s, ref i); Ws(s, ref i); if (i != s.Length) throw Err(s, i); return v; }

        static Exception Err(string s, int i) => new FormatException("bad JSON at " + i);
        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            switch (s[i])
            {
                case '{':
                {
                    var o = new Dictionary<string, object>(); i++; Ws(s, ref i);
                    if (s[i] == '}') { i++; return o; }
                    while (true)
                    {
                        Ws(s, ref i); var k = Str(s, ref i); Ws(s, ref i);
                        if (s[i++] != ':') throw Err(s, i);
                        o[k] = Value(s, ref i); Ws(s, ref i);
                        if (s[i] == ',') { i++; continue; }
                        if (s[i++] == '}') return o;
                        throw Err(s, i);
                    }
                }
                case '[':
                {
                    var a = new List<object>(); i++; Ws(s, ref i);
                    if (s[i] == ']') { i++; return a; }
                    while (true)
                    {
                        a.Add(Value(s, ref i)); Ws(s, ref i);
                        if (s[i] == ',') { i++; continue; }
                        if (s[i++] == ']') return a;
                        throw Err(s, i);
                    }
                }
                case '"': return Str(s, ref i);
                case 't': i += 4; return true;
                case 'f': i += 5; return false;
                case 'n': i += 4; return null;
                default:
                {
                    int st = i;
                    while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                    return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
                }
            }
        }

        static string Str(string s, ref int i)
        {
            if (s[i++] != '"') throw Err(s, i);
            var sb = new StringBuilder();
            while (s[i] != '"')
            {
                char ch = s[i++];
                if (ch != '\\') { sb.Append(ch); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            i++;
            return sb.ToString();
        }
    }
}
