using System;
using System.Collections.Generic;

namespace Rynix_Compiler
{
    public static class Rynix_Compiler
    {
        public static Scanner Rynix_Scanner = new Scanner();
        public static List<Token> TokenStream = new List<Token>();

        public static Parser? Rynix_Parser;
        public static ParseTreeNode? treeroot;

        public static SemanticAnalyzer Rynix_Semantic = new SemanticAnalyzer();
        public static SymbolTable symbolTable = new SymbolTable();

        public static void Start_Compiling(string SourceCode)
        {
            Rynix_Scanner.StartScanning(SourceCode);
            TokenStream = Rynix_Scanner.Tokens;

            Rynix_Parser = new Parser(TokenStream);
            treeroot = Rynix_Parser.ParseProgram();

            Rynix_Semantic.StartSemanticAnalysis(treeroot);
            symbolTable = Rynix_Semantic.symbolTable;
        }
    }
}