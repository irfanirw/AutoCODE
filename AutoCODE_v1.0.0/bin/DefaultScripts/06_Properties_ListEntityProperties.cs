using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using System;
using System.Linq;
using System.Reflection;
using System.Text;

// Lists the readable .NET properties of a picked object: handy to explore the API.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        Editor ed = doc.Editor;

        PromptEntityResult per = ed.GetEntity("\nPick an object: ");
        if (per.Status != PromptStatus.OK)
            return "Cancelled.";

        var sb = new StringBuilder();
        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            DBObject obj = tr.GetObject(per.ObjectId, OpenMode.ForRead);
            sb.AppendLine($"{obj.GetType().FullName}  (Handle {obj.Handle})");

            foreach (PropertyInfo prop in obj.GetType()
                         .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                         .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                         .OrderBy(p => p.Name))
            {
                string value;
                try { value = prop.GetValue(obj)?.ToString() ?? "null"; }
                catch (Exception ex) { value = "<" + (ex.InnerException ?? ex).GetType().Name + ">"; }
                sb.AppendLine($"  {prop.Name,-32} {value}");
            }
            tr.Commit();
        }

        return sb.ToString();
    }
}
