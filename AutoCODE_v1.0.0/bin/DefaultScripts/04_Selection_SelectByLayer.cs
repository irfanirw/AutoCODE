using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;

// Selects every object in the current space on the layer of a picked object.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        Editor ed = doc.Editor;

        var peo = new PromptEntityOptions("\nPick an object on the layer to select: ");
        PromptEntityResult per = ed.GetEntity(peo);
        if (per.Status != PromptStatus.OK)
            return "Cancelled.";

        string layerName;
        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            layerName = ((Entity)tr.GetObject(per.ObjectId, OpenMode.ForRead)).Layer;
            tr.Commit();
        }

        var filter = new SelectionFilter(new[] { new TypedValue((int)DxfCode.LayerName, layerName) });
        PromptSelectionResult psr = ed.SelectAll(filter);
        if (psr.Status != PromptStatus.OK)
            return $"No objects found on layer \"{layerName}\".";

        ed.SetImpliedSelection(psr.Value.GetObjectIds());
        return $"Selected {psr.Value.Count} object(s) on layer \"{layerName}\".";
    }
}
