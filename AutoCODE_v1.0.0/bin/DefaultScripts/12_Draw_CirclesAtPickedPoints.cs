using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;

// Asks for a radius, then draws a circle at each point you pick (Enter to finish).
// Each circle is added in its own transaction, so Undo removes them one by one.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        Editor ed = doc.Editor;

        var pdo = new PromptDistanceOptions("\nCircle radius: ") { DefaultValue = 1.0, AllowNegative = false, AllowZero = false };
        PromptDoubleResult radius = ed.GetDistance(pdo);
        if (radius.Status != PromptStatus.OK)
            return "Cancelled.";

        int count = 0;
        while (true)
        {
            var ppo = new PromptPointOptions("\nPick centre point <Enter to finish>: ") { AllowNone = true };
            PromptPointResult ppr = ed.GetPoint(ppo);
            if (ppr.Status != PromptStatus.OK) break;

            // Picked points are in the current UCS; the database stores WCS.
            Point3d centre = ppr.Value.TransformBy(ed.CurrentUserCoordinateSystem);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);
                var circle = new Circle(centre, ed.CurrentUserCoordinateSystem.CoordinateSystem3d.Zaxis, radius.Value);
                circle.SetDatabaseDefaults();
                space.AppendEntity(circle);
                tr.AddNewlyCreatedDBObject(circle, true);
                tr.Commit();
            }
            count++;
        }

        return $"Drew {count} circle(s) with radius {radius.Value}.";
    }
}
