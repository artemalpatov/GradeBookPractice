using System;
using System.Collections.Generic;
using System.Text;

namespace GradeBook.App
{
    public static class SessionManager
    {
        private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "session.txt");

        public static string? GetSavedEmail()
        {
            try { return File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : null; }
            catch { return null; }
        }

        public static void Save(string email)
        {
            try { File.WriteAllText(FilePath, email); }
            catch { }
        }

        public static void Clear()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch { }
        }
    }
}
