using System;
using System.Collections.Generic;
using SimpleCodeStudio.AST;

namespace SimpleCodeStudio.Interpreter
{
    public class Interpreter
    {
        private Dictionary<string, object> _variables = new Dictionary<string, object>();
        private Dictionary<string, FunctionDeclarationNode> _functions = new Dictionary<string, FunctionDeclarationNode>();
        private Stack<Dictionary<string, object>> _scopes = new Stack<Dictionary<string, object>>();
        private Stack<string> _callStack = new Stack<string>();
        private Queue<string> _inputQueue = new Queue<string>();

        public event Action<string> OnOutput;
        public event Action<Dictionary<string, object>> OnVariablesUpdated;
        public event Action<Stack<string>> OnCallStackUpdated;

        public Interpreter()
        {
            _scopes.Push(new Dictionary<string, object>());
        }

        public void SetInput(string input)
        {
            _inputQueue.Enqueue(input);
        }

        public void Execute(ProgramNode program)
        {
            // Собираем функции
            foreach (var stmt in program.Statements)
            {
                if (stmt is FunctionDeclarationNode funcDecl)
                {
                    _functions[funcDecl.Name] = funcDecl;
                }
            }

            // Выполняем остальные операторы
            foreach (var stmt in program.Statements)
            {
                if (!(stmt is FunctionDeclarationNode))
                {
                    ExecuteStatement(stmt);
                }
            }

            UpdateUI();
        }

        private void ExecuteStatement(ASTNode node)
        {
            if (node is AssignmentNode assignment)
            {
                var value = Evaluate(assignment.Value);
                _scopes.Peek()[assignment.VariableName] = value;
                UpdateUI();
            }
            else if (node is IfNode ifNode)
            {
                ExecuteIf(ifNode);
            }
            else if (node is WhileNode whileNode)
            {
                ExecuteWhile(whileNode);
            }
            else if (node is PrintNode printNode)
            {
                var value = Evaluate(printNode.Expression);
                OnOutput?.Invoke(value?.ToString() ?? "");
            }
            else if (node is FunctionCallNode callNode)
            {
                ExecuteFunctionCall(callNode);
            }
            else if (node is ReturnNode returnNode)
            {
                throw new ReturnException(Evaluate(returnNode.Value));
            }
            else if (node is FunctionDeclarationNode)
            {
                // Игнорируем, функции уже собраны
            }
            else
            {
                throw new Exception($"Неизвестный узел: {node.GetType().Name}");
            }

            UpdateUI();
        }

        private void ExecuteIf(IfNode ifNode)
        {
            var condition = Evaluate(ifNode.Condition);
            if (IsTrue(condition))
            {
                ExecuteBlock(ifNode.ThenStatements);
            }
            else if (ifNode.ElseStatements.Count > 0)
            {
                ExecuteBlock(ifNode.ElseStatements);
            }
        }

        private void ExecuteWhile(WhileNode whileNode)
        {
            while (true)
            {
                var condition = Evaluate(whileNode.Condition);
                if (!IsTrue(condition))
                    break;

                ExecuteBlock(whileNode.Statements);
            }
        }

        private bool IsTrue(object value)
        {
            if (value is bool b)
                return b;
            if (value is int i)
                return i != 0;
            if (value is string s)
                return !string.IsNullOrEmpty(s);
            return value != null;
        }

        private void ExecuteBlock(List<ASTNode> statements)
        {
            _scopes.Push(new Dictionary<string, object>());

            try
            {
                foreach (var stmt in statements)
                {
                    ExecuteStatement(stmt);
                }
            }
            finally
            {
                _scopes.Pop();
            }

            UpdateUI();
        }

        private object ExecuteFunctionCall(FunctionCallNode callNode)
        {
            // Встроенная функция input
            if (callNode.Name == "input")
            {
                if (_inputQueue.Count > 0)
                    return _inputQueue.Dequeue();
                return "";
            }

            if (!_functions.ContainsKey(callNode.Name))
                throw new Exception($"Функция '{callNode.Name}' не определена");

            var func = _functions[callNode.Name];

            if (callNode.Arguments.Count != func.Parameters.Count)
                throw new Exception($"Функция '{callNode.Name}' ожидает {func.Parameters.Count} аргументов, получено {callNode.Arguments.Count}");

            _callStack.Push(callNode.Name);
            _scopes.Push(new Dictionary<string, object>());

            for (int i = 0; i < func.Parameters.Count; i++)
            {
                var argValue = Evaluate(callNode.Arguments[i]);
                _scopes.Peek()[func.Parameters[i]] = argValue;
            }

            object result = null;
            try
            {
                foreach (var stmt in func.Body)
                {
                    ExecuteStatement(stmt);
                }
            }
            catch (ReturnException ex)
            {
                result = ex.Value;
            }
            finally
            {
                _scopes.Pop();
                _callStack.Pop();
            }

            UpdateUI();
            return result;
        }

        private object Evaluate(ASTNode node)
        {
            if (node is NumberNode numNode)
                return numNode.Value;

            if (node is StringNode strNode)
                return strNode.Value;

            if (node is BoolNode boolNode)
                return boolNode.Value;

            if (node is VariableNode varNode)
            {
                foreach (var scope in _scopes)
                {
                    if (scope.ContainsKey(varNode.Name))
                        return scope[varNode.Name];
                }
                throw new Exception($"Переменная '{varNode.Name}' не определена");
            }

            if (node is BinaryOperationNode binOp)
            {
                var left = Evaluate(binOp.Left);
                var right = Evaluate(binOp.Right);
                return EvaluateBinaryOperation(left, binOp.Operator, right);
            }

            if (node is FunctionCallNode callNode)
            {
                return ExecuteFunctionCall(callNode);
            }

            if (node is InputNode)
            {
                if (_inputQueue.Count > 0)
                    return _inputQueue.Dequeue();
                return "";
            }

            throw new Exception($"Не удалось вычислить выражение: {node.GetType().Name}");
        }

        private object EvaluateBinaryOperation(object left, string op, object right)
        {
            // Сравнения (возвращают bool)
            if (op == "==" || op == "!=" || op == "<" || op == ">" || op == "<=" || op == ">=")
            {
                return CompareValues(left, op, right);
            }

            // Арифметика (int + int)
            if (left is int leftInt && right is int rightInt)
            {
                switch (op)
                {
                    case "+": return leftInt + rightInt;
                    case "-": return leftInt - rightInt;
                    case "*": return leftInt * rightInt;
                    case "/": return rightInt != 0 ? leftInt / rightInt : throw new Exception("Деление на ноль");
                }
            }

            // Конкатенация строк
            if (left is string leftStr && right is string rightStr && op == "+")
                return leftStr + rightStr;

            if (left is string leftStr2 && right is int rightInt2 && op == "+")
                return leftStr2 + rightInt2.ToString();

            if (left is int leftInt2 && right is string rightStr2 && op == "+")
                return leftInt2.ToString() + rightStr2;

            throw new Exception($"Неподдерживаемая операция: {left?.GetType().Name} {op} {right?.GetType().Name}");
        }

        private object CompareValues(object left, string op, object right)
        {
            // Сравнение чисел
            if (left is int leftInt && right is int rightInt)
            {
                switch (op)
                {
                    case "==": return leftInt == rightInt;
                    case "!=": return leftInt != rightInt;
                    case "<": return leftInt < rightInt;
                    case ">": return leftInt > rightInt;
                    case "<=": return leftInt <= rightInt;
                    case ">=": return leftInt >= rightInt;
                }
            }

            // Сравнение строк
            if (left is string leftStr && right is string rightStr)
            {
                switch (op)
                {
                    case "==": return leftStr == rightStr;
                    case "!=": return leftStr != rightStr;
                }
            }

            // Сравнение числа и строки
            if (left is int leftInt2 && right is string rightStr2)
            {
                if (int.TryParse(rightStr2, out int rightInt2))
                {
                    switch (op)
                    {
                        case "==": return leftInt2 == rightInt2;
                        case "!=": return leftInt2 != rightInt2;
                        case "<": return leftInt2 < rightInt2;
                        case ">": return leftInt2 > rightInt2;
                        case "<=": return leftInt2 <= rightInt2;
                        case ">=": return leftInt2 >= rightInt2;
                    }
                }
            }

            if (left is string leftStr2 && right is int rightInt3)
            {
                if (int.TryParse(leftStr2, out int leftInt3))
                {
                    switch (op)
                    {
                        case "==": return leftInt3 == rightInt3;
                        case "!=": return leftInt3 != rightInt3;
                        case "<": return leftInt3 < rightInt3;
                        case ">": return leftInt3 > rightInt3;
                        case "<=": return leftInt3 <= rightInt3;
                        case ">=": return leftInt3 >= rightInt3;
                    }
                }
            }

            return false;
        }

        private void UpdateUI()
        {
            var allVars = new Dictionary<string, object>();
            foreach (var scope in _scopes)
            {
                foreach (var kvp in scope)
                {
                    allVars[kvp.Key] = kvp.Value;
                }
            }

            OnVariablesUpdated?.Invoke(allVars);
            OnCallStackUpdated?.Invoke(_callStack);
        }

        private class ReturnException : Exception
        {
            public object Value { get; }

            public ReturnException(object value)
            {
                Value = value;
            }
        }
    }
}
