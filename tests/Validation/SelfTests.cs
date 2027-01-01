using System;
using System.IO;
using System.Linq;
using System.Xml;

namespace ZeroXEdit.Validation
{
    internal static partial class Validation
    {
        private static void Reject(string name, Action test)
        {
            int before = Errors.Count;
            try { test(); }
            catch (XmlException) { return; }
            catch (InvalidDataException) { return; }
            if (Errors.Count == before) Errors.Add("Validator regression: accepted " + name);
            else Errors.RemoveRange(before, Errors.Count - before);
        }

        // Negative fixtures run entirely in memory. Positive fixtures must emit no diagnostics.
        private static void SelfTests()
        {
            Format("test", "{1} {{x}} {0:N0}", "{{x}} {0:N0} {1}");
            Reject("missing repeated placeholder", () => Format("test", "{0}", "{0} {0}"));
            Reject("changed format", () => Format("test", "{0}", "{0:N0}"));
            Reject("unbalanced braces", () => Format("test", "{0}}", "{0}"));
            Reject("changed shortcut", () => Format("test", "Ctrl+F", "Ctrl+H"));
            Reject("unfinished string", () => Plain("test", "TODO"));
            Plain("test", "Seleccionar todo");
            Plain("test", "Calcule o SHA-256 de todo o arquivo.");
            Check(Signature(Protected, "Escolher") == "", "Esc fixture", "Shortcut inside a word.");
            const string sample = "49 44 ?? 00, ??";
            Check(GuideTokens(sample + " and ??", sample) && !GuideTokens("49 44 00 ??", sample) &&
                  !GuideTokens("49 44 ?? 00", sample), "guide fixture", "Wrong wildcard or sample handling.");
            Reject("invalid Unicode", () => Plain("test", "x\uFFFD"));
            Reject("markup", () => Plain("test", "<b>Save</b>"));
            Reject("copied sentence", () => Translation("fr", "test", "test", "Open a file.", "Open a file."));
            Reject("UTF-16 overflow", () => Plain("test", "x\U0001F600", 2));
            string description = new string('a', 10000);
            Plain("test", Value(ParseJson("{\"text\":\"" + description + "\"}"), "text"), 10000);
            Reject("duplicate JSON field", () => ParseJson("{\"x\":{\"y\":1,\"y\":2}}"));
            Reject("trailing comma", () => ParseJson("{\"x\":1,}"));
            Reject("invalid JSON", () => ParseJson("{\"x\":}"));
            Reject("bad Store link", () => Url(ParseJson("{\"url\":\"http://example.org\"}"), "url", Policy));
            Reject("missing named token", () => Copy("fr", "test", "Voir le menu", 100, "{recent}"));
            Reject("invalid PNG", () => Png(new byte[64], 1550, 1000));
            Reject("duplicate key", () => SameSet("test", new[] {"k", "k"}, new[] {"k"}));
            Reject("missing key", () => SameSet("test", new[] {"k"}, new[] {"k", "b"}));
            Reject("obsolete key", () => SameSet("test", new[] {"k", "b"}, new[] {"k"}));
            Check(Categories("ar").Length == 6 && Categories("ja").Single() == "other" &&
                  Categories("fr").Contains("many") && !Categories("ru").Contains("other"),
                  "plural fixture", "Wrong reachable categories.");
            int before = Warnings.Count;
            Scan("fixture", Code("// Text = \"Comment\";\nText = \"Save\"; AccessibleName = \"Help\"; Text = \"SHA-256\";"));
            Scan("fixture", Code("return SHStrDupW(L\"Edit here\", title);"));
            Check(Warnings.Count - before == 3, "source fixture", "Expected three UI candidates.");
            const string sentence = "The search found a matching byte.";
            Translation("fr", "test", "test", "Un résultat. " + sentence, "Found. " + sentence);
            Check(Warnings.Count - before == 4, "copy fixture", "Expected partial translation warning.");
            Warnings.RemoveRange(before, Warnings.Count - before);
        }
    }
}
