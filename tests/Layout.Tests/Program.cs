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
// Synthetic physical monitor coordinates and measured resize borders at common DPI scales.
// The layout fraction must not change with DPI, only the invisible border compensation.
foreach (int scale in new[] {100, 125, 150, 175, 200})
{
    int border = 8 * scale / 100;
    var scaledWork = new LayoutRect(-2560, 40, 0, 1400);
    var visible = new LayoutRect(-2500, 60, -1800, 700);
    var outer = new LayoutRect(visible.Left - border, visible.Top, visible.Right + border, visible.Bottom + border);
    foreach (string command in new[] {"columns 3", "columns 4", "rows 3", "rows 4", "grid 3x2", "grid 2x3"})
    {
        var spec = Parse(command);
        var cells = spec.Cells(scaledWork, spec.Columns * spec.Rows);
        Check(cells.Sum(c => (long)c.Width * c.Height) == (long)scaledWork.Width * scaledWork.Height, "Full physical work area");
        foreach (var cell in cells)
        {
            var target = cell.OuterBoundsFor(outer, visible);
            Check(target.Left + border == cell.Left && target.Top == cell.Top &&
                target.Right - border == cell.Right && target.Bottom - border == cell.Bottom, $"Frame compensation {scale}%");
        }
    }
    var requested = new LayoutRect(-2560, 40, -1920, 1400);
    Check(requested.Matches(new(-2559, 40, -1920, 1399)), "Rounding tolerance");
    Check(!requested.Matches(new(-2560, 40, -1800, 1400)), "Reject min-size overflow");
}
Console.WriteLine("All layout and physical-frame geometry tests passed.");
