using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace ZeroXEdit.Validation
{
    internal static partial class Validation
    {
        // Keep member order and duplicates until checked. Framework's JSON reader maps names
        // such as "1.6.0" to an attribute when they cannot be used as XML element names.
        private static string Key(XElement e) { return (string)e.Attribute("item") ?? e.Name.LocalName; }

        private static XElement ParseJson(string text)
        {
            // Some Framework versions accept trailing commas and non-JSON number tokens.
            string structure = Regex.Replace(text, @"""(?:[^""\\\x00-\x1f]|\\(?:[""\\/bfnrt]|u[0-9A-Fa-f]{4}))*""", "S");
            if (Regex.IsMatch(structure, @",\s*[\]}]") ||
                Regex.IsMatch(Regex.Replace(structure, @"true|false|null|-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?", "N"),
                              @"[^SN\[\]{}:, \t\r\n]|[SN]\s*[SN]"))
                throw new InvalidDataException("Invalid JSON token, escape or trailing comma.");
            var quotas = new XmlDictionaryReaderQuotas { MaxStringContentLength = 100000 };
            using (var reader = JsonReaderWriterFactory.CreateJsonReader(Utf8.GetBytes(text), quotas))
            {
                var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
                foreach (var e in document.Descendants())
                {
                    if ((string)e.Attribute("type") == "object")
                    {
                        var duplicate = e.Elements().GroupBy(Key).FirstOrDefault(g => g.Count() > 1);
                        if (duplicate != null) throw new InvalidDataException("Duplicate JSON field " + duplicate.Key);
                    }
                    if ((string)e.Attribute("type") == "string")
                    {
                        Utf8.GetByteCount(e.Value);
                        if (e.Value.Contains("\uFFFD")) throw new InvalidDataException("Replacement character in " + Key(e));
                    }
                }
                return document.Root;
            }
        }

        private static XElement Field(XElement parent, string name, string type = "object")
        {
            var e = parent.Elements().FirstOrDefault(x => Key(x) == name);
            if (e == null || (string)e.Attribute("type") != type)
                throw new InvalidDataException("Expected " + type + " at " + Key(parent) + "/" + name);
            return e;
        }

        private static string Value(XElement obj, string name) { return Field(obj, name, "string").Value; }

        private static string StringItem(XElement e)
        {
            if ((string)e.Attribute("type") != "string") throw new InvalidDataException("Expected string in " + Key(e.Parent));
            return e.Value;
        }

        private static string[] Items(XElement obj, string key)
        {
            return Field(obj, key, "array").Elements().Select(StringItem).ToArray();
        }

        private static void Fields(XElement obj, string names)
        {
            SameSet(Key(obj), obj.Elements().Select(Key), names.Split(' '));
        }

        private static void Expect(XElement obj, string name, string value)
        {
            Check(Value(obj, name) == value, Key(obj) + "/" + name, "Expected " + value);
        }
    }
}
