internal static class Language
{
    public static bool English { get; set; }
    public static string Text(string ru, string en) { return English ? en : ru; }
}
