using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Rynix_Compiler
{
    public class ParseTreeNode
    {
        public string Name { get; set; }
        public Token Token { get; set; }    
        public string DataType { get; set; }
        public List<ParseTreeNode> Children { get; } = new List<ParseTreeNode>();

        public ParseTreeNode(string name, Token token = null)
        {
            Name = name;
            Token = token;
        }

        public void AddChild(ParseTreeNode child)
        {
            if (child != null)
                Children.Add(child);
        }

        public void AddToken(Token token)
        {
            if (token != null)
                Children.Add(new ParseTreeNode($"{token.token_type}: {token.lex}", token));
        }

        // Convert to WinForms TreeNode for TreeView display
        public TreeNode ToWinFormsTreeNode()
        {
            string label = string.IsNullOrEmpty(DataType) ? Name : $"{Name} [{DataType}]";
            var node = new TreeNode(label);
            foreach (var child in Children)
            {
                node.Nodes.Add(child.ToWinFormsTreeNode());
            }
            return node;
        }
    }

    public class Parser
    {
        private readonly List<Token> _tokens;
        private int _current;

        public Parser(List<Token> tokens)
        {
            _tokens = tokens ?? new List<Token>();
            _current = 0;
        }

        private bool IsAtEnd() => _current >= _tokens.Count;

        private Token Peek(int offset = 0)
        {
            int idx = _current + offset;
            if (idx < 0 || idx >= _tokens.Count) return null;
            return _tokens[idx];
        }

        private Token Previous()
        {
            if (_current == 0 || _tokens.Count == 0) return null;
            return _tokens[_current - 1];
        }

        private bool Check(Token_Class type)
        {
            if (IsAtEnd()) return false;
            return Peek().token_type == type;
        }

        private bool Match(params Token_Class[] types)
        {
            foreach (var type in types)
            {
                if (Check(type))
                {
                    _current++;
                    return true;
                }
            }
            return false;
        }

        private void Consume(Token_Class expected, string message, ParseTreeNode parent)
        {
            if (Check(expected))
            {
                parent.AddToken(Peek());
                _current++;
                return;
            }

            string found = IsAtEnd() ? "EOF" : $"{Peek().token_type} ('{Peek().lex}')";
            Errors.Error_List.Add($"Syntax Error: {message}. Expected {expected}, but found {found}.");
        }

        private void ReportError(string message)
        {
            string found = IsAtEnd() ? "EOF" : $"{Peek().token_type} ('{Peek().lex}')";
            Errors.Error_List.Add($"Syntax Error: {message} near {found}.");
        }

        // Basic synchronization to avoid infinite loops on unexpected tokens
        private void SynchronizeToBlockOrStmtEnd()
        {
            while (!IsAtEnd())
            {
                if (Check(Token_Class.R_Brace) || Check(Token_Class.Fun) ||
                    Check(Token_Class.Class) || Check(Token_Class.Var) ||
                    Check(Token_Class.Val) || Check(Token_Class.If) ||
                    Check(Token_Class.While) || Check(Token_Class.For) ||
                    Check(Token_Class.Return) || Check(Token_Class.Print) ||
                    Check(Token_Class.Break) || Check(Token_Class.Continue))
                {
                    return;
                }
                _current++;
            }
        }

        public ParseTreeNode ParseProgram()
        {
            _current = 0;
            var root = new ParseTreeNode("Program");
            root.AddChild(ParseItems());
            if (!IsAtEnd())
            {
                ReportError("Unexpected trailing token(s)");
            }
            return root;
        }

        private ParseTreeNode ParseItems()
        {
            var node = new ParseTreeNode("Items");
            while (CanStartItem())
            {
                node.AddChild(ParseItem());
            }
            if (node.Children.Count == 0)
                node.AddChild(new ParseTreeNode("ε"));
            return node;
        }

        private bool CanStartItem()
        {
            return Check(Token_Class.Fun) || Check(Token_Class.Class) || CanStartStatement();
        }

        private ParseTreeNode ParseItem()
        {
            var node = new ParseTreeNode("Item");
            if (Check(Token_Class.Fun))
                node.AddChild(ParseFunDecl());
            else if (Check(Token_Class.Class))
                node.AddChild(ParseClassDecl());
            else if (CanStartStatement())
                node.AddChild(ParseStatement());
            else
            {
                ReportError("Expected function declaration, class declaration, or statement");
                if (!IsAtEnd()) _current++;
            }
            return node;
        }

        private ParseTreeNode ParseType()
        {
            var node = new ParseTreeNode("Type");
            if (Match(Token_Class.Int, Token_Class.Float, Token_Class.String,
                      Token_Class.Bool, Token_Class.Char, Token_Class.Void,
                      Token_Class.Identifier))
            {
                node.AddToken(Previous());
            }
            else if (Match(Token_Class.Array))
            {
                node.AddToken(Previous());
                Consume(Token_Class.LessThanOp, "Expected '<' after Array", node);
                node.AddChild(ParseType());
                Consume(Token_Class.GreaterThanOp, "Expected '>' after Array element type", node);
            }
            else
            {
                ReportError("Expected type");
            }
            return node;
        }

        private ParseTreeNode ParseVarDecl()
        {
            var node = new ParseTreeNode("VarDecl");
            Consume(Token_Class.Var, "Expected 'var'", node);
            Consume(Token_Class.Identifier, "Expected identifier after 'var'", node);
            node.AddChild(ParseDeclBody());
            return node;
        }

        private ParseTreeNode ParseValDecl()
        {
            var node = new ParseTreeNode("ValDecl");
            Consume(Token_Class.Val, "Expected 'val'", node);
            Consume(Token_Class.Identifier, "Expected identifier after 'val'", node);
            node.AddChild(ParseDeclBody());
            return node;
        }

        private ParseTreeNode ParseDeclBody()
        {
            var node = new ParseTreeNode("DeclBody");
            if (Match(Token_Class.Colon))
            {
                node.AddToken(Previous());
                node.AddChild(ParseType());
                node.AddChild(ParseInitVal());
            }
            else if (Match(Token_Class.AssignmentOp))
            {
                node.AddToken(Previous());
                node.AddChild(ParseExpr());
            }
            else
            {
                ReportError("Expected ':' or '=' in declaration");
            }
            return node;
        }

        private ParseTreeNode ParseInitVal()
        {
            var node = new ParseTreeNode("InitVal");
            if (Match(Token_Class.AssignmentOp))
            {
                node.AddToken(Previous());
                node.AddChild(ParseExpr());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private ParseTreeNode ParseFunDecl()
        {
            var node = new ParseTreeNode("FunDecl");
            Consume(Token_Class.Fun, "Expected 'fun'", node);
            Consume(Token_Class.Identifier, "Expected function name", node);
            Consume(Token_Class.L_Paren, "Expected '('", node);
            node.AddChild(ParseParams());
            Consume(Token_Class.R_Paren, "Expected ')'", node);
            Consume(Token_Class.Colon, "Expected ':' before return type", node);
            node.AddChild(ParseType());
            node.AddChild(ParseBlock());
            return node;
        }

        private ParseTreeNode ParseParams()
        {
            var node = new ParseTreeNode("Params");
            if (Check(Token_Class.Identifier))
            {
                node.AddChild(ParseParamList());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private ParseTreeNode ParseParamList()
        {
            var node = new ParseTreeNode("ParamList");
            node.AddChild(ParseParam());
            node.AddChild(ParseParList());
            return node;
        }

        private ParseTreeNode ParseParList()
        {
            var node = new ParseTreeNode("ParList");
            if (Match(Token_Class.Comma))
            {
                node.AddToken(Previous());
                node.AddChild(ParseParam());
                node.AddChild(ParseParList());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private ParseTreeNode ParseParam()
        {
            var node = new ParseTreeNode("Param");
            Consume(Token_Class.Identifier, "Expected parameter name", node);
            Consume(Token_Class.Colon, "Expected ':' after parameter name", node);
            node.AddChild(ParseType());
            return node;
        }

        private ParseTreeNode ParseClassDecl()
        {
            var node = new ParseTreeNode("ClassDecl");
            Consume(Token_Class.Class, "Expected 'class'", node);
            Consume(Token_Class.Identifier, "Expected class name", node);
            Consume(Token_Class.L_Brace, "Expected '{'", node);
            node.AddChild(ParseClassBody());
            Consume(Token_Class.R_Brace, "Expected '}'", node);
            return node;
        }

        private ParseTreeNode ParseClassBody()
        {
            var node = new ParseTreeNode("ClassBody");
            node.AddChild(ParseMembers());
            return node;
        }

        private ParseTreeNode ParseMembers()
        {
            var node = new ParseTreeNode("Members");
            while (Check(Token_Class.Var) || Check(Token_Class.Val) ||
                   Check(Token_Class.Fun) || Check(Token_Class.Init))
            {
                node.AddChild(ParseMember());
            }
            if (node.Children.Count == 0)
                node.AddChild(new ParseTreeNode("ε"));
            return node;
        }

        private ParseTreeNode ParseMember()
        {
            var node = new ParseTreeNode("Member");
            if (Check(Token_Class.Var))
                node.AddChild(ParseVarDecl());
            else if (Check(Token_Class.Val))
                node.AddChild(ParseValDecl());
            else if (Check(Token_Class.Fun))
                node.AddChild(ParseFunDecl());
            else if (Check(Token_Class.Init))
                node.AddChild(ParseConstructor());
            else
                ReportError("Expected class member (var, val, fun, or init)");
            return node;
        }

        private ParseTreeNode ParseConstructor()
        {
            var node = new ParseTreeNode("Constructor");
            Consume(Token_Class.Init, "Expected 'init'", node);
            Consume(Token_Class.L_Paren, "Expected '('", node);
            node.AddChild(ParseParams());
            Consume(Token_Class.R_Paren, "Expected ')'", node);
            node.AddChild(ParseBlock());
            return node;
        }

        private ParseTreeNode ParseBlock()
        {
            var node = new ParseTreeNode("Block");
            Consume(Token_Class.L_Brace, "Expected '{'", node);
            node.AddChild(ParseStmtList());
            Consume(Token_Class.R_Brace, "Expected '}'", node);
            return node;
        }

        private ParseTreeNode ParseStmtList()
        {
            var node = new ParseTreeNode("StmtList");
            node.AddChild(ParseStmts());
            return node;
        }

        private ParseTreeNode ParseStmts()
        {
            var node = new ParseTreeNode("Stmts");
            while (CanStartStatement())
            {
                node.AddChild(ParseStatement());
            }
            if (node.Children.Count == 0)
                node.AddChild(new ParseTreeNode("ε"));
            return node;
        }

        private bool CanStartStatement()
        {
            return Check(Token_Class.Var) || Check(Token_Class.Val) ||
                   Check(Token_Class.Identifier) || Check(Token_Class.Print) ||
                   Check(Token_Class.If) || Check(Token_Class.While) ||
                   Check(Token_Class.For) || Check(Token_Class.Break) ||
                   Check(Token_Class.Continue) || Check(Token_Class.Return);
        }

        private ParseTreeNode ParseStatement()
        {
            var node = new ParseTreeNode("Statement");
            if (Check(Token_Class.Var))
                node.AddChild(ParseVarDecl());
            else if (Check(Token_Class.Val))
                node.AddChild(ParseValDecl());
            else if (Check(Token_Class.Identifier))
                node.AddChild(ParseAssignOrCall());
            else if (Check(Token_Class.Print))
                node.AddChild(ParsePrintStmt());
            else if (Check(Token_Class.If))
                node.AddChild(ParseIfStmt());
            else if (Check(Token_Class.While))
                node.AddChild(ParseWhileStmt());
            else if (Check(Token_Class.For))
                node.AddChild(ParseForStmt());
            else if (Check(Token_Class.Break))
                node.AddChild(ParseBreakStmt());
            else if (Check(Token_Class.Continue))
                node.AddChild(ParseContinueStmt());
            else if (Check(Token_Class.Return))
                node.AddChild(ParseReturnStmt());
            else
            {
                ReportError("Invalid statement");
                SynchronizeToBlockOrStmtEnd();
            }
            return node;
        }

        private ParseTreeNode ParseAssignOrCall()
        {
            var node = new ParseTreeNode("AssignOrCall");
            Consume(Token_Class.Identifier, "Expected identifier", node);
            node.AddChild(ParsePostfix());
            node.AddChild(ParseAssign());
            return node;
        }

        private ParseTreeNode ParseAssign()
        {
            var node = new ParseTreeNode("Assign");
            if (Match(Token_Class.AssignmentOp))
            {
                node.AddToken(Previous());
                node.AddChild(ParseExpr());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private ParseTreeNode ParsePrintStmt()
        {
            var node = new ParseTreeNode("PrintStmt");
            Consume(Token_Class.Print, "Expected 'print'", node);
            Consume(Token_Class.L_Paren, "Expected '(' after print", node);
            node.AddChild(ParseExpr());
            Consume(Token_Class.R_Paren, "Expected ')' after print argument", node);
            return node;
        }

        private ParseTreeNode ParseIfStmt()
        {
            var node = new ParseTreeNode("IfStmt");
            Consume(Token_Class.If, "Expected 'if'", node);
            node.AddChild(ParseExpr());
            node.AddChild(ParseBlock());
            node.AddChild(ParseElse());
            return node;
        }

        private ParseTreeNode ParseElse()
        {
            var node = new ParseTreeNode("Else");
            if (Match(Token_Class.Else))
            {
                node.AddToken(Previous());
                node.AddChild(ParseBlock());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private ParseTreeNode ParseWhileStmt()
        {
            var node = new ParseTreeNode("WhileStmt");
            Consume(Token_Class.While, "Expected 'while'", node);
            node.AddChild(ParseExpr());
            node.AddChild(ParseBlock());
            return node;
        }

        private ParseTreeNode ParseForStmt()
        {
            var node = new ParseTreeNode("ForStmt");
            Consume(Token_Class.For, "Expected 'for'", node);
            Consume(Token_Class.Identifier, "Expected loop variable", node);
            Consume(Token_Class.In, "Expected 'in'", node);
            node.AddChild(ParseExpr());
            node.AddChild(ParseRange());
            node.AddChild(ParseBlock());
            return node;
        }

        private ParseTreeNode ParseRange()
        {
            var node = new ParseTreeNode("Range");
            if (Match(Token_Class.Range))
            {
                node.AddToken(Previous());
                node.AddChild(ParseExpr());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private ParseTreeNode ParseBreakStmt()
        {
            var node = new ParseTreeNode("BreakStmt");
            Consume(Token_Class.Break, "Expected 'break'", node);
            return node;
        }

        private ParseTreeNode ParseContinueStmt()
        {
            var node = new ParseTreeNode("ContinueStmt");
            Consume(Token_Class.Continue, "Expected 'continue'", node);
            return node;
        }

        private ParseTreeNode ParseReturnStmt()
        {
            var node = new ParseTreeNode("ReturnStmt");
            Consume(Token_Class.Return, "Expected 'return'", node);
            if (CanStartExpr())
            {
                node.AddChild(ParseExpr());
            }
            return node;
        }

        private ParseTreeNode ParseExpr()
        {
            var node = new ParseTreeNode("Expr");
            node.AddChild(ParseAddExpr());
            node.AddChild(ParseCompare());
            return node;
        }

        private ParseTreeNode ParseCompare()
        {
            var node = new ParseTreeNode("Compare");
            if (IsRelOp())
            {
                node.AddChild(ParseRelOp());
                node.AddChild(ParseAddExpr());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private bool IsRelOp()
        {
            return Check(Token_Class.LessThanOp) || Check(Token_Class.GreaterThanOp) ||
                   Check(Token_Class.LessThanOrEqualOp) || Check(Token_Class.GreaterThanOrEqualOp) ||
                   Check(Token_Class.EqualOp) || Check(Token_Class.NotEqualOp);
        }

        private ParseTreeNode ParseRelOp()
        {
            var node = new ParseTreeNode("RelOp");
            if (Match(Token_Class.LessThanOp, Token_Class.GreaterThanOp,
                      Token_Class.LessThanOrEqualOp, Token_Class.GreaterThanOrEqualOp,
                      Token_Class.EqualOp, Token_Class.NotEqualOp))
            {
                node.AddToken(Previous());
            }
            else
            {
                ReportError("Expected relational operator");
            }
            return node;
        }

        private ParseTreeNode ParseAddExpr()
        {
            var node = new ParseTreeNode("AddExpr");
            node.AddChild(ParseMulExpr());
            node.AddChild(ParseAdd());
            return node;
        }

        private ParseTreeNode ParseAdd()
        {
            var node = new ParseTreeNode("Add");
            if (Match(Token_Class.PlusOp, Token_Class.MinusOp))
            {
                node.AddToken(Previous());
                node.AddChild(ParseMulExpr());
                node.AddChild(ParseAdd());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private ParseTreeNode ParseMulExpr()
        {
            var node = new ParseTreeNode("MulExpr");
            node.AddChild(ParseUnaryExpr());
            node.AddChild(ParseMul());
            return node;
        }

        private ParseTreeNode ParseMul()
        {
            var node = new ParseTreeNode("Mul");
            if (Match(Token_Class.MultiplyOp, Token_Class.DivideOp, Token_Class.ModulusOp))
            {
                node.AddToken(Previous());
                node.AddChild(ParseUnaryExpr());
                node.AddChild(ParseMul());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private ParseTreeNode ParseUnaryExpr()
        {
            var node = new ParseTreeNode("UnaryExpr");
            if (Match(Token_Class.MinusOp))
            {
                node.AddToken(Previous());
                node.AddChild(ParseUnaryExpr());
            }
            else
            {
                node.AddChild(ParsePostfixExpr());
            }
            return node;
        }

        private ParseTreeNode ParsePostfixExpr()
        {
            var node = new ParseTreeNode("PostfixExpr");
            node.AddChild(ParsePrimary());
            node.AddChild(ParsePostfix());
            return node;
        }

        private ParseTreeNode ParsePostfix()
        {
            var node = new ParseTreeNode("Postfix");
            if (Match(Token_Class.L_Paren))
            {
                node.AddToken(Previous());
                node.AddChild(ParseArgs());
                Consume(Token_Class.R_Paren, "Expected ')' after arguments", node);
                node.AddChild(ParsePostfix());
            }
            else if (Match(Token_Class.L_Bracket))
            {
                node.AddToken(Previous());
                node.AddChild(ParseExpr());
                Consume(Token_Class.R_Bracket, "Expected ']' after index expression", node);
                node.AddChild(ParsePostfix());
            }
            else if (Match(Token_Class.Dot))
            {
                node.AddToken(Previous());
                Consume(Token_Class.Identifier, "Expected member name after '.'", node);
                node.AddChild(ParsePostfix());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private ParseTreeNode ParsePrimary()
        {
            var node = new ParseTreeNode("Primary");
            if (Match(Token_Class.IntegerConstant, Token_Class.FloatConstant,
                      Token_Class.StringConstant, Token_Class.CharConstant,
                      Token_Class.True, Token_Class.False, Token_Class.Null,
                      Token_Class.Identifier))
            {
                node.AddToken(Previous());
            }
            else if (Match(Token_Class.L_Paren))
            {
                node.AddToken(Previous());
                node.AddChild(ParseExpr());
                Consume(Token_Class.R_Paren, "Expected ')' after expression", node);
            }
            else if (Check(Token_Class.L_Bracket))
            {
                node.AddChild(ParseArrayLit());
            }
            else if (Check(Token_Class.New))
            {
                node.AddChild(ParseNewObj());
            }
            else if (Match(Token_Class.Input))
            {
                node.AddToken(Previous());
                Consume(Token_Class.L_Paren, "Expected '(' after input", node);
                Consume(Token_Class.R_Paren, "Expected ')' after input(", node);
            }
            else
            {
                ReportError("Expected primary expression");
                if (!IsAtEnd()) _current++;
            }
            return node;
        }

        private ParseTreeNode ParseArrayLit()
        {
            var node = new ParseTreeNode("ArrayLit");
            Consume(Token_Class.L_Bracket, "Expected '['", node);
            node.AddChild(ParseArgs());
            Consume(Token_Class.R_Bracket, "Expected ']'", node);
            return node;
        }

        private ParseTreeNode ParseNewObj()
        {
            var node = new ParseTreeNode("NewObj");
            Consume(Token_Class.New, "Expected 'new'", node);
            Consume(Token_Class.Identifier, "Expected class name after 'new'", node);
            Consume(Token_Class.L_Paren, "Expected '('", node);
            node.AddChild(ParseArgs());
            Consume(Token_Class.R_Paren, "Expected ')'", node);
            return node;
        }

        private ParseTreeNode ParseArgs()
        {
            var node = new ParseTreeNode("Args");
            if (CanStartExpr())
            {
                node.AddChild(ParseExprList());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }

        private bool CanStartExpr()
        {
            return Check(Token_Class.MinusOp) || Check(Token_Class.IntegerConstant) ||
                   Check(Token_Class.FloatConstant) || Check(Token_Class.StringConstant) ||
                   Check(Token_Class.CharConstant) || Check(Token_Class.True) ||
                   Check(Token_Class.False) || Check(Token_Class.Null) ||
                   Check(Token_Class.Identifier) || Check(Token_Class.L_Paren) ||
                   Check(Token_Class.L_Bracket) || Check(Token_Class.New) ||
                   Check(Token_Class.Input);
        }

        private ParseTreeNode ParseExprList()
        {
            var node = new ParseTreeNode("ExprList");
            node.AddChild(ParseExpr());
            node.AddChild(ParseExprs());
            return node;
        }

        private ParseTreeNode ParseExprs()
        {
            var node = new ParseTreeNode("Exprs");
            if (Match(Token_Class.Comma))
            {
                node.AddToken(Previous());
                node.AddChild(ParseExpr());
                node.AddChild(ParseExprs());
            }
            else
            {
                node.AddChild(new ParseTreeNode("ε"));
            }
            return node;
        }
    }
}
