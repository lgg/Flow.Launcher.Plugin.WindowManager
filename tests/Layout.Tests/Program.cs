using System;
using System.Linq;
using Flow.Launcher.Plugin.WindowManager.Helpers;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
static LayoutSpec Parse(string command)
{
    Check(LayoutSpec.TryParse(command, out var spec), command);
    return spec;
}
var work = new LayoutRect(-1921, -30, 0, 1019);
foreach (int n in new[] {2, 3, 4, 5})
{
    var cells = Parse($"Columns {n}").Cells(work, n);
    Check(cells.Count == n && cells.First().Left == work.Left && cells.Last().Right == work.Right, "Column coverage");
    Check(cells.All(c => c.Top == work.Top && c.Bottom == work.Bottom), "Full height");
    Check(cells.Zip(cells.Skip(1)).All(pair => pair.First.Right == pair.Second.Left), "No pixel gaps");
    Check(cells.Max(c => c.Width) - cells.Min(c => c.Width) <= 1, "Equal widths");
}
var rows = Parse("rows auto").Cells(work, 4);
Check(rows.Count == 4 && rows.All(c => c.Width == work.Width) && rows.Last().Bottom == work.Bottom, "Rows auto");
Check(rows.Zip(rows.Skip(1)).All(p => p.First.Bottom == p.Second.Top), "Row continuity");
Check(Parse("columns auto").Cells(work, 7).Count == 7, "Auto columns");
Check(Parse("grid 2x3").Cells(work, 8).Count == 6, "Grid capacity");
var grid = Parse("grid 2 × 3").Cells(work, 6);
Check(grid[0].Right == grid[1].Left && grid[0].Bottom == grid[2].Top && grid[5].Bottom == work.Bottom, "Grid order");
Check(Parse("columns 4").Cells(work, 2).Count == 2, "Empty cells");
Check(Parse("columns auto").Cells(work, 0).Count == 0, "Empty desktop");
Check(Parse("layout restore").Restore, "Undo");
foreach (string invalid in new[] {"grid 0x3", "grid 20x20", "columns -1", "rows 101", "columns 3 extra", "grid 2x", "restore"})
    Check(!LayoutSpec.TryParse(invalid, out _), $"Rejected {invalid}");
try { Parse("columns 3").Cells(new(0, 0, 2, 5), 3); throw new Exception("Tiny work area accepted"); }
catch (ArgumentOutOfRangeException) { }
Console.WriteLine("All layout tests passed.");
