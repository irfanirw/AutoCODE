using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using System.Linq;
using System.Text;

// Lists the objects selected in the drawing (pre-select them, or pick when asked).
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        Editor ed = doc.Editor;

        PromptSelectionResult psr = ed.SelectImplied();
        if (psr.Status != PromptStatus.OK)
            psr = ed.GetSelection();
        if (psr.Status != PromptStatus.OK)
            return "No objects selected.";

        var sb = new StringBuilder();
        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            foreach (ObjectId id in psr.Value.GetObjectIds())
            {
                var ent = (Entity)tr.GetObject(id, OpenMode.ForRead);
                sb.AppendLine($"{ent.GetRXClass().DxfName,-14} Layer: {ent.Layer,-20} Handle: {ent.Handle}");
            }
            tr.Commit();
        }

        return $"Selected objects ({psr.Value.Count}):\n{sb}";
    }
}
