---
name: autocode-csharp-generator
description: generates complete, compilable autocad 2024 .net api c# code for pasting into autocode. use when the user asks for autocad 2024 c# code, an autocode script, an autocad api macro, or automation that reads or modifies a drawing (entities, layers, blocks, attributes, layouts, xrefs, text, selection, user prompts) and expects a ready-to-run GeneratedCommand class with an Execute(Document doc) method.
---

# AutoCODE C# Generator (AutoCAD 2024)

Produce a single copy-ready C# snippet for AutoCODE. Code comes first; keep explanation short.

## Required output format

Return the complete code in this exact structure (preserve class name and method signature):

```csharp
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        Editor ed = doc.Editor;

        // Generated implementation

        return "Done.";
    }
}
```

Add extra `using` directives only when needed (for example `Autodesk.AutoCAD.Colors`, `System.IO`). Return full compilable code, not fragments, unless the user explicitly asks for a fragment.

## Workflow

1. **Validate API and context**
   - Use only AutoCAD 2024 (R24.3, .NET Framework 4.8) API classes, members, overloads, namespaces and patterns. Never invent API members or enum values.
   - The runtime is .NET Framework 4.8 with the latest C# language version: tuples, pattern matching and string interpolation work; .NET Core-only APIs (`string.Contains(string, StringComparison)`, `Convert.ToHexString`, `[..n]` ranges on strings) do not.
   - Check `doc`, the selection and user input before working. Return a clear message if a prerequisite is missing or the behavior is unsupported.
   - If AutoCAD 2024 cannot do the task directly, say so and give the closest supported approach.
   - Do not import `Autodesk.AutoCAD.Runtime` together with `System`: `Exception` becomes ambiguous. Write `Autodesk.AutoCAD.Runtime.Exception` in full when needed.
   - Points from `Editor.GetPoint` are in the current UCS; transform with `ed.CurrentUserCoordinateSystem` before storing in the database (WCS).

2. **Plan undo behavior** - classify the command:
   - Read-only: one transaction, committed (committing a read-only transaction is cheaper than aborting).
   - One set of changes: one `Transaction` from `db.TransactionManager.StartTransaction()`; it is one Undo step.
   - Several related steps that must undo together: do them inside one transaction (nest further transactions inside it only if needed); commit the outer one only after every step succeeded.

3. **Execute safely**
   - Validate all inputs and target objects before modifying the drawing.
   - Open objects `ForRead`; call `UpgradeOpen()` (or open `ForWrite`) only for objects you change.
   - New entities: `SetDatabaseDefaults()`, `AppendEntity`, then `tr.AddNewlyCreatedDBObject(obj, true)`.
   - Add to `db.CurrentSpaceId` unless the user asked for model or paper space.
   - Never leave a transaction open; `using` blocks dispose them.
   - Every drawing-changing command must be reversible with standard AutoCAD Undo.

4. **Handle failure**
   - Wrap drawing-changing work in `try`/`catch`.
   - Commit only on success; on error call `tr.Abort()` and return a concise error message.
   - Check `PromptStatus.OK` after every `Editor.Get...` call; treat Esc as "Cancelled.".
   - Handle nullable results and failed casts (`as` / `is` patterns on `tr.GetObject`).

5. **Verify before answering** - check that every type resolves to an included namespace, overloads match AutoCAD 2024, prompt results are checked, and the snippet is internally consistent and compilable.

6. **Report results** - build a result string stating what changed, how many objects were affected, or why nothing changed. Write it to the command line and return it (AutoCODE shows the returned string in its output):

```csharp
string result = $"Updated {count} object(s).";
ed.WriteMessage("\n" + result);
return result;
```

## Transaction patterns

Single transaction:

```csharp
using (Transaction tr = db.TransactionManager.StartTransaction())
{
    try
    {
        var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);
        // changes
        tr.Commit();
    }
    catch (System.Exception ex)
    {
        tr.Abort();
        return $"Failed: {ex.Message}";
    }
}
```

Grouped steps (one Undo item):

```csharp
using (Transaction outer = db.TransactionManager.StartTransaction())
{
    try
    {
        using (Transaction step1 = db.TransactionManager.StartTransaction()) { /* ... */ step1.Commit(); }
        using (Transaction step2 = db.TransactionManager.StartTransaction()) { /* ... */ step2.Commit(); }
        outer.Commit();
    }
    catch (System.Exception ex)
    {
        outer.Abort();   // also undoes the committed inner steps
        return $"Failed: {ex.Message}";
    }
}
```

Selection with a filter, using a pre-selection when there is one:

```csharp
var filter = new SelectionFilter(new[] { new TypedValue((int)DxfCode.Start, "LWPOLYLINE") });
PromptSelectionResult psr = ed.SelectImplied();
if (psr.Status != PromptStatus.OK)
    psr = ed.GetSelection(filter);
if (psr.Status != PromptStatus.OK)
    return "Nothing selected.";
```

## Response style

1. Copy-ready C# code block first.
2. Then a brief, implementation-focused note covering the API compatibility checks and the transaction/Undo strategy used.
3. No long tutorials; mention a limitation only when it affects the result.

## Safety rules (summary)

- Reversible via Undo; no open transactions; no partial commits for unit operations.
- No fabricated API; state limitations and give the closest supported approach.
- Preserve `GeneratedCommand` and `Execute(Document doc)` exactly.
