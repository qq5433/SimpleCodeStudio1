using System.Collections.Generic;

namespace SimpleCodeStudio.AST
{
    public abstract class ASTNode { }

    public class ProgramNode : ASTNode
    {
        public List<ASTNode> Statements { get; set; } = new List<ASTNode>();
    }

    public class NumberNode : ASTNode
    {
        public int Value { get; set; }
        public NumberNode(int value) { Value = value; }
    }

    public class StringNode : ASTNode
    {
        public string Value { get; set; }
        public StringNode(string value) { Value = value; }
    }

    public class BoolNode : ASTNode
    {
        public bool Value { get; set; }
        public BoolNode(bool value) { Value = value; }
    }

    public class VariableNode : ASTNode
    {
        public string Name { get; set; }
        public VariableNode(string name) { Name = name; }
    }

    public class BinaryOperationNode : ASTNode
    {
        public ASTNode Left { get; set; }
        public string Operator { get; set; }
        public ASTNode Right { get; set; }
        public BinaryOperationNode(ASTNode left, string op, ASTNode right)
        {
            Left = left; Operator = op; Right = right;
        }
    }

    public class AssignmentNode : ASTNode
    {
        public string VariableName { get; set; }
        public ASTNode Value { get; set; }
        public AssignmentNode(string name, ASTNode value)
        {
            VariableName = name; Value = value;
        }
    }

    public class IfNode : ASTNode
    {
        public ASTNode Condition { get; set; }
        public List<ASTNode> ThenStatements { get; set; } = new List<ASTNode>();
        public List<ASTNode> ElseStatements { get; set; } = new List<ASTNode>();
    }

    public class WhileNode : ASTNode
    {
        public ASTNode Condition { get; set; }
        public List<ASTNode> Statements { get; set; } = new List<ASTNode>();
    }

    public class PrintNode : ASTNode
    {
        public ASTNode Expression { get; set; }
        public PrintNode(ASTNode expr) { Expression = expr; }
    }

    public class ReturnNode : ASTNode
    {
        public ASTNode Value { get; set; }
        public ReturnNode(ASTNode value) { Value = value; }
    }

    public class FunctionDeclarationNode : ASTNode
    {
        public string Name { get; set; }
        public List<string> Parameters { get; set; } = new List<string>();
        public List<ASTNode> Body { get; set; } = new List<ASTNode>();
    }

    public class FunctionCallNode : ASTNode
    {
        public string Name { get; set; }
        public List<ASTNode> Arguments { get; set; } = new List<ASTNode>();
    }

    public class InputNode : ASTNode { }
}