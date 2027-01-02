using System.Text;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Dumper;

public sealed class MermaidDumper(bool isStateMachine = false, string direction = "LR") : IWorkflowDumper
{
    public string Dump(Definition definition, Marking? marking = null, string? workflowName = null)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(workflowName))
            sb.AppendLine($"---").AppendLine($"title: {workflowName}").AppendLine($"---");

        sb.AppendLine($"flowchart {direction}");

        var placeIds = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < definition.Places.Count; i++)
        {
            var place = definition.Places[i];
            var id = $"place{i}";
            placeIds[place] = id;

            var isInitial = definition.InitialPlaces.Contains(place, StringComparer.Ordinal);
            var isMarked = marking?.Has(place) == true;

            var shape = isInitial ? $"([{Escape(place)}])" : $"[{Escape(place)}]";
            sb.AppendLine($"    {id}{shape}");

            if (isMarked)
                sb.AppendLine($"    style {id} fill:#2e7d32,color:#fff,stroke:#1b5e20,stroke-width:2px");
            else if (isInitial)
                sb.AppendLine($"    style {id} stroke-width:2px");
        }

        for (var i = 0; i < definition.Transitions.Count; i++)
        {
            var transition = definition.Transitions[i];
            if (isStateMachine && transition.Tos.Count == 1)
            {
                var toId = placeIds[transition.Tos[0]];
                foreach (var from in transition.Froms)
                {
                    var fromId = placeIds[from];
                    sb.AppendLine($"    {fromId} -->|{Escape(transition.Name)}| {toId}");
                }
            }
            else
            {
                var transId = $"transition{i}";
                sb.AppendLine($"    {transId}{{{{{Escape(transition.Name)}}}}}");
                foreach (var from in transition.Froms)
                    sb.AppendLine($"    {placeIds[from]} --> {transId}");
                foreach (var to in transition.Tos)
                    sb.AppendLine($"    {transId} --> {placeIds[to]}");
            }
        }

        return sb.ToString();
    }

    private static string Escape(string value)
        => value.Replace("\"", "&quot;", StringComparison.Ordinal);
}
