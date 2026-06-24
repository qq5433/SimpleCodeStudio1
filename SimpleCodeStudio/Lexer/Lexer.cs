using SimpleCodeStudio.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SimpleCodeStudio.Lexer
{
    public class Lexer
    {
        private string _source;
        private int _position;
        private int _line;
        private int _column;
        private static readonly HashSet<string> Keywords = new HashSet<string>
        {
            "fn", "if", "else", "while", "return", "var", "print"
        };

        public Lexer(string source)
        {
            _source = source;
            _position = 0;
            _line = 1;
            _column = 1;
        }

        public List<Token> Tokenize()
        {
            var tokens = new List<Token>();
            while (_position < _source.Length)
            {
                char current = _source[_position];
                if (char.IsWhiteSpace(current))
                {
                    if (current == '\n') { _line++; _column = 1; }
                    else { _column++; }
                    _position++;
                    continue;
                }
                if (current == '/' && _position + 1 < _source.Length && _source[_position + 1] == '/')
                {
                    int startLine = _line, startCol = _column;
                    _position += 2; _column += 2;
                    var sb = new StringBuilder();
                    while (_position < _source.Length && _source[_position] != '\n')
                    {
                        sb.Append(_source[_position]);
                        _position++; _column++;
                    }
                    tokens.Add(new Token(TokenType.Comment, sb.ToString(), startLine, startCol));
                    continue;
                }
                if (current == '"')
                {
                    int startLine = _line, startCol = _column;
                    _position++; _column++;
                    var sb = new StringBuilder();
                    while (_position < _source.Length && _source[_position] != '"')
                    {
                        sb.Append(_source[_position]);
                        _position++; _column++;
                    }
                    if (_position >= _source.Length) throw new Exception("Незакрытая строка");
                    _position++; _column++;
                    tokens.Add(new Token(TokenType.String, sb.ToString(), startLine, startCol));
                    continue;
                }
                if (char.IsDigit(current))
                {
                    int startLine = _line, startCol = _column;
                    var sb = new StringBuilder();
                    while (_position < _source.Length && char.IsDigit(_source[_position]))
                    {
                        sb.Append(_source[_position]);
                        _position++; _column++;
                    }
                    tokens.Add(new Token(TokenType.Number, sb.ToString(), startLine, startCol));
                    continue;
                }
                if (char.IsLetter(current))
                {
                    int startLine = _line, startCol = _column;
                    var sb = new StringBuilder();
                    while (_position < _source.Length && (char.IsLetterOrDigit(_source[_position]) || _source[_position] == '_'))
                    {
                        sb.Append(_source[_position]);
                        _position++; _column++;
                    }
                    string value = sb.ToString();
                    var type = Keywords.Contains(value) ? TokenType.Keyword : TokenType.Identifier;
                    tokens.Add(new Token(type, value, startLine, startCol));
                    continue;
                }
                if ("+-*/=!<>".Contains(current))
                {
                    int startLine = _line, startCol = _column;
                    char c = _source[_position];
                    _position++; _column++;
                    if (_position < _source.Length)
                    {
                        string op = c.ToString() + _source[_position];
                        if (op == "==" || op == "!=" || op == "<=" || op == ">=")
                        {
                            _position++; _column++;
                            tokens.Add(new Token(TokenType.Operator, op, startLine, startCol));
                            continue;
                        }
                    }
                    tokens.Add(new Token(TokenType.Operator, c.ToString(), startLine, startCol));
                    continue;
                }
                if ("(){};,.".Contains(current))
                {
                    tokens.Add(new Token(TokenType.Punctuation, current.ToString(), _line, _column));
                    _position++; _column++;
                    continue;
                }
                throw new Exception($"Неизвестный символ '{current}'");
            }
            tokens.Add(new Token(TokenType.EOF, "", _line, _column));
            return tokens;
        }
    }
}
