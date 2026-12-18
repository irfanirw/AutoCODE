using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;

// Sums the length of the selected curves (lines, polylines, arcs, splines, ...)
// and the area of the closed ones.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        Editor ed = doc.Editor;

        var filter = new SelectionFilter(new[] {
            new TypedValue((int)DxfCode.Operator, "<OR"),
            new TypedValue((int)DxfCode.Start, "LINE"),
            new TypedValue((int)DxfCode.Start, "LWPOLYLINE"),
            new TypedValue((int)DxfCode.Start, "POLYLINE"),
            new TypedValue((int)DxfCode.Start, "ARC"),
            new TypedValue((int)DxfCode.Start, "CIRCLE"),
            new TypedValue((int)DxfCode.Start, "ELLIPSE"),
            new TypedValue((int)DxfCode.Start, "SPLINE"),
            new TypedValue((int)DxfCode.Operator, "OR>"),
        });

        PromptSelectionResult psr = ed.SelectImplied();
        if (psr.Status != PromptStatus.OK)
            psr = ed.GetSelection(new PromptSelectionOptions { MessageForAdding = "\nSelect curves: " }, filter);
        if (psr.Status != PromptStatus.OK)
            return "No curves selected.";

        double length = 0, area = 0;
        int curves = 0, closed = 0;
        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            foreach (ObjectId id in psr.Value.GetObjectIds())
            {
                if (!(tr.GetObject(id, OpenMode.ForRead) is Curve c)) continue;
                curves++;
                length += c.GetDistanceAtParameter(c.EndParam) - c.GetDistanceAtParameter(c.StartParam);
                if (c.Closed) { closed++; area += c.Area; }
            }
            tr.Commit();
        }

        return $"Curves: {curves}\nTotal length: {length:F3}\nClosed curves: {closed}\nTotal area: {area:F3}";
    }
}
