using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Counts the block references in model space, by block name (dynamic blocks by their real name).
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        var counts = new Dictionary<string, int>();

        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
            foreach (ObjectId id in ms)
            {
                if (id.ObjectClass.DxfName != "INSERT") continue;
                var br = (BlockReference)tr.GetObject(id, OpenMode.ForRead);
                var btr = (BlockTableRecord)tr.GetObject(
                    br.IsDynamicBlock ? br.DynamicBlockTableRecord : br.BlockTableRecord, OpenMode.ForRead);
                counts[btr.Name] = counts.TryGetValue(btr.Name, out int n) ? n + 1 : 1;
            }
            tr.Commit();
        }

        if (counts.Count == 0)
            return "No block references in model space.";

        var sb = new StringBuilder();
        sb.AppendLine($"Block references in model space ({counts.Values.Sum()}):");
        foreach (var kv in counts.OrderByDescending(k => k.Value).ThenBy(k => k.Key))
            sb.AppendLine($"{kv.Value,5}  {kv.Key}");
        return sb.ToString();
    }
}
