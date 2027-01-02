using System.Text;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Dumper;

public sealed class GraphvizDumper(bool isStateMachine = false) : IWorkflowDumper
{
    public string Dump(Definition definition, Marking? marking = null, string? workflowName = null)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var graphName = string.IsNullOrWhiteSpace(workflowName) ? "workflow" : Escape(workflowName);
        var sb = new StringBuilder();
        sb.AppendLine($"digraph \"{graphName}\" {{");
        sb.AppendLine("  rankdir=LR;");

        for (var i = 0; i < definition.Places.Count; i++)
        {
            var place = definition.Places[i];
            var isInitial = definition.InitialPlaces.Contains(place, StringComparer.Ordinal);
            var isMarked = marking?.Has(place) == true;

            var style = isMarked ? "filled" : "solid";
            var fill = isMarked ? ", fillcolor=\"#c8e6c9\"" : string.Empty;
            var peripheries = isInitial ? ", peripheries=2" : string.Empty;

            sb.AppendLine($"  place_{i} [label=\"{Escape(place)}\", shape=circle, style={style}{fill}{peripheries}];");
        }

        var placeIndex = definition.Places
            .Select((p, idx) => (p, idx))
            .ToDictionary(x => x.p, x => x.idx, StringComparer.Ordinal);

        for (var i = 0; i < definition.Transitions.Count; i++)
        {
            var transition = definition.Transitions[i];
            if (isStateMachine && transition.Tos.Count == 1)
            {
                var toIdx = placeIndex[transition.Tos[0]];
                foreach (var from in transition.Froms)
                {
                    var fromIdx = placeIndex[from];
                    sb.AppendLine($"  place_{fromIdx} -> place_{toIdx} [label=\"{Escape(transition.Name)}\"];");
                }
            }
            else
            {
                sb.AppendLine($"  transition_{i} [label=\"{Escape(transition.Name)}\", shape=box];");
                foreach (var from in transition.Froms)
                    sb.AppendLine($"  place_{placeIndex[from]} -> transition_{i};");
                foreach (var to in transition.Tos)
                    sb.AppendLine($"  transition_{i} -> place_{placeIndex[to]};");
            }
        }

        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string Escape(string value)
        => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
}
