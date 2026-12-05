using System;
using System.Collections.Generic;
using System.Text;

namespace GradeBook.App;

/// <summary>Writes technical errors to a file named error.log next to the application.</summary>
internal static class AppLog
{
    private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "error.log");

    public static void Write(Exception ex)
    {
        try { File.AppendAllText(FilePath, $"{DateTime.Now:s}  {ex}{Environment.NewLine}{Environment.NewLine}"); }
        catch { /*Log should not crash the application*/ }
    }
}
