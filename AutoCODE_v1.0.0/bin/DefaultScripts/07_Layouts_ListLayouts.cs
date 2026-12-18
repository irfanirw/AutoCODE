using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Lists the paper space layouts in tab order, with their page setup.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        var layouts = new List<Layout>();

        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            var dict = (DBDictionary)tr.GetObject(db.LayoutDictionaryId, OpenMode.ForRead);
            foreach (DBDictionaryEntry entry in dict)
            {
                var layout = (Layout)tr.GetObject(entry.Value, OpenMode.ForRead);
                if (!layout.ModelType) layouts.Add(layout);
            }

            var sb = new StringBuilder();
            sb.AppendLine($"Layouts ({layouts.Count}):");
            foreach (var layout in layouts.OrderBy(l => l.TabOrder))
            {
                int viewports = layout.GetViewports().Count;
                sb.AppendLine($"{layout.TabOrder,3}. {layout.LayoutName,-24} Device: {layout.PlotConfigurationName,-24} " +
                              $"Paper: {layout.CanonicalMediaName,-28} Viewports: {System.Math.Max(0, viewports - 1)}");
            }
            tr.Commit();
            return sb.ToString();
        }
    }
}
