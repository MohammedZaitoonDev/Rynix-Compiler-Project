using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Rynix_Compiler
{
    public enum SymbolKind
    {
        Var,
        Val,
        Param,
        Function,
        Class,
        Constructor
    }
    public class Symbol
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public SymbolKind Kind { get; set; }
        public string Scope { get; set; }
        public bool IsMutable => Kind == SymbolKind.Var;

        public List<string>? ParamTypes { get; }
        public Symbol(string name, string type, SymbolKind kind, string scope)
        {
            Name = name;
            Type = type;
            Kind = kind;
            Scope = scope;

            if (Kind == SymbolKind.Function || Kind == SymbolKind.Constructor)
            {
                ParamTypes = new List<string>();
            }
        }
    }
    public class SymbolTable
    {
        public List<Symbol> Symbols = new List<Symbol>();


        public bool ExistsInCurrentScope(string name, string currentScope)
        {
            return Symbols.Any(s => s.Name == name && s.Scope == currentScope);
        }

        public void Add(Symbol symbol)
        {
            Symbols.Add(symbol);
        }

        public Symbol? Lookup(string name, string currentScope)
        {
            string currentIterationScope = currentScope;

            while(!string.IsNullOrEmpty(currentIterationScope))
            {
                Symbol? symbol = Symbols.FirstOrDefault(s => s.Name == name && s.Scope == currentIterationScope);
                if (symbol != null)
                {
                    return symbol;
                }
                int lastDot = currentIterationScope.LastIndexOf('.');
                if (lastDot == -1)
                {
                    break;
                }
                currentIterationScope = currentIterationScope.Substring(0, lastDot);
            }
            return null;
        }
        public Symbol? LookupMember(string className, string memberName)
        {
            string classScope = $"Global.{className}";
            return Symbols.FirstOrDefault(s => s.Name == memberName && s.Scope == classScope);
        }
    }
    
}