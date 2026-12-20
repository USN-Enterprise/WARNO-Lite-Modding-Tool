using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Transactions;

namespace WarnoLiteModdingTool.Core.Units;

// Keep the original table untouched, even when the only user is a creation template.
public sealed record CarrierOrders(string File,string Original,string[] Before,string[] Added,Guid Id)
{
    private static readonly string[] Required = ["Load","UnloadFromTransport","UnloadAtPosition"];
    public string Reference => "~/Descriptor_OrderAvailability_WLMT_" + Id.ToString("N");

    public static bool CanCopy(UnitSystems target,CapabilityCatalog catalog) =>
        target.Valid == target.Unlock && catalog.Commands(target.Valid) is { Length: > 0 } commands &&
        (!target.Helo || commands.Contains("Land")) && commands.Distinct().Count() == commands.Length &&
        commands.All(k=>k.Length>0 && k.All(ch=>char.IsAsciiLetterOrDigit(ch) || ch=='_'));

    public static CarrierOrders? Create(UnitSystems target,CapabilityCatalog catalog)
    {
        if (target.CanLoad(catalog)) return null;
        if (!CanCopy(target,catalog)) throw UnitSystems.Invalid("ValidOrders / UnlockableOrders");
        var before = catalog.Commands(target.Valid)!;
        return new(catalog.Order(target.Valid).Source!,target.Valid!,before,Required.Except(before).ToArray(),Guid.NewGuid());
    }

    public void Validate(UnitSystems target,CapabilityCatalog catalog)
    {
        if (Create(target,catalog) is not {} expected || Id == Guid.Empty || expected.Original != Original ||
            expected.File != File || !expected.Before.SequenceEqual(Before) || !expected.Added.SequenceEqual(Added))
            throw UnitSystems.Invalid("Transport orders");
    }

    public static void Plan(string root,IReadOnlyList<DraftOperation> operations,List<PlannedFileChange> files)
    {
        foreach (var op in operations.Where(o=>UnitCapabilities.RequiredSchema(o)==14))
        {
            var state=op.TargetKind==DraftTargetKind.UnitCreate ? UnitCreation.Read(op).Capabilities! : UnitCapabilities.Read(op);
            if (state.Carrier?.Orders is not {} copy) continue;
            var graph = new UnitProjectGraph(root,files);
            copy.Validate(new UnitSystems(op.BaselineRaw),CapabilityCatalog.For(graph));
            var name = copy.Reference[2..];
            if (graph.Files.Values.Any(f => f.Text.Contains(name) && f.Syntax.FindNamedValues(name).Count != 0))
                throw UnitSystems.Invalid(name);
            var file=graph.Files[copy.File];
            var nl=file.Text.Contains("\r\n") ? "\r\n" : "\n";
            var values=string.Join(", ",copy.Before.Concat(copy.Added).Select(k=>"EOrderType/"+k));
            UnitProjectGraph.Put(root,file.Path,file.Text+nl+name+" is ["+values+"]"+nl,files,
                "独立运输命令 / Private transport orders · "+op.ObjectName);
        }
    }
}
