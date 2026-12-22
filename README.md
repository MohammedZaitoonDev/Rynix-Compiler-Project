Rynix Compiler

A 3-phase front-end compiler and interactive visualizer for the Rynix programming language, built with C#, .NET, and Windows Forms.

Rynix is a statically typed, object-oriented language featuring Kotlin-inspired syntax (var/val, fun, class, init, ranges, and typed arrays). The application compiles Rynix source code through lexical, syntactic, and semantic analysis and displays the Token Stream, Annotated Parse Tree, Symbol Table, and Error List side by side.

Features

1. Lexical Analysis (Scanner.cs)

Tokenizes keywords, data types (Int, Float, String, Bool, Char, Array, Void), operators, delimiters, range operators (..), and literals.

Supports single-line (//) and multi-line (/* ... */) comments.

Detects and reports lexical errors such as unrecognized lexemes and unterminated block comments.

2. Syntax Analysis (Parser.cs)

Recursive descent parser that constructs a complete ParseTreeNode hierarchy.

Supports classes, constructors (init), functions, mutable/immutable declarations (var/val) with explicit types or type inference, control flow (if/else, while, for ... in), array literals, object instantiation (new), and chained postfix expressions (calls, indexing, member access).

Includes basic synchronization recovery to continue reporting syntax errors without getting stuck.

3. Semantic Analysis & Symbol Table (SemanticAnalyzer.*.cs, SymbolTable.cs)

Hierarchical Scoped Symbol Table: Tracks symbols (Var, Val, Param, Function, Class, Constructor) across nested scopes (Global, classes, functions, loops, and blocks) with upward scope lookup and class member resolution.

Type Checking & Inference: Validates type compatibility, numeric promotion (Int to Float), Array<T> element consistency, null rules for reference types, and function/constructor argument counts and types.

Language Rules Enforcement: Prevents reassignment to immutable val declarations and parameters, validates L-values, checks break/continue loop context, and verifies function return types.

Annotated Parse Tree: Attaches resolved DataType labels directly to parse tree nodes for visual inspection.

4. Interactive WinForms UI (Form1.cs)

Live code editor with Compile and Clear actions.

Dedicated panels for Tokens, Annotated Parse Tree, Symbol Table, and Diagnostics/Errors.

Sample Rynix Code

class Calculator {
    var factor: Int = 2

    init(f: Int) {
        factor = f
    }

    fun multiply(x: Int): Int {
        return x * factor
    }
}

val calc = new Calculator(3)
var total: Int = 0

for i in 1..5 {
    total = total + calc.multiply(i)
}

print(total)

Project Structure

Rynix_Compiler/
├── Program.cs                          # Application entry point
├── Form1.cs / Form1.Designer.cs        # WinForms UI (Editor, Tokens, Parse Tree, Symbol Table, Errors)
├── Rynix_Compiler.cs                   # Compiler pipeline orchestrator (Scanner -> Parser -> Semantic)
├── Scanner.cs                          # Phase 1: Lexical analyzer & Token_Class definitions
├── Parser.cs                           # Phase 2: Recursive descent parser & ParseTreeNode
├── SemanticAnalyzer.Declarations.cs    # Phase 3: Scopes, classes, functions, statements
├── SemanticAnalyzer.Expressions.cs     # Phase 3: Type checking, expressions, postfix chains
├── SymbolTable.cs                      # Hierarchical scoped symbol table
└── Errors.cs                           # Centralized error list

Getting Started

Prerequisites

.NET SDK (Windows)

Visual Studio 2022 (with .NET desktop development workload)

Run Locally

Clone the repository:

git clone https://github.com/MohammedZaitoonDev/Rynix-Compiler-Project.git

Open the .sln file in Visual Studio.

Press F5 (or click Start) to build and launch the Rynix Compiler UI.

Paste a Rynix snippet into the Rynix Code box and click Compile !.
