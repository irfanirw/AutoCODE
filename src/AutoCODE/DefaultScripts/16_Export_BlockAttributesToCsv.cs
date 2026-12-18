using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// Exports every block reference with attributes in model space to a CSV file
// next to the drawing (or in Documents for an unsaved drawing).
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        var rows = new List<Dictionary<string, string>>();
        var tags = new List<string>();

        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
            foreach (ObjectId id in ms)
            {
                if (!(tr.GetObject(id, OpenMode.ForRead) is BlockReference br) || br.AttributeCollection.Count == 0) continue;
                var btr = (BlockTableRecord)tr.GetObject(
                    br.IsDynamicBlock ? br.DynamicBlockTableRecord : br.BlockTableRecord, OpenMode.ForRead);

                var row = new Dictionary<string, string>
                {
                    ["Block"] = btr.Name,
                    ["Handle"] = br.Handle.ToString(),
                    ["X"] = br.Position.X.ToString("F3"),
                    ["Y"] = br.Position.Y.ToString("F3"),
                };
                foreach (ObjectId attId in br.AttributeCollection)
                {
                    var att = (AttributeReference)tr.GetObject(attId, OpenMode.ForRead);
                    row[att.Tag] = att.TextString;
                    if (!tags.Contains(att.Tag)) tags.Add(att.Tag);
                }
                rows.Add(row);
            }
            tr.Commit();
        }

        if (rows.Count == 0) return "No blocks with attributes in model space.";

        var columns = new[] { "Block", "Handle", "X", "Y" }.Concat(tags).ToList();
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(",", columns.Select(Quote)));
        foreach (var row in rows)
            csv.AppendLine(string.Join(",", columns.Select(c => Quote(row.TryGetValue(c, out var v) ? v : ""))));

        string folder = string.IsNullOrEmpty(db.Filename) || !File.Exists(db.Filename)
            ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            : Path.GetDirectoryName(db.Filename);
        string path = Path.Combine(folder, Path.GetFileNameWithoutExtension(doc.Name) + "_attributes.csv");
        File.WriteAllText(path, csv.ToString(), new UTF8Encoding(true));

        return $"Exported {rows.Count} block(s) to:\n{path}";
    }

    private static string Quote(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
