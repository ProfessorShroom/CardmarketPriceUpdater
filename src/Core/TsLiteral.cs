using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PlutoPrice_Updater.Core
{
    internal sealed class TsLiteral
    {
        private readonly string _s;
        private int _i;

        private TsLiteral(string s, int start)
        {
            _s = s;
            _i = start;
        }

        public static Dictionary<string, object?>? ParseDefaultObject(string source)
        {
            int eq = source.IndexOf("= {", StringComparison.Ordinal);
            if (eq < 0)
                return null;
            var p = new TsLiteral(source, eq + 2);
            return p.Value() as Dictionary<string, object?>;
        }

        private object? Value()
        {
            Skip();
            if (_i >= _s.Length)
                throw Error("unexpected end");

            char c = _s[_i];
            if (c == '{') return Object();
            if (c == '[') return Array();
            if (c is '"' or '\'' or '`')
            {
                string s = Str();
                while (true)
                {
                    int save = _i;
                    Skip();
                    if (Peek() != '+') { _i = save; return s; }
                    _i++;
                    Skip();
                    if (Peek() is not ('"' or '\'' or '`')) throw Error("expected a string after +");
                    s += Str();
                }
            }
            if (c == '-' || char.IsDigit(c)) return Number();

            string word = Identifier();
            return word switch
            {
                "true" => true,
                "false" => false,
                _ => null
            };
        }

        private Dictionary<string, object?> Object()
        {
            _i++;
            var obj = new Dictionary<string, object?>(StringComparer.Ordinal);
            while (true)
            {
                Skip();
                if (Peek() == '}') { _i++; return obj; }

                string key = Peek() is '"' or '\'' ? Str() : Identifier();
                Skip();
                if (Peek() == ':')
                {
                    _i++;
                    obj[key] = Value();
                }
                else
                {
                    obj[key] = null;
                }

                Skip();
                if (Peek() == ',') _i++;
                else if (Peek() != '}') throw Error("expected , or }");
            }
        }

        private List<object?> Array()
        {
            _i++;
            var list = new List<object?>();
            while (true)
            {
                Skip();
                if (Peek() == ']') { _i++; return list; }
                list.Add(Value());
                Skip();
                if (Peek() == ',') _i++;
                else if (Peek() != ']') throw Error("expected , or ]");
            }
        }

        private string Str()
        {
            char quote = _s[_i++];
            var sb = new StringBuilder();
            while (_i < _s.Length && _s[_i] != quote)
            {
                char c = _s[_i++];
                if (c != '\\' || _i >= _s.Length)
                {
                    sb.Append(c);
                    continue;
                }

                char e = _s[_i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': break;
                    case 'u' when _i + 4 <= _s.Length:
                        sb.Append((char)int.Parse(_s.AsSpan(_i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        _i += 4;
                        break;
                    default: sb.Append(e); break;
                }
            }
            _i++;
            return sb.ToString();
        }

        private double Number()
        {
            int start = _i;
            if (_s[_i] == '-') _i++;
            while (_i < _s.Length && (char.IsDigit(_s[_i]) || _s[_i] is '.' or 'e' or 'E' or '_'))
                _i++;
            return double.Parse(_s.AsSpan(start, _i - start).ToString().Replace("_", ""), CultureInfo.InvariantCulture);
        }

        private string Identifier()
        {
            int start = _i;
            while (_i < _s.Length && (char.IsLetterOrDigit(_s[_i]) || _s[_i] is '_' or '$' or '.'))
                _i++;
            if (_i == start)
                throw Error($"unexpected '{_s[_i]}'");
            return _s[start.._i];
        }

        private char Peek() => _i < _s.Length ? _s[_i] : '\0';

        private void Skip()
        {
            while (_i < _s.Length)
            {
                char c = _s[_i];
                if (char.IsWhiteSpace(c) || c == '﻿')
                {
                    _i++;
                }
                else if (c == '/' && _i + 1 < _s.Length && _s[_i + 1] == '/')
                {
                    while (_i < _s.Length && _s[_i] != '\n') _i++;
                }
                else if (c == '/' && _i + 1 < _s.Length && _s[_i + 1] == '*')
                {
                    int end = _s.IndexOf("*/", _i + 2, StringComparison.Ordinal);
                    _i = end < 0 ? _s.Length : end + 2;
                }
                else
                {
                    return;
                }
            }
        }

        private FormatException Error(string what)
        {
            int line = 1;
            for (int k = 0; k < Math.Min(_i, _s.Length); k++)
                if (_s[k] == '\n') line++;
            return new FormatException($"{what} at line {line}");
        }
    }
}
