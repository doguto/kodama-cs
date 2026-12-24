using Microsoft.CodeAnalysis;

namespace Kodama.SourceGenerator
{
    static class KodamaDiagnosticDescriptor
    {
        public static readonly DiagnosticDescriptor NotPartial = Error(
            "KODAMA001", "Type must be partial", "'{0}' must be partial because Kodama generates code into it");

        public static readonly DiagnosticDescriptor NotComponent = Error(
            "KODAMA002", "Type must derive from KodamaComponent", "'{0}' must derive from Kodama.KodamaComponent to have [Port] or [KodamaInject]");

        public static readonly DiagnosticDescriptor NoCategory = Error(
            "KODAMA003", "Node must derive from a node base", "'{0}' must derive from ActionNode, SyncActionNode, DecoratorNode, ControlNode or ScriptFunction");

        public static readonly DiagnosticDescriptor NotInstantiable = Error(
            "KODAMA004", "Node must be instantiable", "'{0}' must not be abstract or generic because it is created by name");

        public static readonly DiagnosticDescriptor DuplicateName = Error(
            "KODAMA005", "Node name is duplicated", "Node name '{0}' is used by both '{1}' and '{2}'");

        public static readonly DiagnosticDescriptor HandWrittenBind = Error(
            "KODAMA006", "Bind must not be written by hand", "'{0}' must not declare Bind because it is generated from [Port] and [KodamaInject]");

        public static readonly DiagnosticDescriptor NotPort = Error(
            "KODAMA007", "Port field must be In<T> or Out<T>", "[Port] field '{0}' must be In<T> or Out<T>");

        public static readonly DiagnosticDescriptor NotLiteralParser = Error(
            "KODAMA008", "Literal parser must be creatable", "'{0}' must derive from LiteralParser<T>, not be abstract or generic, and have a public parameterless constructor");

        static DiagnosticDescriptor Error(string id, string title, string message) =>
            new DiagnosticDescriptor(id, title, message, "Kodama", DiagnosticSeverity.Error, true);
    }
}
