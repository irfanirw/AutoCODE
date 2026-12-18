using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using System;
using System.Text;

// Shows basic information about the active drawing.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        var sb = new StringBuilder();

        sb.AppendLine($"Drawing:        {doc.Name}");
        sb.AppendLine($"Saved as:       {(string.IsNullOrEmpty(db.Filename) ? "(not saved)" : db.Filename)}");
        sb.AppendLine($"Units (INSUNITS): {db.Insunits}");
        sb.AppendLine($"Extents:        {db.Extmin} to {db.Extmax}");
        sb.AppendLine($"Current layer:  {GetName(db, db.Clayer)}");
        sb.AppendLine($"Created:        {db.Tdcreate}");
        sb.AppendLine($"Last updated:   {db.Tdupdate}");
        sb.AppendLine($"Edit time:      {db.Tdindwg}");

        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
            int count = 0;
            foreach (ObjectId _ in ms) count++;
            sb.AppendLine($"Model space objects: {count}");

            var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            int layers = 0;
            foreach (ObjectId _ in lt) layers++;
            sb.AppendLine($"Layers:         {layers}");
            tr.Commit();
        }

        return sb.ToString();
    }

    private static string GetName(Database db, ObjectId layerId)
    {
        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            var layer = (LayerTableRecord)tr.GetObject(layerId, OpenMode.ForRead);
            tr.Commit();
            return layer.Name;
        }
    }
}
