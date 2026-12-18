using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using System.Text;

// Lists the external references (DWG xrefs) and their status.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        var sb = new StringBuilder();
        int count = 0;

        db.ResolveXrefs(true, false);
        using (XrefGraph graph = db.GetHostDwgXrefGraph(true))
        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            for (int i = 1; i < graph.NumNodes; i++)   // node 0 is this drawing
            {
                XrefGraphNode node = graph.GetXrefNode(i);
                string path = "";
                if (!node.BlockTableRecordId.IsNull)
                {
                    var btr = (BlockTableRecord)tr.GetObject(node.BlockTableRecordId, OpenMode.ForRead);
                    path = btr.PathName;
                }
                sb.AppendLine($"{node.Name,-28} {node.XrefStatus,-12} {(node.IsNested ? "nested " : "")}{path}");
                count++;
            }
            tr.Commit();
        }

        return count == 0 ? "No external references." : $"External references ({count}):\n{sb}";
    }
}
