using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using System.Collections.Generic;
using System.Text;

// Purges unused layers, linetypes, text styles, dimension styles and blocks.
// Repeats until nothing more can be purged. One Undo step (Ctrl+Z) reverts it.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        var purged = new List<string>();

        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            try
            {
                bool again = true;
                while (again)
                {
                    var ids = new ObjectIdCollection();
                    foreach (var tableId in new[] { db.LayerTableId, db.LinetypeTableId, db.TextStyleTableId, db.DimStyleTableId, db.BlockTableId })
                    {
                        var table = (SymbolTable)tr.GetObject(tableId, OpenMode.ForRead);
                        foreach (ObjectId id in table) ids.Add(id);
                    }

                    db.Purge(ids);   // leaves only the ids that can be purged
                    again = ids.Count > 0;

                    foreach (ObjectId id in ids)
                    {
                        var rec = (SymbolTableRecord)tr.GetObject(id, OpenMode.ForWrite);
                        purged.Add($"{rec.GetRXClass().DxfName,-12} {rec.Name}");
                        rec.Erase();
                    }
                }
                tr.Commit();
            }
            catch (System.Exception ex)
            {
                tr.Abort();
                return "Purge failed, nothing was changed: " + ex.Message;
            }
        }

        if (purged.Count == 0) return "Nothing to purge.";
        var sb = new StringBuilder();
        sb.AppendLine($"Purged {purged.Count} item(s):");
        foreach (var p in purged) sb.AppendLine("  " + p);
        return sb.ToString();
    }
}
