using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using System;

// Finds and replaces text in single-line text, mtext and block attributes,
// in model space and every layout. One Undo step reverts it.
public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        Editor ed = doc.Editor;

        var find = ed.GetString(new PromptStringOptions("\nFind text: ") { AllowSpaces = true });
        if (find.Status != PromptStatus.OK || find.StringResult.Length == 0) return "Cancelled.";
        var replace = ed.GetString(new PromptStringOptions("\nReplace with: ") { AllowSpaces = true });
        if (replace.Status != PromptStatus.OK) return "Cancelled.";

        string from = find.StringResult, to = replace.StringResult;
        int changed = 0;

        using (Transaction tr = db.TransactionManager.StartTransaction())
        {
            try
            {
                var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                foreach (ObjectId btrId in bt)
                {
                    var btr = (BlockTableRecord)tr.GetObject(btrId, OpenMode.ForRead);
                    if (!btr.IsLayout) continue;

                    foreach (ObjectId id in btr)
                    {
                        var obj = tr.GetObject(id, OpenMode.ForRead);
                        if (obj is DBText text && text.TextString.Contains(from))
                        {
                            text.UpgradeOpen();
                            text.TextString = text.TextString.Replace(from, to);
                            changed++;
                        }
                        else if (obj is MText mtext && mtext.Contents.Contains(from))
                        {
                            mtext.UpgradeOpen();
                            mtext.Contents = mtext.Contents.Replace(from, to);
                            changed++;
                        }
                        else if (obj is BlockReference br)
                        {
                            foreach (ObjectId attId in br.AttributeCollection)
                            {
                                var att = (AttributeReference)tr.GetObject(attId, OpenMode.ForRead);
                                if (!att.TextString.Contains(from)) continue;
                                att.UpgradeOpen();
                                att.TextString = att.TextString.Replace(from, to);
                                changed++;
                            }
                        }
                    }
                }
                tr.Commit();
            }
            catch (Exception ex)
            {
                tr.Abort();
                return "Nothing was changed: " + ex.Message;
            }
        }

        ed.Regen();
        return $"Replaced \"{from}\" with \"{to}\" in {changed} text object(s).";
    }
}
