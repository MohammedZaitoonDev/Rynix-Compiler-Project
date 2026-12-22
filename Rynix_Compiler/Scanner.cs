using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using static System.Runtime.InteropServices.JavaScript.JSType;


public enum Token_Class
{
    // Reserved words
   // MainFunc,
    Var, Val, Fun, Class, Init,
    If, Else, While, For, In,
    Return, New, Print, Input,
    Break, Continue,
    True, False, Null,
    // Data types
    Int, Float, String, Bool, Char, Array, Void,

    // Operators
    AssignmentOp, EqualOp, NotEqualOp,
    LessThanOp, GreaterThanOp,
    LessThanOrEqualOp, GreaterThanOrEqualOp,
    PlusOp, MinusOp, MultiplyOp, DivideOp, ModulusOp,
    NotHelper,

    // Delimiters
    Dot, Range, Comma, Colon,
    L_Paren, R_Paren,
    L_Brace, R_Brace,
    L_Bracket, R_Bracket,

    // Identifiers and constants
    Identifier,
    IntegerConstant, FloatConstant,
    StringConstant, CharConstant
}

namespace Rynix_Compiler
{

    public class Token
    {
       public string lex;
       public Token_Class token_type;
    }

    public class Scanner
    {
        public List<Token> Tokens = new List<Token>();
        Dictionary<string, Token_Class> ReservedWords = new Dictionary<string, Token_Class>();
        Dictionary<string, Token_Class> Operators = new Dictionary<string, Token_Class>();

        public Scanner()
        {
           // ReservedWords.Add("main", Token_Class.MainFunc);
            ReservedWords.Add("var", Token_Class.Var);
            ReservedWords.Add("val", Token_Class.Val);
            ReservedWords.Add("fun", Token_Class.Fun);
            ReservedWords.Add("class", Token_Class.Class);
            ReservedWords.Add("init", Token_Class.Init);
            ReservedWords.Add("if", Token_Class.If);
            ReservedWords.Add("else", Token_Class.Else);
            ReservedWords.Add("while", Token_Class.While);
            ReservedWords.Add("for", Token_Class.For);
            ReservedWords.Add("in", Token_Class.In);
            ReservedWords.Add("return", Token_Class.Return);
            ReservedWords.Add("new", Token_Class.New);
            ReservedWords.Add("print", Token_Class.Print);
            ReservedWords.Add("input", Token_Class.Input);
            ReservedWords.Add("break", Token_Class.Break);
            ReservedWords.Add("continue", Token_Class.Continue);

            ReservedWords.Add("true", Token_Class.True);
            ReservedWords.Add("false", Token_Class.False);
            ReservedWords.Add("null", Token_Class.Null);

            ReservedWords.Add("Int", Token_Class.Int);
            ReservedWords.Add("Float", Token_Class.Float);
            ReservedWords.Add("String", Token_Class.String);
            ReservedWords.Add("Bool", Token_Class.Bool);
            ReservedWords.Add("Char", Token_Class.Char);
            ReservedWords.Add("Array", Token_Class.Array);
            ReservedWords.Add("Void", Token_Class.Void);

            Operators.Add("!", Token_Class.NotHelper);

            Operators.Add("=", Token_Class.AssignmentOp);
            Operators.Add("==", Token_Class.EqualOp);
            Operators.Add("!=", Token_Class.NotEqualOp);
            Operators.Add("<", Token_Class.LessThanOp);
            Operators.Add(">", Token_Class.GreaterThanOp);
            Operators.Add("<=", Token_Class.LessThanOrEqualOp);
            Operators.Add(">=", Token_Class.GreaterThanOrEqualOp);
            Operators.Add("+", Token_Class.PlusOp);
            Operators.Add("-", Token_Class.MinusOp);
            Operators.Add("*", Token_Class.MultiplyOp);
            Operators.Add("/", Token_Class.DivideOp);
            Operators.Add("%", Token_Class.ModulusOp);

            Operators.Add(".", Token_Class.Dot);
            Operators.Add("..", Token_Class.Range);
            Operators.Add(",", Token_Class.Comma);
            Operators.Add(":", Token_Class.Colon);

            Operators.Add("(", Token_Class.L_Paren);
            Operators.Add(")", Token_Class.R_Paren);
            Operators.Add("[", Token_Class.L_Bracket);
            Operators.Add("]", Token_Class.R_Bracket);
            Operators.Add("{", Token_Class.L_Brace);
            Operators.Add("}", Token_Class.R_Brace);
        }

        bool newLine(char c)
        {
            return c == '\n' || c == '\r'; // '\r' Carriage return
        }

        public void StartScanning(string SourceCode)
        {
            Tokens.Clear();
            Errors.Error_List.Clear();

            for (int i = 0; i < SourceCode.Length; i++)
            {
                int j = i;
                char CurrentChar = SourceCode[i];
                string CurrentLexeme = CurrentChar.ToString();


            // 1. SKIP WHITESPACES, and COMMENTS

                // skip whitespaces
                if (Regex.IsMatch(CurrentLexeme, @"\s"))           
                    continue;

                // skip comments
                if (CurrentChar == '/' && i + 1 < SourceCode.Length)
                {
                    // single line
                    if (SourceCode[i + 1] == '/')
                    {
                        j = i + 2;

                        while (j < SourceCode.Length && !newLine(SourceCode[j]))
                        {
                            j++;
                        }

                        i = j - 1;
                        continue;
                    }

                    // multi line comment: /* ... */
                    if (SourceCode[i + 1] == '*')
                    {
                        int commentStart = i;

                        int closingIndex = SourceCode.IndexOf("*/", i + 2, StringComparison.Ordinal);
                        if (closingIndex == -1)
                        {
                            Errors.Error_List.Add($"Unterminated block comment at index {commentStart}.");
                            break;
                        }

                        i = closingIndex + 1;
                        continue;
                    }
                }

            // 2. Process strings, character literals, and operators

                //Is it a String and character literals
                if (CurrentChar == '"' || CurrentChar == '\'')
                {
                    j++;

                    while (j < SourceCode.Length && (SourceCode[j] != CurrentChar && !newLine(SourceCode[j])) )
                    {
                        j++;
                    }

                    // Include the closing quote in the lexeme
                    if (j < SourceCode.Length && SourceCode[j] == CurrentChar)
                    {
                        j++;
                    }
                }

                //Is it an operator?
                else if(Operators.ContainsKey(CurrentLexeme))
                {
                    j++;
                    if (j < SourceCode.Length && Operators.ContainsKey(SourceCode.Substring(i, 2))) // check if the lexeme also includes the next character
                    {
                        j++;
                    }
                }

                // 3. Numbers: allow single '.' for floats, stop before '..' for ranges
                else if (char.IsDigit(CurrentChar))
                {
                    j++;
                    while (j < SourceCode.Length &&
                           !char.IsWhiteSpace(SourceCode[j]) &&
                           (!Operators.ContainsKey(SourceCode[j].ToString()) ||
                            (SourceCode[j] == '.' && !(j + 1 < SourceCode.Length && SourceCode[j + 1] == '.'))))
                    {
                        j++;
                    }
                }
                // 4. Identifiers / keywords: stop at any operator including '.'
                else
                {
                    j++;
                    while (j < SourceCode.Length &&
                           !char.IsWhiteSpace(SourceCode[j]) &&
                           !Operators.ContainsKey(SourceCode[j].ToString()))
                    {
                        j++;
                    }
                }

                CurrentLexeme = SourceCode.Substring(i, j - i);
                FindTokenClass(CurrentLexeme);
                i = j - 1; // because the loop starts with i++, we need to set i to j - 1 to continue from the correct position

                Rynix_Compiler.TokenStream = Tokens;
            }
        }

        void AddToken(string Lex, Token_Class TC)
        {
            Token Tok = new Token();
            Tok.lex = Lex;
            Tok.token_type = TC;

            Tokens.Add(Tok);
        }

        void FindTokenClass(string Lex)
        {
            Token_Class TC;

            //Is it a reserved word?
            if (ReservedWords.TryGetValue(Lex, out TC))
            {
                AddToken(Lex, TC);
                return;
            }

            //Is it an identifier?
            if (Regex.IsMatch(Lex, @"^[A-Za-z_][A-Za-z0-9_]*$"))
            {
                AddToken(Lex, Token_Class.Identifier);
                return;
            }

            //Is it an operator?
            if (Operators.TryGetValue(Lex, out TC))
            {
                AddToken(Lex, TC);
                return;
            }

            // Integer constants
            if (Regex.IsMatch(Lex, @"^[0-9]+$"))
            {
                AddToken(Lex, Token_Class.IntegerConstant);
                return;
            }

            // Floating point constants
            if (Regex.IsMatch(Lex, @"^[0-9]+\.[0-9]+$"))
            {
                AddToken(Lex, Token_Class.FloatConstant);
                return;
            }

            // String constants
            if (Lex.Length >= 2 &&Lex[0] == '"' && Lex[Lex.Length - 1] == '"')
            {
                AddToken(Lex, Token_Class.StringConstant);
                return;
            }

            // Character constants must contain exactly one character
            if (Lex.Length == 3 && Lex[0] == '\'' && Lex[Lex.Length - 1] == '\'')
            {

                AddToken(Lex, Token_Class.CharConstant);
                return;
            }

            /* scanner lexical errors:
                    unknown characters, 
                    malformed numeric constants, 
                    unclosed strings,
                    unclosed comments
            */
            Errors.Error_List.Add($"Unrecognized lexeme '{Lex}'.");
        }
    }
}
