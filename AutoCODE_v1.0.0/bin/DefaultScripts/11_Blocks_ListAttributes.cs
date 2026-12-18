using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using System.Text;

// Lists the attribute tags and values of the selected block references.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        Editor ed = doc.Editor;

        var filter = new SelectionFilter(new[] { new TypedValue((int)DxfCode.Start, "INSERT") });
        PromptSelectionResult psr = ed.SelectImplied();
        if (psr.Status != PromptStatus.OK)
            psr = ed.GetSelection(new PromptSelectionOptions { MessageForAdding = "\nSelect blocks: " }, filter);
        if (psr.Status != PromptStatus.OK)
            return "No blocks selected.";

        var sb = new StringBuilder();
        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            foreach (ObjectId id in psr.Value.GetObjectIds())
            {
                if (!(tr.GetObject(id, OpenMode.ForRead) is BlockReference br)) continue;
                var btr = (BlockTableRecord)tr.GetObject(
                    br.IsDynamicBlock ? br.DynamicBlockTableRecord : br.BlockTableRecord, OpenMode.ForRead);

                sb.AppendLine($"{btr.Name}  (Handle {br.Handle})");
                if (br.AttributeCollection.Count == 0)
                    sb.AppendLine("    (no attributes)");
                foreach (ObjectId attId in br.AttributeCollection)
                {
                    var att = (AttributeReference)tr.GetObject(attId, OpenMode.ForRead);
                    sb.AppendLine($"    {att.Tag,-20} = {att.TextString}");
                }
            }
            tr.Commit();
        }
        return sb.ToString();
    }
}
