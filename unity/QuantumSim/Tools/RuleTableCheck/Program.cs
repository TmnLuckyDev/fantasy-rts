using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using AshAndIron.QuantumData;

static class Program
{
    static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("Usage: RuleTableCheck <rules-export.json>");
            return 2;
        }
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(args[0]));
            int count = 0;
            foreach (var item in json.RootElement.EnumerateObject())
            {
                if (item.Name == "maps") continue; // AI-234 validates map data independently.
                object table = item.Name == "rulesets" ? Rulesets.Rows : Member(typeof(RulesTables), item.Name);
                count += Check(item.Value, table, item.Name);
            }
            Console.WriteLine($"P0_RULE_TABLES_EQUAL races={RulesTables.Races.Count} leaves={count}");
            return 0;
        }
        catch (Exception ex) when (ex is IOException || ex is JsonException || ex is InvalidDataException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    static object Member(object parent, string key)
    {
        if (parent is IDictionary dictionary) return dictionary[key];
        if (parent == null) return null;
        string name = Regex.Replace(key, "(?:^|[-_ ])([a-z0-9])", match => match.Groups[1].Value.ToUpperInvariant(), RegexOptions.IgnoreCase);
        if (parent is Type type)
        {
            var field = type.GetField(name, BindingFlags.Public | BindingFlags.Static);
            return field == null ? type.GetNestedType(name) : field.GetValue(null);
        }
        return parent.GetType().GetField(name)?.GetValue(parent);
    }

    static int Check(JsonElement expected, object actual, string path)
    {
        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                int count = 0;
                foreach (var property in expected.EnumerateObject())
                    count += Check(property.Value, Member(actual, property.Name), path + "/" + property.Name);
                return count;
            case JsonValueKind.Array:
                if (actual is IEnumerable sequence && !(actual is string))
                {
                    var items = sequence.GetEnumerator();
                    int index = 0;
                    foreach (var element in expected.EnumerateArray())
                    {
                        if (!items.MoveNext()) throw new InvalidDataException("Shorter compiled array at " + path);
                        Check(element, items.Current, path + "/" + index++);
                    }
                    if (items.MoveNext()) throw new InvalidDataException("Longer compiled array at " + path);
                    return index;
                }
                break;
            case JsonValueKind.Number:
                if (actual is int number && number == expected.GetInt32()) return 1;
                break;
            case JsonValueKind.String:
                if (actual is string text && text == expected.GetString()) return 1;
                break;
        }
        throw new InvalidDataException($"Table mismatch at {path}: expected {expected}, found {actual ?? "(missing)"}");
    }
}
