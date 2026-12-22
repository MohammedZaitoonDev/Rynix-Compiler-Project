# Rynix Compiler

A 3-phase front-end compiler and interactive visualizer for the **Rynix** programming language, built with **C#**, **.NET**, and **Windows Forms (WinForms)**. It implements lexical analysis, recursive descent parsing, and semantic analysis with a hierarchical scoped symbol table and real-time GUI inspection.

---

## Compiler Pipeline & Features

### 1. Lexical Analysis (`Scanner.cs`)
- Scans Rynix source code into a stream of typed tokens (`Token_Class`).
- Supports keywords (`var`, `val`, `fun`, `class`, `init`, `if`, `else`, `while`, `for`, `in`, `return`, `new`, `print`, `input`, `break`, `continue`), built-in types (`Int`, `Float`, `String`, `Bool`, `Char`, `Array`, `Void`), literals, arithmetic/relational operators, and range (`..`) delimiters.
- Strips whitespace, single-line comments (`//`), and multi-line comments (`/* ... */`).
- Reports lexical errors such as unrecognized lexemes and unterminated block comments.

### 2. Syntax Analysis (`Parser.cs`)
- Recursive descent parser that constructs a hierarchical `ParseTreeNode` structure.
- Supports classes with constructors (`init`) and members, functions, mutable/immutable declarations (`var`/`val`), control flow (`if`/`else`, `while`, `for` over ranges and arrays), expressions with full operator precedence, array literals, object instantiation (`new`), and postfix chaining (calls, indexing, member access).
- Includes synchronization-based error recovery (`SynchronizeToBlockOrStmtEnd`) to prevent infinite loops on malformed input.

### 3. Semantic Analysis (`SemanticAnalyzer.*.cs`, `SymbolTable.cs`)
- **Hierarchical Symbol Table:** Tracks symbols (`Var`, `Val`, `Param`, `Function`, `Class`, `Constructor`) across dot-separated scopes (`Global`, classes, functions, loops, and nested blocks) with lexical scope lookup and class member resolution.
- **Type Checking & Inference:** Infers types for unannotated `var`/`val` declarations, enforces type compatibility (including implicit `Int` to `Float` widening, `Null` assignment rules, and `Array<T>` element consistency), and annotates parse tree nodes with resolved data types.
- **Validation Rules:** Detects duplicate declarations, undeclared identifiers/types/members, invalid `Void` usage, mutability violations on `val`/parameters, argument count/type mismatches on functions and constructors, invalid `break`/`continue` outside loops, non-`Bool` conditions, and mismatched `return` types.

### 4. Interactive WinForms UI (`Form1.cs`)
- **Rynix Code Editor:** Write or paste source code and compile with one click.
- **Token Table:** Displays all scanned lexemes and their corresponding token classes.
- **Annotated Parse Tree:** Interactive `TreeView` displaying grammar nodes alongside resolved semantic types (`Node [DataType]`).
- **Symbol Table View:** Displays every registered symbol's `Name`, `Type`, `Kind`, and `Scope`.
- **Error List:** Aggregates lexical, syntax, and semantic errors in a dedicated panel.

---

## Rynix Language Example

```kotlin
class Student {
    var name: String
    var score: Float

    init(n: String, s: Float) {
        name = n
        score = s
    }

    fun isPassed(): Bool {
        return score >= 50.0
    }
}

val st = new Student("Ali", 85)
var grades: Array<Int> = [80, 90, 100]

for i in 0..2 {
    print(grades[i])
}

if st.isPassed() {
    print(st.name)
}
```

---

## Project Structure

```text
Rynix_Compiler/
├── Program.cs                         # Application entry point
├── Form1.cs & Form1.Designer.cs       # WinForms UI (Editor, Tokens, Parse Tree, Symbol Table, Errors)
├── Rynix_Compiler.cs                  # Compiler pipeline orchestrator (Scanner -> Parser -> Semantic)
├── Scanner.cs                         # Phase 1: Lexical analyzer & Token_Class definitions
├── Parser.cs                          # Phase 2: Recursive descent parser & ParseTreeNode
├── SymbolTable.cs                     # Scoped symbol table & Symbol/SymbolKind definitions
├── SemanticAnalyzer.Declarations.cs   # Phase 3: Declarations, scopes, statements & control flow
├── SemanticAnalyzer.Expressions.cs    # Phase 3: Expression evaluation, type rules & postfix chains
└── Errors.cs                          # Shared error list across all compiler phases
```

---

## Getting Started

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download) (Windows)
- Visual Studio 2022 (with the **.NET desktop development** workload)

### Running the Project
1. Clone the repository:
   ```bash
   git clone [https://github.com/MohammedZaitoonDev/Rynix-Compiler-Project.git](https://github.com/MohammedZaitoonDev/Rynix-Compiler-Project.git)
   cd Rynix-Compiler-Project
   ```
2. Open the solution file (`.sln`) in **Visual Studio** and press **F5** to build and run—or run via CLI:
   ```bash
   dotnet run --project Rynix_Compiler
   ```
3. Enter Rynix code in the **Rynix Code** editor and click **Compile !** to inspect tokens, the annotated parse tree, the symbol table, and any reported errors.

---

## Tech Stack
- **Language:** C#
- **Framework:** .NET 9.0 / Windows Forms (WinForms)


## Tech Stack
- **Language:** C#
- **Framework:** .NET / Windows Forms (WinForms)
