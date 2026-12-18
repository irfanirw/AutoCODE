using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using System.Collections.Generic;
using System.Text;

// Creates a set of standard layers (edit the list below). Existing layers are left as they are.
public static class GeneratedCommand
{
    private static readonly (string Name, short Colour, string Linetype, bool Plot)[] Layers =
    {
        ("A-WALL",       7, "Continuous", true),
        ("A-DOOR",       3, "Continuous", true),
        ("A-GLAZ",       4, "Continuous", true),
        ("A-ANNO-TEXT",  2, "Continuous", true),
        ("A-ANNO-DIMS",  1, "Continuous", true),
        ("A-GRID",       8, "Continuous", true),
        ("A-VPORT",      9, "Continuous", false),
    };

    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        var created = new List<string>();
        var skipped = new List<string>();

        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            var ltypes = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);

            foreach (var spec in Layers)
            {
                if (lt.Has(spec.Name)) { skipped.Add(spec.Name); continue; }

                var layer = new LayerTableRecord
                {
                    Name = spec.Name,
                    Color = Color.FromColorIndex(ColorMethod.ByAci, spec.Colour),
                    IsPlottable = spec.Plot,
                };
                if (ltypes.Has(spec.Linetype))
                    layer.LinetypeObjectId = ltypes[spec.Linetype];

                if (!lt.IsWriteEnabled) lt.UpgradeOpen();
                lt.Add(layer);
                tr.AddNewlyCreatedDBObject(layer, true);
                created.Add(spec.Name);
            }
            tr.Commit();
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Created {created.Count} layer(s): {string.Join(", ", created)}");
        if (skipped.Count > 0) sb.AppendLine($"Already present: {string.Join(", ", skipped)}");
        return sb.ToString();
    }
}
