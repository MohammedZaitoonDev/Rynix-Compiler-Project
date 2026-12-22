using System;
using System.Collections.Generic;

namespace Rynix_Compiler
{
    public static class DataTypes
    {
        public const string Int = "Int";
        public const string Float = "Float";
        public const string String = "String";
        public const string Bool = "Bool";
        public const string Char = "Char";
        public const string Void = "Void";
        public const string Null = "Null";
        public const string Error = "Error";
    }

    public partial class SemanticAnalyzer
    {
        public SymbolTable symbolTable = new SymbolTable();

        private string currentScope = "Global";
        private int blockCounter = 0;
        private string? currentClassName = null;
        private string? currentFunctionReturnType = null;
        private int loopDepth = 0;

        public void StartSemanticAnalysis(ParseTreeNode? root)
        {
            symbolTable = new SymbolTable();
            currentScope = "Global";
            blockCounter = 0;
            currentClassName = null;
            currentFunctionReturnType = null;
            loopDepth = 0;

            if (root != null)
            {
                AnalyzeProgram(root);
            }
        }

        private void EnterScope(string scopeName)
        {
            currentScope = $"{currentScope}.{scopeName}";
        }

        private void ExitScope()
        {
            int lastDot = currentScope.LastIndexOf('.');
            if (lastDot != -1)
            {
                currentScope = currentScope.Substring(0, lastDot);
            }
        }

        private void ReportError(string message)
        {
            Errors.Error_List.Add($"Semantic Error: {message}");
        }

        private void AnalyzeProgram(ParseTreeNode node)
        {
            if (node.Children.Count == 0) return;

            var itemsNode = node.Children[0]; 
            foreach (var item in itemsNode.Children)
            {
                if (item.Name == "ε" || item.Children.Count == 0)
                    continue;

                var inner = item.Children[0]; 
                switch (inner.Name)
                {
                    case "ClassDecl":
                        AnalyzeClassDecl(inner);
                        break;
                    case "FunDecl":
                        AnalyzeFunDecl(inner);
                        break;
                    case "Statement":
                        AnalyzeStatement(inner);
                        break;
                }
            }
        }
        private void AnalyzeClassDecl(ParseTreeNode node)
        {
            if (node.Children.Count < 4 || node.Children[1].Token == null)
                return;

            string className = node.Children[1].Token.lex;

            if (symbolTable.ExistsInCurrentScope(className, currentScope))
            {
                ReportError($"Duplicate class declaration: '{className}' is already declared in scope '{currentScope}'.");
                return;
            }

            symbolTable.Add(new Symbol(className, className, SymbolKind.Class, currentScope));
            node.DataType = className;

            string? prevClass = currentClassName;
            currentClassName = className;
            EnterScope(className);

            var classBody = node.Children[3]; 
            if (classBody.Children.Count > 0)
            {
                var membersNode = classBody.Children[0];
                foreach (var member in membersNode.Children)
                {
                    if (member.Name == "ε" || member.Children.Count == 0)
                        continue;

                    var inner = member.Children[0];
                    switch (inner.Name)
                    {
                        case "VarDecl":
                        case "ValDecl":
                            AnalyzeVarOrValDecl(inner);
                            break;
                        case "FunDecl":
                            AnalyzeFunDecl(inner);
                            break;
                        case "Constructor":
                            AnalyzeConstructor(inner);
                            break;
                    }
                }
            }

            ExitScope();
            currentClassName = prevClass;
        }

        private void AnalyzeFunDecl(ParseTreeNode node)
        {
            if (node.Children.Count < 8 || node.Children[1].Token == null)
                return;

            string funcName = node.Children[1].Token.lex;
            string returnType = ResolveType(node.Children[6]);

            if (symbolTable.ExistsInCurrentScope(funcName, currentScope))
            {
                ReportError($"Duplicate function declaration: '{funcName}' is already declared in scope '{currentScope}'.");
                return;
            }

            var funcSymbol = new Symbol(funcName, returnType, SymbolKind.Function, currentScope);
            symbolTable.Add(funcSymbol);
            node.DataType = returnType;

            string? prevReturnType = currentFunctionReturnType;
            currentFunctionReturnType = returnType;
            EnterScope(funcName);

            AnalyzeParams(node.Children[3], funcSymbol);
            AnalyzeBlock(node.Children[7], createScope: false);

            ExitScope();
            currentFunctionReturnType = prevReturnType;
        }

        private void AnalyzeConstructor(ParseTreeNode node)
        {
            if (node.Children.Count < 5)
                return;

            if (currentClassName == null)
            {
                ReportError("Constructor 'init' can only be declared inside a class.");
                return;
            }

            if (symbolTable.ExistsInCurrentScope("init", currentScope))
            {
                ReportError($"Duplicate constructor 'init' in class '{currentClassName}'.");
                return;
            }

            var ctorSymbol = new Symbol("init", currentClassName, SymbolKind.Constructor, currentScope);
            symbolTable.Add(ctorSymbol);
            node.DataType = currentClassName;

            string? prevReturnType = currentFunctionReturnType;
            currentFunctionReturnType = DataTypes.Void;
            EnterScope("init");

            AnalyzeParams(node.Children[2], ctorSymbol);
            AnalyzeBlock(node.Children[4], createScope: false);

            ExitScope();
            currentFunctionReturnType = prevReturnType;
        }

        private void AnalyzeParams(ParseTreeNode paramsNode, Symbol ownerSymbol)
        {
            if (paramsNode.Children.Count == 0 || paramsNode.Children[0].Name == "ε")
                return;

            var paramList = paramsNode.Children[0]; 
            if (paramList.Children.Count < 2)
                return;

            AnalyzeSingleParam(paramList.Children[0], ownerSymbol);

            var parList = paramList.Children[1]; 
            while (parList.Children.Count >= 3 && parList.Children[0].Name != "ε")
            {
                AnalyzeSingleParam(parList.Children[1], ownerSymbol);
                parList = parList.Children[2];
            }
        }

        private void AnalyzeSingleParam(ParseTreeNode paramNode, Symbol ownerSymbol)
        {
            if (paramNode.Children.Count < 3 || paramNode.Children[0].Token == null)
                return;

            string paramName = paramNode.Children[0].Token.lex;
            string paramType = ResolveType(paramNode.Children[2]);

            if (paramType == DataTypes.Void)
            {
                ReportError($"Parameter '{paramName}' cannot have type 'Void'.");
                paramType = DataTypes.Error;
            }

            if (symbolTable.ExistsInCurrentScope(paramName, currentScope))
            {
                ReportError($"Duplicate parameter '{paramName}' in '{ownerSymbol.Name}'.");
                return;
            }

            symbolTable.Add(new Symbol(paramName, paramType, SymbolKind.Param, currentScope));
            ownerSymbol.ParamTypes?.Add(paramType);
            paramNode.DataType = paramType;
        }
        private string ResolveType(ParseTreeNode typeNode)
        {
            if (typeNode == null || typeNode.Children.Count == 0)
                return DataTypes.Error;

            var first = typeNode.Children[0];
            if (first.Token == null)
                return DataTypes.Error;

            if (first.Token.token_type == Token_Class.Array)
            {
                if (typeNode.Children.Count < 3)
                    return DataTypes.Error;

                string elementType = ResolveType(typeNode.Children[2]);
                if (elementType == DataTypes.Error)
                    return DataTypes.Error;

                string arrayType = $"Array<{elementType}>";
                typeNode.DataType = arrayType;
                return arrayType;
            }

            if (first.Token.token_type == Token_Class.Identifier)
            {
                string className = first.Token.lex;
                var sym = symbolTable.Lookup(className, currentScope);

                if (sym == null || sym.Kind != SymbolKind.Class)
                {
                    ReportError($"Undeclared class/type '{className}'.");
                    return DataTypes.Error;
                }

                typeNode.DataType = className;
                return className;
            }

            string typeName = first.Token.lex;
            typeNode.DataType = typeName;
            return typeName;
        }

        private void AnalyzeVarOrValDecl(ParseTreeNode node)
        {
            if (node.Children.Count < 3 || node.Children[1].Token == null)
                return;

            SymbolKind kind = node.Name == "ValDecl" ? SymbolKind.Val : SymbolKind.Var;
            string varName = node.Children[1].Token.lex;
            var declBody = node.Children[2];

            if (declBody.Children.Count < 2 || declBody.Children[0].Token == null)
                return;

            string finalType = DataTypes.Error;
            var firstBodyToken = declBody.Children[0].Token.token_type;

            if (firstBodyToken == Token_Class.Colon)
            {
                finalType = ResolveType(declBody.Children[1]);

                if (finalType == DataTypes.Void)
                {
                    ReportError($"Variable '{varName}' cannot have type 'Void'.");
                    finalType = DataTypes.Error;
                }

                if (declBody.Children.Count >= 3)
                {
                    var initVal = declBody.Children[2];
                    if (initVal.Children.Count >= 2 && initVal.Children[0].Name != "ε")
                    {
                        string exprType = EvaluateExpr(initVal.Children[1]);

                        if (finalType != DataTypes.Error && exprType != DataTypes.Error &&
                            !AreTypesCompatible(finalType, exprType))
                        {
                            ReportError($"Type mismatch in declaration of '{varName}': cannot assign '{exprType}' to '{finalType}'.");
                        }
                    }
                }
            }
            else if (firstBodyToken == Token_Class.AssignmentOp)
            {
                string exprType = EvaluateExpr(declBody.Children[1]);

                if (exprType == DataTypes.Void || exprType == DataTypes.Null || exprType == "Array<Empty>")
                {
                    ReportError($"Cannot infer type of '{varName}' from '{exprType}'.");
                    finalType = DataTypes.Error;
                }
                else
                {
                    finalType = exprType;
                }
            }

            if (symbolTable.ExistsInCurrentScope(varName, currentScope))
            {
                ReportError($"Duplicate declaration: '{varName}' is already declared in scope '{currentScope}'.");
                return;
            }

            symbolTable.Add(new Symbol(varName, finalType, kind, currentScope));
            node.DataType = finalType;
        }
        private void AnalyzeBlock(ParseTreeNode blockNode, bool createScope = true)
        {
            if (blockNode == null || blockNode.Children.Count < 2)
                return;

            if (createScope)
                EnterScope($"block_{++blockCounter}");

            var stmtList = blockNode.Children[1]; 
            if (stmtList.Children.Count > 0)
            {
                var stmts = stmtList.Children[0]; 
                foreach (var stmt in stmts.Children)
                {
                    if (stmt.Name == "ε")
                        continue;

                    AnalyzeStatement(stmt);
                }
            }

            if (createScope)
                ExitScope();
        }

        private void AnalyzeStatement(ParseTreeNode stmtNode)
        {
            if (stmtNode == null || stmtNode.Children.Count == 0)
                return;

            var inner = stmtNode.Children[0];
            switch (inner.Name)
            {
                case "VarDecl":
                case "ValDecl":
                    AnalyzeVarOrValDecl(inner);
                    break;
                case "AssignOrCall":
                    AnalyzeAssignOrCall(inner);
                    break;
                case "PrintStmt":
                    AnalyzePrintStmt(inner);
                    break;
                case "IfStmt":
                    AnalyzeIfStmt(inner);
                    break;
                case "WhileStmt":
                    AnalyzeWhileStmt(inner);
                    break;
                case "ForStmt":
                    AnalyzeForStmt(inner);
                    break;
                case "BreakStmt":
                case "ContinueStmt":
                    AnalyzeBreakOrContinue(inner);
                    break;
                case "ReturnStmt":
                    AnalyzeReturnStmt(inner);
                    break;
            }
        }

        private void AnalyzePrintStmt(ParseTreeNode node)
        {
            if (node.Children.Count < 3)
                return;

            string exprType = EvaluateExpr(node.Children[2]);
            if (exprType == DataTypes.Void)
            {
                ReportError("Cannot print an expression of type 'Void'.");
            }
        }

        private void AnalyzeIfStmt(ParseTreeNode node)
        {
            if (node.Children.Count < 4)
                return;

            string condType = EvaluateExpr(node.Children[1]);
            if (condType != DataTypes.Bool && condType != DataTypes.Error)
            {
                ReportError($"'if' condition must be of type 'Bool', but found '{condType}'.");
            }

            AnalyzeBlock(node.Children[2]);

            var elseNode = node.Children[3];
            if (elseNode.Children.Count >= 2 && elseNode.Children[0].Name != "ε")
            {
                AnalyzeBlock(elseNode.Children[1]);
            }
        }

        private void AnalyzeWhileStmt(ParseTreeNode node)
        {
            if (node.Children.Count < 3)
                return;

            string condType = EvaluateExpr(node.Children[1]);
            if (condType != DataTypes.Bool && condType != DataTypes.Error)
            {
                ReportError($"'while' condition must be of type 'Bool', but found '{condType}'.");
            }

            loopDepth++;
            AnalyzeBlock(node.Children[2]);
            loopDepth--;
        }

        private void AnalyzeForStmt(ParseTreeNode node)
        {
            if (node.Children.Count < 6 || node.Children[1].Token == null)
                return;

            string loopVar = node.Children[1].Token.lex;
            string startOrIterType = EvaluateExpr(node.Children[3]);
            var rangeNode = node.Children[4];

            string loopVarType = DataTypes.Error;
            bool hasRange = rangeNode.Children.Count >= 2 && rangeNode.Children[0].Name != "ε";

            if (hasRange)
            {
                string endType = EvaluateExpr(rangeNode.Children[1]);

                if (startOrIterType != DataTypes.Int && startOrIterType != DataTypes.Error)
                    ReportError($"Range start in 'for' loop must be 'Int', but found '{startOrIterType}'.");

                if (endType != DataTypes.Int && endType != DataTypes.Error)
                    ReportError($"Range end in 'for' loop must be 'Int', but found '{endType}'.");

                loopVarType = DataTypes.Int;
            }
            else
            {
                if (startOrIterType.StartsWith("Array<") && startOrIterType.EndsWith(">"))
                {
                    loopVarType = startOrIterType.Substring(6, startOrIterType.Length - 7);
                }
                else if (startOrIterType != DataTypes.Error)
                {
                    ReportError($"'for' loop target must be a Range or Array, but found '{startOrIterType}'.");
                }
            }

            EnterScope($"for_{++blockCounter}");
            symbolTable.Add(new Symbol(loopVar, loopVarType, SymbolKind.Val, currentScope));

            loopDepth++;
            AnalyzeBlock(node.Children[5], createScope: false);
            loopDepth--;

            ExitScope();
        }

        private void AnalyzeBreakOrContinue(ParseTreeNode node)
        {
            if (loopDepth == 0)
            {
                string keyword = node.Name == "BreakStmt" ? "break" : "continue";
                ReportError($"'{keyword}' statement can only be used inside a loop.");
            }
        }

        private void AnalyzeReturnStmt(ParseTreeNode node)
        {
            if (currentFunctionReturnType == null)
            {
                ReportError("'return' statement can only be used inside a function.");
                return;
            }

            if (node.Children.Count < 2)
            {
                if (currentFunctionReturnType != DataTypes.Void && currentFunctionReturnType != DataTypes.Error)
                    ReportError($"Function expects return value of type '{currentFunctionReturnType}', but found empty 'return'.");
                return;
            }

            string exprType = EvaluateExpr(node.Children[1]);

            if (currentFunctionReturnType == DataTypes.Void)
            {
                ReportError($"Cannot return a value of type '{exprType}' from a 'Void' function.");
                return;
            }

            if (exprType != DataTypes.Error && currentFunctionReturnType != DataTypes.Error &&
                !AreTypesCompatible(currentFunctionReturnType, exprType))
            {
                ReportError($"Return type mismatch: expected '{currentFunctionReturnType}', but found '{exprType}'.");
            }
        }

       // private string EvaluateExpr(ParseTreeNode exprNode) => DataTypes.Int;
       // private void AnalyzeAssignOrCall(ParseTreeNode node) { }
       // private bool AreTypesCompatible(string expectedType, string actualType) => expectedType == actualType;
    }
}