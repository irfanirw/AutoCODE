using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Checks the drawing for common problems: zero-length lines, empty text,
// objects on layer Defpoints, and objects with colour/linetype overrides.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        int zeroLines = 0, emptyText = 0, onDefpoints = 0, colourOverride = 0, linetypeOverride = 0;

        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
            foreach (ObjectId id in ms)
            {
                var ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (ent == null) continue;

                if (ent is Line line && line.Length < 1e-9) zeroLines++;
                if (ent is DBText t && string.IsNullOrWhiteSpace(t.TextString)) emptyText++;
                if (ent is MText m && string.IsNullOrWhiteSpace(m.Text)) emptyText++;
                if (ent.Layer.Equals("Defpoints", System.StringComparison.OrdinalIgnoreCase)) onDefpoints++;
                if (!ent.Color.IsByLayer) colourOverride++;
                if (!ent.Linetype.Equals("ByLayer", System.StringComparison.OrdinalIgnoreCase)) linetypeOverride++;
            }
            tr.Commit();
        }

        var sb = new StringBuilder();
        sb.AppendLine("Model space check:");
        sb.AppendLine($"  Zero-length lines:          {zeroLines}");
        sb.AppendLine($"  Empty text / mtext:         {emptyText}");
        sb.AppendLine($"  Objects on Defpoints:       {onDefpoints}");
        sb.AppendLine($"  Colour not ByLayer:         {colourOverride}");
        sb.AppendLine($"  Linetype not ByLayer:       {linetypeOverride}");
        sb.AppendLine("Run AUDIT and PURGE for the drawing's structural checks.");
        return sb.ToString();
    }
}
