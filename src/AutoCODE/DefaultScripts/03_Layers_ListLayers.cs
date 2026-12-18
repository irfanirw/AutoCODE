using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Lists every layer with its colour, linetype and state.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        var rows = new List<string>();

        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            foreach (ObjectId id in lt)
            {
                var layer = (LayerTableRecord)tr.GetObject(id, OpenMode.ForRead);
                var linetype = (LinetypeTableRecord)tr.GetObject(layer.LinetypeObjectId, OpenMode.ForRead);
                string state = (layer.IsOff ? "Off " : "") + (layer.IsFrozen ? "Frozen " : "") + (layer.IsLocked ? "Locked" : "");
                rows.Add($"{layer.Name,-30} Colour: {layer.Color.ColorNameForDisplay,-10} Linetype: {linetype.Name,-14} {state.Trim()}");
            }
            tr.Commit();
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Layers ({rows.Count}):");
        foreach (var row in rows.OrderBy(r => r)) sb.AppendLine(row);
        return sb.ToString();
    }
}
