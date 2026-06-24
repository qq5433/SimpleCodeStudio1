using System;
using System.Collections.Generic;
using SimpleCodeStudio.AST;
using SimpleCodeStudio.Models;

namespace SimpleCodeStudio.Parser
{
    public class Parser
    {
        private List<Token> _tokens;
        private int _position;

        public Parser(List<Token> tokens)
        {
            _tokens = tokens;
            _position = 0;
        }

        private Token Current() => _tokens[_position];
        private Token Peek() => _position + 1 < _tokens.Count ? _tokens[_position + 1] : _tokens[_position];

        private void Consume(string expected)
        {
            if (Current().Value != expected)
                throw new Exception($"Ожидалось '{expected}', получено '{Current().Value}'");
            _position++;
        }

        private void Consume(TokenType type)
        {
            if (Current().Type != type)
                throw new Exception($"Ожидался {type}, получен {Current().Type}");
            _position++;
        }

        public ProgramNode Parse()
        {
            var program = new ProgramNode();
            while (Current().Type != TokenType.EOF)
            {
                program.Statements.Add(ParseStatement());
            }
            return program;
        }

        private ASTNode ParseStatement()
        {
            var token = Current();

            if (token.Type == TokenType.Keyword)
            {
                switch (token.Value)
                {
                    case "fn": return ParseFunctionDeclaration();
                    case "if": return ParseIfStatement();
                    case "while": return ParseWhileStatement();
                    case "return": return ParseReturnStatement();
                    case "var": return ParseVariableDeclaration();
                    case "print": return ParsePrintStatement();
                }
            }

            if (token.Type == TokenType.Identifier)
            {
                if (Peek().Type == TokenType.Punctuation && Peek().Value == "(")
                    return ParseFunctionCall();
                return ParseAssignment();
            }

            throw new Exception($"Неожиданный токен '{token.Value}'");
        }

        private FunctionDeclarationNode ParseFunctionDeclaration()
        {
            Consume("fn");
            string name = Current().Value;
            Consume(TokenType.Identifier);
            Consume("(");

            var parameters = new List<string>();
            if (Current().Value != ")")
            {
                parameters.Add(Current().Value);
                Consume(TokenType.Identifier);
                while (Current().Value == ",")
                {
                    Consume(",");
                    parameters.Add(Current().Value);
                    Consume(TokenType.Identifier);
                }
            }
            Consume(")");
            Consume("{");

            var body = new List<ASTNode>();
            while (Current().Value != "}")
                body.Add(ParseStatement());
            Consume("}");

            return new FunctionDeclarationNode
            {
                Name = name,
                Parameters = parameters,
                Body = body
            };
        }

        private IfNode ParseIfStatement()
        {
            Consume("if");
            Consume("(");
            var condition = ParseExpression();  // ← ЗДЕСЬ БЫЛА ПРОБЛЕМА!
            Consume(")");
            Consume("{");

            var thenStatements = new List<ASTNode>();
            while (Current().Value != "}")
                thenStatements.Add(ParseStatement());
            Consume("}");

            var elseStatements = new List<ASTNode>();
            if (Current().Type == TokenType.Keyword && Current().Value == "else")
            {
                Consume("else");
                Consume("{");
                while (Current().Value != "}")
                    elseStatements.Add(ParseStatement());
                Consume("}");
            }

            return new IfNode
            {
                Condition = condition,
                ThenStatements = thenStatements,
                ElseStatements = elseStatements
            };
        }

        private WhileNode ParseWhileStatement()
        {
            Consume("while");
            Consume("(");
            var condition = ParseExpression();  // ← ЗДЕСЬ ТОЖЕ БЫЛА ПРОБЛЕМА!
            Consume(")");
            Consume("{");

            var statements = new List<ASTNode>();
            while (Current().Value != "}")
                statements.Add(ParseStatement());
            Consume("}");

            return new WhileNode
            {
                Condition = condition,
                Statements = statements
            };
        }

        private ReturnNode ParseReturnStatement()
        {
            Consume("return");
            var value = ParseExpression();
            if (Current().Value == ";")
                Consume(";");
            return new ReturnNode(value);
        }

        private AssignmentNode ParseVariableDeclaration()
        {
            Consume("var");
            string name = Current().Value;
            Consume(TokenType.Identifier);
            Consume("=");
            var value = ParseExpression();
            if (Current().Value == ";")
                Consume(";");
            return new AssignmentNode(name, value);
        }

        private AssignmentNode ParseAssignment()
        {
            string name = Current().Value;
            Consume(TokenType.Identifier);
            Consume("=");
            var value = ParseExpression();
            if (Current().Value == ";")
                Consume(";");
            return new AssignmentNode(name, value);
        }

        private PrintNode ParsePrintStatement()
        {
            Consume("print");
            var expr = ParseExpression();
            if (Current().Value == ";")
                Consume(";");
            return new PrintNode(expr);
        }

        private FunctionCallNode ParseFunctionCall()
        {
            string name = Current().Value;
            Consume(TokenType.Identifier);
            Consume("(");

            var args = new List<ASTNode>();
            if (Current().Value != ")")
            {
                args.Add(ParseExpression());
                while (Current().Value == ",")
                {
                    Consume(",");
                    args.Add(ParseExpression());
                }
            }
            Consume(")");

            return new FunctionCallNode
            {
                Name = name,
                Arguments = args
            };
        }

        private InputNode ParseInput()
        {
            Consume("input");
            Consume("(");
            Consume(")");
            return new InputNode();
        }

        private ASTNode ParseExpression()
        {
            return ParseComparison();  // ← ГЛАВНОЕ ИЗМЕНЕНИЕ!
        }

        // ← НОВЫЙ МЕТОД для сравнения!
        private ASTNode ParseComparison()
        {
            var left = ParseAdditive();

            while (Current().Type == TokenType.Operator &&
                   (Current().Value == "==" || Current().Value == "!=" ||
                    Current().Value == "<" || Current().Value == ">" ||
                    Current().Value == "<=" || Current().Value == ">="))
            {
                string op = Current().Value;
                _position++;
                var right = ParseAdditive();
                left = new BinaryOperationNode(left, op, right);
            }

            return left;
        }

        private ASTNode ParseAdditive()
        {
            var left = ParseMultiplicative();

            while (Current().Type == TokenType.Operator &&
                   (Current().Value == "+" || Current().Value == "-"))
            {
                string op = Current().Value;
                _position++;
                var right = ParseMultiplicative();
                left = new BinaryOperationNode(left, op, right);
            }

            return left;
        }

        private ASTNode ParseMultiplicative()
        {
            var left = ParsePrimary();

            while (Current().Type == TokenType.Operator &&
                   (Current().Value == "*" || Current().Value == "/"))
            {
                string op = Current().Value;
                _position++;
                var right = ParsePrimary();
                left = new BinaryOperationNode(left, op, right);
            }

            return left;
        }

        private ASTNode ParsePrimary()
        {
            var token = Current();

            if (token.Type == TokenType.Number)
            {
                _position++;
                return new NumberNode(int.Parse(token.Value));
            }

            if (token.Type == TokenType.String)
            {
                _position++;
                return new StringNode(token.Value);
            }

            if (token.Type == TokenType.Identifier)
            {
                if (Peek().Type == TokenType.Punctuation && Peek().Value == "(")
                    return ParseFunctionCall();
                _position++;
                return new VariableNode(token.Value);
            }

            if (token.Type == TokenType.Keyword && token.Value == "input")
                return ParseInput();

            if (token.Value == "(")
            {
                _position++;
                var expr = ParseExpression();
                Consume(")");
                return expr;
            }

            throw new Exception($"Неожиданный токен в выражении: '{token.Value}'");
        }
    }
}