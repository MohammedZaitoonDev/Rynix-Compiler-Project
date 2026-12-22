using System;
using System.Collections.Generic;

namespace Rynix_Compiler
{
    public partial class SemanticAnalyzer
    {
        private bool AreTypesCompatible(string expectedType, string actualType)
        {
            if (expectedType == DataTypes.Error || actualType == DataTypes.Error)
                return true;

            if (expectedType == actualType)
                return true;

            if (expectedType == DataTypes.Float && actualType == DataTypes.Int)
                return true;

            
            if (actualType == "Array<Empty>" && expectedType.StartsWith("Array<"))
                return true;

            
            if (actualType == DataTypes.Null)
            {
                bool isPrimitive = expectedType == DataTypes.Int   ||
                                   expectedType == DataTypes.Float ||
                                   expectedType == DataTypes.Bool  ||
                                   expectedType == DataTypes.Char  ||
                                   expectedType == DataTypes.Void;
                return !isPrimitive;
            }

            return false;
        } 

        private bool IsNumeric(string type)
        {
            return type == DataTypes.Int || type == DataTypes.Float;
        }

        private List<ParseTreeNode> ExtractArgs(ParseTreeNode argsNode)
        {
            var result = new List<ParseTreeNode>();

            if (argsNode == null || argsNode.Children.Count == 0 || argsNode.Children[0].Name == "ε")
                return result;

            var exprList = argsNode.Children[0];
            if (exprList.Children.Count < 2)
                return result;

            result.Add(exprList.Children[0]);

            var exprs = exprList.Children[1]; 
            while (exprs.Children.Count >= 3 && exprs.Children[0].Name != "ε")
            {
                result.Add(exprs.Children[1]);
                exprs = exprs.Children[2];
            }

            return result;
        }

        private string EvaluateExpr(ParseTreeNode exprNode)
        {
            if (exprNode == null || exprNode.Children.Count == 0)
                return DataTypes.Error;

            string leftType = EvaluateAddExpr(exprNode.Children[0]); 

            if (exprNode.Children.Count > 1)
            {
                var compareNode = exprNode.Children[1]; 
                if (compareNode.Children.Count >= 2 && compareNode.Children[0].Name != "ε")
                {
                    var relOpNode = compareNode.Children[0];
                    var relOpToken = relOpNode.Children.Count > 0 ? relOpNode.Children[0].Token : null;
                    string rightType = EvaluateAddExpr(compareNode.Children[1]);

                    if (relOpToken == null || leftType == DataTypes.Error || rightType == DataTypes.Error)
                    {
                        exprNode.DataType = DataTypes.Error;
                        return DataTypes.Error;
                    }

                    if (relOpToken.token_type == Token_Class.EqualOp || // ==
                        relOpToken.token_type == Token_Class.NotEqualOp) //  ! =
                    {
                        bool valid = leftType != DataTypes.Void &&
                                     rightType != DataTypes.Void &&
                                     (AreTypesCompatible(leftType, rightType) || AreTypesCompatible(rightType, leftType));
                        if (!valid)
                        {
                            ReportError($"Cannot compare '{leftType}' and '{rightType}' using '{relOpToken.lex}'.");
                            exprNode.DataType = DataTypes.Error;
                            return DataTypes.Error;
                        }
                    }
                    else
                    {
                        if (!IsNumeric(leftType) || !IsNumeric(rightType))
                        {
                            ReportError($"Operator '{relOpToken.lex}' requires numeric operands, got '{leftType}' and '{rightType}'.");
                            exprNode.DataType = DataTypes.Error;
                            return DataTypes.Error;
                        }
                    }

                    exprNode.DataType = DataTypes.Bool;
                    return DataTypes.Bool;  
                }
            }

            exprNode.DataType = leftType; //data type of the expression before the compare op
            return leftType;
        }
        
        private string EvaluateAddExpr(ParseTreeNode addExprNode)
        {
            if (addExprNode == null || addExprNode.Children.Count == 0)
                return DataTypes.Error;

            string currentType = EvaluateMulExpr(addExprNode.Children[0]);

            if (addExprNode.Children.Count > 1)
            {
                var addNode = addExprNode.Children[1]; 
                while (addNode.Children.Count >= 3 && addNode.Children[0].Name != "ε")
                {
                    var opToken = addNode.Children[0].Token;
                    string rightType = EvaluateMulExpr(addNode.Children[1]);

                    if (opToken == null || currentType == DataTypes.Error || rightType == DataTypes.Error)
                    {
                        currentType = DataTypes.Error;
                    }
                    else if (opToken.token_type == Token_Class.PlusOp)
                    {
                        if (currentType == DataTypes.String && rightType == DataTypes.String)
                            currentType = DataTypes.String;
                        else if (IsNumeric(currentType) && IsNumeric(rightType))
                            currentType = (currentType == DataTypes.Float || rightType == DataTypes.Float)
                                ? DataTypes.Float : DataTypes.Int; //if at least one float assign float if not then int
                        else
                        {
                            ReportError($"Cannot apply '+' to '{currentType}' and '{rightType}'.");
                            currentType = DataTypes.Error;
                        }
                    }
                    else //if '-'
                    {
                        if (IsNumeric(currentType) && IsNumeric(rightType))
                            currentType = (currentType == DataTypes.Float || rightType == DataTypes.Float)
                                ? DataTypes.Float : DataTypes.Int;
                        else
                        {
                            ReportError($"Cannot apply '-' to '{currentType}' and '{rightType}'.");
                            currentType = DataTypes.Error;
                        }
                    }

                    addNode.DataType = currentType;
                    addNode = addNode.Children[2]; //deepens in the parse tree
                }
            }

            addExprNode.DataType = currentType;
            return currentType;  
        }

        private string EvaluateMulExpr(ParseTreeNode mulExprNode)
        {
            if (mulExprNode == null || mulExprNode.Children.Count == 0)
                return DataTypes.Error;

            string currentType = EvaluateUnaryExpr(mulExprNode.Children[0]);

            if (mulExprNode.Children.Count > 1)
            {
                var mulNode = mulExprNode.Children[1]; 
                while (mulNode.Children.Count >= 3 && mulNode.Children[0].Name != "ε")
                {
                    var opToken = mulNode.Children[0].Token;
                    string rightType = EvaluateUnaryExpr(mulNode.Children[1]);

                    if (opToken == null || currentType == DataTypes.Error || rightType == DataTypes.Error)
                    {
                        currentType = DataTypes.Error;
                    }
                    else if (opToken.token_type == Token_Class.ModulusOp)
                    {
                        if (currentType == DataTypes.Int && rightType == DataTypes.Int)
                            currentType = DataTypes.Int;
                        else
                        {
                            ReportError($"Operator '%' requires Int operands, got '{currentType}' and '{rightType}'.");
                            currentType = DataTypes.Error;
                        }
                    }
                    else // if (* or /)
                    {
                        if (IsNumeric(currentType) && IsNumeric(rightType))
                            currentType = (currentType == DataTypes.Float || rightType == DataTypes.Float)
                                ? DataTypes.Float : DataTypes.Int;
                        else
                        {
                            ReportError($"Cannot apply '{opToken.lex}' to '{currentType}' and '{rightType}'.");
                            currentType = DataTypes.Error;
                        }
                    }

                    mulNode.DataType = currentType;
                    mulNode = mulNode.Children[2];
                }
            }

            mulExprNode.DataType = currentType;
            return currentType;
        }

        private string EvaluateUnaryExpr(ParseTreeNode unaryNode)
        {
            if (unaryNode == null || unaryNode.Children.Count == 0)
                return DataTypes.Error;

            if (unaryNode.Children.Count == 2 && unaryNode.Children[0].Token?.token_type == Token_Class.MinusOp)
            {
                string operandType = EvaluateUnaryExpr(unaryNode.Children[1]); //works if --5

                if (operandType == DataTypes.Error)
                {
                    unaryNode.DataType = DataTypes.Error;
                    return DataTypes.Error;
                }

                if (!IsNumeric(operandType))
                {
                    ReportError($"Unary '-' requires a numeric operand, got '{operandType}'.");
                    unaryNode.DataType = DataTypes.Error;
                    return DataTypes.Error;
                }

                unaryNode.DataType = operandType;
                return operandType;
            }

            string resultType = EvaluatePostfixExpr(unaryNode.Children[0]);
            unaryNode.DataType = resultType;
            return resultType;
        }

        private struct EvalResult
        {
            public string Type;
            public Symbol? Symbol;
            public bool IsLValue;
            public bool IsMutable;
            public bool EndedWithCall;

            public static EvalResult Error() => new EvalResult
            {
                Type = DataTypes.Error,
                Symbol = null,
                IsLValue = false,
                IsMutable = false,
                EndedWithCall = false
            };

            public static EvalResult Value(string type) => new EvalResult
            {
                Type = type,
                Symbol = null,
                IsLValue = false,
                IsMutable = false,
                EndedWithCall = false
            };
        }

        private EvalResult LookupIdentifier(string name)
        {
            var sym = symbolTable.Lookup(name, currentScope);
            if (sym == null)
            {
                ReportError($"Undeclared identifier '{name}'.");
                return EvalResult.Error();
            }

            if (sym.Kind == SymbolKind.Class) // it is a class name without using new
            {
                ReportError($"Class '{name}' cannot be used as a value.");
                return EvalResult.Error();
            }

            if (sym.Kind == SymbolKind.Constructor) //it is a constructor with init() only
            {
                ReportError($"Constructor 'init' cannot be called directly; use 'new {sym.Type}()'."); // you can't call it without 'new'
                return EvalResult.Error();
            }

            bool isAssignable =
                                sym.Kind == SymbolKind.Var ||
                                sym.Kind == SymbolKind.Val ||
                                sym.Kind == SymbolKind.Param; 

            return new EvalResult
            {
                Type = sym.Type,
                Symbol = sym,
                IsLValue = isAssignable,
                IsMutable = sym.IsMutable, //if Kind is Var
                EndedWithCall = false
            };
        }

        private void ValidateArguments(Symbol targetSymbol, List<ParseTreeNode> argNodes, string targetDescription)
        {
            var expectedParams = targetSymbol.ParamTypes ?? new List<string>(); 

            var actualTypes = new List<string>();
            foreach (var argNode in argNodes)
            {
                actualTypes.Add(EvaluateExpr(argNode));
            }

            if (actualTypes.Count != expectedParams.Count)
            {
                ReportError($"Argument count mismatch in {targetDescription}: expected {expectedParams.Count}, got {actualTypes.Count}.");
                return;
            }

            for (int i = 0; i < expectedParams.Count; i++)
            {
                if (!AreTypesCompatible(expectedParams[i], actualTypes[i]))
                {
                    ReportError($"Argument {i + 1} type mismatch in {targetDescription}: expected '{expectedParams[i]}', got '{actualTypes[i]}'.");
                }
            }
        }

        private string EvaluatePostfixExpr(ParseTreeNode postfixExprNode)
        {
            if (postfixExprNode == null || postfixExprNode.Children.Count == 0)
                return DataTypes.Error;

            EvalResult result = EvaluatePrimary(postfixExprNode.Children[0]);

            if (postfixExprNode.Children.Count > 1)
            {
                result = EvaluatePostfixChain(result, postfixExprNode.Children[1]);
            }

            if (result.Type != DataTypes.Error && result.Symbol != null && result.Symbol.Kind == SymbolKind.Function) //using add() without ()
            {
                ReportError($"Function '{result.Symbol.Name}' must be called with '()'.");
                postfixExprNode.DataType = DataTypes.Error;
                return DataTypes.Error;
            }

            postfixExprNode.DataType = result.Type; //Annotated Parse Tree
            return result.Type;
        }
        
        private EvalResult EvaluatePrimary(ParseTreeNode primaryNode)
        {
            if (primaryNode == null || primaryNode.Children.Count == 0)
                return EvalResult.Error();

            var first = primaryNode.Children[0];
            EvalResult result;

            if (first.Name == "ArrayLit")
            {
                result = EvalResult.Value(EvaluateArrayLit(first));
            }
           
            else if (first.Name == "NewObj")
            {
                result = EvalResult.Value(EvaluateNewObj(first));
            }
           
            else if (first.Token != null)
            {
                switch (first.Token.token_type)
                {
                    case Token_Class.IntegerConstant:
                        result = EvalResult.Value(DataTypes.Int);
                        break;
                    case Token_Class.FloatConstant:
                        result = EvalResult.Value(DataTypes.Float);
                        break;
                    case Token_Class.StringConstant:
                        result = EvalResult.Value(DataTypes.String);
                        break;
                    case Token_Class.CharConstant:
                        result = EvalResult.Value(DataTypes.Char);
                        break;
                    case Token_Class.True:
                    case Token_Class.False:
                        result = EvalResult.Value(DataTypes.Bool);
                        break;
                    case Token_Class.Null:
                        result = EvalResult.Value(DataTypes.Null);
                        break;
                    case Token_Class.Input:
                        result = EvalResult.Value(DataTypes.String);
                        break;
                    case Token_Class.Identifier:
                        result = LookupIdentifier(first.Token.lex);
                        break;
                    case Token_Class.L_Paren: // (Expr)
                        string innerType = primaryNode.Children.Count > 1
                            ? EvaluateExpr(primaryNode.Children[1])
                            : DataTypes.Error;
                        result = EvalResult.Value(innerType);
                        break;
                    default:
                        result = EvalResult.Error();
                        break;
                }
            }
            else
            {
                result = EvalResult.Error();
            }

            primaryNode.DataType = result.Type;
            return result;
        }

        private string EvaluateArrayLit(ParseTreeNode arrayLitNode)
        {
            if (arrayLitNode.Children.Count < 2)
                return DataTypes.Error;

            var args = ExtractArgs(arrayLitNode.Children[1]);

            if (args.Count == 0)
            {
                arrayLitNode.DataType = "Array<Empty>";
                return "Array<Empty>";
            }

            string? elementType = null;
            bool hasError = false;

            foreach (var elemNode in args)
            {
                string t = EvaluateExpr(elemNode);

                if (t == DataTypes.Error)
                {
                    hasError = true;
                    continue;
                }

                if (t == DataTypes.Void)
                {
                    ReportError("Array elements cannot be of type 'Void'.");
                    hasError = true;
                    continue;
                }

                if (elementType == null) //if first element (giving an initially datatype)
                {
                    elementType = t;
                }
                else if (elementType == DataTypes.Int && t == DataTypes.Float)
                {
                    elementType = DataTypes.Float; //Promoted to float
                }
                else if (elementType == DataTypes.Null && AreTypesCompatible(t, DataTypes.Null))
                {
                    elementType = t; //Promoted to type compatible with Nulls -> sring
                }
                else if (elementType == "Array<Empty>" && t.StartsWith("Array<"))
                {
                    elementType = t; 
                }
                else if (!AreTypesCompatible(elementType, t))
                {
                    ReportError($"Inconsistent element types in array literal: expected '{elementType}', got '{t}'.");
                    hasError = true;
                }
            }

            if (hasError || elementType == null)
            {
                arrayLitNode.DataType = DataTypes.Error; //Annotated Parse Tree
                return DataTypes.Error;
            }

            string arrayType = $"Array<{elementType}>";
            arrayLitNode.DataType = arrayType;
            return arrayType;
        }

        private string EvaluateNewObj(ParseTreeNode newObjNode)
        {
            if (newObjNode.Children.Count < 4 || newObjNode.Children[1].Token == null)
                return DataTypes.Error;

            string className = newObjNode.Children[1].Token.lex;
            var args = ExtractArgs(newObjNode.Children[3]);

            var classSym = symbolTable.Lookup(className, currentScope);
            if (classSym == null || classSym.Kind != SymbolKind.Class)
            {
                ReportError($"Undeclared class '{className}'.");
                foreach (var arg in args) 
                    EvaluateExpr(arg);
                newObjNode.DataType = DataTypes.Error;
                return DataTypes.Error;
            }

            var ctor = symbolTable.LookupMember(className, "init");
            if (ctor != null && ctor.Kind == SymbolKind.Constructor)
            {
                ValidateArguments(ctor, args, $"constructor of '{className}'");
            }
            else if (args.Count > 0)
            {
                foreach (var arg in args)
                    EvaluateExpr(arg);
                ReportError($"Class '{className}' has no constructor taking {args.Count} argument(s).");
            }

            newObjNode.DataType = className;
            return className;
        }
       
        private EvalResult EvaluatePostfixChain(EvalResult current, ParseTreeNode? postfixNode)
        {
            while (postfixNode != null && postfixNode.Children.Count > 0 && postfixNode.Children[0].Name != "ε")
            {
                var firstToken = postfixNode.Children[0].Token;
                if (firstToken == null)
                    break;

                if (firstToken.token_type == Token_Class.L_Paren)  //Case 1:if (...)
                {
                    var args = postfixNode.Children.Count > 1 ? ExtractArgs(postfixNode.Children[1]) : new List<ParseTreeNode>();

                    if (current.Type == DataTypes.Error) 
                    {
                        foreach (var arg in args)
                            EvaluateExpr(arg);
                        current = EvalResult.Error();
                        current.EndedWithCall = true;
                    }
                    else if (current.Symbol == null || current.Symbol.Kind != SymbolKind.Function) 
                    {
                        foreach (var arg in args)
                            EvaluateExpr(arg);
                        ReportError($"Cannot call non-function of type '{current.Type}'.");
                        current = EvalResult.Error();
                    }
                    else
                    {
                        ValidateArguments(current.Symbol, args, $"function '{current.Symbol.Name}'");
                        current = new EvalResult
                        {
                            Type = current.Symbol.Type,
                            Symbol = null,
                            IsLValue = false,
                            IsMutable = false,
                            EndedWithCall = true
                        };
                    }
                }
                
                else if (firstToken.token_type == Token_Class.L_Bracket) //Case 2: if [...]
                {
                    string indexType = postfixNode.Children.Count > 1 ? EvaluateExpr(postfixNode.Children[1]) :  DataTypes.Error;

                    if (indexType != DataTypes.Int && indexType != DataTypes.Error) //index has to be INT
                    {
                        ReportError($"Array index must be 'Int', got '{indexType}'.");
                    }

                    if (current.Type == DataTypes.Error)
                    {
                        current = EvalResult.Error();
                    }
                    else if (current.Symbol != null && current.Symbol.Kind == SymbolKind.Function)
                    {
                        ReportError($"Cannot index function '{current.Symbol.Name}' without calling it.");
                        current = EvalResult.Error();
                    }
                    else if (current.Type == "Array<Empty>")
                    {
                        ReportError("Cannot index an empty array literal.");
                        current = EvalResult.Error();
                    }
                    else if (current.Type.StartsWith("Array<") && current.Type.EndsWith(">"))
                    {
                        string elemType = current.Type.Substring(6, current.Type.Length - 7); //to extract the array type only
                        current = new EvalResult
                        {
                            Type = elemType,
                            Symbol = null,
                            IsLValue = true,
                            IsMutable = true,
                            EndedWithCall = false
                        };
                    }
                    else
                    {
                        ReportError($"Cannot index non-array type '{current.Type}'.");
                        current = EvalResult.Error();
                    }
                }
             
                else if (firstToken.token_type == Token_Class.Dot) //Case 3 : if .member
                {
                    if (postfixNode.Children.Count < 2 || postfixNode.Children[1].Token == null)
                        break;

                    string memberName = postfixNode.Children[1].Token.lex;

                    if (current.Type == DataTypes.Error)
                    {
                        current = EvalResult.Error();
                    }
                    else if (current.Symbol != null && current.Symbol.Kind == SymbolKind.Function) //accessing member without calling fucntion
                    {
                        ReportError($"Cannot access member '{memberName}' on function '{current.Symbol.Name}' without calling it.");
                        current = EvalResult.Error();
                    }
                    else
                    {
                        var classSym = symbolTable.Lookup(current.Type, "Global");
                        if (classSym == null || classSym.Kind != SymbolKind.Class) // if current is not a known class
                        {
                            ReportError($"Cannot access member '{memberName}' on non-class type '{current.Type}'.");
                            current = EvalResult.Error();
                        }
                        else
                        {
                            var memberSym = symbolTable.LookupMember(current.Type, memberName);
                            if (memberSym == null)
                            {
                                ReportError($"Class '{current.Type}' does not contain a member named '{memberName}'.");
                                current = EvalResult.Error();
                            }
                            else if (memberSym.Kind == SymbolKind.Constructor)
                            {
                                ReportError($"Cannot access constructor 'init' directly on an instance of '{current.Type}'.");
                                current = EvalResult.Error();
                            }
                            else
                            {
                                bool isField = memberSym.Kind == SymbolKind.Var || memberSym.Kind == SymbolKind.Val;
                                current = new EvalResult
                                {
                                    Type = memberSym.Type,
                                    Symbol = memberSym,
                                    IsLValue = isField,
                                    IsMutable = memberSym.IsMutable,
                                    EndedWithCall = false
                                };
                            }
                        }
                    }
                }

                postfixNode.DataType = current.Type;

                var lastChild = postfixNode.Children[postfixNode.Children.Count - 1];
                postfixNode = lastChild.Name == "Postfix" ? lastChild : null;
            }

            return current;
        }
       
        private void AnalyzeAssignOrCall(ParseTreeNode node)
        {
            if (node == null || node.Children.Count < 3 || node.Children[0].Token == null)
                return;

         
            string identName = node.Children[0].Token.lex;
            EvalResult target = LookupIdentifier(identName);
            node.Children[0].DataType = target.Type;

            target = EvaluatePostfixChain(target, node.Children[1]);
           
            var assignNode = node.Children[2];
            bool hasAssignment = assignNode.Children.Count >= 2 && assignNode.Children[0].Name != "ε";

            if (hasAssignment)
            {
                string rhsType = EvaluateExpr(assignNode.Children[1]); //We Evaluate the RHS of the assignment op

                if (target.Type == DataTypes.Error)
                {
                    node.DataType = DataTypes.Error;
                    return;
                }

                if (!target.IsLValue)
                {
                    ReportError($"Invalid assignment target: cannot assign a value to '{identName}'.");
                    node.DataType = DataTypes.Error;
                    return;
                }

                if (!target.IsMutable)
                {
                    string kindName = target.Symbol != null ? target.Symbol.Kind.ToString().ToLower() : "target";
                    string symName = target.Symbol != null ? target.Symbol.Name : identName;
                    ReportError($"Cannot reassign immutable {kindName} '{symName}'.");
                    node.DataType = DataTypes.Error;
                    return;
                }

                if (!AreTypesCompatible(target.Type, rhsType))
                {
                    ReportError($"Type mismatch in assignment: cannot assign '{rhsType}' to '{target.Type}'.");
                    node.DataType = DataTypes.Error;
                    return;
                }

                node.DataType = target.Type; //passes the 4 obstacles
            }
            else
            {

                if (target.Type == DataTypes.Error)
                {
                    node.DataType = DataTypes.Error;
                    return;
                }

                if (!target.EndedWithCall)
                {
                    if (target.Symbol != null && target.Symbol.Kind == SymbolKind.Function)
                        ReportError($"Function '{target.Symbol.Name}' must be called with '()'.");
                    else
                        ReportError($"Invalid statement: '{identName}' must be an assignment or a function call.");

                    node.DataType = DataTypes.Error;
                    return;
                }

                node.DataType = target.Type; 
            }
        }
    
    }
}
