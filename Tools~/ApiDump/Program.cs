using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;

// Dev-only: prints public API of selected types from managed DLLs (no Unity needed).
class Provider : ISignatureTypeProvider<string, object>
{
    public string GetArrayType(string e, ArrayShape s) => e + "[" + new string(',', s.Rank - 1) + "]";
    public string GetByReferenceType(string e) => "ref " + e;
    public string GetFunctionPointerType(MethodSignature<string> s) => "fnptr";
    public string GetGenericInstantiation(string g, ImmutableArray<string> a) => g + "<" + string.Join(",", a) + ">";
    public string GetGenericMethodParameter(object c, int i) => "!!" + i;
    public string GetGenericTypeParameter(object c, int i) => "!" + i;
    public string GetModifiedType(string m, string u, bool r) => u;
    public string GetPinnedType(string e) => e;
    public string GetPointerType(string e) => e + "*";
    public string GetPrimitiveType(PrimitiveTypeCode t) => t.ToString().ToLower();
    public string GetSZArrayType(string e) => e + "[]";
    MetadataReader R(object c) => (MetadataReader)c;
    public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte k) { var d = r.GetTypeDefinition(h); return r.GetString(d.Name); }
    public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte k) { var d = r.GetTypeReference(h); return r.GetString(d.Name); }
    public string GetTypeFromSpecification(MetadataReader r, object c, TypeSpecificationHandle h, byte k) => r.GetTypeSpecification(h).DecodeSignature(this, c);
}

static class P
{
    static void Main(string[] args)
    {
        var dll = args[0];
        var names = new HashSet<string>(args.Skip(1));
        using var fs = File.OpenRead(dll);
        using var pe = new PEReader(fs);
        var r = pe.GetMetadataReader();
        var prov = new Provider();
        foreach (var th in r.TypeDefinitions)
        {
            var t = r.GetTypeDefinition(th);
            var name = r.GetString(t.Name);
            var ns = r.GetString(t.Namespace);
            var full = (ns.Length > 0 ? ns + "." : "") + name;
            if (names.Count > 0 && !names.Contains(name) && !names.Contains(full)) continue;
            string baseName = "";
            if (!t.BaseType.IsNil)
            {
                baseName = t.BaseType.Kind == HandleKind.TypeReference ? r.GetString(r.GetTypeReference((TypeReferenceHandle)t.BaseType).Name)
                         : t.BaseType.Kind == HandleKind.TypeDefinition ? r.GetString(r.GetTypeDefinition((TypeDefinitionHandle)t.BaseType).Name) : "?";
            }
            Console.WriteLine($"=== {full} : {baseName}  [{t.Attributes}]");
            foreach (var fh in t.GetFields())
            {
                var f = r.GetFieldDefinition(fh);
                if ((f.Attributes & System.Reflection.FieldAttributes.FieldAccessMask) < System.Reflection.FieldAttributes.Family) continue;
                var sig = f.DecodeSignature(prov, null);
                Console.WriteLine($"  field {((f.Attributes & System.Reflection.FieldAttributes.Static) != 0 ? "static " : "")}{sig} {r.GetString(f.Name)}");
            }
            foreach (var mh in t.GetMethods())
            {
                var m = r.GetMethodDefinition(mh);
                var acc = m.Attributes & System.Reflection.MethodAttributes.MemberAccessMask;
                if (acc < System.Reflection.MethodAttributes.Family) continue;
                var sig = m.DecodeSignature(prov, null);
                var ps = new List<string>();
                var plist = m.GetParameters().Select(p => r.GetParameter(p)).Where(p => p.SequenceNumber > 0).OrderBy(p => p.SequenceNumber).ToList();
                for (int i = 0; i < sig.ParameterTypes.Length; i++)
                {
                    var pn = i < plist.Count ? r.GetString(plist[i].Name) : "p" + i;
                    var ptxt = sig.ParameterTypes[i];
                    if (i < plist.Count && (plist[i].Attributes & System.Reflection.ParameterAttributes.Out) != 0 && ptxt.StartsWith("ref ")) ptxt = "out " + ptxt.Substring(4);
                    ps.Add(ptxt + " " + pn);
                }
                var st = (m.Attributes & System.Reflection.MethodAttributes.Static) != 0 ? "static " : "";
                Console.WriteLine($"  {st}{sig.ReturnType} {r.GetString(m.Name)}({string.Join(", ", ps)})");
            }
            foreach (var nh in t.GetNestedTypes())
            {
                var n = r.GetTypeDefinition(nh);
                Console.WriteLine($"  nested {r.GetString(n.Name)}");
                foreach (var fh in n.GetFields())
                {
                    var f = r.GetFieldDefinition(fh);
                    if ((f.Attributes & System.Reflection.FieldAttributes.FieldAccessMask) < System.Reflection.FieldAttributes.Family) continue;
                    Console.WriteLine($"      {r.GetString(f.Name)}");
                }
            }
        }
    }
}
